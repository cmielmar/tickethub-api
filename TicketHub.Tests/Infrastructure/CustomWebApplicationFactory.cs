using Microsoft.AspNetCore.Hosting;
using Microsoft.AspNetCore.Mvc.Testing;
using Microsoft.Extensions.DependencyInjection;
using Testcontainers.PostgreSql;
using Xunit;

namespace TicketHub.Tests.Infrastructure;

/// <summary>
/// Boots the real API pipeline against a real PostgreSQL instance in a throwaway container,
/// so the tests exercise the same database provider as production. Requires Docker to be running.
/// One container per test class, torn down afterwards.
/// </summary>
public class CustomWebApplicationFactory : WebApplicationFactory<Program>, IAsyncLifetime
{
    private readonly PostgreSqlContainer container = new PostgreSqlBuilder()
        .WithImage("postgres:16-alpine")
        .Build();

    public const string ValidApiKey = "local-dev-key-change-me";

    public async Task InitializeAsync()
    {
        await container.StartAsync();

        // Touching Services builds the host and applies startup migrations, so the container
        // must already be started to hand over a connection string.
        using var scope = Services.CreateScope();
    }

    protected override void ConfigureWebHost(IWebHostBuilder builder)
    {
        // The infrastructure layer reads this key from configuration, so overriding the setting
        // is enough — no need to unpick and re-register the DbContext in the container.
        builder.UseSetting("ConnectionStrings:TicketHubDb", container.GetConnectionString());
    }

    async Task IAsyncLifetime.DisposeAsync()
    {
        await base.DisposeAsync();
        await container.DisposeAsync();
    }

    public HttpClient CreateAuthenticatedClient()
    {
        var client = CreateClient();
        client.DefaultRequestHeaders.Add("X-Api-Key", ValidApiKey);
        return client;
    }
}
