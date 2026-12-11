using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using Dapper;
using Npgsql;
using Sense.Api.Auth;
using Sense.Api.Data;
using Sense.Api.Tests.Infraestructura;

namespace Sense.Api.Tests;

public sealed class ReportesTests(ApiConBaseDeDatos fixture) : IClassFixture<ApiConBaseDeDatos>
{
    private readonly HttpClient _cliente = fixture.Factory.CreateClient();

    [Fact]
    public async Task VentasPorDia_SinToken_Devuelve401()
    {
        var respuesta = await _cliente.GetAsync(
            "/api/reportes/ventas-por-dia?desde=2025-01-15&hasta=2025-01-17");

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }

    

    [Fact]
    public async Task VentasPorDia_ConDatos_IncluyeDiasSinVentasYAislaNegocios()
    {
        var authA = await RegistrarNegocioAsync(
            "Reportes A", "reportes-a@sense.test");

        var authB = await RegistrarNegocioAsync(
            "Reportes B", "reportes-b@sense.test");

        await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
        await conexion.OpenAsync();

        var negocioA = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authA.Usuario.Id });

        var negocioB = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authB.Usuario.Id });

        // Dos ventas el primer día y una venta el segundo día.
        await InsertarVentaAsync(conexion, negocioA, authA.Usuario.Id,
            new DateOnly(2025, 1, 15), 100.50m);

        await InsertarVentaAsync(conexion, negocioA, authA.Usuario.Id,
            new DateOnly(2025, 1, 15), 49.50m);

        await InsertarVentaAsync(conexion, negocioA, authA.Usuario.Id,
            new DateOnly(2025, 1, 16), 200.00m);

        // Esta venta pertenece a otro negocio y no debe aparecer.
        await InsertarVentaAsync(conexion, negocioB, authB.Usuario.Id,
            new DateOnly(2025, 1, 15), 5000.00m);

        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/reportes/ventas-por-dia?desde=2025-01-15&hasta=2025-01-17");

        req.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", authA.Token);

        var respuesta = await _cliente.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);

        var resultados =
            await respuesta.Content.ReadFromJsonAsync<List<VentaPorDiaResponse>>();

        Assert.NotNull(resultados);
        Assert.Equal(3, resultados.Count);

        Assert.Equal(new DateOnly(2025, 1, 15), resultados[0].Fecha);
        Assert.Equal(2, resultados[0].CantidadVentas);
        Assert.Equal(150.00m, resultados[0].MontoTotal);

        Assert.Equal(new DateOnly(2025, 1, 16), resultados[1].Fecha);
        Assert.Equal(1, resultados[1].CantidadVentas);
        Assert.Equal(200.00m, resultados[1].MontoTotal);

        Assert.Equal(new DateOnly(2025, 1, 17), resultados[2].Fecha);
        Assert.Equal(0, resultados[2].CantidadVentas);
        Assert.Equal(0m, resultados[2].MontoTotal);
    }

    [Theory]
    [InlineData("?desde=incorrecta&hasta=2025-01-17")]
    [InlineData("?desde=2025-01-17&hasta=2025-01-15")]
    [InlineData("?desde=2025-01-01&hasta=2026-01-02")]
    [InlineData("")]
    public async Task VentasPorDia_ConRangoInvalido_Devuelve400(string parametros)
    {
        var auth = await RegistrarNegocioAsync(
    "Reportes inválidos", $"reportes-invalidos-{Guid.NewGuid():N}@sense.test");

        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/reportes/ventas-por-dia{parametros}");

        req.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);

        var respuesta = await _cliente.SendAsync(req);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }


    [Fact]
    public async Task ProductosMasVendidos_OrdenaDescendente_AplicaLimiteYAislaNegocios()
    {
        var authA = await RegistrarNegocioAsync(
            "Top A", "top-a@sense.test");
        var authB = await RegistrarNegocioAsync(
            "Top B", "top-b@sense.test");

        await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
        await conexion.OpenAsync();

        var negocioA = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authA.Usuario.Id });
        var negocioB = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authB.Usuario.Id });

        // Seis productos con cantidades vendidas distintas; el sexto queda fuera del límite 5.
        // Cantidades: P1=10 (6+4 en dos ventas), P2=9, P3=8, P4=7, P5=6, P6=5.
        var productos = new List<(long Id, string Nombre)>();
        for (var i = 1; i <= 6; i++)
        {
            var id = await CrearProductoAsync(conexion, negocioA, $"Producto {i}");
            productos.Add((id, $"Producto {i}"));
        }

        var fecha = new DateOnly(2025, 1, 15);
        // Producto 1 vende en dos ventas: 6 + 4 = 10 unidades (prueba la suma).
        await InsertarVentaConDetalleAsync(conexion, negocioA, authA.Usuario.Id, fecha, productos[0].Id, 6m);
        await InsertarVentaConDetalleAsync(conexion, negocioA, authA.Usuario.Id, fecha, productos[0].Id, 4m);
        for (var i = 1; i < 6; i++)
        {
            await InsertarVentaConDetalleAsync(conexion, negocioA, authA.Usuario.Id, fecha, productos[i].Id, 10m - i);
        }

        // Venta de otro negocio con cantidad enorme: no debe aparecer.
        var productoB = await CrearProductoAsync(conexion, negocioB, "Ajeno");
        await InsertarVentaConDetalleAsync(conexion, negocioB, authB.Usuario.Id, fecha, productoB, 999m);

        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            "/api/reportes/productos-mas-vendidos?desde=2025-01-01&hasta=2025-01-31&limite=5");
        req.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", authA.Token);

        var respuesta = await _cliente.SendAsync(req);

        Assert.Equal(HttpStatusCode.OK, respuesta.StatusCode);
        var top = await respuesta.Content.ReadFromJsonAsync<List<ProductoMasVendidoResponse>>();
        Assert.NotNull(top);
        Assert.Equal(5, top.Count);

        // Orden descendente exacto: P1(10), P2(9), P3(8), P4(7), P5(6).
        for (var i = 0; i < top.Count; i++)
        {
            Assert.Equal(productos[i].Id, top[i].ProductoId);
            Assert.Equal(productos[i].Nombre, top[i].Nombre);
        }
        Assert.Equal(10m, top[0].CantidadVendida);
        // El sexto producto (5 unidades) quedó fuera por el límite.
        Assert.DoesNotContain(top, p => p.ProductoId == productos[5].Id);
    }

    [Theory]
    [InlineData("limite=0")]
    [InlineData("limite=-3")]
    public async Task ProductosMasVendidos_ConLimiteInvalido_Devuelve400(string parametro)
    {
        var auth = await RegistrarNegocioAsync(
            "Top inválido", $"top-invalidos-{Guid.NewGuid():N}@sense.test");

        using var req = new HttpRequestMessage(
            HttpMethod.Get,
            $"/api/reportes/productos-mas-vendidos?desde=2025-01-01&hasta=2025-01-31&{parametro}");
        req.Headers.Authorization =
            new AuthenticationHeaderValue("Bearer", auth.Token);

        var respuesta = await _cliente.SendAsync(req);

        Assert.Equal(HttpStatusCode.BadRequest, respuesta.StatusCode);
    }


private async Task<long> CrearProductoAsync(
    NpgsqlConnection conexion,
    long negocioId,
    string nombre)
{
    return await conexion.ExecuteScalarAsync<long>(
        """
        INSERT INTO productos (negocio_id, nombre, precio_venta)
        VALUES (@negocioId, @nombre, 10.00)
        RETURNING id;
        """,
        new { negocioId, nombre });
}

private async Task InsertarVentaConDetalleAsync(
    NpgsqlConnection conexion,
    long negocioId,
    long usuarioId,
    DateOnly fecha,
    long productoId,
    decimal cantidad)
{
    var ventaId = await conexion.ExecuteScalarAsync<long>(
        """
        INSERT INTO ventas (negocio_id, usuario_id, fecha, total)
        VALUES (
            @negocioId,
            @usuarioId,
            (@fecha::date::timestamp AT TIME ZONE 'America/Santo_Domingo'),
            @total
        )
        RETURNING id;
        """,
        new
        {
            negocioId,
            usuarioId,
            fecha,
            total = cantidad * 10m
        });

    await conexion.ExecuteAsync(
        """
        INSERT INTO detalle_ventas
            (negocio_id, venta_id, producto_id, cantidad, precio_unitario)
        VALUES
            (@negocioId, @ventaId, @productoId, @cantidad, 10.00);
        """,
        new { negocioId, ventaId, productoId, cantidad });
}


    private async Task InsertarVentaAsync(
        NpgsqlConnection conexion,
        long negocioId,
        long usuarioId,
        DateOnly fecha,
        decimal total)
    {
        await conexion.ExecuteAsync(
            """
            INSERT INTO ventas (negocio_id, usuario_id, fecha, total)
            VALUES (
                @negocioId,
                @usuarioId,
                (@fecha::date::timestamp AT TIME ZONE 'America/Santo_Domingo'),
                @total
            );
            """,
            new { negocioId, usuarioId, fecha, total });
    }

    private async Task<AuthResponse> RegistrarNegocioAsync(
        string nombreNegocio,
        string email)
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
