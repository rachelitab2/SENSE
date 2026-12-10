using Dapper;
using Npgsql;
using Sense.Api.Catalogo;
using Sense.Api.Importacion;

namespace Sense.Api.Data;

/// <summary>
/// Productos e inventario del negocio (RFC-011). Toda consulta filtra por negocio_id,
/// que sale del token del usuario y nunca de la solicitud.
/// </summary>
public sealed class ProductoRepository(DatabaseConnection database)
{
    private const string Seleccion = """
        SELECT p.id                        AS Id,
               p.codigo                    AS Codigo,
               p.nombre                    AS Nombre,
               p.categoria_id              AS CategoriaId,
               c.nombre                    AS CategoriaNombre,
               p.precio_venta              AS PrecioVenta,
               p.costo                     AS Costo,
               p.activo                    AS Activo,
               COALESCE(i.cantidad, 0)     AS Cantidad,
               COALESCE(i.stock_minimo, 0) AS StockMinimo
        FROM productos p
        LEFT JOIN categorias c  ON c.negocio_id = p.negocio_id AND c.id = p.categoria_id
        LEFT JOIN inventarios i ON i.negocio_id = p.negocio_id AND i.producto_id = p.id
        """;

    /// <summary>Productos activos, con búsqueda por nombre o código y filtro por categoría.</summary>
    public async Task<IReadOnlyList<ProductoResponse>> ListarAsync(
        long negocioId, string? buscar, long? categoriaId, CancellationToken ct)
    {
        buscar = string.IsNullOrWhiteSpace(buscar) ? null : buscar.Trim();
        await using var conexion = await database.AbrirAsync(ct);
        // position() en lugar de ILIKE: el texto buscado no actúa como comodín (% o _).
        var filas = await conexion.QueryAsync<ProductoResponse>(new CommandDefinition(
            $"""
            {Seleccion}
            WHERE p.negocio_id = @negocioId AND p.activo
              AND (@buscar::text IS NULL
                   OR position(lower(@buscar::text) in lower(p.nombre)) > 0
                   OR position(lower(@buscar::text) in lower(coalesce(p.codigo, ''))) > 0)
              AND (@categoriaId::bigint IS NULL OR p.categoria_id = @categoriaId::bigint)
            ORDER BY p.nombre, p.id
            """,
            new { negocioId, buscar, categoriaId }, cancellationToken: ct));
        return filas.AsList();
    }

    public async Task<ProductoResponse?> ObtenerAsync(long negocioId, long id, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        return await ObtenerAsync(conexion, negocioId, id, null, ct);
    }

    public async Task<ProductoResponse> CrearAsync(long negocioId, ProductoNuevoRequest datos, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        await using var transaccion = await conexion.BeginTransactionAsync(ct);

        long id;
        try
        {
            id = await conexion.ExecuteScalarAsync<long>(new CommandDefinition(
                """
                INSERT INTO productos (negocio_id, categoria_id, codigo, nombre, precio_venta, costo)
                VALUES (@negocioId, @categoriaId, @codigo, @nombre, @precioVenta, @costo)
                RETURNING id
                """,
                new
                {
                    negocioId,
                    categoriaId = datos.CategoriaId,
                    codigo = NormalizarCodigo(datos.Codigo),
                    nombre = datos.Nombre.Trim(),
                    precioVenta = datos.PrecioVenta,
                    costo = datos.Costo,
                },
                transaccion, cancellationToken: ct));

            await conexion.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
                VALUES (@id, @negocioId, @cantidad, @stockMinimo)
                """,
                new { id, negocioId, cantidad = datos.CantidadInicial ?? 0m, stockMinimo = datos.StockMinimo ?? 0m },
                transaccion, cancellationToken: ct));
        }
        catch (PostgresException e)
        {
            throw Traducir(e);
        }

        await transaccion.CommitAsync(ct);
        return (await ObtenerAsync(conexion, negocioId, id, null, ct))!;
    }

    /// <summary>Modifica los datos de un producto activo. null si no existe en el negocio.</summary>
    public async Task<ProductoResponse?> ActualizarAsync(
        long negocioId, long id, ProductoActualizarRequest datos, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        int filas;
        try
        {
            filas = await conexion.ExecuteAsync(new CommandDefinition(
                """
                UPDATE productos
                SET categoria_id = @categoriaId, codigo = @codigo, nombre = @nombre,
                    precio_venta = @precioVenta, costo = @costo
                WHERE id = @id AND negocio_id = @negocioId AND activo
                """,
                new
                {
                    id,
                    negocioId,
                    categoriaId = datos.CategoriaId,
                    codigo = NormalizarCodigo(datos.Codigo),
                    nombre = datos.Nombre.Trim(),
                    precioVenta = datos.PrecioVenta,
                    costo = datos.Costo,
                },
                cancellationToken: ct));
        }
        catch (PostgresException e)
        {
            throw Traducir(e);
        }

        return filas == 0 ? null : await ObtenerAsync(conexion, negocioId, id, null, ct);
    }

    /// <summary>Ajusta la cantidad y el mínimo de un producto activo. null si no existe.</summary>
    public async Task<ProductoResponse?> AjustarInventarioAsync(
        long negocioId, long id, InventarioRequest datos, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        var filas = await conexion.ExecuteAsync(new CommandDefinition(
            """
            UPDATE inventarios i
            SET cantidad = @cantidad, stock_minimo = @stockMinimo, actualizado_en = now()
            FROM productos p
            WHERE i.producto_id = @id AND i.negocio_id = @negocioId
              AND p.id = i.producto_id AND p.negocio_id = i.negocio_id AND p.activo
            """,
            new { id, negocioId, cantidad = datos.Cantidad, stockMinimo = datos.StockMinimo },
            cancellationToken: ct));

        return filas == 0 ? null : await ObtenerAsync(conexion, negocioId, id, null, ct);
    }

    /// <summary>
    /// Si el producto tiene ventas se marca activo = false para no romper detalle_ventas;
    /// si no, se borra. false si no existe (o ya estaba dado de baja).
    /// </summary>
    public async Task<bool> EliminarAsync(long negocioId, long id, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        var afectados = await conexion.ExecuteScalarAsync<long>(new CommandDefinition(
            """
            WITH objetivo AS (
                SELECT p.id, EXISTS (
                    SELECT 1 FROM detalle_ventas d
                    WHERE d.negocio_id = p.negocio_id AND d.producto_id = p.id) AS con_ventas
                FROM productos p
                WHERE p.id = @id AND p.negocio_id = @negocioId AND p.activo
            ),
            baja AS (
                UPDATE productos SET activo = false
                WHERE id IN (SELECT id FROM objetivo WHERE con_ventas) AND negocio_id = @negocioId
                RETURNING id
            ),
            borrado AS (
                DELETE FROM productos
                WHERE id IN (SELECT id FROM objetivo WHERE NOT con_ventas) AND negocio_id = @negocioId
                RETURNING id
            )
            SELECT (SELECT count(*) FROM baja) + (SELECT count(*) FROM borrado)
            """,
            new { id, negocioId }, cancellationToken: ct));
        return afectados > 0;
    }

    /// <summary>
    /// Importa un lote de productos (RFC-014): los códigos que ya existen en el negocio se actualizan
    /// y los demás se crean, junto con las categorías que falten. Todo ocurre en una sola
    /// transacción; con <paramref name="guardar"/> en false solo cuenta lo que haría, sin escribir.
    /// Un producto dado de baja que reaparece en el archivo se reactiva.
    /// </summary>
    public async Task<ResumenLote> ImportarLoteAsync(
        long negocioId, IReadOnlyList<FilaProducto> filas, bool guardar, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        await using var transaccion = await conexion.BeginTransactionAsync(ct);
        try
        {
            // Categorías: se comparan sin distinguir mayúsculas; el nombre nuevo conserva la primera grafía.
            var categorias = (await conexion.QueryAsync<(long Id, string Nombre)>(new CommandDefinition(
                "SELECT id, nombre FROM categorias WHERE negocio_id = @negocioId",
                new { negocioId }, transaccion, cancellationToken: ct)))
                .ToDictionary(c => c.Nombre.ToLowerInvariant(), c => c.Id);

            var categoriasNuevas = 0;
            foreach (var nombre in filas.Select(f => f.Categoria).Where(c => c is not null).Cast<string>())
            {
                if (categorias.ContainsKey(nombre.ToLowerInvariant())) continue;
                categoriasNuevas++;
                categorias[nombre.ToLowerInvariant()] = guardar
                    ? await conexion.ExecuteScalarAsync<long>(new CommandDefinition(
                        "INSERT INTO categorias (negocio_id, nombre) VALUES (@negocioId, @nombre) RETURNING id",
                        new { negocioId, nombre }, transaccion, cancellationToken: ct))
                    : 0;
            }

            var existentes = (await conexion.QueryAsync<(long Id, string Codigo)>(new CommandDefinition(
                "SELECT id, codigo FROM productos WHERE negocio_id = @negocioId AND codigo = ANY(@codigos)",
                new { negocioId, codigos = filas.Select(f => f.Codigo).ToArray() },
                transaccion, cancellationToken: ct)))
                .ToDictionary(p => p.Codigo, p => p.Id, StringComparer.Ordinal);

            int nuevos = 0, actualizados = 0;
            foreach (var fila in filas)
            {
                long? categoriaId = fila.Categoria is null ? null : categorias[fila.Categoria.ToLowerInvariant()];
                if (existentes.TryGetValue(fila.Codigo, out var id))
                {
                    actualizados++;
                    if (!guardar) continue;
                    // Una celda vacía deja el valor actual (COALESCE): importar no borra datos.
                    await conexion.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE productos
                        SET nombre = @nombre, categoria_id = COALESCE(@categoriaId::bigint, categoria_id),
                            precio_venta = @precioVenta, costo = COALESCE(@costo::numeric, costo), activo = true
                        WHERE id = @id AND negocio_id = @negocioId
                        """,
                        new { id, negocioId, nombre = fila.Nombre, categoriaId, precioVenta = fila.PrecioVenta, costo = fila.Costo },
                        transaccion, cancellationToken: ct));
                    await conexion.ExecuteAsync(new CommandDefinition(
                        """
                        UPDATE inventarios
                        SET cantidad = COALESCE(@cantidad::numeric, cantidad),
                            stock_minimo = COALESCE(@stockMinimo::numeric, stock_minimo),
                            actualizado_en = now()
                        WHERE producto_id = @id AND negocio_id = @negocioId
                        """,
                        new { id, negocioId, cantidad = fila.Cantidad, stockMinimo = fila.StockMinimo },
                        transaccion, cancellationToken: ct));
                }
                else
                {
                    nuevos++;
                    if (!guardar) continue;
                    var nuevoId = await conexion.ExecuteScalarAsync<long>(new CommandDefinition(
                        """
                        INSERT INTO productos (negocio_id, categoria_id, codigo, nombre, precio_venta, costo)
                        VALUES (@negocioId, @categoriaId, @codigo, @nombre, @precioVenta, @costo)
                        RETURNING id
                        """,
                        new { negocioId, categoriaId, codigo = fila.Codigo, nombre = fila.Nombre, precioVenta = fila.PrecioVenta, costo = fila.Costo },
                        transaccion, cancellationToken: ct));
                    await conexion.ExecuteAsync(new CommandDefinition(
                        """
                        INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
                        VALUES (@id, @negocioId, @cantidad, @stockMinimo)
                        """,
                        new { id = nuevoId, negocioId, cantidad = fila.Cantidad ?? 0m, stockMinimo = fila.StockMinimo ?? 0m },
                        transaccion, cancellationToken: ct));
                }
            }

            if (guardar) await transaccion.CommitAsync(ct);
            return new ResumenLote(nuevos, actualizados, categoriasNuevas);
        }
        catch (PostgresException e)
        {
            throw Traducir(e);
        }
    }

    private static Task<ProductoResponse?> ObtenerAsync(
        NpgsqlConnection conexion, long negocioId, long id, NpgsqlTransaction? transaccion, CancellationToken ct) =>
        conexion.QuerySingleOrDefaultAsync<ProductoResponse>(new CommandDefinition(
            $"{Seleccion} WHERE p.id = @id AND p.negocio_id = @negocioId AND p.activo",
            new { id, negocioId }, transaccion, cancellationToken: ct));

    private static string? NormalizarCodigo(string? codigo) =>
        string.IsNullOrWhiteSpace(codigo) ? null : codigo.Trim();

    private static Exception Traducir(PostgresException e) => e.SqlState switch
    {
        PostgresErrorCodes.UniqueViolation => new CodigoEnUsoException(),
        PostgresErrorCodes.ForeignKeyViolation => new CategoriaInvalidaException(),
        _ => e,
    };
}
