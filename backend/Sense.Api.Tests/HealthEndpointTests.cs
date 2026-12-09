using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Sense.Api.Tests;

/// <summary>
/// Pruebas de los endpoints de salud. La API se levanta en memoria,
/// sin abrir puertos y sin necesitar una base de datos real.
/// </summary>
public class HealthEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    private sealed record HealthResponse(string Status, string? Service);

    [Fact]
    public async Task Health_responde_200()
    {
        using var client = factory.CreateClient();

        var response = await client.GetAsync("/api/health");

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal(new HealthResponse("roto", "sense-api"), body);
    }

    [Theory]
    // Sin cadena de conexión.
    [InlineData("", "not_configured")]
    // Con una cadena que apunta a un puerto donde no hay PostgreSQL.
    [InlineData("Host=127.0.0.1;Port=1;Database=sense;Username=prueba;Timeout=2", "unavailable")]
    public async Task Health_database_responde_503_sin_base_de_datos(string connectionString, string expectedStatus)
    {
        // UseSetting tiene prioridad sobre las variables de entorno de la máquina.
        using var custom = factory.WithWebHostBuilder(
            builder => builder.UseSetting("ConnectionStrings:Default", connectionString));
        using var client = custom.CreateClient();

        var response = await client.GetAsync("/api/health/database");

        Assert.Equal(HttpStatusCode.ServiceUnavailable, response.StatusCode);
        var body = await response.Content.ReadFromJsonAsync<HealthResponse>();
        Assert.Equal(expectedStatus, body?.Status);
    }
}
