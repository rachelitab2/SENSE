
using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Data;

namespace Sense.Api.Controllers;

/// <summary>Alertas de inventario del negocio (RFC-013).</summary>
[ApiController]
[Route("api/alertas")]
public class AlertasController(DashboardRepository dashboard) : ControllerBase
{
    /// <summary>
    /// Obtiene los productos activos cuya existencia es igual o inferior
    /// al stock mínimo configurado.
    /// </summary>
    [HttpGet("bajo-inventario")]
    [ProducesResponseType<IReadOnlyList<Sense.Api.Catalogo.ProductoResponse>>(
        StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerProductosBajoInventario(CancellationToken ct)
    {
        var negocioId = User.ObtenerNegocioId();

        var productos = await dashboard.ObtenerProductosBajoMinimoAsync(
            negocioId, ct);

        return Ok(productos);
    }
}
