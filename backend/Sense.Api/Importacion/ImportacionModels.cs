namespace Sense.Api.Importacion;

/// <summary>Un problema encontrado en el archivo. Fila 1 es el encabezado; los datos empiezan en la 2.</summary>
public sealed record ErrorImportacion(int Fila, string? Columna, string Mensaje);

/// <summary>
/// Una fila de productos ya validada. Los valores opcionales vacíos son null: al actualizar un
/// producto existente significan «no cambiar», y al crearlo toman su valor por defecto.
/// </summary>
public sealed record FilaProducto(
    int Fila,
    string Codigo,
    string Nombre,
    string? Categoria,
    decimal PrecioVenta,
    decimal? Costo,
    decimal? Cantidad,
    decimal? StockMinimo);

/// <summary>Resultado de validar o importar un archivo de productos.</summary>
public sealed record ResultadoImportacion(
    bool Guardado,
    int TotalFilas,
    int Nuevos,
    int Actualizados,
    int CategoriasNuevas,
    IReadOnlyList<ErrorImportacion> Errores);

/// <summary>Cuántos productos y categorías crea o modifica un lote.</summary>
public sealed record ResumenLote(int Nuevos, int Actualizados, int CategoriasNuevas);

/// <summary>El archivo no se pudo leer (formato, tamaño o estructura inválidos).</summary>
public sealed class ArchivoInvalidoException(string mensaje, int estado = StatusCodes.Status400BadRequest)
    : Exception(mensaje)
{
    public int Estado { get; } = estado;
}
