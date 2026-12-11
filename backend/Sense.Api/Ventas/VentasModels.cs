using System.ComponentModel.DataAnnotations;

namespace Sense.Api.Ventas;

/// <summary>Una línea de la venta. El precio nunca viaja en la solicitud: se lee de la base de datos.</summary>
public sealed record LineaVentaRequest(
    [Required] long? ProductoId,
    [Required, Range(0.001, 999999999.999)] decimal? Cantidad);

public sealed record VentaRequest(
    [Required, MinLength(1, ErrorMessage = "La venta necesita al menos un producto."), MaxLength(200)]
    List<LineaVentaRequest> Lineas);

public sealed record DetalleVentaResponse(
    long ProductoId,
    string ProductoNombre,
    string? ProductoCodigo,
    decimal Cantidad,
    decimal PrecioUnitario,
    decimal Subtotal);

public sealed record VentaResponse(
    long Id,
    DateTime Fecha,
    decimal Total,
    long UsuarioId,
    string UsuarioNombre,
    IReadOnlyList<DetalleVentaResponse> Lineas);

/// <summary>Fila del historial (sin el detalle de cada línea).</summary>
public sealed record VentaResumen(long Id, DateTime Fecha, decimal Total, string UsuarioNombre, int Lineas);

public sealed record PaginaVentas(
    IReadOnlyList<VentaResumen> Items, int Pagina, int TamanoPagina, int TotalVentas, int TotalPaginas);

/// <summary>Un producto no tiene existencias suficientes para la cantidad pedida.</summary>
public sealed class StockInsuficienteException(
    long productoId, string productoNombre, decimal disponible, decimal solicitada)
    : Exception($"No hay existencias suficientes de «{productoNombre}».")
{
    public long ProductoId { get; } = productoId;
    public string ProductoNombre { get; } = productoNombre;
    public decimal Disponible { get; } = disponible;
    public decimal Solicitada { get; } = solicitada;
}

/// <summary>El producto no existe en el negocio del usuario o está dado de baja.</summary>
public sealed class ProductoNoVendibleException(long productoId)
    : Exception("El producto no existe o no está disponible para la venta.")
{
    public long ProductoId { get; } = productoId;
}
