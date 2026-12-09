using System.Security.Claims;
using System.Text;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace Sense.Api.Auth;

public sealed record TokenEmitido(string Token, DateTimeOffset ExpiraEn);

/// <summary>Emite los JWT de SENSE (HMAC-SHA256).</summary>
public sealed class TokenService(IOptions<JwtOptions> opciones, TimeProvider reloj)
{
    /// <summary>Falla con 503 antes de tocar la base de datos si el JWT no está configurado.</summary>
    public void VerificarConfiguracion()
    {
        if (!opciones.Value.EstaConfigurado)
        {
            throw new ServicioNoDisponibleException(
                "La autenticación no está configurada: falta Jwt__Secret (mínimo 32 bytes).");
        }
    }

    public TokenEmitido Crear(UsuarioCuenta usuario)
    {
        VerificarConfiguracion();
        var jwt = opciones.Value;

        var ahora = reloj.GetUtcNow();
        var expira = ahora.AddHours(jwt.ExpiraHoras);

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = jwt.Issuer,
            Audience = jwt.Audience,
            IssuedAt = ahora.UtcDateTime,
            NotBefore = ahora.UtcDateTime,
            Expires = expira.UtcDateTime,
            Subject = new ClaimsIdentity(
            [
                new Claim(SenseClaims.UsuarioId, usuario.Id.ToString()),
                new Claim(SenseClaims.NegocioId, usuario.NegocioId.ToString()),
                new Claim(SenseClaims.Rol, usuario.Rol),
                new Claim(SenseClaims.Nombre, usuario.Nombre),
                new Claim(SenseClaims.Email, usuario.Email),
            ]),
            SigningCredentials = new SigningCredentials(ClaveDeFirma(jwt.Secret!), SecurityAlgorithms.HmacSha256),
        };

        return new TokenEmitido(new JsonWebTokenHandler().CreateToken(descriptor), expira);
    }

    public static SymmetricSecurityKey ClaveDeFirma(string secreto) =>
        new(Encoding.UTF8.GetBytes(secreto));
}
