using Microsoft.EntityFrameworkCore;
using TicketHub.Domain.Entities;

namespace TicketHub.Infrastructure.Persistence;

public class TicketHubDbContext(DbContextOptions<TicketHubDbContext> options) : DbContext(options)
{
    public DbSet<Event> Events => Set<Event>();
    public DbSet<Order> Orders => Set<Order>();
    public DbSet<OrderLine> OrderLines => Set<OrderLine>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        modelBuilder.ApplyConfigurationsFromAssembly(typeof(TicketHubDbContext).Assembly);
        base.OnModelCreating(modelBuilder);
    }
}
