using System.Globalization;

namespace Sense.Api.Importacion;

/// <summary>
/// Valida las filas de un archivo de productos y las convierte en <see cref="FilaProducto"/>.
/// Reúne todos los errores del archivo, no solo el primero, para que se corrijan de una vez.
/// </summary>
public static class ValidadorProductos
{
    private const decimal MaximoPrecio = 9999999999.99m;
    private const decimal MaximoCantidad = 999999999.999m;

    public static (IReadOnlyList<FilaProducto> Filas, IReadOnlyList<ErrorImportacion> Errores) Validar(
        IReadOnlyList<FilaCruda> crudas)
    {
        var errores = new List<ErrorImportacion>();
        var encabezado = crudas.FirstOrDefault();
        if (encabezado is null)
        {
            errores.Add(new ErrorImportacion(1, null, "El archivo está vacío."));
            return ([], errores);
        }

        var indices = LeerEncabezado(encabezado, errores);
        if (errores.Count > 0) return ([], errores);

        var filas = new List<FilaProducto>();
        var codigosVistos = new Dictionary<string, int>(StringComparer.Ordinal);

        foreach (var cruda in crudas.Skip(1))
        {
            if (cruda.Celdas.All(string.IsNullOrWhiteSpace)) continue; // fila en blanco

            string Celda(string columna) =>
                indices.TryGetValue(columna, out var i) && i < cruda.Celdas.Length ? cruda.Celdas[i] : "";

            var erroresAntes = errores.Count;
            void Error(string columna, string mensaje) => errores.Add(new ErrorImportacion(cruda.Fila, columna, mensaje));

            var codigo = Celda(Plantilla.Codigo);
            if (codigo.Length == 0) Error(Plantilla.Codigo, "El código es obligatorio.");
            else if (codigo.Length > 50) Error(Plantilla.Codigo, "El código no puede pasar de 50 caracteres.");
            else if (codigosVistos.TryGetValue(codigo, out var primera))
                Error(Plantilla.Codigo, $"El código «{codigo}» está repetido: ya aparece en la fila {primera}.");
            else codigosVistos[codigo] = cruda.Fila;

            var nombre = Celda(Plantilla.Nombre);
            if (nombre.Length == 0) Error(Plantilla.Nombre, "El nombre es obligatorio.");
            else if (nombre.Length > 150) Error(Plantilla.Nombre, "El nombre no puede pasar de 150 caracteres.");

            var categoria = Celda(Plantilla.Categoria);
            if (categoria.Length > 100) Error(Plantilla.Categoria, "La categoría no puede pasar de 100 caracteres.");

            var precio = Numero(Celda(Plantilla.PrecioVenta), Plantilla.PrecioVenta, 2, MaximoPrecio, obligatorio: true, Error);
            var costo = Numero(Celda(Plantilla.Costo), Plantilla.Costo, 2, MaximoPrecio, obligatorio: false, Error);
            var cantidad = Numero(Celda(Plantilla.Cantidad), Plantilla.Cantidad, 3, MaximoCantidad, obligatorio: false, Error);
            var minimo = Numero(Celda(Plantilla.StockMinimo), Plantilla.StockMinimo, 3, MaximoCantidad, obligatorio: false, Error);

            if (errores.Count == erroresAntes)
            {
                filas.Add(new FilaProducto(
                    cruda.Fila, codigo, nombre, categoria.Length == 0 ? null : categoria,
                    precio!.Value, costo, cantidad, minimo));
            }
        }

        if (filas.Count == 0 && errores.Count == 0)
            errores.Add(new ErrorImportacion(2, null, "El archivo no tiene productos: solo trae el encabezado."));

        return (filas, errores);
    }

    private static Dictionary<string, int> LeerEncabezado(FilaCruda encabezado, List<ErrorImportacion> errores)
    {
        var indices = new Dictionary<string, int>(StringComparer.Ordinal);
        for (var i = 0; i < encabezado.Celdas.Length; i++)
        {
            // El BOM de los CSV de Excel se pega al primer nombre; se quita junto con mayúsculas y espacios.
            var nombre = encabezado.Celdas[i].Trim('﻿', ' ').ToLowerInvariant();
            if (nombre.Length == 0 || !Plantilla.Columnas.Contains(nombre)) continue; // columnas extra se ignoran
            if (!indices.TryAdd(nombre, i))
                errores.Add(new ErrorImportacion(1, nombre, $"La columna «{nombre}» está repetida."));
        }

        foreach (var faltante in Plantilla.Requeridas.Where(c => !indices.ContainsKey(c)))
            errores.Add(new ErrorImportacion(1, faltante, $"Falta la columna «{faltante}»."));
        return indices;
    }

    private static decimal? Numero(
        string texto, string columna, int decimales, decimal maximo, bool obligatorio, Action<string, string> error)
    {
        if (texto.Length == 0)
        {
            if (obligatorio) error(columna, $"El valor de «{columna}» es obligatorio.");
            return null;
        }

        // Solo punto decimal y sin separador de miles: «1,5» y «1.000,50» se rechazan con un aviso claro.
        if (!decimal.TryParse(texto, NumberStyles.AllowLeadingSign | NumberStyles.AllowDecimalPoint,
                CultureInfo.InvariantCulture, out var valor))
        {
            error(columna, texto.Contains(',')
                ? $"«{texto}» no es válido: usa punto como separador decimal (por ejemplo 12.50) y sin separador de miles."
                : $"«{texto}» no es un número.");
            return null;
        }

        if (valor < 0) { error(columna, "El valor no puede ser negativo."); return null; }
        if (valor > maximo) { error(columna, "El valor es demasiado grande."); return null; }
        if (decimal.Round(valor, decimales) != valor)
        {
            error(columna, $"Máximo {decimales} decimales.");
            return null;
        }
        return valor;
    }
}
