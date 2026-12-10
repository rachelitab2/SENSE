using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Data;
using Sense.Api.Ventas;

namespace Sense.Api.Controllers;

/// <summary>
/// Registro e historial de ventas del negocio del usuario autenticado (RFC-012).
/// El negocio y el usuario salen siempre del token, y el precio de la base de datos.
/// </summary>
[ApiController]
[Route("api/ventas")]
public class VentasController(VentaRepository ventas) : ControllerBase
{
    private const int TamanoMaximo = 100;

    /// <summary>Registra una venta de uno o varios productos y descuenta el inventario.</summary>
    [HttpPost]
    [ProducesResponseType<VentaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Registrar(VentaRequest solicitud, CancellationToken ct)
    {
        try
        {
            var venta = await ventas.RegistrarAsync(
                User.ObtenerNegocioId(), User.ObtenerUsuarioId(), solicitud.Lineas, ct);
            return Created($"/api/ventas/{venta.Id}", venta);
        }
        catch (StockInsuficienteException e)
        {
            var problema = ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                StatusCodes.Status409Conflict,
                "Stock insuficiente",
                detail: $"No hay existencias suficientes de «{e.ProductoNombre}»: " +
                        $"disponibles {e.Disponible:0.###}, solicitadas {e.Solicitada:0.###}.");
            problema.Extensions["productoId"] = e.ProductoId;
            return new ObjectResult(problema) { StatusCode = StatusCodes.Status409Conflict };
        }
        catch (ProductoNoVendibleException e)
        {
            var problema = ProblemDetailsFactory.CreateProblemDetails(
                HttpContext,
                StatusCodes.Status400BadRequest,
                "Producto no válido",
                detail: $"El producto {e.ProductoId} no existe en tu negocio o ya no está disponible.");
            problema.Extensions["productoId"] = e.ProductoId;
            return new ObjectResult(problema) { StatusCode = StatusCodes.Status400BadRequest };
        }
    }

    /// <summary>
    /// Historial del más reciente al más antiguo. <c>desde</c> y <c>hasta</c> son fechas y horas
    /// ISO 8601 (inclusivas); <c>tamano</c> admite hasta 100.
    /// </summary>
    [HttpGet]
    [ProducesResponseType<PaginaVentas>(StatusCodes.Status200OK)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    public async Task<IActionResult> Listar(
        [FromQuery] DateTimeOffset? desde,
        [FromQuery] DateTimeOffset? hasta,
        [FromQuery] int pagina = 1,
        [FromQuery] int tamano = 20,
        CancellationToken ct = default)
    {
        if (pagina < 1 || tamano < 1 || tamano > TamanoMaximo || (desde > hasta))
        {
            return ValidationProblem(new ValidationProblemDetails(new Dictionary<string, string[]>
            {
                ["parametros"] = [$"pagina debe ser 1 o más, tamano entre 1 y {TamanoMaximo}, y desde no puede ser posterior a hasta."],
            }));
        }

        return Ok(await ventas.ListarAsync(User.ObtenerNegocioId(), desde, hasta, pagina, tamano, ct));
    }

    [HttpGet("{id:long}")]
    [ProducesResponseType<VentaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, CancellationToken ct)
    {
        var venta = await ventas.ObtenerAsync(User.ObtenerNegocioId(), id, ct);
        return venta is null ? NotFound() : Ok(venta);
    }
}
