using TicketHub.Domain.Repositories;
using TicketHub.Infrastructure.Persistence;

namespace TicketHub.Infrastructure.Repositories;

public class UnitOfWork(TicketHubDbContext dbContext) : IUnitOfWork
{
    // Task<int> is assignable to Task, so the affected-row count stays available to EF internally
    // without leaking into the domain's contract.
    public Task SaveChangesAsync(CancellationToken ct = default)
        => dbContext.SaveChangesAsync(ct);
}
