using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Design;

namespace TicketHub.Infrastructure.Persistence;

/// <summary>Lets `dotnet ef migrations add` run against this project directly.</summary>
public class TicketHubDbContextFactory : IDesignTimeDbContextFactory<TicketHubDbContext>
{
    public TicketHubDbContext CreateDbContext(string[] args)
    {
        var optionsBuilder = new DbContextOptionsBuilder<TicketHubDbContext>();
        optionsBuilder.UseNpgsql(
            "Host=localhost;Database=tickethub;Username=tickethub;Password=tickethub");

        return new TicketHubDbContext(optionsBuilder.Options);
    }
}
