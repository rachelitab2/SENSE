using System.Net;
using System.Net.Http.Json;
using Microsoft.AspNetCore.Mvc.Testing;

namespace Sense.Api.Tests;

/// <summary>
/// El endpoint del asistente exige autenticación (RFC-010). No necesita base de
/// datos: la política JWT rechaza la petición antes de llegar al controlador.
/// </summary>
public class AsistenteEndpointTests(WebApplicationFactory<Program> factory)
    : IClassFixture<WebApplicationFactory<Program>>
{
    [Fact]
    public async Task Consultas_SinToken_Devuelve401()
    {
        using var client = factory.CreateClient();

        var respuesta = await client.PostAsJsonAsync(
            "/api/asistente/consultas", new { pregunta = "¿Cómo van mis ventas?" });

        Assert.Equal(HttpStatusCode.Unauthorized, respuesta.StatusCode);
    }
}
