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
}
