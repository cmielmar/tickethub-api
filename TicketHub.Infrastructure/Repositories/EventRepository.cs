using Microsoft.EntityFrameworkCore;
using TicketHub.Domain.Entities;
using TicketHub.Domain.Repositories;
using TicketHub.Infrastructure.Persistence;

namespace TicketHub.Infrastructure.Repositories;

public class EventRepository(TicketHubDbContext dbContext) : IEventRepository
{
    public Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => dbContext.Events.FirstOrDefaultAsync(e => e.Id == id, ct);

    public async Task<Event?> GetForUpdateAsync(Guid id, CancellationToken ct = default)
    {
        // Requires an ambient transaction (see IUnitOfWork.ExecuteInTransactionAsync). On Postgres,
        // "FOR UPDATE" takes a row lock so two concurrent orders can't both oversell the same
        // event's capacity. SQLite (used by the integration tests) has no equivalent row-locking
        // syntax and serializes writes at the database level anyway, so it falls back to a plain read.
        if (dbContext.Database.IsNpgsql())
        {
            return await dbContext.Events
                .FromSqlInterpolated($"SELECT * FROM \"Events\" WHERE \"Id\" = {id} FOR UPDATE")
                .FirstOrDefaultAsync(ct);
        }

        return await dbContext.Events.FirstOrDefaultAsync(e => e.Id == id, ct);
    }

    public async Task<PagedResult<Event>> GetPagedAsync(
        int page, int pageSize, string? category, CancellationToken ct = default)
    {
        var query = dbContext.Events.AsQueryable();

        if (!string.IsNullOrWhiteSpace(category))
        {
            query = query.Where(e => e.Category == category);
        }

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .OrderBy(e => e.StartsAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Event>(items, page, pageSize, totalCount);
    }

    public async Task AddAsync(Event @event, CancellationToken ct = default)
        => await dbContext.Events.AddAsync(@event, ct);
}
