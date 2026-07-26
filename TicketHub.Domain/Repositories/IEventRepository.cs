using TicketHub.Domain.Entities;

namespace TicketHub.Domain.Repositories;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default);

    /// <summary>Locks the row for update within the current transaction, to serialize concurrent ticket sales.</summary>
    Task<Event?> GetForUpdateAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<Event>> GetPagedAsync(int page, int pageSize, string? category, CancellationToken ct = default);

    Task AddAsync(Event @event, CancellationToken ct = default);
}
