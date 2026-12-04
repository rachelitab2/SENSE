using Npgsql;

var builder = WebApplication.CreateBuilder(args);

builder.Services.AddControllers();
builder.Services.AddOpenApi();

// La cadena de conexión llega por configuración externa:
// variable de entorno ConnectionStrings__Default o user-secrets.
builder.Services.AddSingleton(_ =>
{
    var connectionString = builder.Configuration.GetConnectionString("Default");
    return new DatabaseConnection(string.IsNullOrWhiteSpace(connectionString)
        ? null
        : NpgsqlDataSource.Create(connectionString));
});

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseAuthorization();

app.MapControllers();

app.Run();
