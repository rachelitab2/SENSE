using Dapper;
using Npgsql;
using Sense.Api.Auth;

namespace Sense.Api.Data;

/// <summary>El correo ya pertenece a otro usuario (índice único ux_usuarios_email).</summary>
public sealed class EmailEnUsoException() : Exception("El correo ya está registrado.");

/// <summary>
/// Acceso a negocios y usuarios con Dapper sobre el esquema de database/init (RFC-003).
/// Toda consulta de un usuario autenticado filtra también por negocio_id.
/// </summary>
public sealed class UsuarioRepository(DatabaseConnection database)
{
    private const string ColumnasUsuario = """
        u.id            AS Id,
        u.negocio_id    AS NegocioId,
        n.nombre        AS NegocioNombre,
        u.nombre        AS Nombre,
        u.email         AS Email,
        u.rol           AS Rol,
        u.password_hash AS PasswordHash
        """;

    private NpgsqlDataSource Origen => database.DataSource
        ?? throw new ServicioNoDisponibleException(
            "La base de datos no está configurada: falta ConnectionStrings__Default.");

    /// <summary>Crea el negocio y su usuario propietario en una sola transacción.</summary>
    public async Task<UsuarioCuenta> RegistrarPropietarioAsync(
        string nombreNegocio, string nombre, string email, string passwordHash, CancellationToken ct)
    {
        await using var conexion = await Origen.OpenConnectionAsync(ct);
        await using var transaccion = await conexion.BeginTransactionAsync(ct);

        var negocioId = await conexion.ExecuteScalarAsync<long>(new CommandDefinition(
            "INSERT INTO negocios (nombre) VALUES (@nombreNegocio) RETURNING id",
            new { nombreNegocio }, transaccion, cancellationToken: ct));

        long usuarioId;
        try
        {
            usuarioId = await conexion.ExecuteScalarAsync<long>(new CommandDefinition(
                """
                INSERT INTO usuarios (negocio_id, nombre, email, password_hash, rol)
                VALUES (@negocioId, @nombre, @email, @passwordHash, 'propietario')
                RETURNING id
                """,
                new { negocioId, nombre, email, passwordHash }, transaccion, cancellationToken: ct));
        }
        catch (PostgresException e) when (e.SqlState == PostgresErrorCodes.UniqueViolation)
        {
            // La transacción se revierte al liberarla: no queda un negocio huérfano.
            throw new EmailEnUsoException();
        }

        await transaccion.CommitAsync(ct);

        return new UsuarioCuenta
        {
            Id = usuarioId,
            NegocioId = negocioId,
            NegocioNombre = nombreNegocio,
            Nombre = nombre,
            Email = email,
            Rol = "propietario",
            PasswordHash = passwordHash,
        };
    }

    /// <summary>Busca un usuario activo por correo, sin distinguir mayúsculas (para el login).</summary>
    public async Task<UsuarioCuenta?> BuscarActivoPorEmailAsync(string email, CancellationToken ct)
    {
        await using var conexion = await Origen.OpenConnectionAsync(ct);
        return await conexion.QuerySingleOrDefaultAsync<UsuarioCuenta>(new CommandDefinition(
            $"""
            SELECT {ColumnasUsuario}
            FROM usuarios u
            JOIN negocios n ON n.id = u.negocio_id
            WHERE lower(u.email) = lower(@email) AND u.activo
            """,
            new { email }, cancellationToken: ct));
    }

    /// <summary>
    /// Usuario autenticado. Filtra por id y por negocio: un token con un negocio
    /// que no es el del usuario no devuelve nada.
    /// </summary>
    public async Task<UsuarioCuenta?> ObtenerActivoAsync(long usuarioId, long negocioId, CancellationToken ct)
    {
        await using var conexion = await Origen.OpenConnectionAsync(ct);
        return await conexion.QuerySingleOrDefaultAsync<UsuarioCuenta>(new CommandDefinition(
            $"""
            SELECT {ColumnasUsuario}
            FROM usuarios u
            JOIN negocios n ON n.id = u.negocio_id
            WHERE u.id = @usuarioId AND u.negocio_id = @negocioId AND u.activo
            """,
            new { usuarioId, negocioId }, cancellationToken: ct));
    }

    /// <summary>Guarda un hash nuevo cuando el formato del hash quedó obsoleto.</summary>
    public async Task ActualizarPasswordHashAsync(
        long usuarioId, long negocioId, string passwordHash, CancellationToken ct)
    {
        await using var conexion = await Origen.OpenConnectionAsync(ct);
        await conexion.ExecuteAsync(new CommandDefinition(
            "UPDATE usuarios SET password_hash = @passwordHash WHERE id = @usuarioId AND negocio_id = @negocioId",
            new { usuarioId, negocioId, passwordHash }, cancellationToken: ct));
    }
}
