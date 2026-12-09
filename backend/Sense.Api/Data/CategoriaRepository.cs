using Dapper;
using Npgsql;
using Sense.Api.Catalogo;

namespace Sense.Api.Data;

/// <summary>Categorías del negocio (RFC-011). Toda consulta filtra por negocio_id.</summary>
public sealed class CategoriaRepository(DatabaseConnection database)
{
    public async Task<IReadOnlyList<CategoriaResponse>> ListarAsync(long negocioId, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        var filas = await conexion.QueryAsync<CategoriaResponse>(new CommandDefinition(
            "SELECT id AS Id, nombre AS Nombre FROM categorias WHERE negocio_id = @negocioId ORDER BY nombre",
            new { negocioId }, cancellationToken: ct));
        return filas.AsList();
    }

    public async Task<CategoriaResponse> CrearAsync(long negocioId, string nombre, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        try
        {
            return await conexion.QuerySingleAsync<CategoriaResponse>(new CommandDefinition(
                "INSERT INTO categorias (negocio_id, nombre) VALUES (@negocioId, @nombre) RETURNING id AS Id, nombre AS Nombre",
                new { negocioId, nombre }, cancellationToken: ct));
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new CategoriaRepetidaException();
        }
    }

    public async Task<CategoriaResponse?> ActualizarAsync(long negocioId, long id, string nombre, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        try
        {
            return await conexion.QuerySingleOrDefaultAsync<CategoriaResponse>(new CommandDefinition(
                """
                UPDATE categorias SET nombre = @nombre
                WHERE id = @id AND negocio_id = @negocioId
                RETURNING id AS Id, nombre AS Nombre
                """,
                new { negocioId, id, nombre }, cancellationToken: ct));
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            throw new CategoriaRepetidaException();
        }
    }

    /// <summary>Elimina la categoría; sus productos quedan sin categoría. false si no existe.</summary>
    public async Task<bool> EliminarAsync(long negocioId, long id, CancellationToken ct)
    {
        await using var conexion = await database.AbrirAsync(ct);
        await using var transaccion = await conexion.BeginTransactionAsync(ct);

        await conexion.ExecuteAsync(new CommandDefinition(
            "UPDATE productos SET categoria_id = NULL WHERE categoria_id = @id AND negocio_id = @negocioId",
            new { negocioId, id }, transaccion, cancellationToken: ct));
        var borradas = await conexion.ExecuteAsync(new CommandDefinition(
            "DELETE FROM categorias WHERE id = @id AND negocio_id = @negocioId",
            new { negocioId, id }, transaccion, cancellationToken: ct));

        await transaccion.CommitAsync(ct);
        return borradas > 0;
    }
}
