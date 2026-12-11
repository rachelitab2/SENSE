using System.Security.Cryptography;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.Tokens;
using Npgsql;
using Sense.Api.AiAgent;
using Sense.Api.Auth;
using Sense.Api.Data;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// Errores en formato ProblemDetails (RFC 9457); dependencias caídas → 503.
builder.Services.AddProblemDetails();
builder.Services.AddExceptionHandler<SenseExceptionHandler>();

// La cadena de conexión llega por configuración externa:
// variable de entorno ConnectionStrings__Default o user-secrets.
builder.Services.AddSingleton(_ =>
{
    var connectionString = builder.Configuration.GetConnectionString("Default");
    return new DatabaseConnection(string.IsNullOrWhiteSpace(connectionString)
        ? null
        : NpgsqlDataSource.Create(connectionString));
});
builder.Services.AddScoped<UsuarioRepository>();
builder.Services.AddScoped<CategoriaRepository>();
builder.Services.AddScoped<ProductoRepository>();
builder.Services.AddScoped<VentaRepository>();
builder.Services.AddScoped<DashboardRepository>();
builder.Services.AddScoped<ReportesRepository>();

// Asistente de IA (RFC-015): el backend arma el contexto y llama al AI Agent.
builder.Services.AddOptions<AiAgentOptions>().BindConfiguration(AiAgentOptions.Seccion);
builder.Services.AddHttpClient<AiAgentClient>((sp, cliente) =>
{
    var opciones = sp.GetRequiredService<IOptions<AiAgentOptions>>().Value;
    if (opciones.TimeoutSegundos > 0)
    {
        cliente.Timeout = TimeSpan.FromSeconds(opciones.TimeoutSegundos);
    }
});
builder.Services.AddScoped<ContextoAsistente>();


// Autenticación JWT (RFC-010). El secreto llega por Jwt__Secret; nunca se versiona.
builder.Services.AddOptions<JwtOptions>().BindConfiguration(JwtOptions.Seccion);
builder.Services.AddSingleton(TimeProvider.System);
builder.Services.AddSingleton<TokenService>();
builder.Services.AddSingleton<IPasswordHasher<UsuarioCuenta>, PasswordHasher<UsuarioCuenta>>();

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme).AddJwtBearer();
builder.Services.AddOptions<JwtBearerOptions>(JwtBearerDefaults.AuthenticationScheme)
    .Configure<IOptions<JwtOptions>>((bearer, opciones) =>
    {
        var jwt = opciones.Value;
        // Sin secreto configurado se valida contra una clave aleatoria: ningún token se acepta.
        var clave = jwt.EstaConfigurado
            ? TokenService.ClaveDeFirma(jwt.Secret!)
            : new SymmetricSecurityKey(RandomNumberGenerator.GetBytes(64));

        bearer.MapInboundClaims = false;
        bearer.TokenValidationParameters = new TokenValidationParameters
        {
            ValidIssuer = jwt.Issuer,
            ValidAudience = jwt.Audience,
            IssuerSigningKey = clave,
            ValidAlgorithms = [SecurityAlgorithms.HmacSha256],
            NameClaimType = SenseClaims.Nombre,
            RoleClaimType = SenseClaims.Rol,
            ClockSkew = TimeSpan.FromMinutes(1),
        };
    });

// Todo endpoint exige un usuario autenticado salvo los marcados con [AllowAnonymous].
builder.Services.AddAuthorizationBuilder()
    .SetFallbackPolicy(new AuthorizationPolicyBuilder().RequireAuthenticatedUser().Build());

var app = builder.Build();

app.UseExceptionHandler();
app.UseStatusCodePages();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi().AllowAnonymous();
}

app.UseAuthentication();
app.UseAuthorization();

app.MapControllers();

app.Run();
