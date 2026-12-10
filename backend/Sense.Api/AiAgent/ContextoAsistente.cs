using System.Globalization;
using System.Text;
using Sense.Api.Data;

namespace Sense.Api.AiAgent;

/// <summary>
/// Arma el contexto que el backend envía al AI Agent (RFC-015). Solo incluye
/// datos del negocio del token; el AI Agent nunca accede a la base de datos.
/// El texto se limita en tamaño para no saturar el modelo.
/// </summary>
public sealed class ContextoAsistente(
    DashboardRepository dashboard,
    ReportesRepository reportes)
{
    private static readonly TimeZoneInfo ZonaSantoDomingo =
        TimeZoneInfo.FindSystemTimeZoneById("America/Santo_Domingo");

    /// <summary>Días de historial de ventas que se incluyen en el contexto.</summary>
    private const int DiasHistorial = 30;

    /// <summary>Máximo de días con ventas que se detallan en el contexto.</summary>
    private const int MaximoDiasConVentas = 15;

    /// <summary>Máximo de productos listados en cada sección del contexto.</summary>
    private const int MaximoProductos = 10;

    /// <summary>Construye el contexto en texto plano con las cifras del negocio.</summary>
    public async Task<string> ConstruirAsync(long negocioId, CancellationToken ct)
    {
        var hoy = DateOnly.FromDateTime(
            TimeZoneInfo.ConvertTimeFromUtc(DateTime.UtcNow, ZonaSantoDomingo));
        var desde = hoy.AddDays(-(DiasHistorial - 1));

        var resumen = await dashboard.ObtenerResumenAsync(negocioId, ct);
        var ventasPorDia = await reportes.ObtenerVentasPorDiaAsync(
            negocioId, desde, hoy, ct);
        var bajoMinimo = await dashboard.ObtenerProductosBajoMinimoAsync(negocioId, ct);
        var masVendidos = await reportes.ObtenerProductosMasVendidosAsync(
            negocioId, desde, hoy, MaximoProductos, ct);

        var texto = new StringBuilder();
        texto.AppendLine($"Fecha de hoy: {hoy:dd/MM/yyyy} (zona America/Santo_Domingo).");
        texto.AppendLine();
        texto.AppendLine("RESUMEN DEL NEGOCIO");
        texto.AppendLine($"- Ventas de hoy: {Dinero(resumen.VentasHoyMonto)} ({resumen.VentasHoyCantidad} ventas)");
        texto.AppendLine($"- Ventas del mes: {Dinero(resumen.VentasMesMonto)} ({resumen.VentasMesCantidad} ventas)");
        texto.AppendLine($"- Productos activos: {resumen.ProductosActivos}");
        texto.AppendLine($"- Valor del inventario: {Dinero(resumen.ValorInventario)}");
        texto.AppendLine($"- Productos bajo el stock mínimo: {resumen.ProductosBajoMinimo}");
        texto.AppendLine();

        var diasConVentas = ventasPorDia
            .Where(d => d.CantidadVentas > 0)
            .TakeLast(MaximoDiasConVentas)
            .ToList();

        texto.AppendLine($"VENTAS POR DÍA (últimos {DiasHistorial} días, solo días con ventas)");
        if (diasConVentas.Count == 0)
        {
            texto.AppendLine("- Sin ventas registradas en el período.");
        }
        else
        {
            foreach (var dia in diasConVentas)
            {
                texto.AppendLine(
                    $"- {dia.Fecha:dd/MM/yyyy}: {Dinero(dia.MontoTotal)} ({dia.CantidadVentas} ventas)");
            }
        }
        texto.AppendLine();

        texto.AppendLine($"PRODUCTOS BAJO EL STOCK MÍNIMO (máximo {MaximoProductos})");
        if (bajoMinimo.Count == 0)
        {
            texto.AppendLine("- Sin productos bajo el stock mínimo.");
        }
        else
        {
            foreach (var producto in bajoMinimo.Take(MaximoProductos))
            {
                texto.AppendLine(
                    $"- {producto.Nombre}: {Cantidad(producto.Cantidad)} disponibles " +
                    $"(stock mínimo: {Cantidad(producto.StockMinimo)})");
            }
        }
        texto.AppendLine();

        texto.AppendLine($"PRODUCTOS MÁS VENDIDOS (últimos {DiasHistorial} días, máximo {MaximoProductos})");
        if (masVendidos.Count == 0)
        {
            texto.AppendLine("- Sin ventas registradas en el período.");
        }
        else
        {
            foreach (var producto in masVendidos)
            {
                texto.AppendLine(
                    $"- {producto.Nombre}: {Cantidad(producto.CantidadVendida)} unidades vendidas");
            }
        }

        return texto.ToString();
    }

    private static string Dinero(decimal valor) =>
        valor.ToString("C2", CultureInfo.GetCultureInfo("es-DO"));

    private static string Cantidad(decimal valor) =>
        valor.ToString("0.###", CultureInfo.InvariantCulture);
}
