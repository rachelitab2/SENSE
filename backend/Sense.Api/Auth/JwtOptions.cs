using System.Text;

namespace Sense.Api.Auth;

/// <summary>
/// Configuración del JWT (sección "Jwt"). Llega por configuración externa:
/// variables de entorno Jwt__Secret, Jwt__Issuer y Jwt__ExpiraHoras o user-secrets.
/// </summary>
public sealed class JwtOptions
{
    public const string Seccion = "Jwt";

    /// <summary>Longitud mínima del secreto para firmar con HMAC-SHA256.</summary>
    public const int BytesMinimosSecreto = 32;

    public string? Secret { get; set; }

    public string Issuer { get; set; } = "sense-api";

    public string Audience { get; set; } = "sense-web";

    public int ExpiraHoras { get; set; } = 8;

    /// <summary>
    /// Sin un secreto válido la API arranca igual (los endpoints de salud siguen
    /// funcionando), pero registro y login responden 503 y ningún token se acepta.
    /// </summary>
    public bool EstaConfigurado =>
        !string.IsNullOrWhiteSpace(Secret)
        && Encoding.UTF8.GetByteCount(Secret) >= BytesMinimosSecreto
        && ExpiraHoras > 0;
}
