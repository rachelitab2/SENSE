using System.Net.Http.Json;
using Dapper;
using Microsoft.Extensions.DependencyInjection;
using Npgsql;
using Sense.Api.AiAgent;
using Sense.Api.Auth;
using Sense.Api.Data;
using Sense.Api.Tests.Infraestructura;

namespace Sense.Api.Tests;

/// <summary>
/// Verifica que el contexto del asistente (RFC-015) incluya las secciones de
/// inventario y ventas con datos reales del negocio del token, sin filtrar
/// información de otros negocios. Usa PostgreSQL desechable (Testcontainers).
/// </summary>
public sealed class ContextoAsistenteTests(ApiConBaseDeDatos fixture)
    : IClassFixture<ApiConBaseDeDatos>
{
    private readonly HttpClient _cliente = fixture.Factory.CreateClient();

    [Fact]
    public async Task Contexto_ConDatos_ContieneTodasLasSeccionesDelNegocio()
    {
        var authA = await RegistrarNegocioAsync("Asistente A", "asistente-a@sense.test");
        var authB = await RegistrarNegocioAsync("Asistente B", "asistente-b@sense.test");

        await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
        await conexion.OpenAsync();

        var negocioA = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authA.Usuario.Id });
        var negocioB = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = authB.Usuario.Id });

        // Producto A bajo el mínimo: cantidad = stock mínimo (debe aparecer).
        var bajoMinimo = await CrearProductoAsync(conexion, negocioA, "Harina");
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 2.000, 2.000);
            """,
            new { p = bajoMinimo, n = negocioA });

        // Producto A sobre el mínimo: no debe aparecer en la sección.
        var normal = await CrearProductoAsync(conexion, negocioA, "Azúcar");
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 50.000, 5.000);
            """,
            new { p = normal, n = negocioA });

        // Producto inactivo bajo el mínimo: la consulta del repositorio lo excluye.
        var inactivo = await conexion.ExecuteScalarAsync<long>(
            """
            INSERT INTO productos (negocio_id, nombre, precio_venta, activo)
            VALUES (@n, 'Descontinuado', 10.00, false) RETURNING id;
            """,
            new { n = negocioA });
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 0.000, 5.000);
            """,
            new { p = inactivo, n = negocioA });

        // Ventas con detalle para el top de más vendidos (Harina 8, Azúcar 3).
        var hoy = await conexion.ExecuteScalarAsync<DateTime>(
            "SELECT (now() AT TIME ZONE 'America/Santo_Domingo')::date::timestamp AT TIME ZONE 'America/Santo_Domingo';");

        async Task VentaConDetalle(long productoId, decimal cantidad)
        {
            var ventaId = await conexion.ExecuteScalarAsync<long>(
                """
                INSERT INTO ventas (negocio_id, usuario_id, fecha, total)
                VALUES (@n, @u, @f, @t) RETURNING id;
                """,
                new { n = negocioA, u = authA.Usuario.Id, f = hoy, t = cantidad * 10m });
            await conexion.ExecuteAsync(
                """
                INSERT INTO detalle_ventas
                    (negocio_id, venta_id, producto_id, cantidad, precio_unitario)
                VALUES (@n, @v, @p, @c, 10.00);
                """,
                new { n = negocioA, v = ventaId, p = productoId, c = cantidad });
        }

        await VentaConDetalle(bajoMinimo, 8m);
        await VentaConDetalle(normal, 3m);

        // Datos del negocio B que NO deben aparecer en el contexto de A.
        var productoB = await CrearProductoAsync(conexion, negocioB, "Secreto Ajeno");
        await conexion.ExecuteAsync(
            """
            INSERT INTO inventarios (producto_id, negocio_id, cantidad, stock_minimo)
            VALUES (@p, @n, 1.000, 9.000);
            """,
            new { p = productoB, n = negocioB });

        var texto = await ConstruirContextoAsync(negocioA);

        Assert.Contains("RESUMEN DEL NEGOCIO", texto);
        Assert.Contains("VENTAS POR DÍA", texto);
        Assert.Contains("PRODUCTOS BAJO EL STOCK MÍNIMO", texto);
        Assert.Contains("PRODUCTOS MÁS VENDIDOS", texto);

        // Secciones con datos reales.
        Assert.Contains("Harina: 2 disponibles (stock mínimo: 2)", texto);
        Assert.DoesNotContain("Azúcar: 50 disponibles", texto);
        Assert.DoesNotContain("Descontinuado", texto);
        Assert.Contains("Harina: 8 unidades vendidas", texto);
        Assert.Contains("Azúcar: 3 unidades vendidas", texto);

        // Los montos se escriben como decimales planos (sin "RD$" ni separador
        // de miles) para que el modelo los interprete correctamente.
        Assert.Contains("Ventas de hoy: 110.00", texto);
        Assert.DoesNotContain("RD$", texto);
        Assert.DoesNotContain(",", texto.Split('\n')
            .First(l => l.Contains("Ventas de hoy")).Split(':')[1]);

        // Aislamiento: nada del negocio B.
        Assert.DoesNotContain("Secreto Ajeno", texto);
    }

    [Fact]
    public async Task Contexto_NegocioVacio_IndicaListasVacias()
    {
        var auth = await RegistrarNegocioAsync("Asistente Vacío", "asistente-vacio@sense.test");

        await using var conexion = new NpgsqlConnection(fixture.ConnectionString);
        await conexion.OpenAsync();
        var negocioId = await conexion.ExecuteScalarAsync<long>(
            "SELECT negocio_id FROM usuarios WHERE id = @id;",
            new { id = auth.Usuario.Id });

        var texto = await ConstruirContextoAsync(negocioId);

        Assert.Contains("PRODUCTOS BAJO EL STOCK MÍNIMO", texto);
        Assert.Contains("- Sin productos bajo el stock mínimo.", texto);
        Assert.Contains("PRODUCTOS MÁS VENDIDOS", texto);
        Assert.Contains("- Sin ventas registradas en el período.", texto);
    }

    private async Task<string> ConstruirContextoAsync(long negocioId)
    {
        await using var scope = fixture.Factory.Services.CreateAsyncScope();
        var contexto = scope.ServiceProvider.GetRequiredService<ContextoAsistente>();
        return await contexto.ConstruirAsync(negocioId, CancellationToken.None);
    }

    private async Task<long> CrearProductoAsync(
        NpgsqlConnection conexion, long negocioId, string nombre)
    {
        return await conexion.ExecuteScalarAsync<long>(
            """
            INSERT INTO productos (negocio_id, nombre, precio_venta)
            VALUES (@negocioId, @nombre, 10.00)
            RETURNING id;
            """,
            new { negocioId, nombre });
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
