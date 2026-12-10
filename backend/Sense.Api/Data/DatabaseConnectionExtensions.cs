using Npgsql;

namespace Sense.Api.Data;

public static class DatabaseConnectionExtensions
{
    /// <summary>Abre una conexión; responde 503 (vía <see cref="SenseExceptionHandler"/>) si no hay base de datos configurada.</summary>
    public static async Task<NpgsqlConnection> AbrirAsync(this DatabaseConnection database, CancellationToken ct)
    {
        var origen = database.DataSource
            ?? throw new ServicioNoDisponibleException(
                "La base de datos no está configurada: falta ConnectionStrings__Default.");
        return await origen.OpenConnectionAsync(ct);
    }
}
