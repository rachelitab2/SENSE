using System.Globalization;
using ClosedXML.Excel;
using CsvHelper;
using CsvHelper.Configuration;

namespace Sense.Api.Importacion;

/// <summary>Una fila del archivo con sus celdas como texto. Fila 1 es el encabezado.</summary>
public sealed record FilaCruda(int Fila, string[] Celdas);

/// <summary>Lee archivos .csv y .xlsx y los entrega como filas de texto.</summary>
public static class LectorArchivos
{
    public const int MaximoFilas = 5000;

    public static IReadOnlyList<FilaCruda> Leer(string nombreArchivo, Stream contenido)
    {
        var extension = Path.GetExtension(nombreArchivo).ToLowerInvariant();
        try
        {
            return extension switch
            {
                ".csv" => LeerCsv(contenido),
                ".xlsx" => LeerExcel(contenido),
                _ => throw new ArchivoInvalidoException("El archivo debe ser .csv o .xlsx."),
            };
        }
        catch (ArchivoInvalidoException)
        {
            throw;
        }
        catch (Exception e) when (e is not OperationCanceledException)
        {
            // El contenido lo controla quien sube el archivo: cualquier fallo de las librerías
            // al leerlo (zip roto, XML mal formado, CSV con comillas abiertas...) es un 400, no un 500.
            throw new ArchivoInvalidoException(
                "No se pudo leer el archivo. Comprueba que sea un .csv o un .xlsx válido.");
        }
    }

    private static List<FilaCruda> LeerCsv(Stream contenido)
    {
        using var lector = new StreamReader(contenido, System.Text.Encoding.UTF8, detectEncodingFromByteOrderMarks: true);
        var configuracion = new CsvConfiguration(CultureInfo.InvariantCulture)
        {
            HasHeaderRecord = false,
            // Excel en español guarda el CSV con «;»; así se aceptan ambos separadores.
            DetectDelimiter = true,
            DetectDelimiterValues = [",", ";", "\t"],
            BadDataFound = null,
        };

        var filas = new List<FilaCruda>();
        using var csv = new CsvReader(lector, configuracion);
        var numero = 0;
        while (csv.Read())
        {
            numero++;
            if (numero > MaximoFilas + 1) throw ExcedeFilas();
            var record = csv.Parser.Record ?? [];
            filas.Add(new FilaCruda(numero, record.Select(c => c.Trim()).ToArray()));
        }
        return filas;
    }

    private static List<FilaCruda> LeerExcel(Stream contenido)
    {
        using var libro = new XLWorkbook(contenido);
        var hoja = libro.Worksheets.FirstOrDefault()
            ?? throw new ArchivoInvalidoException("El libro de Excel no tiene hojas.");
        var ultimaFila = hoja.LastRowUsed()?.RowNumber() ?? 0;
        var ultimaColumna = hoja.LastColumnUsed()?.ColumnNumber() ?? 0;
        if (ultimaFila > MaximoFilas + 1) throw ExcedeFilas();

        var filas = new List<FilaCruda>(ultimaFila);
        for (var fila = 1; fila <= ultimaFila; fila++)
        {
            var celdas = new string[ultimaColumna];
            for (var columna = 1; columna <= ultimaColumna; columna++)
            {
                celdas[columna - 1] = TextoDe(hoja.Cell(fila, columna));
            }
            filas.Add(new FilaCruda(fila, celdas));
        }
        return filas;
    }

    // Una celda con fórmula entrega su valor calculado. Los números salen con punto decimal.
    private static string TextoDe(IXLCell celda)
    {
        var valor = celda.Value;
        if (valor.IsBlank) return "";
        if (valor.IsNumber) return Convert.ToDecimal(valor.GetNumber()).ToString(CultureInfo.InvariantCulture);
        if (valor.IsBoolean) return valor.GetBoolean() ? "true" : "false";
        if (valor.IsDateTime) return valor.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (valor.IsError) return "#ERROR";
        return valor.GetText().Trim();
    }

    private static ArchivoInvalidoException ExcedeFilas() =>
        new($"El archivo tiene más de {MaximoFilas} productos. Divídelo en varios archivos.");
}
