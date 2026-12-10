using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text.Json;
using Npgsql;
using Sense.Api.Auth;
using Sense.Api.Catalogo;
using Sense.Api.Tests.Infraestructura;
using Sense.Api.Ventas;

namespace Sense.Api.Tests;

/// <summary>
/// Pruebas del registro e historial de ventas y de su aislamiento entre negocios (RFC-012).
/// Usan una base de datos PostgreSQL real (ver <see cref="ApiConBaseDeDatos"/>).
/// </summary>
public class VentasTests(ApiConBaseDeDatos api) : IClassFixture<ApiConBaseDeDatos>
{
    private sealed record Negocio(HttpClient Cliente, long NegocioId, long UsuarioId, string UsuarioNombre) : IDisposable
    {
        public void Dispose() => Cliente.Dispose();
    }

    private async Task<Negocio> NuevoNegocioAsync(string nombre = "Colmado de prueba")
    {
        using var anonimo = api.Factory.CreateClient();
        var respuesta = await anonimo.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest(nombre, "Ana Pérez", $"ana.{Guid.NewGuid():N}@ejemplo.com", "Clave-Segura-123"));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var auth = (await respuesta.Content.ReadFromJsonAsync<AuthResponse>())!;

        var cliente = api.Factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return new Negocio(cliente, auth.Usuario.Negocio.Id, auth.Usuario.Id, auth.Usuario.Nombre);
    }

    private static async Task<ProductoResponse> CrearProductoAsync(
        HttpClient cliente, string nombre, decimal precio, decimal cantidad, string? codigo = null)
    {
        var respuesta = await cliente.PostAsJsonAsync("/api/productos",
            new ProductoNuevoRequest(nombre, codigo, null, precio, null, cantidad, 0m));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<ProductoResponse>())!;
    }

    private static Task<HttpResponseMessage> VenderAsync(HttpClient cliente, params (long ProductoId, decimal Cantidad)[] lineas) =>
        cliente.PostAsJsonAsync("/api/ventas",
            new VentaRequest(lineas.Select(l => new LineaVentaRequest(l.ProductoId, l.Cantidad)).ToList()));

    private static async Task<VentaResponse> VentaCorrectaAsync(
        HttpClient cliente, params (long ProductoId, decimal Cantidad)[] lineas)
    {
        var respuesta = await VenderAsync(cliente, lineas);
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<VentaResponse>())!;
    }

    private static async Task<decimal> ExistenciaAsync(HttpClient cliente, long productoId) =>
        (await cliente.GetFromJsonAsync<ProductoResponse>($"/api/productos/{productoId}"))!.Cantidad;

    // --- Seguridad -------------------------------------------------------------------

    [Fact]
    public async Task Sin_token_los_endpoints_de_ventas_responden_401()
    {
        using var cliente = api.Factory.CreateClient();

        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/ventas")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized, (await cliente.GetAsync("/api/ventas/1")).StatusCode);
        Assert.Equal(HttpStatusCode.Unauthorized,
            (await cliente.PostAsJsonAsync("/api/ventas", new VentaRequest([]))).StatusCode);
    }

    // --- Registrar una venta ----------------------------------------------------------

    [Fact]
    public async Task Una_venta_de_varios_productos_descuenta_el_inventario_y_calcula_el_total()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 150m, 20m, "ARR-1");
        var jugo = await CrearProductoAsync(negocio.Cliente, "Jugo", 80.50m, 10m);

        var venta = await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 3m), (jugo.Id, 2m));

        Assert.Equal(150m * 3 + 80.50m * 2, venta.Total);
        Assert.Equal(2, venta.Lineas.Count);
        var lineaArroz = venta.Lineas.Single(l => l.ProductoId == arroz.Id);
        Assert.Equal("Arroz", lineaArroz.ProductoNombre);
        Assert.Equal("ARR-1", lineaArroz.ProductoCodigo);
        Assert.Equal(3m, lineaArroz.Cantidad);
        Assert.Equal(150m, lineaArroz.PrecioUnitario);
        Assert.Equal(450m, lineaArroz.Subtotal);
        Assert.Equal(negocio.UsuarioId, venta.UsuarioId);
        Assert.Equal(negocio.UsuarioNombre, venta.UsuarioNombre);
        Assert.Equal(17m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
        Assert.Equal(8m, await ExistenciaAsync(negocio.Cliente, jugo.Id));
    }

    [Fact]
    public async Task El_precio_se_lee_de_la_base_de_datos_aunque_el_cuerpo_traiga_otro()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 150m, 20m);

        var respuesta = await negocio.Cliente.PostAsJsonAsync("/api/ventas", new
        {
            lineas = new[] { new { productoId = arroz.Id, cantidad = 2, precioUnitario = 1, total = 1 } },
            total = 1,
        });

        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var venta = (await respuesta.Content.ReadFromJsonAsync<VentaResponse>())!;
        Assert.Equal(300m, venta.Total);
        Assert.Equal(150m, venta.Lineas.Single().PrecioUnitario);
    }

    [Fact]
    public async Task El_mismo_producto_repetido_se_suma_en_una_sola_linea()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 10m);

        var venta = await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 2m), (arroz.Id, 3m));

        var linea = Assert.Single(venta.Lineas);
        Assert.Equal(5m, linea.Cantidad);
        Assert.Equal(500m, venta.Total);
        Assert.Equal(5m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
    }

    [Fact]
    public async Task Las_cantidades_decimales_se_redondean_a_dos_decimales_en_el_subtotal()
    {
        using var negocio = await NuevoNegocioAsync();
        var queso = await CrearProductoAsync(negocio.Cliente, "Queso por libra", 33.33m, 10m);

        var venta = await VentaCorrectaAsync(negocio.Cliente, (queso.Id, 2.5m));

        // 2.5 × 33.33 = 83.325 → 83.33
        Assert.Equal(83.33m, venta.Lineas.Single().Subtotal);
        Assert.Equal(83.33m, venta.Total);
        Assert.Equal(7.5m, await ExistenciaAsync(negocio.Cliente, queso.Id));
    }

    [Fact]
    public async Task Se_puede_vender_todo_el_inventario_pero_no_mas()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 4m);

        await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 4m));
        var otra = await VenderAsync(negocio.Cliente, (arroz.Id, 1m));

        Assert.Equal(0m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
        Assert.Equal(HttpStatusCode.Conflict, otra.StatusCode);
    }

    // --- Stock insuficiente: todo o nada -------------------------------------------------

    [Fact]
    public async Task Sin_stock_suficiente_responde_409_nombra_el_producto_y_no_cambia_nada()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 150m, 20m);
        var jugo = await CrearProductoAsync(negocio.Cliente, "Jugo de naranja", 80m, 2m);

        // El arroz sí alcanza, el jugo no: la venta completa debe rechazarse.
        var respuesta = await VenderAsync(negocio.Cliente, (arroz.Id, 5m), (jugo.Id, 3m));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        using var problema = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        Assert.Contains("Jugo de naranja", problema.RootElement.GetProperty("detail").GetString());
        Assert.Equal(jugo.Id, problema.RootElement.GetProperty("productoId").GetInt64());
        Assert.Equal(20m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
        Assert.Equal(2m, await ExistenciaAsync(negocio.Cliente, jugo.Id));
        Assert.Equal(0, await ContarAsync("ventas", negocio.NegocioId));
        Assert.Equal(0, await ContarAsync("detalle_ventas", negocio.NegocioId));
    }

    [Fact]
    public async Task Dos_lineas_del_mismo_producto_que_juntas_superan_el_stock_se_rechazan()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 5m);

        var respuesta = await VenderAsync(negocio.Cliente, (arroz.Id, 3m), (arroz.Id, 3m));

        Assert.Equal(HttpStatusCode.Conflict, respuesta.StatusCode);
        Assert.Equal(5m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
    }

    [Fact]
    public async Task Ventas_simultaneas_nunca_dejan_el_stock_negativo()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 3m);

        var respuestas = await Task.WhenAll(Enumerable.Range(0, 8)
            .Select(_ => VenderAsync(negocio.Cliente, (arroz.Id, 1m))));

        Assert.Equal(3, respuestas.Count(r => r.StatusCode == HttpStatusCode.Created));
        Assert.Equal(5, respuestas.Count(r => r.StatusCode == HttpStatusCode.Conflict));
        Assert.Equal(0m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
        Assert.Equal(3, await ContarAsync("ventas", negocio.NegocioId));
    }

    // --- Validaciones ---------------------------------------------------------------------

    [Fact]
    public async Task Una_venta_sin_productos_responde_400()
    {
        using var negocio = await NuevoNegocioAsync();

        var respuesta = await negocio.Cliente.PostAsJsonAsync("/api/ventas", new VentaRequest([]));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(0, await ContarAsync("ventas", negocio.NegocioId));
    }

    [Theory]
    [InlineData(0)]
    [InlineData(-2)]
    public async Task Una_cantidad_cero_o_negativa_responde_400_y_no_cambia_nada(double cantidad)
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 5m);

        var respuesta = await negocio.Cliente.PostAsJsonAsync("/api/ventas",
            new { lineas = new[] { new { productoId = arroz.Id, cantidad } } });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(5m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
    }

    [Fact]
    public async Task Una_linea_sin_producto_o_sin_cantidad_responde_400()
    {
        using var negocio = await NuevoNegocioAsync();

        var sinProducto = await negocio.Cliente.PostAsJsonAsync("/api/ventas", new { lineas = new[] { new { cantidad = 1 } } });
        var sinCantidad = await negocio.Cliente.PostAsJsonAsync("/api/ventas", new { lineas = new[] { new { productoId = 1 } } });

        Assert.Equal(HttpStatusCode.BadRequest, sinProducto.StatusCode);
        Assert.Equal(HttpStatusCode.BadRequest, sinCantidad.StatusCode);
    }

    [Fact]
    public async Task Un_producto_inexistente_responde_400_y_el_resto_de_la_venta_no_se_aplica()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 5m);

        var respuesta = await VenderAsync(negocio.Cliente, (arroz.Id, 1m), (999999L, 1m));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(5m, await ExistenciaAsync(negocio.Cliente, arroz.Id));
        Assert.Equal(0, await ContarAsync("ventas", negocio.NegocioId));
    }

    [Fact]
    public async Task Un_producto_dado_de_baja_no_se_puede_vender()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 100m, 5m);
        await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 1m));
        // Con ventas, eliminar el producto lo da de baja (RFC-011).
        Assert.Equal(HttpStatusCode.NoContent, (await negocio.Cliente.DeleteAsync($"/api/productos/{arroz.Id}")).StatusCode);

        var respuesta = await VenderAsync(negocio.Cliente, (arroz.Id, 1m));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    // --- Historial y detalle -------------------------------------------------------------------

    [Fact]
    public async Task El_detalle_de_una_venta_se_obtiene_por_su_id()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 150m, 20m);
        var creada = await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 2m));

        var obtenida = await negocio.Cliente.GetFromJsonAsync<VentaResponse>($"/api/ventas/{creada.Id}");

        Assert.Equal(creada.Id, obtenida!.Id);
        Assert.Equal(300m, obtenida.Total);
        Assert.Equal("Arroz", Assert.Single(obtenida.Lineas).ProductoNombre);
        Assert.Equal(HttpStatusCode.NotFound, (await negocio.Cliente.GetAsync("/api/ventas/999999")).StatusCode);
    }

    [Fact]
    public async Task El_historial_va_del_mas_reciente_al_mas_antiguo_y_esta_paginado()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 10m, 100m);
        var ids = new List<long>();
        for (var i = 1; i <= 5; i++)
        {
            ids.Add((await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, i))).Id);
        }

        var primera = await negocio.Cliente.GetFromJsonAsync<PaginaVentas>("/api/ventas?pagina=1&tamano=2");
        var tercera = await negocio.Cliente.GetFromJsonAsync<PaginaVentas>("/api/ventas?pagina=3&tamano=2");

        Assert.Equal(5, primera!.TotalVentas);
        Assert.Equal(3, primera.TotalPaginas);
        Assert.Equal(new[] { ids[4], ids[3] }, primera.Items.Select(v => v.Id));
        Assert.Equal(50m, primera.Items[0].Total);
        Assert.Equal(1, primera.Items[0].Lineas);
        Assert.Equal(negocio.UsuarioNombre, primera.Items[0].UsuarioNombre);
        Assert.Equal(new[] { ids[0] }, tercera!.Items.Select(v => v.Id));
    }

    [Fact]
    public async Task El_historial_se_filtra_por_fechas()
    {
        using var negocio = await NuevoNegocioAsync();
        var arroz = await CrearProductoAsync(negocio.Cliente, "Arroz", 10m, 100m);
        var antigua = await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 1m));
        var media = await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 1m));
        var reciente = await VentaCorrectaAsync(negocio.Cliente, (arroz.Id, 1m));
        await FijarFechaAsync(antigua.Id, "2026-01-10T12:00:00Z");
        await FijarFechaAsync(media.Id, "2026-02-15T12:00:00Z");
        await FijarFechaAsync(reciente.Id, "2026-03-20T12:00:00Z");

        var soloFebrero = await negocio.Cliente.GetFromJsonAsync<PaginaVentas>(
            "/api/ventas?desde=2026-02-01T00:00:00Z&hasta=2026-02-28T23:59:59Z");
        var desdeFebrero = await negocio.Cliente.GetFromJsonAsync<PaginaVentas>("/api/ventas?desde=2026-02-01T00:00:00Z");
        var hastaEnero = await negocio.Cliente.GetFromJsonAsync<PaginaVentas>("/api/ventas?hasta=2026-01-31T23:59:59Z");

        Assert.Equal(media.Id, Assert.Single(soloFebrero!.Items).Id);
        Assert.Equal(new[] { reciente.Id, media.Id }, desdeFebrero!.Items.Select(v => v.Id));
        Assert.Equal(antigua.Id, Assert.Single(hastaEnero!.Items).Id);
    }

    [Theory]
    [InlineData("pagina=0")]
    [InlineData("tamano=0")]
    [InlineData("tamano=101")]
    [InlineData("desde=2026-03-01T00:00:00Z&hasta=2026-02-01T00:00:00Z")]
    public async Task Parametros_de_historial_invalidos_responden_400(string consulta)
    {
        using var negocio = await NuevoNegocioAsync();

        var respuesta = await negocio.Cliente.GetAsync($"/api/ventas?{consulta}");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    // --- Aislamiento entre negocios -------------------------------------------------------------------

    [Fact]
    public async Task Un_negocio_no_ve_las_ventas_de_otro()
    {
        using var negocioA = await NuevoNegocioAsync("Negocio A");
        using var negocioB = await NuevoNegocioAsync("Negocio B");
        var arroz = await CrearProductoAsync(negocioA.Cliente, "Arroz", 100m, 10m);
        var deA = await VentaCorrectaAsync(negocioA.Cliente, (arroz.Id, 1m));

        var historialB = await negocioB.Cliente.GetFromJsonAsync<PaginaVentas>("/api/ventas");
        var detalleB = await negocioB.Cliente.GetAsync($"/api/ventas/{deA.Id}");

        Assert.Empty(historialB!.Items);
        Assert.Equal(0, historialB.TotalVentas);
        Assert.Equal(HttpStatusCode.NotFound, detalleB.StatusCode);
        Assert.Single((await negocioA.Cliente.GetFromJsonAsync<PaginaVentas>("/api/ventas"))!.Items);
    }

    [Fact]
    public async Task Un_negocio_no_puede_vender_los_productos_de_otro()
    {
        using var negocioA = await NuevoNegocioAsync("Negocio A");
        using var negocioB = await NuevoNegocioAsync("Negocio B");
        var deA = await CrearProductoAsync(negocioA.Cliente, "Producto de A", 100m, 10m);

        var respuesta = await VenderAsync(negocioB.Cliente, (deA.Id, 1m));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(10m, await ExistenciaAsync(negocioA.Cliente, deA.Id));
        Assert.Equal(0, await ContarAsync("ventas", negocioB.NegocioId));
    }

    // --- Utilidades ---------------------------------------------------------------------------------------

    private async Task<long> ContarAsync(string tabla, long negocioId)
    {
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand($"SELECT count(*) FROM {tabla} WHERE negocio_id = @n", conexion);
        comando.Parameters.AddWithValue("n", negocioId);
        return (long)(await comando.ExecuteScalarAsync())!;
    }

    private async Task FijarFechaAsync(long ventaId, string fechaIso)
    {
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand("UPDATE ventas SET fecha = @f WHERE id = @id", conexion);
        comando.Parameters.AddWithValue("f", DateTime.Parse(fechaIso, null, System.Globalization.DateTimeStyles.AdjustToUniversal));
        comando.Parameters.AddWithValue("id", ventaId);
        await comando.ExecuteNonQueryAsync();
    }
}
