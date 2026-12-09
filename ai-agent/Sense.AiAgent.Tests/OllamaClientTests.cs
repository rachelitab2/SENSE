using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Sense.AiAgent.Configuration;
using Sense.AiAgent.Services;
using Xunit;

namespace Sense.AiAgent.Tests;

public sealed class OllamaClientTests
{
    private static OllamaClient CreateClient(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handlerFunc,
        int timeoutSegundos = 120)
    {
        var handler = new FakeHttpMessageHandler(handlerFunc);
        var httpClient = new HttpClient(handler);
        var options = Options.Create(new OllamaOptions
        {
            BaseUrl = "http://ollama:11434",
            Model = "qwen2.5:3b",
            TimeoutSegundos = timeoutSegundos
        });

        return new OllamaClient(httpClient, options);
    }

    [Fact]
    public async Task ConsultarAsync_RespuestaExitosa_DevuelveContenido()
    {
        var client = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"message":{"role":"assistant","content":"SENSE es una plataforma inteligente."}}""",
                    Encoding.UTF8,
                    "application/json")
            }));

        var resultado = await client.ConsultarAsync("¿Qué es SENSE?", "SENSE es una plataforma inteligente.");

        Assert.Equal("SENSE es una plataforma inteligente.", resultado);
    }

    [Fact]
    public async Task ConsultarAsync_ErrorHttp_LanzaHttpRequestException()
    {
        var client = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.InternalServerError)
            {
                Content = new StringContent("error interno")
            }));

        await Assert.ThrowsAsync<HttpRequestException>(() =>
            client.ConsultarAsync("¿Qué es SENSE?", "Contexto"));
    }

    [Fact]
    public async Task ConsultarAsync_JsonInvalido_LanzaInvalidOperationException()
    {
        var client = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent("{no-es-json", Encoding.UTF8, "application/json")
            }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.ConsultarAsync("¿Qué es SENSE?", "Contexto"));
    }

    [Fact]
    public async Task ConsultarAsync_RespuestaVacia_LanzaInvalidOperationException()
    {
        var client = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"message":{"role":"assistant","content":"   "}}""",
                    Encoding.UTF8,
                    "application/json")
            }));

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            client.ConsultarAsync("¿Qué es SENSE?", "Contexto"));
    }

    [Fact]
    public async Task ConsultarAsync_ConBloqueThink_LimpiaBloqueYConservaRespuesta()
    {
        var client = CreateClient((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"message":{"role":"assistant","content":"<think>\nRazonamiento interno\nen varias líneas\n</think>\nRespuesta final en español."}}""",
                    Encoding.UTF8,
                    "application/json")
            }));

        var resultado = await client.ConsultarAsync("¿Qué es SENSE?", "Contexto");

        Assert.Equal("Respuesta final en español.", resultado);
    }

    [Fact]
    public async Task ConsultarAsync_Timeout_LanzaTimeoutException()
    {
        var client = CreateClient((_, _) =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException("Simulated timeout")),
            timeoutSegundos: 5);

        await Assert.ThrowsAsync<TimeoutException>(() =>
            client.ConsultarAsync("¿Qué es SENSE?", "Contexto"));
    }

    [Fact]
    public async Task ConsultarAsync_Cancelacion_LanzaOperationCanceledException()
    {
        using var cts = new CancellationTokenSource();
        cts.Cancel();

        var client = CreateClient((_, ct) =>
            Task.FromCanceled<HttpResponseMessage>(ct));

        await Assert.ThrowsAnyAsync<OperationCanceledException>(() =>
            client.ConsultarAsync("¿Qué es SENSE?", "Contexto", cts.Token));
    }

    [Fact]
    public async Task ConsultarAsync_EnviaModeloTemperaturaPreguntaYContexto()
    {
        string? capturedBody = null;

        var client = CreateClient(async (request, ct) =>
        {
            capturedBody = await request.Content!.ReadAsStringAsync(ct);
            return new HttpResponseMessage(HttpStatusCode.OK)
            {
                Content = new StringContent(
                    """{"message":{"role":"assistant","content":"Respuesta válida."}}""",
                    Encoding.UTF8,
                    "application/json")
            };
        });

        await client.ConsultarAsync("¿Qué es SENSE?", "SENSE es una plataforma de gestión.");

        Assert.NotNull(capturedBody);
        using var doc = System.Text.Json.JsonDocument.Parse(capturedBody);
        var root = doc.RootElement;

        Assert.Equal("qwen2.5:3b", root.GetProperty("model").GetString());
        Assert.Equal(0.1, root.GetProperty("options").GetProperty("temperature").GetDouble());

        var messages = root.GetProperty("messages");
        var userMessage = messages[1].GetProperty("content").GetString();
        Assert.NotNull(userMessage);
        Assert.Contains("SENSE es una plataforma de gestión.", userMessage);
        Assert.Contains("¿Qué es SENSE?", userMessage);
    }

    private sealed class FakeHttpMessageHandler(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> handlerFunc)
        : HttpMessageHandler
    {
        protected override Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request,
            CancellationToken cancellationToken) => handlerFunc(request, cancellationToken);
    }
}
