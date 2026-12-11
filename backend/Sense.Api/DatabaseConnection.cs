using Npgsql;

/// <summary>Acceso a PostgreSQL. DataSource es null si no hay cadena de conexión.</summary>
public sealed record DatabaseConnection(NpgsqlDataSource? DataSource) : IAsyncDisposable
{
    public ValueTask DisposeAsync() => DataSource?.DisposeAsync() ?? ValueTask.CompletedTask;
}
