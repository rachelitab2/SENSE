using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Catalogo;
using Sense.Api.Data;

namespace Sense.Api.Controllers;

/// <summary>
/// Productos e inventario del negocio del usuario autenticado (RFC-011).
/// El negocio sale siempre del token, nunca de la URL ni del cuerpo.
/// </summary>
[ApiController]
[Route("api/productos")]
public class ProductosController(ProductoRepository productos) : ControllerBase
{
    /// <summary>Lista los productos activos; <c>buscar</c> filtra por nombre o código.</summary>
    [HttpGet]
    public async Task<IReadOnlyList<ProductoResponse>> Listar(
        [FromQuery] string? buscar, [FromQuery] long? categoriaId, CancellationToken ct) =>
        await productos.ListarAsync(User.ObtenerNegocioId(), buscar, categoriaId, ct);

    [HttpGet("{id:long}")]
    [ProducesResponseType<ProductoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Obtener(long id, CancellationToken ct)
    {
        var producto = await productos.ObtenerAsync(User.ObtenerNegocioId(), id, ct);
        return producto is null ? NotFound() : Ok(producto);
    }

    [HttpPost]
    [ProducesResponseType<ProductoResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ValidationProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(ProductoNuevoRequest solicitud, CancellationToken ct)
    {
        try
        {
            var creado = await productos.CrearAsync(User.ObtenerNegocioId(), solicitud, ct);
            return Created($"/api/productos/{creado.Id}", creado);
        }
        catch (Exception e) when (e is CodigoEnUsoException or CategoriaInvalidaException)
        {
            return ErrorDeCatalogo(e);
        }
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<ProductoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(long id, ProductoActualizarRequest solicitud, CancellationToken ct)
    {
        try
        {
            var producto = await productos.ActualizarAsync(User.ObtenerNegocioId(), id, solicitud, ct);
            return producto is null ? NotFound() : Ok(producto);
        }
        catch (Exception e) when (e is CodigoEnUsoException or CategoriaInvalidaException)
        {
            return ErrorDeCatalogo(e);
        }
    }

    /// <summary>Ajusta la cantidad en existencia y el stock mínimo.</summary>
    [HttpPut("{id:long}/inventario")]
    [ProducesResponseType<ProductoResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> AjustarInventario(long id, InventarioRequest solicitud, CancellationToken ct)
    {
        var producto = await productos.AjustarInventarioAsync(User.ObtenerNegocioId(), id, solicitud, ct);
        return producto is null ? NotFound() : Ok(producto);
    }

    /// <summary>Borra el producto; si ya tiene ventas lo da de baja (activo = false).</summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(long id, CancellationToken ct) =>
        await productos.EliminarAsync(User.ObtenerNegocioId(), id, ct) ? NoContent() : NotFound();

    private ObjectResult ErrorDeCatalogo(Exception e) => e is CodigoEnUsoException
        ? Problem(
            statusCode: StatusCodes.Status409Conflict,
            title: "Código en uso",
            detail: "Ya existe un producto con ese código en tu negocio.")
        : Problem(
            statusCode: StatusCodes.Status400BadRequest,
            title: "Categoría no válida",
            detail: "La categoría indicada no existe en tu negocio.");
}
