using Microsoft.AspNetCore.Diagnostics;
using Npgsql;

/// <summary>
/// Convierte los fallos de dependencias externas en ProblemDetails 503.
/// El resto de excepciones sigue el manejo por defecto (500 sin detalles internos).
/// </summary>
public sealed class SenseExceptionHandler(
    IProblemDetailsService problemDetails,
    ILogger<SenseExceptionHandler> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(
        HttpContext httpContext, Exception exception, CancellationToken cancellationToken)
    {
        string? detalle = exception switch
        {
            ServicioNoDisponibleException e => e.Message,
            // Errores de conexión. Los errores de SQL (PostgresException) son fallos reales: 500.
            NpgsqlException e when e is not PostgresException => "La base de datos no está disponible.",
            _ => null,
        };

        if (detalle is null)
        {
            return false;
        }

        logger.LogError(exception, "Servicio no disponible: {Detalle}", detalle);
        httpContext.Response.StatusCode = StatusCodes.Status503ServiceUnavailable;
        return await problemDetails.TryWriteAsync(new ProblemDetailsContext
        {
            HttpContext = httpContext,
            Exception = exception,
            ProblemDetails =
            {
                Status = StatusCodes.Status503ServiceUnavailable,
                Title = "Servicio no disponible",
                Detail = detalle,
            },
        });
    }
}
