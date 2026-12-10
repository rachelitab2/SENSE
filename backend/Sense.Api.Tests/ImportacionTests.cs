using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Text;
using System.Text.Json;
using ClosedXML.Excel;
using Npgsql;
using Sense.Api.Auth;
using Sense.Api.Catalogo;
using Sense.Api.Importacion;
using Sense.Api.Tests.Infraestructura;

namespace Sense.Api.Tests;

/// <summary>
/// Pruebas de la importación de productos desde CSV y Excel (RFC-014).
/// Usan una base de datos PostgreSQL real (ver <see cref="ApiConBaseDeDatos"/>).
/// </summary>
public class ImportacionTests(ApiConBaseDeDatos api) : IClassFixture<ApiConBaseDeDatos>
{
    private const string Encabezado = "codigo,nombre,categoria,precio_venta,costo,cantidad,stock_minimo";

    private async Task<HttpClient> NuevoNegocioAsync()
    {
        using var anonimo = api.Factory.CreateClient();
        var respuesta = await anonimo.PostAsJsonAsync("/api/auth/registro",
            new RegistroRequest("Colmado de prueba", "Ana Pérez", $"ana.{Guid.NewGuid():N}@ejemplo.com", "Clave-Segura-123"));
        Assert.Equal(HttpStatusCode.Created, respuesta.StatusCode);
        var auth = (await respuesta.Content.ReadFromJsonAsync<AuthResponse>())!;
        var cliente = api.Factory.CreateClient();
        cliente.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);
        return cliente;
    }

    private static string Csv(params string[] filas) => string.Join("\n", filas.Prepend(Encabezado));

    private static Task<HttpResponseMessage> SubirAsync(
        HttpClient cliente, byte[] contenido, string nombre, bool validar = false)
    {
        var formulario = new MultipartFormDataContent
        {
            { new ByteArrayContent(contenido), "archivo", nombre },
        };
        return cliente.PostAsync($"/api/importaciones/productos{(validar ? "?validar=true" : "")}", formulario);
    }

    private static Task<HttpResponseMessage> SubirCsvAsync(HttpClient cliente, string csv, bool validar = false) =>
        SubirAsync(cliente, Encoding.UTF8.GetBytes(csv), "productos.csv", validar);

    private static async Task<ResultadoImportacion> LeerResultadoAsync(HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        return (await respuesta.Content.ReadFromJsonAsync<ResultadoImportacion>())!;
    }

    private static async Task<List<ErrorImportacion>> LeerErroresDe400Async(HttpResponseMessage respuesta)
    {
        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
        using var documento = JsonDocument.Parse(await respuesta.Content.ReadAsStringAsync());
        return documento.RootElement.GetProperty("errores").Deserialize<List<ErrorImportacion>>(
            new JsonSerializerOptions(JsonSerializerDefaults.Web))!;
    }

    private static async Task<List<ProductoResponse>> ProductosAsync(HttpClient cliente) =>
        (await cliente.GetFromJsonAsync<List<ProductoResponse>>("/api/productos"))!;

    private static byte[] Excel(Action<IXLWorksheet> llenar)
    {
        using var libro = new XLWorkbook();
        llenar(libro.AddWorksheet("Productos"));
        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }

    // --- Plantillas ---------------------------------------------------------------

    [Fact]
    public async Task Importar_la_plantilla_csv_crea_los_productos_con_su_inventario()
    {
        var cliente = await NuevoNegocioAsync();
        var plantilla = await api.Factory.CreateClient().GetByteArrayAsync("/api/importaciones/productos/plantilla?formato=csv");

        var resultado = await LeerResultadoAsync(await SubirAsync(cliente, plantilla, "productos.csv"));

        Assert.True(resultado.Guardado);
        Assert.Equal(3, resultado.Nuevos);
        Assert.Equal(0, resultado.Actualizados);
        Assert.Equal(2, resultado.CategoriasNuevas);
        var productos = await ProductosAsync(cliente);
        Assert.Equal(3, productos.Count);
        var arroz = productos.Single(p => p.Codigo == "ARR-001");
        Assert.Equal("Arroz Selecto 5 lb", arroz.Nombre);
        Assert.Equal("Granos", arroz.CategoriaNombre);
        Assert.Equal(150m, arroz.PrecioVenta);
        Assert.Equal(120m, arroz.Costo);
        Assert.Equal(20m, arroz.Cantidad);
        Assert.Equal(5m, arroz.StockMinimo);
    }

    [Fact]
    public async Task Importar_la_plantilla_excel_da_el_mismo_resultado_que_el_csv()
    {
        var csvCliente = await NuevoNegocioAsync();
        var excelCliente = await NuevoNegocioAsync();
        using var anonimo = api.Factory.CreateClient();
        await SubirAsync(csvCliente, await anonimo.GetByteArrayAsync("/api/importaciones/productos/plantilla?formato=csv"), "p.csv");

        var resultado = await LeerResultadoAsync(await SubirAsync(
            excelCliente, await anonimo.GetByteArrayAsync("/api/importaciones/productos/plantilla?formato=xlsx"), "p.xlsx"));

        Assert.Equal(3, resultado.Nuevos);
        Assert.Equal(2, resultado.CategoriasNuevas);
        static object[] Huella(List<ProductoResponse> l) => l
            .OrderBy(p => p.Codigo).Select(p => (object)(p.Codigo, p.Nombre, p.CategoriaNombre, p.PrecioVenta, p.Costo, p.Cantidad, p.StockMinimo)).ToArray();
        Assert.Equal(Huella(await ProductosAsync(csvCliente)), Huella(await ProductosAsync(excelCliente)));
    }

    [Fact]
    public async Task La_plantilla_es_publica_y_rechaza_formatos_desconocidos()
    {
        using var anonimo = api.Factory.CreateClient();

        var csv = await anonimo.GetAsync("/api/importaciones/productos/plantilla");
        var invalido = await anonimo.GetAsync("/api/importaciones/productos/plantilla?formato=pdf");

        Assert.Equal(HttpStatusCode.OK, csv.StatusCode);
        Assert.StartsWith("codigo,nombre", (await csv.Content.ReadAsStringAsync()).TrimStart('﻿'));
        Assert.Equal(HttpStatusCode.BadRequest, invalido.StatusCode);
    }

    // --- Archivos con errores -----------------------------------------------------

    [Fact]
    public async Task Un_archivo_con_errores_indica_fila_y_columna_y_no_guarda_nada()
    {
        var cliente = await NuevoNegocioAsync();
        var csv = Csv(
            "OK-1,Producto bueno,Granos,10.00,5.00,3,1",   // fila 2 correcta
            "OK-2,,Granos,10.00,5.00,3,1",                  // fila 3: sin nombre
            "OK-3,Con precio malo,Granos,abc,5.00,3,1",     // fila 4: precio no numérico
            "OK-4,Negativo,Granos,10.00,5.00,-2,1");        // fila 5: cantidad negativa

        var respuesta = await SubirCsvAsync(cliente, csv);

        var errores = await LeerErroresDe400Async(respuesta);
        Assert.Equal(3, errores.Count);
        Assert.Contains(errores, e => e.Fila == 3 && e.Columna == "nombre");
        Assert.Contains(errores, e => e.Fila == 4 && e.Columna == "precio_venta");
        Assert.Contains(errores, e => e.Fila == 5 && e.Columna == "cantidad");
        Assert.Empty(await ProductosAsync(cliente));
        Assert.Equal(0, await ContarAsync("categorias", cliente));
    }

    [Fact]
    public async Task Validar_devuelve_el_resumen_sin_guardar()
    {
        var cliente = await NuevoNegocioAsync();

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(cliente,
            Csv("A-1,Uno,Granos,10,5,3,1", "A-2,Dos,Bebidas,20,10,4,2"), validar: true));

        Assert.False(resultado.Guardado);
        Assert.Equal(2, resultado.Nuevos);
        Assert.Equal(2, resultado.CategoriasNuevas);
        Assert.Empty(resultado.Errores);
        Assert.Empty(await ProductosAsync(cliente));
        Assert.Equal(0, await ContarAsync("categorias", cliente));
    }

    [Fact]
    public async Task Validar_con_errores_responde_200_con_la_lista()
    {
        var cliente = await NuevoNegocioAsync();

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(cliente, Csv("A-1,,Granos,10,5,3,1"), validar: true));

        Assert.False(resultado.Guardado);
        var error = Assert.Single(resultado.Errores);
        Assert.Equal(2, error.Fila);
        Assert.Equal("nombre", error.Columna);
    }

    [Fact]
    public async Task Un_archivo_sin_columnas_requeridas_indica_cuales_faltan()
    {
        var cliente = await NuevoNegocioAsync();

        var errores = await LeerErroresDe400Async(await SubirCsvAsync(cliente, "nombre,costo\nArroz,10"));

        Assert.Contains(errores, e => e.Fila == 1 && e.Columna == "codigo");
        Assert.Contains(errores, e => e.Fila == 1 && e.Columna == "precio_venta");
        Assert.DoesNotContain(errores, e => e.Columna == "nombre");
    }

    [Fact]
    public async Task Los_codigos_repetidos_dentro_del_archivo_se_reportan()
    {
        var cliente = await NuevoNegocioAsync();

        var errores = await LeerErroresDe400Async(await SubirCsvAsync(cliente,
            Csv("DUP,Uno,,10,,,", "OTRO,Dos,,10,,,", "DUP,Tres,,10,,,")));

        var error = Assert.Single(errores);
        Assert.Equal(4, error.Fila);
        Assert.Equal("codigo", error.Columna);
        Assert.Contains("fila 2", error.Mensaje);
        Assert.Empty(await ProductosAsync(cliente));
    }

    [Theory]
    [InlineData("12,50", "punto")]            // coma decimal
    [InlineData("1.000,50", "punto")]         // separador de miles
    [InlineData("10.555", "2 decimales")]     // más decimales de los que guarda la base
    [InlineData("99999999999", "grande")]     // fuera de rango
    public async Task Los_precios_con_formato_invalido_se_rechazan_con_un_mensaje_claro(string precio, string pista)
    {
        var cliente = await NuevoNegocioAsync();

        var errores = await LeerErroresDe400Async(await SubirCsvAsync(cliente, Csv($"A-1,Uno,,\"{precio}\",,,")));

        var error = Assert.Single(errores);
        Assert.Equal("precio_venta", error.Columna);
        Assert.Contains(pista, error.Mensaje);
    }

    [Fact]
    public async Task Un_archivo_solo_con_encabezado_o_vacio_se_rechaza()
    {
        var cliente = await NuevoNegocioAsync();

        var soloEncabezado = await LeerErroresDe400Async(await SubirCsvAsync(cliente, Encabezado));
        var vacio = await SubirAsync(cliente, [], "vacio.csv");

        Assert.Single(soloEncabezado);
        Assert.Equal(HttpStatusCode.BadRequest, vacio.StatusCode);
    }

    // --- Archivos y límites --------------------------------------------------------

    [Fact]
    public async Task Un_archivo_de_mas_de_5_MB_se_rechaza_con_413()
    {
        var cliente = await NuevoNegocioAsync();
        var relleno = new string('x', 5 * 1024 * 1024 + 1024);

        var respuesta = await SubirCsvAsync(cliente, Csv($"A-1,{relleno},,10,,,"));

        Assert.Equal(HttpStatusCode.RequestEntityTooLarge, respuesta.StatusCode);
        Assert.Empty(await ProductosAsync(cliente));
    }

    [Theory]
    [InlineData("productos.txt")]
    [InlineData("productos.xls")]
    [InlineData("productos")]
    public async Task Solo_se_aceptan_archivos_csv_y_xlsx(string nombre)
    {
        var cliente = await NuevoNegocioAsync();

        var respuesta = await SubirAsync(cliente, Encoding.UTF8.GetBytes(Csv("A-1,Uno,,10,,,")), nombre);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Un_xlsx_dañado_responde_400_y_no_500()
    {
        var cliente = await NuevoNegocioAsync();

        var respuesta = await SubirAsync(cliente, Encoding.UTF8.GetBytes("esto no es un excel"), "roto.xlsx");

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Sin_archivo_responde_400()
    {
        var cliente = await NuevoNegocioAsync();

        var respuesta = await cliente.PostAsync("/api/importaciones/productos", new MultipartFormDataContent());

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }

    [Fact]
    public async Task Sin_token_importar_responde_401()
    {
        using var anonimo = api.Factory.CreateClient();

        var respuesta = await SubirCsvAsync(anonimo, Csv("A-1,Uno,,10,,,"));

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    // --- Formatos ----------------------------------------------------------------

    [Fact]
    public async Task Acepta_punto_y_coma_como_separador_y_el_BOM_de_Excel()
    {
        var cliente = await NuevoNegocioAsync();
        var csv = "﻿Codigo;Nombre;Categoria;Precio_Venta;Costo;Cantidad;Stock_Minimo\nS-1;Café molido;Despensa;85.50;60;10;2\n";

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(cliente, csv));

        Assert.Equal(1, resultado.Nuevos);
        var producto = Assert.Single(await ProductosAsync(cliente));
        Assert.Equal("Café molido", producto.Nombre);
        Assert.Equal(85.5m, producto.PrecioVenta);
    }

    [Fact]
    public async Task Un_excel_con_numeros_formulas_y_filas_en_blanco_se_lee_bien()
    {
        var cliente = await NuevoNegocioAsync();
        var archivo = Excel(hoja =>
        {
            string[] columnas = ["codigo", "nombre", "categoria", "precio_venta", "costo", "cantidad", "stock_minimo"];
            for (var i = 0; i < columnas.Length; i++) hoja.Cell(1, i + 1).Value = columnas[i];
            hoja.Cell(2, 1).Value = "X-1";
            hoja.Cell(2, 2).Value = "Producto con fórmula";
            hoja.Cell(2, 4).FormulaA1 = "=100+50.25";   // se importa el valor calculado
            hoja.Cell(2, 6).Value = 7.5;
            // fila 3 en blanco
            hoja.Cell(4, 1).Value = "X-2";
            hoja.Cell(4, 2).Value = "Código de texto numérico";
            hoja.Cell(4, 4).Value = 20;
        });

        var resultado = await LeerResultadoAsync(await SubirAsync(cliente, archivo, "datos.xlsx"));

        Assert.Equal(2, resultado.Nuevos);
        var productos = (await ProductosAsync(cliente)).OrderBy(p => p.Codigo).ToList();
        Assert.Equal(150.25m, productos[0].PrecioVenta);
        Assert.Equal(7.5m, productos[0].Cantidad);
        Assert.Equal(20m, productos[1].PrecioVenta);
        Assert.Null(productos[1].CategoriaNombre);
    }

    [Fact]
    public async Task Un_excel_con_errores_los_reporta_con_su_fila()
    {
        var cliente = await NuevoNegocioAsync();
        var archivo = Excel(hoja =>
        {
            string[] columnas = ["codigo", "nombre", "precio_venta"];
            for (var i = 0; i < columnas.Length; i++) hoja.Cell(1, i + 1).Value = columnas[i];
            hoja.Cell(2, 1).Value = "E-1";
            hoja.Cell(2, 2).Value = "Bueno";
            hoja.Cell(2, 3).Value = 10;
            hoja.Cell(3, 1).Value = "E-2";
            hoja.Cell(3, 2).Value = "Sin precio";
        });

        var errores = await LeerErroresDe400Async(await SubirAsync(cliente, archivo, "datos.xlsx"));

        var error = Assert.Single(errores);
        Assert.Equal(3, error.Fila);
        Assert.Equal("precio_venta", error.Columna);
        Assert.Empty(await ProductosAsync(cliente));
    }

    // --- Reimportar ---------------------------------------------------------------

    [Fact]
    public async Task Reimportar_el_mismo_archivo_actualiza_en_vez_de_duplicar()
    {
        var cliente = await NuevoNegocioAsync();
        await SubirCsvAsync(cliente, Csv("A-1,Arroz,Granos,100,60,10,2", "A-2,Habichuela,Granos,50,30,5,1"));

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(cliente,
            Csv("A-1,Arroz Premium,Granos,120,70,25,4", "A-2,Habichuela,Granos,50,30,5,1", "A-3,Azúcar,Despensa,40,,8,")));

        Assert.Equal(1, resultado.Nuevos);
        Assert.Equal(2, resultado.Actualizados);
        Assert.Equal(1, resultado.CategoriasNuevas);
        var productos = await ProductosAsync(cliente);
        Assert.Equal(3, productos.Count);
        var arroz = productos.Single(p => p.Codigo == "A-1");
        Assert.Equal("Arroz Premium", arroz.Nombre);
        Assert.Equal(120m, arroz.PrecioVenta);
        Assert.Equal(25m, arroz.Cantidad);
        Assert.Equal(4m, arroz.StockMinimo);
    }

    [Fact]
    public async Task Al_actualizar_una_celda_vacia_conserva_el_valor_actual()
    {
        var cliente = await NuevoNegocioAsync();
        await SubirCsvAsync(cliente, Csv("A-1,Arroz,Granos,100,60,10,2"));

        await SubirCsvAsync(cliente, Csv("A-1,Arroz,,150,,,"));

        var arroz = Assert.Single(await ProductosAsync(cliente));
        Assert.Equal(150m, arroz.PrecioVenta);
        Assert.Equal("Granos", arroz.CategoriaNombre);
        Assert.Equal(60m, arroz.Costo);
        Assert.Equal(10m, arroz.Cantidad);
        Assert.Equal(2m, arroz.StockMinimo);
    }

    [Fact]
    public async Task Las_categorias_existentes_se_reutilizan_sin_distinguir_mayusculas()
    {
        var cliente = await NuevoNegocioAsync();
        await cliente.PostAsJsonAsync("/api/categorias", new CategoriaRequest("Granos"));

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(cliente,
            Csv("A-1,Arroz,granos,100,,,", "A-2,Frijol,GRANOS,50,,,", "A-3,Sal,Despensa,10,,,", "A-4,Pimienta,despensa,10,,,")));

        Assert.Equal(1, resultado.CategoriasNuevas);
        Assert.Equal(2, await ContarAsync("categorias", cliente));
    }

    [Fact]
    public async Task Un_producto_dado_de_baja_se_reactiva_al_reimportarlo()
    {
        var cliente = await NuevoNegocioAsync();
        await SubirCsvAsync(cliente, Csv("A-1,Arroz,,100,,10,"));
        await EjecutarAsync("UPDATE productos SET activo = false WHERE codigo = 'A-1'" , cliente);
        Assert.Empty(await ProductosAsync(cliente));

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(cliente, Csv("A-1,Arroz,,110,,15,")));

        Assert.Equal(1, resultado.Actualizados);
        var arroz = Assert.Single(await ProductosAsync(cliente));
        Assert.Equal(110m, arroz.PrecioVenta);
        Assert.Equal(15m, arroz.Cantidad);
    }

    [Fact]
    public async Task Cada_negocio_importa_sin_tocar_los_productos_del_otro()
    {
        var a = await NuevoNegocioAsync();
        var b = await NuevoNegocioAsync();
        await SubirCsvAsync(a, Csv("COMUN,Producto de A,,100,,10,"));

        var resultado = await LeerResultadoAsync(await SubirCsvAsync(b, Csv("COMUN,Producto de B,,200,,5,")));

        Assert.Equal(1, resultado.Nuevos);
        Assert.Equal(0, resultado.Actualizados);
        Assert.Equal("Producto de A", Assert.Single(await ProductosAsync(a)).Nombre);
        Assert.Equal("Producto de B", Assert.Single(await ProductosAsync(b)).Nombre);
    }

    // --- Ayudas con la base de datos -----------------------------------------------

    private async Task<long> ContarAsync(string tabla, HttpClient cliente)
    {
        var negocioId = await NegocioDeAsync(cliente);
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand($"SELECT count(*) FROM {tabla} WHERE negocio_id = @n", conexion);
        comando.Parameters.AddWithValue("n", negocioId);
        return (long)(await comando.ExecuteScalarAsync())!;
    }

    private async Task EjecutarAsync(string sql, HttpClient cliente)
    {
        var negocioId = await NegocioDeAsync(cliente);
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand($"{sql} AND negocio_id = @n", conexion);
        comando.Parameters.AddWithValue("n", negocioId);
        await comando.ExecuteNonQueryAsync();
    }

    private static async Task<long> NegocioDeAsync(HttpClient cliente)
    {
        var yo = await cliente.GetFromJsonAsync<UsuarioResponse>("/api/auth/yo");
        return yo!.Negocio.Id;
    }
}
