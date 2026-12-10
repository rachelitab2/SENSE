using System.Globalization;
using System.Text;
using ClosedXML.Excel;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.Features;
using Microsoft.AspNetCore.Mvc;
using Sense.Api.Auth;
using Sense.Api.Catalogo;
using Sense.Api.Data;
using Sense.Api.Importacion;

namespace Sense.Api.Controllers;

/// <summary>Importación de productos desde archivos CSV y Excel (RFC-014).</summary>
[ApiController]
[Route("api/importaciones")]
public class ImportacionesController(ProductoRepository productos) : ControllerBase
{
    public const long TamanoMaximo = 5 * 1024 * 1024;

    /// <summary>
    /// Valida el archivo y, salvo con <c>validar=true</c>, lo importa. Si hay errores no guarda nada:
    /// con <c>validar=true</c> responde 200 con la lista; sin él, 400 con la misma lista.
    /// </summary>
    [HttpPost("productos")]
    [RequestSizeLimit(TamanoMaximo + 1024 * 1024)]
    [RequestFormLimits(MultipartBodyLengthLimit = TamanoMaximo + 1024 * 1024)]
    [ProducesResponseType<ResultadoImportacion>(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status409Conflict)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status413PayloadTooLarge)]
    public async Task<IActionResult> ImportarProductos(
        IFormFile? archivo, [FromQuery] bool validar, CancellationToken ct)
    {
        if (archivo is null || archivo.Length == 0)
            return Problem(statusCode: 400, title: "Archivo no válido", detail: "Adjunta un archivo .csv o .xlsx en el campo «archivo».");
        if (archivo.Length > TamanoMaximo)
            return Problem(statusCode: 413, title: "Archivo demasiado grande", detail: "El archivo no puede pasar de 5 MB.");

        IReadOnlyList<FilaProducto> filas;
        IReadOnlyList<ErrorImportacion> errores;
        try
        {
            await using var contenido = archivo.OpenReadStream();
            (filas, errores) = ValidadorProductos.Validar(LectorArchivos.Leer(archivo.FileName, contenido));
        }
        catch (ArchivoInvalidoException e)
        {
            return Problem(statusCode: e.Estado, title: "Archivo no válido", detail: e.Message);
        }

        var negocioId = User.ObtenerNegocioId();
        var totalFilas = filas.Count;

        if (errores.Count > 0)
        {
            var conErrores = new ResultadoImportacion(false, totalFilas, 0, 0, 0, errores);
            return validar ? Ok(conErrores) : ErroresDeFilas(conErrores);
        }

        try
        {
            var lote = await productos.ImportarLoteAsync(negocioId, filas, guardar: !validar, ct);
            return Ok(new ResultadoImportacion(!validar, totalFilas, lote.Nuevos, lote.Actualizados, lote.CategoriasNuevas, []));
        }
        catch (CodigoEnUsoException)
        {
            return Problem(statusCode: 409, title: "Código en uso", detail: "Otro proceso creó un producto con uno de esos códigos. Vuelve a intentarlo.");
        }
    }

    /// <summary>Plantilla de ejemplo para llenar y subir. No lleva datos del negocio, por eso es pública.</summary>
    [AllowAnonymous]
    [HttpGet("productos/plantilla")]
    [ProducesResponseType(StatusCodes.Status200OK)]
    [ProducesResponseType<ProblemDetails>(StatusCodes.Status400BadRequest)]
    public IActionResult Plantilla([FromQuery] string formato = "csv")
    {
        switch (formato.ToLowerInvariant())
        {
            case "csv":
                var csv = new StringBuilder();
                csv.AppendLine(string.Join(',', Importacion.Plantilla.Columnas));
                foreach (var fila in Importacion.Plantilla.Ejemplos) csv.AppendLine(string.Join(',', fila));
                // BOM para que Excel abra el CSV en UTF-8 y respete las tildes.
                return File(Encoding.UTF8.GetPreamble().Concat(Encoding.UTF8.GetBytes(csv.ToString())).ToArray(),
                    "text/csv; charset=utf-8", "productos.csv");
            case "xlsx":
                using (var libro = new XLWorkbook())
                {
                    var hoja = libro.AddWorksheet("Productos");
                    for (var c = 0; c < Importacion.Plantilla.Columnas.Length; c++)
                        hoja.Cell(1, c + 1).Value = Importacion.Plantilla.Columnas[c];
                    for (var f = 0; f < Importacion.Plantilla.Ejemplos.Length; f++)
                    {
                        var ejemplo = Importacion.Plantilla.Ejemplos[f];
                        for (var c = 0; c < ejemplo.Length; c++)
                        {
                            // Las columnas numéricas van como número de Excel, no como texto.
                            if (c >= 3) hoja.Cell(f + 2, c + 1).Value = decimal.Parse(ejemplo[c], CultureInfo.InvariantCulture);
                            else hoja.Cell(f + 2, c + 1).Value = ejemplo[c];
                        }
                    }
                    hoja.Row(1).Style.Font.Bold = true;
                    hoja.Columns().AdjustToContents();
                    using var memoria = new MemoryStream();
                    libro.SaveAs(memoria);
                    return File(memoria.ToArray(),
                        "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", "productos.xlsx");
                }
            default:
                return Problem(statusCode: 400, title: "Formato no válido", detail: "El formato debe ser csv o xlsx.");
        }
    }

    private ObjectResult ErroresDeFilas(ResultadoImportacion resultado)
    {
        var problema = new ProblemDetails
        {
            Status = StatusCodes.Status400BadRequest,
            Title = "El archivo tiene errores",
            Detail = $"Se encontraron {resultado.Errores.Count} errores. No se guardó nada.",
        };
        problema.Extensions["errores"] = resultado.Errores;
        return new ObjectResult(problema) { StatusCode = StatusCodes.Status400BadRequest };
    }
}
