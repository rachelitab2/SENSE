using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Sense.Api.AiAgent;
using Sense.Api.Auth;

namespace Sense.Api.Controllers;

/// <summary>Consultas en lenguaje natural al asistente de IA (RFC-015).</summary>
[ApiController]
[Route("api/asistente")]
public class AsistenteController(AiAgentClient agente, ContextoAsistente contexto) : ControllerBase
{
    /// <summary>
    /// Responde una pregunta del usuario usando únicamente los datos de su negocio.
    /// El backend arma el contexto; el AI Agent no accede a la base de datos.
    /// </summary>
    [HttpPost("consultas")]
    [ProducesResponseType<ConsultaAsistenteResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> Consultar(
        ConsultaAsistenteRequest solicitud, CancellationToken ct)
    {
        var negocioId = User.ObtenerNegocioId();
        var contextoTexto = await contexto.ConstruirAsync(negocioId, ct);
        var respuesta = await agente.ConsultarAsync(solicitud.Pregunta.Trim(), contextoTexto, ct);
        return Ok(new ConsultaAsistenteResponse(respuesta));
    }
}

/// <summary>Pregunta del usuario para el asistente.</summary>
public sealed record ConsultaAsistenteRequest(
    [Required, StringLength(1000, MinimumLength = 1)] string Pregunta);

/// <summary>Respuesta del asistente en texto.</summary>
public sealed record ConsultaAsistenteResponse(string Respuesta);
