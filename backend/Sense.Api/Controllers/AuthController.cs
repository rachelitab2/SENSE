using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Data;

namespace Sense.Api.Controllers;

/// <summary>Registro, inicio de sesión y usuario actual (RFC-010).</summary>
[ApiController]
[Route("api/auth")]
public class AuthController(
    UsuarioRepository usuarios,
    IPasswordHasher<UsuarioCuenta> hasher,
    TokenService tokens) : ControllerBase
{
    // Hash de referencia para que un correo inexistente tarde lo mismo que una
    // contraseña incorrecta (evita descubrir qué correos están registrados).
    private static readonly Lazy<string> HashDeReferencia =
        new(() => new PasswordHasher<UsuarioCuenta>().HashPassword(new UsuarioCuenta(), Guid.NewGuid().ToString()));

    /// <summary>Crea un negocio y su usuario propietario, y devuelve un token.</summary>
    [AllowAnonymous]
    [HttpPost("registro")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(RegistroRequest solicitud, CancellationToken ct)
    {
        tokens.VerificarConfiguracion();
        var email = solicitud.Email.Trim().ToLowerInvariant();
        var hash = hasher.HashPassword(new UsuarioCuenta(), solicitud.Password);

        UsuarioCuenta usuario;
        try
        {
            usuario = await usuarios.RegistrarPropietarioAsync(
                solicitud.NombreNegocio.Trim(), solicitud.Nombre.Trim(), email, hash, ct);
        }
        catch (EmailEnUsoException)
        {
            return Problem(
                statusCode: StatusCodes.Status409Conflict,
                title: "Correo en uso",
                detail: "Ya existe una cuenta con ese correo.");
        }

        return Created("/api/auth/yo", CrearRespuesta(usuario));
    }

    /// <summary>Valida las credenciales y devuelve un token (expira en Jwt__ExpiraHoras).</summary>
    [AllowAnonymous]
    [HttpPost("login")]
    [ProducesResponseType<AuthResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Login(LoginRequest solicitud, CancellationToken ct)
    {
        tokens.VerificarConfiguracion();
        var usuario = await usuarios.BuscarActivoPorEmailAsync(solicitud.Email.Trim(), ct);

        var resultado = hasher.VerifyHashedPassword(
            usuario ?? new UsuarioCuenta(), usuario?.PasswordHash ?? HashDeReferencia.Value, solicitud.Password);

        if (usuario is null || resultado == PasswordVerificationResult.Failed)
        {
            // El mismo mensaje para correo inexistente y contraseña incorrecta.
            return Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Credenciales incorrectas",
                detail: "El correo o la contraseña no son correctos.");
        }

        if (resultado == PasswordVerificationResult.SuccessRehashNeeded)
        {
            await usuarios.ActualizarPasswordHashAsync(
                usuario.Id, usuario.NegocioId, hasher.HashPassword(usuario, solicitud.Password), ct);
        }

        return Ok(CrearRespuesta(usuario));
    }

    /// <summary>Datos del usuario autenticado y de su negocio.</summary>
    [HttpGet("yo")]
    [ProducesResponseType<UsuarioResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> Yo(CancellationToken ct)
    {
        var usuario = await usuarios.ObtenerActivoAsync(
            User.ObtenerUsuarioId(), User.ObtenerNegocioId(), ct);

        // Usuario desactivado, eliminado o token con un negocio que no es el suyo.
        return usuario is null
            ? Problem(
                statusCode: StatusCodes.Status401Unauthorized,
                title: "Sesión no válida",
                detail: "Vuelve a iniciar sesión.")
            : Ok(usuario.ARespuesta());
    }

    private AuthResponse CrearRespuesta(UsuarioCuenta usuario)
    {
        var token = tokens.Crear(usuario);
        return new AuthResponse(token.Token, token.ExpiraEn, usuario.ARespuesta());
    }
}
