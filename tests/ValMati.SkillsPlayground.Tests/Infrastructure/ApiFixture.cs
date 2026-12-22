using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using Npgsql;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Tests.Infrastructure;

/// <summary>
/// Runs the whole application in memory against its own temporary database.
/// Use it as a class fixture, so that each test class gets one database.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private TestDatabase? _database;
    private WebApplicationFactory<Program>? _applicationWithoutTestAuthentication;
    private WebApplicationFactory<Program>? _application;

    public async Task InitializeAsync()
    {
        _database = await TestDatabase.CreateAsync();
        StartApplication();

        // The temporary database is empty: create the schema the application expects.
        await using AsyncServiceScope scope = _application!.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LendingDbContext>().Database.MigrateAsync();
    }

    /// <summary>Stops the application and starts a new one on the same database.</summary>
    public async Task RestartApplicationAsync()
    {
        await _applicationWithoutTestAuthentication!.DisposeAsync();
        StartApplication();
    }

    public HttpClient CreateManagerClient()
    {
        HttpClient client = CreateUserClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RoleHeader, "Manager");

        return client;
    }

    /// <summary>A caller who is not a known User.</summary>
    public HttpClient CreateAnonymousClient() => _application!.CreateClient();

    /// <summary>A client of the application with only its own authentication setup.</summary>
    public HttpClient CreateClientWithoutTestAuthentication() => _applicationWithoutTestAuthentication!.CreateClient();

    public HttpClient CreateUserClient()
    {
        HttpClient client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, Guid.NewGuid().ToString());

        return client;
    }

    public const string MissingDatabaseName = "lending_test_missing";

    /// <summary>A User of an application connected to a database that does not exist.</summary>
    public HttpClient CreateUserClientWithMissingDatabase()
    {
        string connectionString = new NpgsqlConnectionStringBuilder(_database!.ConnectionString)
        {
            Database = MissingDatabaseName,
        }.ConnectionString;

        // Disposed together with the factory it derives from.
        HttpClient client = _application!
            .WithWebHostBuilder(builder => builder.UseSetting("ConnectionStrings:Lending", connectionString))
            .CreateClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, Guid.NewGuid().ToString());

        return client;
    }

    private void StartApplication()
    {
        _applicationWithoutTestAuthentication = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // Not "Development", so that no development setting reaches the tests.
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Lending", _database!.ConnectionString);
        });

        _application = _applicationWithoutTestAuthentication.WithWebHostBuilder(builder =>
            builder.ConfigureTestServices(services => services
                .AddAuthentication(TestAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName, configureOptions: null)));
    }

    public async Task DisposeAsync()
    {
        // Disposing this factory also disposes the ones derived from it.
        if (_applicationWithoutTestAuthentication is not null)
        {
            await _applicationWithoutTestAuthentication.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}
