using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Data;

namespace Sense.Api.Controllers;

/// <summary>Indicadores principales del negocio (RFC-013).</summary>
[ApiController]
[Route("api/dashboard")]
public class DashboardController(DashboardRepository dashboard) : ControllerBase
{
    /// <summary>Devuelve el resumen de ventas, productos e inventario del negocio autenticado.</summary>
    [HttpGet("resumen")]
    [ProducesResponseType<DashboardResumenResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerResumen(CancellationToken ct)
    {
        var negocioId = User.ObtenerNegocioId();
        var resumen = await dashboard.ObtenerResumenAsync(negocioId, ct);
        return Ok(resumen);
    }
}
