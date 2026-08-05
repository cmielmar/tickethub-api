using Microsoft.EntityFrameworkCore;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Repositories;
using TicketHub.Infrastructure.Persistence;

namespace TicketHub.Infrastructure.Repositories;

public class UnitOfWork(TicketHubDbContext dbContext) : IUnitOfWork
{
    public async Task SaveChangesAsync(CancellationToken ct = default)
    {
        try
        {
            await dbContext.SaveChangesAsync(ct);
        }
        catch (DbUpdateConcurrencyException)
        {
            // Translated here so the retry can live in the domain service without OrderService
            // ever naming an EF Core type.
            throw new ConcurrencyConflictException(
                "The event was updated by another request while this one was being processed.");
        }
    }

    // Detaching everything forces the next repository read to hit the database, picking up both
    // the current TicketsSold and the current xmin. Without this a retry would re-submit the same
    // stale version and conflict forever.
    public void DiscardChanges() => dbContext.ChangeTracker.Clear();
}
