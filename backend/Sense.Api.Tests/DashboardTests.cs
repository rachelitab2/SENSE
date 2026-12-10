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
