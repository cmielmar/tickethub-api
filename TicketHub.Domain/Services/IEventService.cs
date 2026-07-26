using TicketHub.Domain.Entities;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public interface IEventService
{
    Task<Event> CreateEventAsync(
        string name, string venue, string category, DateTimeOffset startsAt,
        decimal ticketPrice, int ticketCapacity, CancellationToken ct = default);

    Task<Event> GetEventAsync(Guid eventId, CancellationToken ct = default);

    Task<PagedResult<Event>> GetEventsAsync(int page, int pageSize, string? category, CancellationToken ct = default);
}
