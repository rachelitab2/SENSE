using System.ComponentModel.DataAnnotations;

namespace Sense.Api.Catalogo;

// --- Categorías ---------------------------------------------------------------

public sealed record CategoriaRequest([Required, StringLength(100)] string Nombre);

public sealed record CategoriaResponse(long Id, string Nombre);

// --- Productos ----------------------------------------------------------------

/// <summary>Datos para crear un producto. Crea también su fila de inventario.</summary>
public sealed record ProductoNuevoRequest(
    [Required, StringLength(150)] string Nombre,
    [StringLength(50)] string? Codigo,
    long? CategoriaId,
    [Required, Range(0, 9999999999.99)] decimal? PrecioVenta,
    [Range(0, 9999999999.99)] decimal? Costo,
    [Range(0, 999999999.999)] decimal? CantidadInicial,
    [Range(0, 999999999.999)] decimal? StockMinimo);

/// <summary>Datos para modificar un producto. La cantidad se cambia en /inventario.</summary>
public sealed record ProductoActualizarRequest(
    [Required, StringLength(150)] string Nombre,
    [StringLength(50)] string? Codigo,
    long? CategoriaId,
    [Required, Range(0, 9999999999.99)] decimal? PrecioVenta,
    [Range(0, 9999999999.99)] decimal? Costo);

public sealed record InventarioRequest(
    [Required, Range(0, 999999999.999)] decimal? Cantidad,
    [Required, Range(0, 999999999.999)] decimal? StockMinimo);

public sealed record ProductoResponse(
    long Id,
    string? Codigo,
    string Nombre,
    long? CategoriaId,
    string? CategoriaNombre,
    decimal PrecioVenta,
    decimal? Costo,
    bool Activo,
    decimal Cantidad,
    decimal StockMinimo)
{
    /// <summary>Cantidad menor o igual al mínimo (RFC-011).</summary>
    public bool BajoStock => Cantidad <= StockMinimo;
}

/// <summary>El código ya lo usa otro producto del mismo negocio.</summary>
public sealed class CodigoEnUsoException() : Exception("El código ya está en uso.");

/// <summary>La categoría indicada no existe en el negocio del usuario.</summary>
public sealed class CategoriaInvalidaException() : Exception("La categoría no existe.");

/// <summary>Ya existe una categoría con ese nombre en el negocio.</summary>
public sealed class CategoriaRepetidaException() : Exception("La categoría ya existe.");
