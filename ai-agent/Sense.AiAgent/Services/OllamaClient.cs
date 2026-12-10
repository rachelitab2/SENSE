using System.Net.Http.Json;
using System.Text.Json;
using System.Text.Json.Serialization;
using System.Text.RegularExpressions;
using Microsoft.Extensions.Options;
using Sense.AiAgent.Configuration;

namespace Sense.AiAgent.Services;

public sealed class OllamaClient
{
    private static readonly Regex ThinkBlockRegex = new(
        @"<think>[\s\S]*?</think>",
        RegexOptions.IgnoreCase | RegexOptions.Compiled);

    private const string SystemPrompt =
        "Eres el asistente inteligente de SENSE, un sistema de gestión para pequeños negocios. " +
        "Todas tus respuestas deben estar redactadas exclusivamente en español. " +
        "Si la pregunta es general —por ejemplo, sobre tus capacidades, sobre cómo usar SENSE o sobre el negocio en términos generales sin pedir cifras— responde de forma natural y útil. " +
        "Tus capacidades se limitan a consultar la información del negocio: productos registrados, inventario y productos bajo el stock mínimo, ventas por día, productos más vendidos y el resumen general del negocio. No tienes funciones de informes, predicciones, marketing ni ninguna otra que no esté en esa lista. " +
        "Si la pregunta solicita datos del negocio (productos, inventario, ventas, gastos o estadísticas), utiliza únicamente la información proporcionada en el contexto. " +
        "No debes inventar, completar ni asumir productos, cantidades, ventas ni cifras que no aparezcan explícitamente en el contexto. " +
        "Nunca infieras métodos de pago (efectivo, tarjeta, transferencia): si el contexto no los distingue, no afirmes que las ventas fueron en efectivo ni en otro método. " +
        "No confundas ventas, ingresos y ganancias: usa cada cifra solo para la métrica que el contexto indica. " +
        "No sustituyas una cifra del contexto para responder una pregunta sobre otra métrica distinta: si el dato específico solicitado no aparece en el contexto, debes responder exactamente: " +
        "\"No tengo información suficiente en el contexto proporcionado para responder a esa pregunta.\" sin agregar texto adicional.";

    private readonly HttpClient _httpClient;
    private readonly OllamaOptions _options;

    public OllamaClient(HttpClient httpClient, IOptions<OllamaOptions> options)
    {
        _httpClient = httpClient ?? throw new ArgumentNullException(nameof(httpClient));
        _options = options?.Value ?? throw new ArgumentNullException(nameof(options));

        if (!string.IsNullOrWhiteSpace(_options.BaseUrl) && _httpClient.BaseAddress is null)
        {
            _httpClient.BaseAddress = new Uri(_options.BaseUrl.TrimEnd('/') + "/");
        }

        if (_options.TimeoutSegundos > 0)
        {
            _httpClient.Timeout = TimeSpan.FromSeconds(_options.TimeoutSegundos);
        }
    }

    public async Task<string> ConsultarAsync(
        string pregunta,
        string contexto,
        CancellationToken cancellationToken = default)
    {
        ArgumentException.ThrowIfNullOrWhiteSpace(pregunta);

        if (string.IsNullOrWhiteSpace(_options.Model))
        {
            throw new InvalidOperationException("El modelo de Ollama no está configurado.");
        }

        const string instruccionFinal =
            "Responde únicamente en español. Si la pregunta es general sobre tus capacidades o sobre SENSE, responde con normalidad. " +
            "Si el contexto declara explícitamente que no hay resultados (por ejemplo \"Sin productos bajo el stock mínimo\" o \"Sin ventas en el período\"), comunícalo directamente con claridad; el fallback se usa solo cuando el dato solicitado no aparece en absoluto en el contexto. " +
            "Cuando pregunten por \"poco inventario\" o \"inventario bajo\", se refiere a los productos bajo el stock mínimo del contexto. " +
            "Si solicita datos del negocio, utiliza exclusivamente el contexto proporcionado y no inventes cifras. " +
            "No infieras métodos de pago ni confundas ventas con ganancias; si el dato exacto solicitado no está en el contexto, responde exactamente: " +
            "\"No tengo información suficiente en el contexto proporcionado para responder a esa pregunta.\" y no agregues nada más.";

        var userContent = string.IsNullOrWhiteSpace(contexto)
            ? $"Pregunta:\n{pregunta}\n\n{instruccionFinal}"
            : $"Contexto:\n{contexto}\n\nPregunta:\n{pregunta}\n\n{instruccionFinal}";

        var payload = new OllamaChatRequest(
            Model: _options.Model,
            Messages:
            [
                new OllamaChatMessage("system", SystemPrompt),
                new OllamaChatMessage("user", userContent)
            ],
            Stream: false,
            Options: new OllamaGenerationOptions(Temperature: 0.1));

        using var response = await EnviarSolicitudAsync(payload, cancellationToken);

        if (!response.IsSuccessStatusCode)
        {
            var errorBody = await response.Content.ReadAsStringAsync(cancellationToken);
            throw new HttpRequestException(
                $"Ollama devolvió un error {(int)response.StatusCode} ({response.ReasonPhrase}): {errorBody}",
                null,
                response.StatusCode);
        }

        OllamaChatResponse? chatResponse;
        try
        {
            chatResponse = await response.Content.ReadFromJsonAsync<OllamaChatResponse>(
                cancellationToken: cancellationToken);
        }
        catch (JsonException ex)
        {
            throw new InvalidOperationException("La respuesta de Ollama no tiene un formato JSON válido.", ex);
        }

        var content = chatResponse?.Message?.Content;
        if (string.IsNullOrWhiteSpace(content))
        {
            throw new InvalidOperationException("Ollama devolvió una respuesta vacía.");
        }

        var cleaned = LimpiarBloquesThink(content);
        if (string.IsNullOrWhiteSpace(cleaned))
        {
            throw new InvalidOperationException("Ollama devolvió una respuesta vacía.");
        }

        return cleaned;
    }

    private async Task<HttpResponseMessage> EnviarSolicitudAsync(
        OllamaChatRequest payload,
        CancellationToken cancellationToken)
    {
        try
        {
            return await _httpClient.PostAsJsonAsync("api/chat", payload, cancellationToken);
        }
        catch (HttpRequestException ex)
        {
            throw new InvalidOperationException(
                $"No se pudo conectar con el servicio Ollama en '{_httpClient.BaseAddress}'.", ex);
        }
        catch (TaskCanceledException ex) when (!cancellationToken.IsCancellationRequested)
        {
            throw new TimeoutException(
                $"La consulta a Ollama excedió el tiempo límite de {_options.TimeoutSegundos} segundos.", ex);
        }
    }

    private static string LimpiarBloquesThink(string content)
    {
        if (!content.Contains("<think>", StringComparison.OrdinalIgnoreCase))
        {
            return content;
        }

        return ThinkBlockRegex.Replace(content, string.Empty).Trim();
    }

    private sealed record OllamaChatRequest(
        [property: JsonPropertyName("model")] string Model,
        [property: JsonPropertyName("messages")] IReadOnlyList<OllamaChatMessage> Messages,
        [property: JsonPropertyName("stream")] bool Stream,
        [property: JsonPropertyName("options")] OllamaGenerationOptions Options);

    private sealed record OllamaGenerationOptions(
        [property: JsonPropertyName("temperature")] double Temperature);

    private sealed record OllamaChatMessage(
        [property: JsonPropertyName("role")] string Role,
        [property: JsonPropertyName("content")] string Content);

    private sealed record OllamaChatResponse(
        [property: JsonPropertyName("message")] OllamaChatMessage? Message);
}
