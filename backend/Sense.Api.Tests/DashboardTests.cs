using Sense.Api.Catalogo;
using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Dapper;
using Npgsql;
using Sense.Api.Auth;
using Sense.Api.Data;
using Sense.Api.Tests.Infraestructura;

namespace Sense.Api.Tests;

public sealed class DashboardTests(ApiConBaseDeDatos fixture) : IClassFixture<ApiConBaseDeDatos>
{
    private readonly HttpClient _cliente = fixture.Factory.CreateClient();

    [Fact]
    public async Task Resumen_SinToken_Devuelve401()
    {
        var respuesta = await _cliente.GetAsync("/api/dashboard/resumen");
        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    [Fact]
    public async Task Resumen_NegocioVacio_DevuelveCeros()
    {
        var auth = await RegistrarNegocioAsync("Negocio Vacío", "vacio@sense.test");
        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/dashboard/resumen");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", auth.Token);

        var respuesta = await _cliente.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var resumen = await respuesta.Content.ReadFromJsonAsync<DashboardResumenResponse>();
        Assert.NotNull(resumen);
        Assert.Equal(0m, resumen.VentasHoyMonto);
        Assert.Equal(0, resumen.VentasHoyCantidad);
        Assert.Equal(0m, resumen.VentasMesMonto);
        Assert.Equal(0, resumen.VentasMesCantidad);
        Assert.Equal(0, resumen.ProductosActivos);
        Assert.Equal(0m, resumen.ValorInventario);
        Assert.Equal(0, resumen.ProductosBajoMinimo);
    }

    [Fact]
    public async Task Resumen_ConDatosYAislamientoEntreNegocios_CalculaIndicadoresCorrectos()
    {
        var authA = await RegistrarNegocioAsync("Negocio A", "dash-a@sense.test");
        var authB = await RegistrarNegocioAsync("Negocio B", "dash-b@sense.test");

        await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
        await conexion.OpenAsync();

        var negocioA = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authA.Usuario.Id });
        var negocioB = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authB.Usuario.Id });

        // Negocio A:
        // - Producto 1 (activo): costo 50.00, cantidad 10, stock_minimo 5 -> valor 500.00, no bajo mínimo
        // - Producto 2 (activo): costo NULL, cantidad 3, stock_minimo 3 -> valor 0.00, bajo mínimo (3 <= 3)
        // - Producto 3 (inactivo): costo 100.00, cantidad 2, stock_minimo 5 -> excluido de todo
        var prodA1 = await conexion.ExecuteScalarAsync<long>(
            """
            INSERT INTO productos (negocio_id, nombre, precio_venta, costo, activo)
            VALUES (@n, 'Café', 80.00, 50.00, true) RETURNING id;
            """,
            new { n = negocioA });
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 10.000, 5.000);
            """,
            new { p = prodA1, n = negocioA });

        var prodA2 = await conexion.ExecuteScalarAsync<long>(
            """
            INSERT INTO productos (negocio_id, nombre, precio_venta, costo, activo)
            VALUES (@n, 'Azúcar', 40.00, NULL, true) RETURNING id;
            """,
            new { n = negocioA });
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 3.000, 3.000);
            """,
            new { p = prodA2, n = negocioA });

        var prodA3 = await conexion.ExecuteScalarAsync<long>(
            """
            INSERT INTO productos (negocio_id, nombre, precio_venta, costo, activo)
            VALUES (@n, 'Inactivo', 150.00, 100.00, false) RETURNING id;
            """,
            new { n = negocioA });
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 2.000, 5.000);
            """,
            new { p = prodA3, n = negocioA });

        // Ventas Negocio A: 2 hoy (100.50 + 49.50 = 150.00) y 1 el mes pasado (excluida)
        await conexion.ExecuteAsync(
            """
            INSERT INTO ventas (negocio_id, usuario_id, fecha, total) VALUES
                (@n, @u, now(), 100.50),
                (@n, @u, now(), 49.50),
                (@n, @u, date_trunc('month', now()) - interval '1 day', 999.00);
            """,
            new { n = negocioA, u = authA.Usuario.Id });

        // Negocio B (no debe contaminar a Negocio A)
        var prodB1 = await conexion.ExecuteScalarAsync<long>(
            """
            INSERT INTO productos (negocio_id, nombre, precio_venta, costo, activo)
            VALUES (@n, 'Otro', 200.00, 120.00, true) RETURNING id;
            """,
            new { n = negocioB });
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 1.000, 10.000);
            """,
            new { p = prodB1, n = negocioB });
        await conexion.ExecuteAsync(
            """
            INSERT INTO ventas (negocio_id, usuario_id, fecha, total)
            VALUES (@n, @u, now(), 5000.00);
            """,
            new { n = negocioB, u = authB.Usuario.Id });

        using var req = new HttpRequestMessage(HttpMethod.Get, "/api/dashboard/resumen");
        req.Headers.Authorization = new AuthenticationHeaderValue("Bearer", authA.Token);

        var respuesta = await _cliente.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var resumen = await respuesta.Content.ReadFromJsonAsync<DashboardResumenResponse>();
        Assert.NotNull(resumen);
        Assert.Equal(150.00m, resumen.VentasHoyMonto);
        Assert.Equal(2, resumen.VentasHoyCantidad);
        Assert.Equal(150.00m, resumen.VentasMesMonto);
        Assert.Equal(2, resumen.VentasMesCantidad);
        Assert.Equal(2, resumen.ProductosActivos);
        Assert.Equal(500.00m, resumen.ValorInventario);
        Assert.Equal(1, resumen.ProductosBajoMinimo);
    }


    [Fact]
    public async Task Resumen_YVentasPorDia_UsanLaMismaZonaHorariaAmericaSantoDomingo()
    {
        var auth = await RegistrarNegocioAsync("Negocio Zona Horaria", "zona@sense.test");

        await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
        await conexion.OpenAsync();

        var negocioId = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = auth.Usuario.Id });

        // Venta de control: hoy a mediodía en America/Santo_Domingo.
        // Venta límite: ayer a las 20:00 SD = hoy 00:00 UTC. Con la zona horaria
        // del servidor en UTC, el cálculo anterior la contaba como "hoy" por error.
        await conexion.ExecuteAsync(
            """
            INSERT INTO ventas (negocio_id, usuario_id, fecha, total) VALUES
                (@n, @u,
                 (((now() AT TIME ZONE 'America/Santo_Domingo')::date)::timestamp
                     + interval '12 hours') AT TIME ZONE 'America/Santo_Domingo',
                 100.00),
                (@n, @u,
                 (((now() AT TIME ZONE 'America/Santo_Domingo')::date - 1)::timestamp
                     + interval '20 hours') AT TIME ZONE 'America/Santo_Domingo',
                 999.00);
            """,
            new { n = negocioId, u = auth.Usuario.Id });

        using var reqResumen = new HttpRequestMessage(HttpMethod.Get, "/api/dashboard/resumen");
        reqResumen.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);
        var respuestaResumen = await _cliente.SendAsync(reqResumen);
        Assert.Equal(HttpStatusCode.OK, respuestaResumen.StatusCode);
        var resumen = await respuestaResumen.Content.ReadFromJsonAsync<DashboardResumenResponse>();
        Assert.NotNull(resumen);

        // "Hoy" en SD solo incluye la venta de control.
        Assert.Equal(100.00m, resumen.VentasHoyMonto);
        Assert.Equal(1, resumen.VentasHoyCantidad);

        // "Este mes" incluye la venta límite solo si ayer SD sigue en el mismo mes.
        var ventasMesEsperadas = await conexion.ExecuteScalarAsync<int>(
            """
            SELECT CASE WHEN ((now() AT TIME ZONE 'America/Santo_Domingo')::date - 1)
                     >= date_trunc('month', now() AT TIME ZONE 'America/Santo_Domingo')::date
                   THEN 2 ELSE 1 END;
            """);
        Assert.Equal(ventasMesEsperadas, resumen.VentasMesCantidad);

        // Coherencia con el reporte diario: la suma del mes SD debe coincidir
        // con ventasMes del resumen.
        var (desdeMes, hastaHoy) = await conexion.QuerySingleAsync<(DateTime Desde, DateTime Hasta)>(
            """
            SELECT date_trunc('month', now() AT TIME ZONE 'America/Santo_Domingo')::date,
                   (now() AT TIME ZONE 'America/Santo_Domingo')::date;
            """);

        using var reqReporte = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/reportes/ventas-por-dia?desde={desdeMes:yyyy-MM-dd}&hasta={hastaHoy:yyyy-MM-dd}");
        reqReporte.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);
        var respuestaReporte = await _cliente.SendAsync(reqReporte);
        Assert.Equal(HttpStatusCode.OK, respuestaReporte.StatusCode);

        var dias = await respuestaReporte.Content.ReadFromJsonAsync<List<VentaPorDiaResponse>>();
        Assert.NotNull(dias);
        Assert.Equal(resumen.VentasMesCantidad, dias.Sum(d => d.CantidadVentas));
        Assert.Equal(resumen.VentasMesMonto, dias.Sum(d => d.MontoTotal));
    }


[Fact]
public async Task AlertasBajoInventario_SinToken_Devuelve401()
{
    var respuesta = await _cliente.GetAsync("/api/alertas/bajo-inventario");

    Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
}

[Fact]
public async Task AlertasBajoInventario_RespetaMinimoEstadoActivoYAislamiento()
{
    var authA = await RegistrarNegocioAsync("Negocio Alertas A", "alertas-a@sense.test");
    var authB = await RegistrarNegocioAsync("Negocio Alertas B", "alertas-b@sense.test");

    await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
    await conexion.OpenAsync();

    var negocioA = await conexion.ExecuteScalarAsync<long>(
        "SELECT negocio_id FROM usuarios WHERE id = @id;",
        new { id = authA.Usuario.Id });

    var negocioB = await conexion.ExecuteScalarAsync<long>(
        "SELECT negocio_id FROM usuarios WHERE id = @id;",
        new { id = authB.Usuario.Id });

    // Producto A: cantidad igual al mínimo. Debe aparecer.
    var productoIgual = await conexion.ExecuteScalarAsync<long>(
        """
        INSERT INTO productos (negocio_id, nombre, precio_venta, activo)
        VALUES (@n, 'Producto Igual', 50.00, true) RETURNING id;
        """,
        new { n = negocioA });

    await conexion.ExecuteAsync(
        """
        INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
        VALUES (@p, @n, 3.000, 3.000);
        """,
        new { p = productoIgual, n = negocioA });

    // Producto A: cantidad superior al mínimo. No debe aparecer.
    var productoNormal = await conexion.ExecuteScalarAsync<long>(
        """
        INSERT INTO productos (negocio_id, nombre, precio_venta, activo)
        VALUES (@n, 'Producto Normal', 50.00, true) RETURNING id;
        """,
        new { n = negocioA });

    await conexion.ExecuteAsync(
        """
        INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
        VALUES (@p, @n, 10.000, 3.000);
        """,
        new { p = productoNormal, n = negocioA });

    // Producto A inactivo: no debe aparecer.
    var productoInactivo = await conexion.ExecuteScalarAsync<long>(
        """
        INSERT INTO productos (negocio_id, nombre, precio_venta, activo)
        VALUES (@n, 'Producto Inactivo', 50.00, false) RETURNING id;
        """,
        new { n = negocioA });

    await conexion.ExecuteAsync(
        """
        INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
        VALUES (@p, @n, 1.000, 5.000);
        """,
        new { p = productoInactivo, n = negocioA });

    // Producto del negocio B: no debe aparecer en la respuesta de A.
    var productoOtroNegocio = await conexion.ExecuteScalarAsync<long>(
        """
        INSERT INTO productos (negocio_id, nombre, precio_venta, activo)
        VALUES (@n, 'Producto Otro Negocio', 50.00, true) RETURNING id;
        """,
        new { n = negocioB });

    await conexion.ExecuteAsync(
        """
        INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
        VALUES (@p, @n, 1.000, 5.000);
        """,
        new { p = productoOtroNegocio, n = negocioB });

    using var req = new HttpRequestMessage(
        HttpMethod.Get, "/api/alertas/bajo-inventario");

    req.Headers.Authorization =
        new AuthenticationHeaderValue("Bearer", authA.Token);

    var respuesta = await _cliente.SendAsync(req);

    Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

    var productos = await respuesta.Content.ReadFromJsonAsync<List<ProductoResponse>>();

    Assert.NotNull(productos);
    var producto = Assert.Single(productos);

    Assert.Equal(productoIgual, producto.Id);
    Assert.Equal("Producto Igual", producto.Nombre);
    Assert.Equal(3m, producto.Cantidad);
    Assert.Equal(3m, producto.StockMinimo);
    Assert.True(producto.BajoStock);
}


    private async Task<AuthResponse> RegistrarNegocioAsync(string nombreNegocio, string email)
    {
        var respuesta = await _cliente.PostAsJsonAsync("/api/auth/registro", new
        {
            nombreNegocio,
            nombre = "Propietario",
            email,
            password = "PasswordSegura123!",
        });
        respuesta.EnsureSuccessStatusCode();
        return (await respuesta.Content.ReadFromJsonAsync<AuthResponse>())!;
    }
}