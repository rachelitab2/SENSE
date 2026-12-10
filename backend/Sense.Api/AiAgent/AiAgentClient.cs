using System.Net.Http.Json;
using Microsoft.Extensions.Options;

namespace Sense.Api.AiAgent;

/// <summary>
/// Cliente del AI Agent (RFC-015). Expone POST /api/consultas con la pregunta
/// del usuario y el contexto armado por el backend. El AI Agent nunca accede a
/// la base de datos: toda la información del negocio viaja en <paramref name="contexto"/>.
/// </summary>
public sealed class AiAgentClient(HttpClient httpClient, IOptions<AiAgentOptions> options)
{
    private readonly AiAgentOptions _opciones = options.Value;

    /// <summary>Envía la consulta al AI Agent y devuelve su respuesta en texto.</summary>
    public async Task<string> ConsultarAsync(
        string pregunta, string contexto, CancellationToken ct)
    {
        if (!_opciones.EstaConfigurado)
        {
            throw new ServicioNoDisponibleException(
                "El asistente no está configurado: falta AiAgent__BaseUrl.");
        }

        var baseUri = new Uri(_opciones.BaseUrl!.TrimEnd('/') + "/");
        var uri = new Uri(baseUri, "api/consultas");

        HttpResponseMessage respuesta;
        try
        {
            respuesta = await httpClient.PostAsJsonAsync(
                uri,
                new ConsultaAiAgentRequest(pregunta, contexto),
                ct);
        }
        catch (OperationCanceledException) when (!ct.IsCancellationRequested)
        {
            throw new ServicioNoDisponibleException(
                "El asistente de IA no respondió a tiempo.");
        }
        catch (HttpRequestException ex)
        {
            throw new ServicioNoDisponibleException(
                $"El asistente de IA no está disponible: {ex.Message}");
        }

        using (respuesta)
        {
            if (!respuesta.IsSuccessStatusCode)
            {
                throw new ServicioNoDisponibleException(
                    $"El asistente de IA respondió con error {(int)respuesta.StatusCode}.");
            }

            var consulta = await respuesta.Content
                .ReadFromJsonAsync<ConsultaAiAgentResponse>(cancellationToken: ct);

            return string.IsNullOrWhiteSpace(consulta?.Respuesta)
                ? throw new ServicioNoDisponibleException("El asistente de IA devolvió una respuesta vacía.")
                : consulta.Respuesta;
        }
    }
}

/// <summary>Petición que espera el AI Agent en POST /api/consultas.</summary>
public sealed record ConsultaAiAgentRequest(string Pregunta, string Contexto);

/// <summary>Respuesta del AI Agent: { "respuesta": "..." }.</summary>
public sealed record ConsultaAiAgentResponse(string? Respuesta);
