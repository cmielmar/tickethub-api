using TicketHub.Domain.Entities;

namespace TicketHub.Domain.Repositories;

public interface IEventRepository
{
    Task<Event?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<Event>> GetPagedAsync(int page, int pageSize, string? category, CancellationToken ct = default);

    void Add(Event evt);
}
