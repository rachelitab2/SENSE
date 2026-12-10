using Dapper;
using Npgsql;
using Sense.Api.Ventas;

namespace Sense.Api.Data;

/// <summary>
/// Ventas del negocio (RFC-012). Registrar una venta es una sola transacción: descuenta el
/// inventario, inserta la venta y su detalle y calcula el total. Toda consulta filtra por negocio_id.
/// </summary>
public sealed class VentaRepository(DatabaseConnection database)
{
    private sealed class ProductoDescontado
    {
        public string Nombre { get; init; } = "";
        public decimal PrecioVenta { get; init; }
    }

    private sealed class EstadoProducto
    {
        public string Nombre { get; init; } = "";
        public decimal Cantidad { get; init; }
    }

    private sealed class FilaVenta
    {
        public long Id { get; init; }
        public DateTime Fecha { get; init; }
        public decimal Total { get; init; }
        public long UsuarioId { get; init; }
        public string UsuarioNombre { get; init; } = "";
    }

    /// <summary>
    /// Registra una venta. Si cualquier línea falla, no cambia nada: ni inventario ni ventas.
    /// Lanza <see cref="StockInsuficienteException"/> o <see cref="ProductoNoVendibleException"/>.
    /// </summary>
    public async Task<VentaResponse> RegistrarAsync(
        long negocioId, long usuarioId, IEnumerable<LineaVentaRequest> lineas, CancellationToken ct)
    {
        // Un mismo producto repetido se suma en una sola línea. Se procesa ordenado por id
        // para que dos ventas simultáneas bloqueen las filas en el mismo orden (sin interbloqueos).
        var pedidas = lineas
            .GroupBy(l => l.ProductoId!.Value)
            .Select(g => (ProductoId: g.Key, Cantidad: g.Sum(l => l.Cantidad!.Value)))
            .OrderBy(l => l.ProductoId)
            .ToList();

        await using var conexion = await database.AbrirAsync(ct);
        await using var transaccion = await conexion.BeginTransactionAsync(ct);

        var vendidos = new List<(long ProductoId, decimal Cantidad, decimal Precio)>();
        foreach (var (productoId, cantidad) in pedidas)
        {
            // Descuenta solo si alcanza. El precio sale de la base de datos, nunca de la solicitud.
            var descontado = await conexion.QuerySingleOrDefaultAsync<ProductoDescontado>(new CommandDefinition(
                """
                UPDATE inventarios i
                SET cantidad = i.cantidad - @cantidad, actualizado_en = now()
                FROM productos p
                WHERE i.producto_id = @productoId AND i.negocio_id = @negocioId
                  AND p.id = i.producto_id AND p.negocio_id = i.negocio_id
                  AND p.activo AND i.cantidad >= @cantidad
                RETURNING p.nombre AS Nombre, p.precio_venta AS PrecioVenta
                """,
                new { productoId, negocioId, cantidad }, transaccion, cancellationToken: ct));

            if (descontado is null)
            {
                throw await ExplicarFalloAsync(conexion, transaccion, negocioId, productoId, cantidad, ct);
            }

            vendidos.Add((productoId, cantidad, descontado.PrecioVenta));
        }

        var venta = await conexion.QuerySingleAsync<(long Id, DateTime Fecha)>(new CommandDefinition(
            "INSERT INTO ventas (negocio_id, usuario_id, total) VALUES (@negocioId, @usuarioId, 0) RETURNING id, fecha",
            new { negocioId, usuarioId }, transaccion, cancellationToken: ct));

        foreach (var (productoId, cantidad, precio) in vendidos)
        {
            await conexion.ExecuteAsync(new CommandDefinition(
                """
                INSERT INTO detalle_ventas (negocio_id, venta_id, producto_id, cantidad, precio_unitario)
                VALUES (@negocioId, @ventaId, @productoId, @cantidad, @precio)
                """,
                new { negocioId, ventaId = venta.Id, productoId, cantidad, precio },
                transaccion, cancellationToken: ct));
        }

        // El total es la suma de los subtotales calculados por la base de datos.
        await conexion.ExecuteAsync(new CommandDefinition(
            """
            UPDATE ventas
            SET total = (SELECT COALESCE(sum(subtotal), 0) FROM detalle_ventas
                         WHERE negocio_id = @negocioId AND venta_id = @ventaId)
            WHERE id = @ventaId AND negocio_id = @negocioId
            """,
            new { negocioId, ventaId = venta.Id }, transaccion, cancellationToken: ct));

        await transaccion.CommitAsync(ct);
        return (await ObtenerAsync(conexion, negocioId, venta.Id, ct))!;
    }

    public async Task<VentaResponse?> ObtenerAsync(long negocioId, long id, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        return await ObtenerAsync(conexion, negocioId, id, ct);
    }

    /// <summary>Historial del más reciente al más antiguo. <c>desde</c> y <c>hasta</c> son inclusivos.</summary>
    public async Task<PaginaVentas> ListarAsync(
        long negocioId, DateTimeOffset? desde, DateTimeOffset? hasta, int pagina, int tamano, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        var parametros = new
        {
            negocioId,
            desde = desde?.UtcDateTime,
            hasta = hasta?.UtcDateTime,
            limite = tamano,
            salto = (pagina - 1) * tamano,
        };

        const string Filtro = """
            WHERE v.negocio_id = @negocioId
              AND (@desde::timestamptz IS NULL OR v.fecha >= @desde::timestamptz)
              AND (@hasta::timestamptz IS NULL OR v.fecha <= @hasta::timestamptz)
            """;

        var total = await conexion.ExecuteScalarAsync<int>(new CommandDefinition(
            $"SELECT count(*) FROM ventas v {Filtro}", parametros, cancellationToken: ct));

        var items = await conexion.QueryAsync<VentaResumen>(new CommandDefinition(
            $"""
            SELECT v.id AS Id, v.fecha AS Fecha, v.total AS Total, u.nombre AS UsuarioNombre,
                   (SELECT count(*)::int FROM detalle_ventas d
                    WHERE d.negocio_id = v.negocio_id AND d.venta_id = v.id) AS Lineas
            FROM ventas v
            JOIN usuarios u ON u.negocio_id = v.negocio_id AND u.id = v.usuario_id
            {Filtro}
            ORDER BY v.fecha DESC, v.id DESC
            LIMIT @limite OFFSET @salto
            """,
            parametros, cancellationToken: ct));

        return new PaginaVentas(items.AsList(), pagina, tamano, total, (int)Math.Ceiling(total / (double)tamano));
    }

    private static async Task<VentaResponse?> ObtenerAsync(
        NpgsqlConnection conexion, long negocioId, long id, CancellationToken ct)
    {
        var fila = await conexion.QuerySingleOrDefaultAsync<FilaVenta>(new CommandDefinition(
            """
            SELECT v.id AS Id, v.fecha AS Fecha, v.total AS Total,
                   v.usuario_id AS UsuarioId, u.nombre AS UsuarioNombre
            FROM ventas v
            JOIN usuarios u ON u.negocio_id = v.negocio_id AND u.id = v.usuario_id
            WHERE v.id = @id AND v.negocio_id = @negocioId
            """,
            new { id, negocioId }, cancellationToken: ct));
        if (fila is null)
        {
            return null;
        }

        var lineas = await conexion.QueryAsync<DetalleVentaResponse>(new CommandDefinition(
            """
            SELECT d.producto_id AS ProductoId, p.nombre AS ProductoNombre, p.codigo AS ProductoCodigo,
                   d.cantidad AS Cantidad, d.precio_unitario AS PrecioUnitario, d.subtotal AS Subtotal
            FROM detalle_ventas d
            JOIN productos p ON p.negocio_id = d.negocio_id AND p.id = d.producto_id
            WHERE d.venta_id = @id AND d.negocio_id = @negocioId
            ORDER BY d.id
            """,
            new { id, negocioId }, cancellationToken: ct));

        return new VentaResponse(fila.Id, fila.Fecha, fila.Total, fila.UsuarioId, fila.UsuarioNombre, lineas.AsList());
    }

    /// <summary>Distingue entre un producto inexistente o dado de baja y uno sin existencias suficientes.</summary>
    private static async Task<Exception> ExplicarFalloAsync(
        NpgsqlConnection conexion, NpgsqlTransaction transaccion, long negocioId, long productoId,
        decimal solicitada, CancellationToken ct)
    {
        var estado = await conexion.QuerySingleOrDefaultAsync<EstadoProducto>(new CommandDefinition(
            """
            SELECT p.nombre AS Nombre, COALESCE(i.cantidad, 0) AS Cantidad
            FROM productos p
            LEFT JOIN inventarios i ON i.negocio_id = p.negocio_id AND i.producto_id = p.id
            WHERE p.id = @productoId AND p.negocio_id = @negocioId AND p.activo
            """,
            new { productoId, negocioId }, transaccion, cancellationToken: ct));

        return estado is null
            ? new ProductoNoVendibleException(productoId)
            : new StockInsuficienteException(productoId, estado.Nombre, estado.Cantidad, solicitada);
    }
}
