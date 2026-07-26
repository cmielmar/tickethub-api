using TicketHub.Domain.Repositories;
using TicketHub.Infrastructure.Persistence;

namespace TicketHub.Infrastructure.Repositories;

public class UnitOfWork(TicketHubDbContext dbContext) : IUnitOfWork
{
    public Task<int> SaveChangesAsync(CancellationToken ct = default)
        => dbContext.SaveChangesAsync(ct);
}
