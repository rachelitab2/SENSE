using Dapper;
using Npgsql;

namespace Sense.Api.Data;

/// <summary>Ventas agrupadas por día para un negocio (RFC-013).</summary>
public sealed record VentaPorDiaResponse
{
    public DateOnly Fecha { get; init; }
    public int CantidadVentas { get; init; }
    public decimal MontoTotal { get; init; }
}

/// <summary>Producto ordenado por cantidad total vendida (RFC-013).</summary>
public sealed record ProductoMasVendidoResponse
{
    public long ProductoId { get; init; }
    public string Nombre { get; init; } = string.Empty;
    public decimal CantidadVendida { get; init; }
}

/// <summary>Consultas de reportes de ventas mediante Dapper.</summary>
public sealed class ReportesRepository(DatabaseConnection database)
{
    private NpgsqlDataSource Origen => database.DataSource
        ?? throw new ServicioNoDisponibleException(
            "La base de datos no está configurada: falta ConnectionStrings__Default.");

    /// <summary>Obtiene las ventas agrupadas por día, incluyendo días sin ventas.</summary>
    public async Task<IReadOnlyList<VentaPorDiaResponse>> ObtenerVentasPorDiaAsync(
        long negocioId,
        DateOnly desde,
        DateOnly hasta,
        CancellationToken ct)


    {
        await using var conexion = await Origen.OpenConnectionAsync(ct);

        const string sql = """
            WITH dias AS (
                SELECT generate_series(
                    @Desde::date,
                    @Hasta::date,
                    interval '1 day'
                )::date AS fecha
            )
            SELECT
                d.fecha AS Fecha,
                COUNT(v.id)::int AS CantidadVentas,
                COALESCE(SUM(v.total), 0)::numeric(12,2) AS MontoTotal
            FROM dias d
            LEFT JOIN ventas v
                ON v.negocio_id = @NegocioId
               AND v.fecha >= (d.fecha::timestamp AT TIME ZONE 'America/Santo_Domingo')
               AND v.fecha < ((d.fecha + 1)::timestamp AT TIME ZONE 'America/Santo_Domingo')
            GROUP BY d.fecha
            ORDER BY d.fecha;
            """;

        var resultados = await conexion.QueryAsync<VentaPorDiaResponse>(
            new CommandDefinition(
                sql,
                new { negocioId, desde, hasta },
                cancellationToken: ct));

        return resultados.AsList();
    }

    /// <summary>Obtiene los productos con mayor cantidad vendida en un rango de fechas.</summary>
public async Task<IReadOnlyList<ProductoMasVendidoResponse>> ObtenerProductosMasVendidosAsync(
    long negocioId,
    DateOnly desde,
    DateOnly hasta,
    int limite,
    CancellationToken ct)
{
    await using var conexion = await Origen.OpenConnectionAsync(ct);

    const string sql = """
        SELECT
            p.id AS ProductoId,
            p.nombre AS Nombre,
            SUM(d.cantidad) AS CantidadVendida
        FROM detalle_ventas d
        INNER JOIN ventas v
            ON v.negocio_id = d.negocio_id
           AND v.id = d.venta_id
        INNER JOIN productos p
            ON p.negocio_id = d.negocio_id
           AND p.id = d.producto_id
        WHERE d.negocio_id = @NegocioId
          AND v.fecha >= (@Desde::date::timestamp AT TIME ZONE 'America/Santo_Domingo')
          AND v.fecha < ((@Hasta::date + 1)::timestamp AT TIME ZONE 'America/Santo_Domingo')
        GROUP BY p.id, p.nombre
        ORDER BY SUM(d.cantidad) DESC, p.nombre, p.id
        LIMIT @Limite;
        """;

    var resultados = await conexion.QueryAsync<ProductoMasVendidoResponse>(
        new CommandDefinition(
            sql,
            new { negocioId, desde, hasta, limite },
            cancellationToken: ct));

    return resultados.AsList();
}
}



