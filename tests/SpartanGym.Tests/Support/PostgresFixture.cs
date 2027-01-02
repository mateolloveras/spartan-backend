using Microsoft.EntityFrameworkCore;
using Npgsql;
using SpartanGym.Infrastructure.Persistence;

namespace SpartanGym.Tests.Support;

// Crea una base descartable spartan_test_<guid>; nunca usa ni borra otra
public sealed class PostgresFixture : IAsyncLifetime
{
    public const string DatabasePrefix = "spartan_test_";

    private readonly string _database = $"{DatabasePrefix}{Guid.NewGuid():N}";
    private bool _created;

    public string ConnectionString { get; private set; } = string.Empty;

    public SpartanGymDbContext CreateContext()
    {
        var builder = new DbContextOptionsBuilder<SpartanGymDbContext>();
        SpartanGymDbContextOptions.Configure(builder, ConnectionString);
        return new SpartanGymDbContext(builder.Options);
    }

    public async Task ResetAsync()
    {
        await using var context = CreateContext();
        await context.Database.ExecuteSqlRawAsync("TRUNCATE users");
    }

    public async Task InitializeAsync()
    {
        if (!PostgresEnvironment.Enabled)
            return;

        if (string.IsNullOrWhiteSpace(PostgresEnvironment.Server))
            throw new InvalidOperationException(
                $"{PostgresEnvironment.RequiredVariable}=1 exige definir {PostgresEnvironment.ServerVariable}.");

        await ExecuteOnServerAsync($"CREATE DATABASE \"{_database}\"");
        _created = true;

        ConnectionString = new NpgsqlConnectionStringBuilder(PostgresEnvironment.Server) { Database = _database }
            .ConnectionString;

        try
        {
            await using var context = CreateContext();
            await context.Database.MigrateAsync();
        }
        catch
        {
            await DisposeAsync();
            throw;
        }
    }

    public async Task DisposeAsync()
    {
        if (!_created)
            return;

        NpgsqlConnection.ClearAllPools();
        await ExecuteOnServerAsync($"DROP DATABASE IF EXISTS \"{_database}\" WITH (FORCE)");
        _created = false;
    }

    private static async Task ExecuteOnServerAsync(string sql)
    {
        var builder = new NpgsqlConnectionStringBuilder(PostgresEnvironment.Server)
        {
            Database = "postgres",
            Pooling = false
        };

        await using var connection = new NpgsqlConnection(builder.ConnectionString);
        await connection.OpenAsync();
        await using var command = new NpgsqlCommand(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}

[CollectionDefinition(Name)]
public sealed class PostgresCollection : ICollectionFixture<PostgresFixture>
{
    public const string Name = "Postgres";
}
