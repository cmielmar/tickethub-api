using Microsoft.EntityFrameworkCore;
using TicketHub.Domain.Entities;
using TicketHub.Domain.Repositories;
using TicketHub.Infrastructure.Persistence;

namespace TicketHub.Infrastructure.Repositories;

public class EventRepository(TicketHubDbContext dbContext) : IEventRepository
{
    public Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => dbContext.Events.FirstOrDefaultAsync(e => e.Id == id, ct);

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

    public void Add(Event evt) => dbContext.Events.Add(evt);
}
