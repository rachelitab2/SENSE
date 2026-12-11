namespace Sense.Api.AiAgent;

/// <summary>
/// Configuración del AI Agent (sección "AiAgent"). Llega por configuración externa:
/// variable de entorno AiAgent__BaseUrl (ver docker-compose.yml).
/// </summary>
public sealed class AiAgentOptions
{
    public const string Seccion = "AiAgent";

    /// <summary>URL base del AI Agent, por ejemplo http://ai-agent:8080.</summary>
    public string? BaseUrl { get; set; }

    /// <summary>Tiempo máximo de espera por respuesta del AI Agent, en segundos.</summary>
    public int TimeoutSegundos { get; set; } = 120;

    /// <summary>Sin URL base el asistente no puede consultar al AI Agent.</summary>
    public bool EstaConfigurado =>
        !string.IsNullOrWhiteSpace(BaseUrl)
        && TimeoutSegundos > 0;
}
