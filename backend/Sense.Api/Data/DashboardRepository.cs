using Sense.Api.Catalogo;
using Dapper;
using Npgsql;

namespace Sense.Api.Data;

/// <summary>Indicadores principales del dashboard para un negocio (RFC-013).</summary>
public sealed record DashboardResumenResponse
{
    public decimal VentasHoyMonto { get; init; }
    public int VentasHoyCantidad { get; init; }
    public decimal VentasMesMonto { get; init; }
    public int VentasMesCantidad { get; init; }
    public int ProductosActivos { get; init; }
    public decimal ValorInventario { get; init; }
    public int ProductosBajoMinimo { get; init; }
}

/// <summary>
/// Consultas de indicadores del dashboard con Dapper sobre PostgreSQL (RFC-013).
/// Todas las consultas filtran explícitamente por negocio_id.
/// </summary>
public sealed class DashboardRepository(DatabaseConnection database)
{
    private NpgsqlDataSource Origen => database.DataSource
        ?? throw new ServicioNoDisponibleException(
            "La base de datos no está configurada: falta ConnectionStrings__Default.");

    /// <summary>Obtiene el resumen de ventas, productos e inventario del negocio.</summary>
    public async Task<DashboardResumenResponse> ObtenerResumenAsync(long negocioId, CancellationToken ct)
    {
        await using var conexion = await Origen.OpenConnectionAsync(ct);

        // "Hoy" y "este mes" se calculan en America/Santo_Domingo, la misma zona
        // que usa ReportesRepository para agrupar las ventas por día. El servidor
        // puede estar en UTC: sin esto, ambos resúmenes podrían discrepar en los bordes.
        const string sqlVentas = """
            WITH limites AS (
                SELECT
                    (date_trunc('day', now() AT TIME ZONE 'America/Santo_Domingo')
                        AT TIME ZONE 'America/Santo_Domingo') AS hoy,
                    (date_trunc('month', now() AT TIME ZONE 'America/Santo_Domingo')
                        AT TIME ZONE 'America/Santo_Domingo') AS mes
            )
            SELECT
                COALESCE(SUM(CASE WHEN v.fecha >= l.hoy THEN v.total ELSE 0 END), 0) AS VentasHoyMonto,
                COUNT(*) FILTER (WHERE v.fecha >= l.hoy)::int AS VentasHoyCantidad,
                COALESCE(SUM(CASE WHEN v.fecha >= l.mes THEN v.total ELSE 0 END), 0) AS VentasMesMonto,
                COUNT(*) FILTER (WHERE v.fecha >= l.mes)::int AS VentasMesCantidad
            FROM ventas v
            CROSS JOIN limites l
            WHERE v.negocio_id = @negocioId
              AND v.fecha >= l.mes;
            """;

        var ventas = await conexion.QuerySingleAsync<(
            decimal VentasHoyMonto,
            int VentasHoyCantidad,
            decimal VentasMesMonto,
            int VentasMesCantidad)>(new CommandDefinition(sqlVentas, new { negocioId }, cancellationToken: ct));

        const string sqlInventario = """
            SELECT
                COUNT(*) FILTER (WHERE p.activo = true)::int AS ProductosActivos,
                COALESCE(SUM(CASE WHEN p.activo = true THEN COALESCE(i.cantidad, 0) * COALESCE(p.costo, 0) ELSE 0 END), 0) AS ValorInventario,
                COUNT(*) FILTER (WHERE p.activo = true AND i.producto_id IS NOT NULL AND i.cantidad <= i.stock_minimo)::int AS ProductosBajoMinimo
            FROM productos p
            LEFT JOIN inventarios i
                ON i.negocio_id = p.negocio_id
               AND i.producto_id = p.id
            WHERE p.negocio_id = @negocioId;
            """;

        var inventario = await conexion.QuerySingleAsync<(
            int ProductosActivos,
            decimal ValorInventario,
            int ProductosBajoMinimo)>(new CommandDefinition(sqlInventario, new { negocioId }, cancellationToken: ct));

        return new DashboardResumenResponse
        {
            VentasHoyMonto = ventas.VentasHoyMonto,
            VentasHoyCantidad = ventas.VentasHoyCantidad,
            VentasMesMonto = ventas.VentasMesMonto,
            VentasMesCantidad = ventas.VentasMesCantidad,
            ProductosActivos = inventario.ProductosActivos,
            ValorInventario = inventario.ValorInventario,
            ProductosBajoMinimo = inventario.ProductosBajoMinimo,
        };
    }

    /// <summary>Obtiene los productos activos con existencias iguales o inferiores al mínimo.</summary>
public async Task<IReadOnlyList<ProductoResponse>> ObtenerProductosBajoMinimoAsync(
    long negocioId, CancellationToken ct)
{
    await using var conexion = await Origen.OpenConnectionAsync(ct);

    const string sql = """
        SELECT p.id AS Id,
               p.codigo AS Codigo,
               p.nombre AS Nombre,
               p.categoria_id AS CategoriaId,
               c.nombre AS CategoriaNombre,
               p.precio_venta AS PrecioVenta,
               p.costo AS Costo,
               p.activo AS Activo,
               i.cantidad AS Cantidad,
               i.stock_minimo AS StockMinimo
        FROM productos p
        INNER JOIN inventarios i
            ON i.negocio_id = p.negocio_id
           AND i.producto_id = p.id
        LEFT JOIN categorias c
            ON c.negocio_id = p.negocio_id
           AND c.id = p.categoria_id
        WHERE p.negocio_id = @negocioId
          AND p.activo = true
          AND i.cantidad <= i.stock_minimo
        ORDER BY p.nombre, p.id;
        """;

    var resultados = await conexion.QueryAsync<ProductoResponse>(
        new CommandDefinition(sql, new { negocioId }, cancellationToken: ct));

    return resultados.AsList();
}
}
