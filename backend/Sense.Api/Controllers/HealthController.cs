using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Npgsql;

namespace Sense.Api.Controllers;

// Público: lo usan el healthcheck de Docker y el CI sin token (RFC-010).
[AllowAnonymous]
[ApiController]
[Route("api/health")]
public class HealthController(DatabaseConnection database, ILogger<HealthController> logger) : ControllerBase
{
    /// <summary>Endpoint de prueba: confirma que la API responde.</summary>
    [HttpGet]
    public IActionResult Get() => Ok(new { status = "ok", service = "sense-api" });

    /// <summary>Confirma que la API puede consultar PostgreSQL.</summary>
    [HttpGet("database")]
    public async Task<IActionResult> GetDatabase(CancellationToken cancellationToken)
    {
        if (database.DataSource is null)
        {
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "not_configured" });
        }

        try
        {
            await using var command = database.DataSource.CreateCommand("SELECT 1");
            await command.ExecuteScalarAsync(cancellationToken);
            return Ok(new { status = "ok" });
        }
        catch (NpgsqlException ex)
        {
            logger.LogError(ex, "No se pudo conectar con PostgreSQL");
            return StatusCode(StatusCodes.Status503ServiceUnavailable, new { status = "unavailable" });
        }
    }
}
