using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Npgsql;
using Sense.Api.Auth;
using Sense.Api.Catalogo;
using Sense.Api.Tests.Infraestructura;

namespace Sense.Api.Tests;

/// <summary>
/// Pruebas de categorías, productos e inventario, y de su aislamiento entre negocios (RFC-011).
/// Usan una base de datos PostgreSQL real (ver <see cref="ApiConBaseDeDatos"/>).
/// </summary>
public class ProductosTests(ApiConBaseDeDatos api) : IClassFixture<ApiConBaseDeDatos>
{
    private async Task<(HttpClient Cliente, long NegocioId)> NuevoNegocioAsync(string nombre = "Colmado de prueba")
    {
        using var anonimo = api.Factory.CreateClient();
        var respuesta = await anonimo.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest(nombre, "Ana Pérez", $"ana.{Guid.NewGuid():N}@ejemplo.com", "Clave-Segura-123"));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var auth = (await respuesta.Content.ReadFromJsonAsync<AuthResponse>())!;

        var cliente = api.Factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return (cliente, auth.Usuario.Negocio.Id);
    }

    private static async Task<T> LeerAsync<T>(HttpResponseMessage respuesta, HttpStatusCode esperado)
    {
        Assert.Equal(esperado, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<T>())!;
    }

    private static Task<ProductoResponse> CrearProductoAsync(
        HttpClient cliente, string nombre = "Arroz 5 lb", string? codigo = "ARR-1", long? categoriaId = null,
        decimal precio = 150m, decimal cantidad = 20m, decimal minimo = 5m) =>
        cliente.PostAsJsonAsync("/api/productos",
            new ProductoNuevoRequest(nombre, codigo, categoriaId, precio, 100m, cantidad, minimo))
            .ContinueWith(t => LeerAsync<ProductoResponse>(t.Result, HttpStatusCode.Created)).Unwrap();

    // --- Seguridad ----------------------------------------------------------------

    [Theory]
    [InlineData("/api/productos")]
    [InlineData("/api/categorias")]
    public async Task Sin_token_los_endpoints_responden_401(string ruta)
    {
        using var cliente = api.Factory.CreateClient();

        var respuesta = await cliente.GetAsync(ruta);

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    // --- Productos: CRUD ------------------------------------------------------------

    [Fact]
    public async Task Crear_producto_crea_tambien_su_inventario()
    {
        var (cliente, negocioId) = await NuevoNegocioAsync();
        using var _ = cliente;

        var producto = await CrearProductoAsync(cliente, cantidad: 12.5m, minimo: 3m);

        Assert.True(producto.Id > 0);
        Assert.Equal("Arroz 5 lb", producto.Nombre);
        Assert.Equal(150m, producto.PrecioVenta);
        Assert.Equal(12.5m, producto.Cantidad);
        Assert.Equal(3m, producto.StockMinimo);
        Assert.True(producto.Activo);
        Assert.Equal(1, await ContarAsync("inventarios", negocioId));
    }

    [Fact]
    public async Task Se_puede_obtener_editar_y_eliminar_un_producto()
    {
        var (cliente, negocioId) = await NuevoNegocioAsync();
        using var _ = cliente;
        var creado = await CrearProductoAsync(cliente);

        var obtenido = await LeerAsync<ProductoResponse>(
            await cliente.GetAsync($"/api/productos/{creado.Id}"), HttpStatusCode.OK);
        Assert.Equal(creado, obtenido);

        var editado = await LeerAsync<ProductoResponse>(
            await cliente.PutAsJsonAsync($"/api/productos/{creado.Id}",
                new ProductoActualizarRequest("Arroz 10 lb", "ARR-10", null, 290m, 200m)),
            HttpStatusCode.OK);
        Assert.Equal("Arroz 10 lb", editado.Nombre);
        Assert.Equal("ARR-10", editado.Codigo);
        Assert.Equal(290m, editado.PrecioVenta);
        Assert.Equal(creado.Cantidad, editado.Cantidad);

        var borrado = await cliente.DeleteAsync($"/api/productos/{creado.Id}");
        Assert.Equal(HttpStatusCode.NoContent, borrado.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/productos/{creado.Id}")).StatusCode);
        Assert.Equal(0, await ContarAsync("productos", negocioId));
        Assert.Equal(0, await ContarAsync("inventarios", negocioId));
    }

    [Fact]
    public async Task Eliminar_un_producto_con_ventas_lo_da_de_baja_sin_borrarlo()
    {
        var (cliente, negocioId) = await NuevoNegocioAsync();
        using var _ = cliente;
        var producto = await CrearProductoAsync(cliente);
        await RegistrarVentaAsync(negocioId, producto.Id);

        var respuesta = await cliente.DeleteAsync($"/api/productos/{producto.Id}");

        Assert.Equal(HttpStatusCode.NoContent, respuesta.StatusCode);
        Assert.Equal(1, await ContarAsync("productos", negocioId));
        Assert.Equal(1, await ContarAsync("detalle_ventas", negocioId));
        var lista = await cliente.GetFromJsonAsync<List<ProductoResponse>>("/api/productos");
        Assert.Empty(lista!);
        Assert.Equal(HttpStatusCode.NotFound, (await cliente.GetAsync($"/api/productos/{producto.Id}")).StatusCode);
    }

    // --- Validaciones -----------------------------------------------------------------

    [Fact]
    public async Task Un_codigo_repetido_responde_409_pero_otro_negocio_puede_usarlo()
    {
        var (clienteA, _) = await NuevoNegocioAsync("Negocio A");
        var (clienteB, _) = await NuevoNegocioAsync("Negocio B");
        using var a = clienteA;
        using var b = clienteB;
        await CrearProductoAsync(clienteA, codigo: "COD-1");

        var repetido = await clienteA.PostAsJsonAsync("/api/productos",
            new ProductoNuevoRequest("Otro", "COD-1", null, 10m, null, 0m, 0m));
        var enOtroNegocio = await clienteB.PostAsJsonAsync("/api/productos",
            new ProductoNuevoRequest("Otro", "COD-1", null, 10m, null, 0m, 0m));

        Assert.Equal(HttpStatusCode.Conflict, repetido.StatusCode);
        Assert.Contains("código", await repetido.Content.ReadAsStringAsync());
        Assert.Equal(HttpStatusCode.Created, enOtroNegocio.StatusCode);
    }

    [Fact]
    public async Task Productos_sin_codigo_pueden_repetirse()
    {
        var (cliente, _) = await NuevoNegocioAsync();
        using var _ = cliente;

        await CrearProductoAsync(cliente, "Hielo", codigo: null);
        await CrearProductoAsync(cliente, "Agua", codigo: "  ");

        var lista = await cliente.GetFromJsonAsync<List<ProductoResponse>>("/api/productos");
        Assert.Equal(2, lista!.Count);
        Assert.All(lista, p => Assert.Null(p.Codigo));
    }

    [Theory]
    [InlineData("", 10, 0, 0)]
    [InlineData("   ", 10, 0, 0)]
    [InlineData("Arroz", -1, 0, 0)]
    [InlineData("Arroz", 10, -5, 0)]
    [InlineData("Arroz", 10, 0, -1)]
    public async Task Datos_invalidos_responden_400(string nombre, decimal precio, decimal cantidad, decimal minimo)
    {
        var (cliente, negocioId) = await NuevoNegocioAsync();
        using var _ = cliente;

        var respuesta = await cliente.PostAsJsonAsync("/api/productos",
            new ProductoNuevoRequest(nombre, null, null, precio, null, cantidad, minimo));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        Assert.Equal(0, await ContarAsync("productos", negocioId));
    }

    [Fact]
    public async Task Sin_precio_responde_400()
    {
        var (cliente, _) = await NuevoNegocioAsync();
        using var _ = cliente;

        var respuesta = await cliente.PostAsJsonAsync("/api/productos", new { nombre = "Arroz" });

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    // --- Categorías y filtros --------------------------------------------------------------

    [Fact]
    public async Task Los_productos_se_asignan_a_una_categoria_y_se_filtran_por_ella()
    {
        var (cliente, _) = await NuevoNegocioAsync();
        using var _ = cliente;
        var granos = await LeerAsync<CategoriaResponse>(
            await cliente.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Granos")), HttpStatusCode.Created);
        var bebidas = await LeerAsync<CategoriaResponse>(
            await cliente.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Bebidas")), HttpStatusCode.Created);
        var arroz = await CrearProductoAsync(cliente, "Arroz", "A1", granos.Id);
        await CrearProductoAsync(cliente, "Jugo", "J1", bebidas.Id);

        var filtrados = await cliente.GetFromJsonAsync<List<ProductoResponse>>($"/api/productos?categoriaId={granos.Id}");

        var unico = Assert.Single(filtrados!);
        Assert.Equal(arroz.Id, unico.Id);
        Assert.Equal("Granos", unico.CategoriaNombre);
    }

    [Fact]
    public async Task Una_categoria_de_otro_negocio_responde_400()
    {
        var (clienteA, _) = await NuevoNegocioAsync("Negocio A");
        var (clienteB, _) = await NuevoNegocioAsync("Negocio B");
        using var a = clienteA;
        using var b = clienteB;
        var deB = await LeerAsync<CategoriaResponse>(
            await clienteB.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Solo de B")), HttpStatusCode.Created);

        var respuesta = await clienteA.PostAsJsonAsync("/api/productos",
            new ProductoNuevoRequest("Arroz", null, deB.Id, 10m, null, 0m, 0m));

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Categoria_repetida_responde_409_y_se_puede_renombrar_y_eliminar()
    {
        var (cliente, _) = await NuevoNegocioAsync();
        using var _ = cliente;
        var categoria = await LeerAsync<CategoriaResponse>(
            await cliente.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Granos")), HttpStatusCode.Created);
        var producto = await CrearProductoAsync(cliente, categoriaId: categoria.Id);

        var repetida = await cliente.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Granos"));
        var renombrada = await LeerAsync<CategoriaResponse>(
            await cliente.PutAsJsonAsync($"/api/categorias/{categoria.Id}", new CategoriaRequest("Cereales")),
            HttpStatusCode.OK);
        var borrada = await cliente.DeleteAsync($"/api/categorias/{categoria.Id}");
        var productoDespues = await cliente.GetFromJsonAsync<ProductoResponse>($"/api/productos/{producto.Id}");

        Assert.Equal(HttpStatusCode.Conflict, repetida.StatusCode);
        Assert.Equal("Cereales", renombrada.Nombre);
        Assert.Equal(HttpStatusCode.NoContent, borrada.StatusCode);
        Assert.Null(productoDespues!.CategoriaId);
        Assert.Empty((await cliente.GetFromJsonAsync<List<CategoriaResponse>>("/api/categorias"))!);
    }

    [Fact]
    public async Task La_busqueda_encuentra_por_nombre_o_codigo_sin_usar_comodines()
    {
        var (cliente, _) = await NuevoNegocioAsync();
        using var _ = cliente;
        await CrearProductoAsync(cliente, "Arroz Selecto", "ARZ-001");
        await CrearProductoAsync(cliente, "Habichuelas", "HAB-002");

        var porNombre = await cliente.GetFromJsonAsync<List<ProductoResponse>>("/api/productos?buscar=arroz");
        var porCodigo = await cliente.GetFromJsonAsync<List<ProductoResponse>>("/api/productos?buscar=hab-0");
        var comodin = await cliente.GetFromJsonAsync<List<ProductoResponse>>("/api/productos?buscar=%25");

        Assert.Equal("Arroz Selecto", Assert.Single(porNombre!).Nombre);
        Assert.Equal("Habichuelas", Assert.Single(porCodigo!).Nombre);
        Assert.Empty(comodin!);
    }

    // --- Inventario ----------------------------------------------------------------------

    [Fact]
    public async Task Ajustar_el_inventario_cambia_cantidad_y_minimo_y_marca_bajo_stock()
    {
        var (cliente, _) = await NuevoNegocioAsync();
        using var _ = cliente;
        var producto = await CrearProductoAsync(cliente, cantidad: 20m, minimo: 5m);
        Assert.False(producto.BajoStock);

        var ajustado = await LeerAsync<ProductoResponse>(
            await cliente.PutAsJsonAsync($"/api/productos/{producto.Id}/inventario", new InventarioRequest(5m, 5m)),
            HttpStatusCode.OK);

        Assert.Equal(5m, ajustado.Cantidad);
        Assert.True(ajustado.BajoStock);

        var negativo = await cliente.PutAsJsonAsync(
            $"/api/productos/{producto.Id}/inventario", new InventarioRequest(-1m, 0m));
        Assert.Equal(HttpStatusCode.BadRequest, negativo.StatusCode);
    }

    // --- Aislamiento entre negocios ------------------------------------------------------------

    [Fact]
    public async Task Un_negocio_no_ve_ni_modifica_los_productos_de_otro()
    {
        var (clienteA, _) = await NuevoNegocioAsync("Negocio A");
        var (clienteB, negocioB) = await NuevoNegocioAsync("Negocio B");
        using var a = clienteA;
        using var b = clienteB;
        var deA = await CrearProductoAsync(clienteA, "Producto de A", "A-1");

        var lista = await clienteB.GetFromJsonAsync<List<ProductoResponse>>("/api/productos");
        var obtener = await clienteB.GetAsync($"/api/productos/{deA.Id}");
        var editar = await clienteB.PutAsJsonAsync($"/api/productos/{deA.Id}",
            new ProductoActualizarRequest("Robado", null, null, 1m, null));
        var ajustar = await clienteB.PutAsJsonAsync($"/api/productos/{deA.Id}/inventario", new InventarioRequest(0m, 0m));
        var borrar = await clienteB.DeleteAsync($"/api/productos/{deA.Id}");

        Assert.Empty(lista!);
        Assert.Equal(HttpStatusCode.NotFound, obtener.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, editar.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, ajustar.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, borrar.StatusCode);
        Assert.Equal(0, await ContarAsync("productos", negocioB));

        // El producto de A sigue intacto.
        var intacto = await clienteA.GetFromJsonAsync<ProductoResponse>($"/api/productos/{deA.Id}");
        Assert.Equal("Producto de A", intacto!.Nombre);
        Assert.Equal(deA.Cantidad, intacto.Cantidad);
    }

    [Fact]
    public async Task Un_negocio_no_ve_ni_borra_las_categorias_de_otro()
    {
        var (clienteA, _) = await NuevoNegocioAsync("Negocio A");
        var (clienteB, _) = await NuevoNegocioAsync("Negocio B");
        using var a = clienteA;
        using var b = clienteB;
        var deA = await LeerAsync<CategoriaResponse>(
            await clienteA.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Privada")), HttpStatusCode.Created);

        var lista = await clienteB.GetFromJsonAsync<List<CategoriaResponse>>("/api/categorias");
        var renombrar = await clienteB.PutAsJsonAsync($"/api/categorias/{deA.Id}", new CategoriaRequest("Hackeada"));
        var borrar = await clienteB.DeleteAsync($"/api/categorias/{deA.Id}");

        Assert.Empty(lista!);
        Assert.Equal(HttpStatusCode.NotFound, renombrar.StatusCode);
        Assert.Equal(HttpStatusCode.NotFound, borrar.StatusCode);
        Assert.Single((await clienteA.GetFromJsonAsync<List<CategoriaResponse>>("/api/categorias"))!);
    }

    // --- Utilidades ---------------------------------------------------------------------------------

    private async Task<long> ContarAsync(string tabla, long negocioId)
    {
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand($"SELECT count(*) FROM {tabla} WHERE negocio_id = @n", conexion);
        comando.Parameters.AddWithValue("n", negocioId);
        return (long)(await comando.ExecuteScalarAsync())!;
    }

    /// <summary>Inserta una venta de 1 unidad del producto (la API de ventas llega con el RFC-012).</summary>
    private async Task RegistrarVentaAsync(long negocioId, long productoId)
    {
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(
            """
            WITH v AS (
                INSERT INTO ventas (negocio_id, usuario_id, total)
                VALUES (@n, (SELECT id FROM usuarios WHERE negocio_id = @n LIMIT 1), 150)
                RETURNING id)
            INSERT INTO detalle_ventas (negocio_id, venta_id, producto_id, cantidad, precio_unitario)
            SELECT @n, v.id, @p, 1, 150 FROM v
            """, conexion);
        comando.Parameters.AddWithValue("n", negocioId);
        comando.Parameters.AddWithValue("p", productoId);
        await comando.ExecuteNonQueryAsync();
    }
}
