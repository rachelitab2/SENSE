using Sense.AiAgent.Contracts;
using Sense.AiAgent.Configuration;
using Sense.AiAgent.Services;
var builder = WebApplication.CreateBuilder(args);
builder.Services.Configure<OllamaOptions>(
    builder.Configuration.GetSection(OllamaOptions.SectionName));
builder.Services.AddHttpClient<OllamaClient>();
var app = builder.Build();
app.MapGet("/health", () => Results.Ok(new
{
    status = "healthy"
}));

app.MapPost("/api/consultas", async (
    ConsultaRequest? request,
    OllamaClient ollamaClient,
    CancellationToken cancellationToken) =>
{
    if (request is null || string.IsNullOrWhiteSpace(request.Pregunta))
    {
        return Results.BadRequest(new { error = "La pregunta es obligatoria." });
    }

    try
    {
        var respuesta = await ollamaClient.ConsultarAsync(
            request.Pregunta,
            request.Contexto,
            cancellationToken);

        return Results.Ok(new { respuesta });
    }
    catch (OperationCanceledException) when (cancellationToken.IsCancellationRequested)
    {
        return Results.StatusCode(StatusCodes.Status499ClientClosedRequest);
    }
    catch (TimeoutException)
    {
        return Results.Problem(
            title: "Tiempo de espera agotado",
            detail: "El servicio de IA tardó demasiado en responder.",
            statusCode: StatusCodes.Status504GatewayTimeout);
    }
    catch (Exception ex) when (ex is HttpRequestException or InvalidOperationException)
    {
        return Results.Problem(
            title: "Servicio de IA no disponible",
            detail: "No se pudo obtener una respuesta del servicio de IA.",
            statusCode: StatusCodes.Status503ServiceUnavailable);
    }
});
app.Run();
