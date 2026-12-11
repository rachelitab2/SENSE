using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Data;
using System.Globalization;

namespace Sense.Api.Controllers;

/// <summary>Reportes de ventas del negocio (RFC-013).</summary>
[ApiController]
[Route("api/reportes")]
public class ReportesController(ReportesRepository reportes) : ControllerBase
{
    /// <summary>Obtiene las ventas agrupadas por día en un rango de fechas.</summary>
    [HttpGet("ventas-por-dia")]
    [ProducesResponseType<IReadOnlyList<VentaPorDiaResponse>>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status401Unauthorized)]
    public async Task<IActionResult> ObtenerVentasPorDia(
        [FromQuery] string? desde,
        [FromQuery] string? hasta,
        CancellationToken ct)
    {
        if (!DateOnly.TryParseExact(
                desde, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var fechaDesde) ||
            !DateOnly.TryParseExact(
                hasta, "yyyy-MM-dd", CultureInfo.InvariantCulture,
                DateTimeStyles.None, out var fechaHasta))
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Fechas inválidas",
                detail: "Las fechas desde y hasta son obligatorias y deben tener formato yyyy-MM-dd.");
        }

        if (fechaDesde > fechaHasta)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Rango de fechas inválido",
                detail: "La fecha desde no puede ser posterior a la fecha hasta.");
        }

        var dias = fechaHasta.DayNumber - fechaDesde.DayNumber + 1;

        if (dias > 366)
        {
            return Problem(
                statusCode: StatusCodes.Status400BadRequest,
                title: "Rango demasiado amplio",
                detail: "El rango de fechas no puede superar los 366 días.");
        }

        var negocioId = User.ObtenerNegocioId();

        var resultados = await reportes.ObtenerVentasPorDiaAsync(
            negocioId, fechaDesde, fechaHasta, ct);

        return Ok(resultados);
    }


/// <summary>Obtiene los productos más vendidos por cantidad en un rango de fechas.</summary>
[HttpGet("productos-mas-vendidos")]
[ProducesResponseType<IReadOnlyList<ProductoMasVendidoResponse>>(StatusCodes.Status200OK)]
[ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
[ProducesResponseType(StatusCodes.Status401Unauthorized)]
public async Task<IActionResult> ObtenerProductosMasVendidos(
    [FromQuery] string? desde,
    [FromQuery] string? hasta,
    [FromQuery] int limite = 5,
    CancellationToken ct = default)
{
    if (!DateOnly.TryParseExact(
            desde, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var fechaDesde) ||
        !DateOnly.TryParseExact(
            hasta, "yyyy-MM-dd", CultureInfo.InvariantCulture,
            DateTimeStyles.None, out var fechaHasta))
    {
        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Fechas inválidas",
            detail: "Las fechas desde y hasta son obligatorias y deben tener formato yyyy-MM-dd.");
    }

    if (fechaDesde > fechaHasta)
    {
        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Rango de fechas inválido",
            detail: "La fecha desde no puede ser posterior a la fecha hasta.");
    }

    var dias = fechaHasta.DayNumber - fechaDesde.DayNumber + 1;

    if (dias > 366)
    {
        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Rango demasiado amplio",
            detail: "El rango de fechas no puede superar los 366 días.");
    }

    if (limite <= 0)
    {
        return Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Límite inválido",
            detail: "El límite debe ser mayor que cero.");
    }

    var negocioId = User.ObtenerNegocioId();

    var resultados = await reportes.ObtenerProductosMasVendidosAsync(
        negocioId, fechaDesde, fechaHasta, limite, ct);

    return Ok(resultados);
}

}