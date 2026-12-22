using Microsoft.Extensions.Configuration;

using Npgsql;

namespace ValMati.SkillsPlayground.Tests.Infrastructure;

/// <summary>
/// A temporary database on the test PostgreSQL server, dropped on disposal.
/// </summary>
public sealed class TestDatabase : IAsyncDisposable
{
    private const string SettingName = "ConnectionStrings:TestServer";

    private readonly string _serverConnectionString;
    private readonly string _name;

    private TestDatabase(string serverConnectionString, string name)
    {
        _serverConnectionString = serverConnectionString;
        _name = name;
        ConnectionString = new NpgsqlConnectionStringBuilder(serverConnectionString) { Database = name }.ConnectionString;
    }

    public string ConnectionString { get; }

    public static async Task<TestDatabase> CreateAsync()
    {
        string serverConnectionString = ReadServerConnectionString();
        string name = $"lending_test_{Guid.NewGuid():N}";

        await ExecuteAsync(serverConnectionString, $"CREATE DATABASE {name}");

        return new TestDatabase(serverConnectionString, name);
    }

    public async ValueTask DisposeAsync()
    {
        await ExecuteAsync(_serverConnectionString, $"DROP DATABASE IF EXISTS {_name} WITH (FORCE)");
    }

    // Reads only the test project's own sources, never the application's settings.
    private static string ReadServerConnectionString()
    {
        IConfiguration configuration = new ConfigurationBuilder()
            .AddUserSecrets<TestDatabase>()
            .AddEnvironmentVariables()
            .Build();

        string? connectionString = configuration[SettingName];

        if (string.IsNullOrWhiteSpace(connectionString))
        {
            throw new InvalidOperationException(
                $"The test server connection is not configured. Set '{SettingName}' in the user secrets of the " +
                "test project, or the 'ConnectionStrings__TestServer' environment variable.");
        }

        return connectionString;
    }

    private static async Task ExecuteAsync(string connectionString, string sql)
    {
        await using NpgsqlConnection connection = new(connectionString);
        await connection.OpenAsync();

        await using NpgsqlCommand command = new(sql, connection);
        await command.ExecuteNonQueryAsync();
    }
}
