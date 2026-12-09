using System.ComponentModel.DataAnnotations;

namespace Sense.Api.Auth;

/// <summary>Datos para crear un negocio y su usuario propietario.</summary>
public sealed record RegistroRequest(
    [Required, StringLength(150)] string NombreNegocio,
    [Required, StringLength(150)] string Nombre,
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(100, MinimumLength = 8)] string Password);

public sealed record LoginRequest(
    [Required, EmailAddress, StringLength(254)] string Email,
    [Required, StringLength(100)] string Password);

public sealed record NegocioResponse(long Id, string Nombre);

public sealed record UsuarioResponse(long Id, string Nombre, string Email, string Rol, NegocioResponse Negocio);

public sealed record AuthResponse(string Token, DateTimeOffset ExpiraEn, UsuarioResponse Usuario);

/// <summary>Fila de usuario leída de la base de datos (Dapper).</summary>
public sealed class UsuarioCuenta
{
    public long Id { get; init; }
    public long NegocioId { get; init; }
    public string NegocioNombre { get; init; } = "";
    public string Nombre { get; init; } = "";
    public string Email { get; init; } = "";
    public string Rol { get; init; } = "";
    public string PasswordHash { get; init; } = "";

    public UsuarioResponse ARespuesta() =>
        new(Id, Nombre, Email, Rol, new NegocioResponse(NegocioId, NegocioNombre));
}
