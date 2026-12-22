using Microsoft.AspNetCore.Authentication;
using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.AspNetCore.TestHost;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;

using ValMati.SkillsPlayground.Api.Data;

namespace ValMati.SkillsPlayground.Tests.Infrastructure;

/// <summary>
/// Runs the whole application in memory against its own temporary database.
/// Use it as a class fixture, so that each test class gets one database.
/// </summary>
public sealed class ApiFixture : IAsyncLifetime
{
    private TestDatabase? _database;
    private WebApplicationFactory<Program>? _application;

    public async Task InitializeAsync()
    {
        _database = await TestDatabase.CreateAsync();

        _application = new WebApplicationFactory<Program>().WithWebHostBuilder(builder =>
        {
            // Not "Development", so that no development setting reaches the tests.
            builder.UseEnvironment("Testing");
            builder.UseSetting("ConnectionStrings:Lending", _database.ConnectionString);
            builder.ConfigureTestServices(services => services
                .AddAuthentication(TestAuthenticationHandler.SchemeName)
                .AddScheme<AuthenticationSchemeOptions, TestAuthenticationHandler>(
                    TestAuthenticationHandler.SchemeName, configureOptions: null));
        });

        // The temporary database is empty: create the schema the application expects.
        await using AsyncServiceScope scope = _application.Services.CreateAsyncScope();
        await scope.ServiceProvider.GetRequiredService<LendingDbContext>().Database.MigrateAsync();
    }

    public HttpClient CreateManagerClient()
    {
        HttpClient client = CreateUserClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.RoleHeader, "Manager");

        return client;
    }

    /// <summary>A caller who is not a known User.</summary>
    public HttpClient CreateAnonymousClient() => _application!.CreateClient();

    public HttpClient CreateUserClient()
    {
        HttpClient client = CreateAnonymousClient();
        client.DefaultRequestHeaders.Add(TestAuthenticationHandler.UserHeader, Guid.NewGuid().ToString());

        return client;
    }

    public async Task DisposeAsync()
    {
        if (_application is not null)
        {
            await _application.DisposeAsync();
        }

        if (_database is not null)
        {
            await _database.DisposeAsync();
        }
    }
}
