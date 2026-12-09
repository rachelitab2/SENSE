using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Npgsql;
using Testcontainers.PostgreSql;

namespace Sense.Api.Tests.Infraestructura;

/// <summary>
/// Levanta la API en memoria con una base de datos PostgreSQL real y vacía, creada
/// con los scripts de <c>database/init</c> (el mismo esquema que usa Docker Compose).
///
/// Origen de PostgreSQL:
/// - Si existe la variable <c>SENSE_TEST_POSTGRES</c> (cadena de conexión con permiso
///   para crear bases de datos), se usa ese servidor.
/// - Si no, se arranca un contenedor <c>postgres:17-alpine</c> con Testcontainers
///   (requiere Docker; el runner de GitHub Actions lo tiene).
/// </summary>
public sealed class ApiConBaseDeDatos : IAsyncLifetime
{
    public const string VariableServidorExterno = "SENSE_TEST_POSTGRES";
    public const string SecretoJwt = "clave-de-pruebas-de-sense-con-mas-de-32-bytes";
    public const string Issuer = "sense-api";
    public const string Audience = "sense-web";

    private PostgreSqlContainer? _contenedor;
    private string? _conexionAdministrador;
    private string _nombreBase = "";

    public WebApplicationFactory<Program> Factory { get; private set; } = null!;

    /// <summary>Cadena de conexión a la base de datos de esta ejecución.</summary>
    public string ConnectionString { get; private set; } = "";

    public async Task InitializeAsync()
    {
        _conexionAdministrador = Environment.GetEnvironmentVariable(VariableServidorExterno);
        if (string.IsNullOrWhiteSpace(_conexionAdministrador))
        {
            _contenedor = new PostgreSqlBuilder("postgres:17-alpine").Build();
            await _contenedor.StartAsync();
            _conexionAdministrador = _contenedor.GetConnectionString();
        }

        _nombreBase = $"sense_pruebas_{Guid.NewGuid():N}"[..30];
        await using (var administrador = new NpgsqlConnection(_conexionAdministrador))
        {
            await administrador.OpenAsync();
            await using var crear = new NpgsqlCommand($"CREATE DATABASE {_nombreBase}", administrador);
            await crear.ExecuteNonQueryAsync();
        }

        ConnectionString = new NpgsqlConnectionStringBuilder(_conexionAdministrador)
        {
            Database = _nombreBase,
        }.ConnectionString;

        await AplicarEsquemaAsync();

        Factory = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // UseSetting tiene prioridad sobre las variables de entorno de la máquina.
            builder.UseSetting("ConnectionStrings:Default", ConnectionString);
            builder.UseSetting("Jwt:Secret", SecretoJwt);
            builder.UseSetting("Jwt:Issuer", Issuer);
            builder.UseSetting("Jwt:Audience", Audience);
            builder.UseSetting("Jwt:ExpiraHoras", "8");
        });
    }

    public async Task DisposeAsync()
    {
        if (Factory is not null)
        {
            await Factory.DisposeAsync();
        }

        NpgsqlConnection.ClearAllPools();

        if (_contenedor is not null)
        {
            await _contenedor.DisposeAsync();
            return;
        }

        // Servidor externo: se borra la base de datos de esta ejecución.
        await using var administrador = new NpgsqlConnection(_conexionAdministrador);
        await administrador.OpenAsync();
        await using var borrar = new NpgsqlCommand($"DROP DATABASE IF EXISTS {_nombreBase} WITH (FORCE)", administrador);
        await borrar.ExecuteNonQueryAsync();
    }

    private async Task AplicarEsquemaAsync()
    {
        var scripts = Directory.GetFiles(BuscarCarpetaInit(), "*.sql").Order(StringComparer.Ordinal);

        await using var conexion = new NpgsqlConnection(ConnectionString);
        await conexion.OpenAsync();
        foreach (var script in scripts)
        {
            await using var comando = new NpgsqlCommand(await File.ReadAllTextAsync(script), conexion);
            await comando.ExecuteNonQueryAsync();
        }
    }

    /// <summary>Sube desde la carpeta de salida de las pruebas hasta encontrar database/init.</summary>
    private static string BuscarCarpetaInit()
    {
        for (var carpeta = new DirectoryInfo(AppContext.BaseDirectory); carpeta is not null; carpeta = carpeta.Parent)
        {
            var init = Path.Combine(carpeta.FullName, "database", "init");
            if (Directory.Exists(init))
            {
                return init;
            }
        }

        throw new DirectoryNotFoundException("No se encontró la carpeta database/init del repositorio.");
    }
}
