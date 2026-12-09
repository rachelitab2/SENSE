using System.Net;
using System.Net.Http.Headers;
using System.Net.Http.Json;
using System.Security.Claims;
using System.Text;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Sense.Api.Auth;
using Sense.Api.Tests.Infraestructura;

namespace Sense.Api.Tests;

/// <summary>
/// Pruebas de registro, login, usuario actual y aislamiento entre negocios (RFC-010).
/// Usan una base de datos PostgreSQL real (ver <see cref="ApiConBaseDeDatos"/>).
/// </summary>
public class AuthEndpointTests(ApiConBaseDeDatos api) : IClassFixture<ApiConBaseDeDatos>
{
    private const string Password = "Clave-Segura-123";

    private static RegistroRequest NuevoRegistro(string negocio = "Colmado de prueba") =>
        new(negocio, "Ana Pérez", $"ana.{Guid.NewGuid():N}@ejemplo.com", Password);

    private async Task<AuthResponse> RegistrarAsync(RegistroRequest registro)
    {
        using var client = api.Factory.CreateClient();
        var response = await client.PostAsJsonAsync("/api/auth/registro", registro);
        Assert.Equal(HttpStatusCode.Created, response.StatusCode);
        return (await response.Content.ReadFromJsonAsync<AuthResponse>())!;
    }

    private HttpClient ClienteConToken(string token)
    {
        var client = api.Factory.CreateClient();
        client.DefaultRequestHeaders.Authorization = new AuthenticationHeaderValue("Bearer", token);
        return client;
    }

    // --- Registro ---------------------------------------------------------------

    [Fact]
    public async Task Registro_crea_negocio_y_usuario_propietario()
    {
        var registro = NuevoRegistro("Ferretería Central");

        var respuesta = await RegistrarAsync(registro);

        Assert.False(string.IsNullOrWhiteSpace(respuesta.Token));
        Assert.True(respuesta.ExpiraEn > DateTimeOffset.UtcNow.AddHours(7));
        Assert.Equal(registro.Email, respuesta.Usuario.Email);
        Assert.Equal("propietario", respuesta.Usuario.Rol);
        Assert.Equal("Ferretería Central", respuesta.Usuario.Negocio.Nombre);
        Assert.True(respuesta.Usuario.Negocio.Id > 0);
    }

    [Fact]
    public async Task Registro_con_correo_repetido_responde_409_sin_crear_otro_negocio()
    {
        var registro = NuevoRegistro();
        await RegistrarAsync(registro);
        var negociosAntes = await ContarNegociosAsync();

        using var client = api.Factory.CreateClient();
        var repetido = registro with { NombreNegocio = "Otro negocio", Email = registro.Email.ToUpperInvariant() };
        var response = await client.PostAsJsonAsync("/api/auth/registro", repetido);

        Assert.Equal(HttpStatusCode.Conflict, response.StatusCode);
        Assert.Equal("application/problem+json", response.Content.Headers.ContentType?.MediaType);
        Assert.Equal(negociosAntes, await ContarNegociosAsync());
    }

    [Theory]
    [InlineData("", "Ana", "ana@ejemplo.com", Password)]
    [InlineData("Negocio", "", "ana@ejemplo.com", Password)]
    [InlineData("Negocio", "Ana", "no-es-un-correo", Password)]
    [InlineData("Negocio", "Ana", "ana@ejemplo.com", "corta")]
    public async Task Registro_con_datos_invalidos_responde_400(
        string negocio, string nombre, string email, string password)
    {
        using var client = api.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/registro", new RegistroRequest(negocio, nombre, email, password));

        Assert.Equal(HttpStatusCode.BadRequest, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ValidationProblemDetails>();
        Assert.NotEmpty(problema!.Errors);
    }

    [Fact]
    public async Task La_contrasena_se_guarda_con_hash()
    {
        var registro = NuevoRegistro();
        await RegistrarAsync(registro);

        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand(
            "SELECT password_hash FROM usuarios WHERE email = @email", conexion);
        comando.Parameters.AddWithValue("email", registro.Email);
        var hash = (string)(await comando.ExecuteScalarAsync())!;

        Assert.NotEqual(Password, hash);
        Assert.DoesNotContain(Password, hash);
        Assert.Equal(
            PasswordVerificationResult.Success,
            new PasswordHasher<UsuarioCuenta>().VerifyHashedPassword(new UsuarioCuenta(), hash, Password));
    }

    // --- Login ------------------------------------------------------------------

    [Fact]
    public async Task Login_correcto_devuelve_token_y_usuario()
    {
        var registro = NuevoRegistro();
        var registrado = await RegistrarAsync(registro);
        using var client = api.Factory.CreateClient();

        var response = await client.PostAsJsonAsync(
            "/api/auth/login", new LoginRequest(registro.Email.ToUpperInvariant(), Password));

        Assert.Equal(HttpStatusCode.OK, response.StatusCode);
        var respuesta = await response.Content.ReadFromJsonAsync<AuthResponse>();
        Assert.False(string.IsNullOrWhiteSpace(respuesta!.Token));
        Assert.Equal(registrado.Usuario, respuesta.Usuario);
    }

    [Theory]
    [InlineData(true)]  // contraseña incorrecta
    [InlineData(false)] // correo inexistente
    public async Task Login_incorrecto_responde_401_con_el_mismo_mensaje(bool correoExiste)
    {
        var registro = NuevoRegistro();
        if (correoExiste)
        {
            await RegistrarAsync(registro);
        }

        using var client = api.Factory.CreateClient();
        var response = await client.PostAsJsonAsync(
            "/api/auth/login",
            new LoginRequest(registro.Email, correoExiste ? "Contrasena-incorrecta" : Password));

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
        var problema = await response.Content.ReadFromJsonAsync<ProblemDetails>();
        Assert.Equal("El correo o la contraseña no son correctos.", problema!.Detail);
    }

    // --- Usuario actual y protección de endpoints -----------------------------------

    [Fact]
    public async Task Yo_con_token_devuelve_el_usuario_y_su_negocio()
    {
        var registrado = await RegistrarAsync(NuevoRegistro());
        using var client = ClienteConToken(registrado.Token);

        var usuario = await client.GetFromJsonAsync<UsuarioResponse>("/api/auth/yo");

        Assert.Equal(registrado.Usuario, usuario);
    }

    [Fact]
    public async Task Endpoint_protegido_sin_token_responde_401()
    {
        using var client = api.Factory.CreateClient();

        var response = await client.GetAsync("/api/auth/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Token_firmado_con_otra_clave_responde_401()
    {
        var registrado = await RegistrarAsync(NuevoRegistro());
        var falso = CrearToken(
            registrado.Usuario.Id, registrado.Usuario.Negocio.Id, "otra-clave-que-no-es-la-del-servidor-1234567");
        using var client = ClienteConToken(falso);

        var response = await client.GetAsync("/api/auth/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    [Fact]
    public async Task Endpoints_de_salud_siguen_siendo_publicos()
    {
        using var client = api.Factory.CreateClient();

        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health")).StatusCode);
        Assert.Equal(HttpStatusCode.OK, (await client.GetAsync("/api/health/database")).StatusCode);
    }

    // --- Aislamiento entre negocios -------------------------------------------------

    [Fact]
    public async Task Un_usuario_solo_ve_los_datos_de_su_negocio()
    {
        var negocioA = await RegistrarAsync(NuevoRegistro("Negocio A"));
        var negocioB = await RegistrarAsync(NuevoRegistro("Negocio B"));

        using var clienteA = ClienteConToken(negocioA.Token);
        var vistoPorA = await clienteA.GetFromJsonAsync<UsuarioResponse>("/api/auth/yo");

        Assert.NotEqual(negocioA.Usuario.Negocio.Id, negocioB.Usuario.Negocio.Id);
        Assert.Equal(negocioA.Usuario.Negocio, vistoPorA!.Negocio);
        Assert.NotEqual(negocioB.Usuario.Id, vistoPorA.Id);
    }

    [Fact]
    public async Task Token_con_el_negocio_de_otro_usuario_no_da_acceso()
    {
        // Aunque el token sea válido (firmado con la clave del servidor), el usuario A
        // no pertenece al negocio B: la consulta filtra por usuario y negocio.
        var negocioA = await RegistrarAsync(NuevoRegistro("Negocio A"));
        var negocioB = await RegistrarAsync(NuevoRegistro("Negocio B"));
        var mezclado = CrearToken(negocioA.Usuario.Id, negocioB.Usuario.Negocio.Id, ApiConBaseDeDatos.SecretoJwt);
        using var client = ClienteConToken(mezclado);

        var response = await client.GetAsync("/api/auth/yo");

        Assert.Equal(HttpStatusCode.Unauthorized, response.StatusCode);
    }

    // --- Utilidades -----------------------------------------------------------------

    private static string CrearToken(long usuarioId, long negocioId, string secreto) =>
        new JsonWebTokenHandler().CreateToken(new SecurityTokenDescriptor
        {
            Issuer = ApiConBaseDeDatos.Issuer,
            Audience = ApiConBaseDeDatos.Audience,
            Expires = DateTime.UtcNow.AddHours(1),
            Subject = new ClaimsIdentity(
            [
                new Claim(SenseClaims.UsuarioId, usuarioId.ToString()),
                new Claim(SenseClaims.NegocioId, negocioId.ToString()),
                new Claim(SenseClaims.Rol, "propietario"),
            ]),
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(secreto)), SecurityAlgorithms.HmacSha256),
        });

    private async Task<long> ContarNegociosAsync()
    {
        await using var conexion = new NpgsqlConnection(api.ConnectionString);
        await conexion.OpenAsync();
        await using var comando = new NpgsqlCommand("SELECT count(*) FROM negocios", conexion);
        return (long)(await comando.ExecuteScalarAsync())!;
    }
}
