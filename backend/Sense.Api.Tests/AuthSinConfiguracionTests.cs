using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Testing;
using Sense.Api.Auth;

namespace Sense.Api.Tests;

/// <summary>
/// Sin Jwt__Secret o sin base de datos la API sigue arrancando, pero la autenticación
/// responde 503 en lugar de fallar con un 500. No necesitan PostgreSQL.
/// </summary>
public class AuthSinConfiguracionTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private static readonly LoginRequest Login = new("ana@ejemplo.com", "Clave-Segura-123");

    [Fact]
    public async Task Sin_secreto_jwt_el_login_responde_503()
    {
        using var custom = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:Secret", "");
            builder.UseSetting("ConnectionStrings:Default", "");
        });
        using var client = custom.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", Login);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("Jwt__Secret", problema!.Detail);
    }

    [Fact]
    public async Task Sin_base_de_datos_el_login_responde_503()
    {
        using var custom = factory.WithWebHostBuilder(builder =>
        {
            builder.UseSetting("Jwt:Secret", "clave-de-pruebas-de-sense-con-mas-de-32-bytes");
            builder.UseSetting("ConnectionStrings:Default", "");
        });
        using var client = custom.CreateClient();

        var response = await client.PostAsJsonAsync("/api/auth/login", Login);

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Contains("ConnectionStrings__Default", problema!.Detail);
    }

    [Fact]
    public async Task Sin_secreto_jwt_ningun_token_es_aceptado()
    {
        using var custom = factory.WithWebHostBuilder(builder => builder.UseSetting("Jwt:Secret", ""));
        using var client = custom.CreateClient();
        client.DefaultRequestHeaders.Authorization = new("Bearer", "eyJhbGciOiJIUzI1NiJ9.e30.firma");

        var response = await client.GetAsync("/api/auth/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }
}
