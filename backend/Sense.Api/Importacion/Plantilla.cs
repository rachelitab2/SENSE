namespace Sense.Api.Importacion;

/// <summary>Columnas del archivo de productos y la plantilla de ejemplo que se descarga.</summary>
public static class Plantilla
{
    public const string Codigo = "codigo";
    public const string Nombre = "nombre";
    public const string Categoria = "categoria";
    public const string PrecioVenta = "precio_venta";
    public const string Costo = "costo";
    public const string Cantidad = "cantidad";
    public const string StockMinimo = "stock_minimo";

    /// <summary>Orden en que aparecen en la plantilla.</summary>
    public static readonly string[] Columnas =
        [Codigo, Nombre, Categoria, PrecioVenta, Costo, Cantidad, StockMinimo];

    /// <summary>Sin ellas el archivo no se puede importar. El código identifica al producto al reimportar.</summary>
    public static readonly string[] Requeridas = [Codigo, Nombre, PrecioVenta];

    public static readonly string[][] Ejemplos =
    [
        ["ARR-001", "Arroz Selecto 5 lb", "Granos", "150.00", "120.00", "20", "5"],
        ["HAB-002", "Habichuelas rojas", "Granos", "95.50", "70.00", "40", "10"],
        ["JUG-001", "Jugo de naranja 1 L", "Bebidas", "85.00", "60.00", "12", "6"],
    ];
}
