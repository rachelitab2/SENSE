using System.Security.Claims;

namespace Sense.Api.Auth;

/// <summary>Nombres de los claims que lleva el token de SENSE.</summary>
public static class SenseClaims
{
    public const string UsuarioId = "sub";
    public const string NegocioId = "negocio_id";
    public const string Rol = "rol";
    public const string Nombre = "name";
    public const string Email = "email";

    /// <summary>Id del usuario autenticado, tomado del token.</summary>
    public static long ObtenerUsuarioId(this ClaimsPrincipal usuario) =>
        LeerId(usuario, UsuarioId);

    /// <summary>
    /// Negocio del usuario autenticado. Es la única fuente válida del negocio:
    /// nunca se toma del cuerpo ni de la URL (RFC-010).
    /// </summary>
    public static long ObtenerNegocioId(this ClaimsPrincipal usuario) =>
        LeerId(usuario, NegocioId);

    private static long LeerId(ClaimsPrincipal usuario, string claim) =>
        long.TryParse(usuario.FindFirstValue(claim), out var id)
            ? id
            : throw new InvalidOperationException($"El token no contiene el claim '{claim}'.");
}
