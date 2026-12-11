using System.Net;
using System.Text;
using Microsoft.Extensions.Options;
using Sense.Api.AiAgent;

namespace Sense.Api.Tests;

/// <summary>
/// Pruebas del cliente del AI Agent con un HttpMessageHandler falso que simula
/// a Ollama/AI Agent (el CI no descarga el modelo).
/// </summary>
public class AiAgentClientTests
{
    private static AiAgentClient CrearCliente(
        HttpMessageHandler handler, string? baseUrl = "http://ai-agent:8080") =>
        new(new HttpClient(handler), Options.Create(new AiAgentOptions
        {
            BaseUrl = baseUrl,
            TimeoutSegundos = 5,
        }));

    private sealed class HandlerFalso(
        Func<HttpRequestMessage, CancellationToken, Task<HttpResponseMessage>> responder)
        : HttpMessageHandler
    {
        public HttpRequestMessage? UltimaPeticion { get; private set; }
        public string? UltimoCuerpo { get; private set; }

        protected override async Task<HttpResponseMessage> SendAsync(
            HttpRequestMessage request, CancellationToken cancellationToken)
        {
            UltimaPeticion = request;
            if (request.Content is not null)
            {
                UltimoCuerpo = await request.Content.ReadAsStringAsync(cancellationToken);
            }
            return await responder(request, cancellationToken);
        }
    }

    private static HttpResponseMessage JsonOk(string cuerpo) =>
        new(HttpStatusCode.OK)
        {
            Content = new StringContent(cuerpo, Encoding.UTF8, "application/json"),
        };

    [Fact]
    public async Task Consultar_EnvioCorrecto_DevuelveRespuesta()
    {
        var handler = new HandlerFalso((_, _) =>
            Task.FromResult(JsonOk("""{"respuesta":"Tienes 3 productos con poco inventario."}""")));
        var cliente = CrearCliente(handler);

        var respuesta = await cliente.ConsultarAsync("¿Qué productos tienen poco inventario?", "CONTEXTO-DE-PRUEBA", CancellationToken.None);

        Assert.Equal("Tienes 3 productos con poco inventario.", respuesta);
        Assert.Equal(HttpMethod.Post, handler.UltimaPeticion!.Method);
        Assert.Equal("http://ai-agent:8080/api/consultas", handler.UltimaPeticion.RequestUri!.ToString());
        using var cuerpo = System.Text.Json.JsonDocument.Parse(handler.UltimoCuerpo!);
        Assert.Equal("¿Qué productos tienen poco inventario?", cuerpo.RootElement.GetProperty("pregunta").GetString());
        Assert.Equal("CONTEXTO-DE-PRUEBA", cuerpo.RootElement.GetProperty("contexto").GetString());
    }

    [Fact]
    public async Task Consultar_AiAgentRespondeError_LanzaServicioNoDisponible()
    {
        var handler = new HandlerFalso((_, _) =>
            Task.FromResult(new HttpResponseMessage(HttpStatusCode.ServiceUnavailable)));
        var cliente = CrearCliente(handler);

        var ex = await Assert.ThrowsAsync<ServicioNoDisponibleException>(
            () => cliente.ConsultarAsync("hola", "ctx", CancellationToken.None));
        Assert.Contains("503", ex.Message);
    }

    [Fact]
    public async Task Consultar_SinConexion_LanzaServicioNoDisponible()
    {
        var handler = new HandlerFalso((_, _) =>
            throw new HttpRequestException("connection refused"));
        var cliente = CrearCliente(handler);

        await Assert.ThrowsAsync<ServicioNoDisponibleException>(
            () => cliente.ConsultarAsync("hola", "ctx", CancellationToken.None));
    }

    [Fact]
    public async Task Consultar_TimeoutDelHttpClient_LanzaServicioNoDisponible()
    {
        var handler = new HandlerFalso(async (_, ct) =>
        {
            await Task.Delay(Timeout.Infinite, ct);
            return JsonOk("{}");
        });
        var cliente = CrearCliente(handler);

        // El handler respeta la cancelación del HttpClient.Timeout: TaskCanceledException
        // sin cancelación del llamador se traduce a "no disponible".
        var ex = await Assert.ThrowsAsync<ServicioNoDisponibleException>(
            () => cliente.ConsultarAsync("hola", "ctx", CancellationToken.None));
        Assert.Contains("tiempo", ex.Message);
    }

    [Fact]
    public async Task Consultar_CancelacionDelCliente_SePropaga()
    {
        var handler = new HandlerFalso((_, ct) =>
            Task.FromException<HttpResponseMessage>(new TaskCanceledException()));
        var cliente = CrearCliente(handler);
        using var cancelacion = new CancellationTokenSource();
        await cancelacion.CancelAsync();

        await Assert.ThrowsAnyAsync<OperationCanceledException>(
            () => cliente.ConsultarAsync("hola", "ctx", cancelacion.Token));
    }

    [Fact]
    public async Task Consultar_SinBaseUrlConfigurada_LanzaServicioNoDisponible()
    {
        var handler = new HandlerFalso((_, _) =>
            Task.FromResult(JsonOk("""{"respuesta":"nunca"}""")));
        var cliente = CrearCliente(handler, baseUrl: null);

        var ex = await Assert.ThrowsAsync<ServicioNoDisponibleException>(
            () => cliente.ConsultarAsync("hola", "ctx", CancellationToken.None));
        Assert.Contains("AiAgent__BaseUrl", ex.Message);
        Assert.Null(handler.UltimaPeticion);
    }

    [Fact]
    public async Task Consultar_RespuestaVacia_LanzaServicioNoDisponible()
    {
        var handler = new HandlerFalso((_, _) =>
            Task.FromResult(JsonOk("""{"respuesta":"  "}""")));
        var cliente = CrearCliente(handler);

        await Assert.ThrowsAsync<ServicioNoDisponibleException>(
            () => cliente.ConsultarAsync("hola", "ctx", CancellationToken.None));
    }
}
