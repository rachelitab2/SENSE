using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Catalogo;
using Sense.Api.Data;

namespace Sense.Api.Controllers;

/// <summary>Categorías de productos del negocio del usuario autenticado (RFC-011).</summary>
[ApiController]
[Route("api/categorias")]
public class CategoriasController(CategoriaRepository categorias) : ControllerBase
{
    [HttpGet]
    public async Task<IReadOnlyList<CategoriaResponse>> Listar(CancellationToken ct) =>
        await categorias.ListarAsync(User.ObtenerNegocioId(), ct);

    [HttpPost]
    [ProducesResponseType<CategoriaResponse>(StatusCodes.Status201Created)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Crear(CategoriaRequest solicitud, CancellationToken ct)
    {
        try
        {
            var creada = await categorias.CrearAsync(User.ObtenerNegocioId(), solicitud.Nombre.Trim(), ct);
            return Created($"/api/categorias/{creada.Id}", creada);
        }
        catch (CategoriaRepetidaException)
        {
            return Repetida();
        }
    }

    [HttpPut("{id:long}")]
    [ProducesResponseType<CategoriaResponse>(StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    public async Task<IActionResult> Actualizar(long id, CategoriaRequest solicitud, CancellationToken ct)
    {
        try
        {
            var categoria = await categorias.ActualizarAsync(User.ObtenerNegocioId(), id, solicitud.Nombre.Trim(), ct);
            return categoria is null ? NotFound() : Ok(categoria);
        }
        catch (CategoriaRepetidaException)
        {
            return Repetida();
        }
    }

    /// <summary>Elimina la categoría; sus productos quedan sin categoría.</summary>
    [HttpDelete("{id:long}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    [ProducesResponseType(StatusCodes.Status404NotFound)]
    public async Task<IActionResult> Eliminar(long id, CancellationToken ct) =>
        await categorias.EliminarAsync(User.ObtenerNegocioId(), id, ct) ? NoContent() : NotFound();

    private ObjectResult Repetida() => Problem(
        statusCode: StatusCodes.Status409Conflict,
        title: "Categoría repetida",
        detail: "Ya existe una categoría con ese nombre.");
}
