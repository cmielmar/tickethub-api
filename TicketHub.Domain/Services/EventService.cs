using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public class EventService(IEventRepository eventRepository, IUnitOfWork unitOfWork) : IEventService
{
    public async Task<Event> CreateEventAsync(
        string name, string venue, string category, DateTimeOffset startsAt,
        decimal ticketPrice, int ticketCapacity, RefundPolicyKind refundPolicy,
        CancellationToken ct = default)
    {
        // Validation lives in the constructor, so an invalid Event can't be built at all.
        var evt = new Event(
            name, venue, category, startsAt, ticketPrice, ticketCapacity, refundPolicy,
            DateTimeOffset.UtcNow);

        eventRepository.Add(evt);
        await unitOfWork.SaveChangesAsync(ct);
        return evt;
    }

    public async Task<Event> GetEventAsync(Guid eventId, CancellationToken ct = default)
        => await eventRepository.GetByIdAsync(eventId, ct)
            ?? throw new NotFoundException(nameof(Event), eventId);

    public Task<PagedResult<Event>> GetEventsAsync(
        int page, int pageSize, string? category, CancellationToken ct = default)
        => eventRepository.GetPagedAsync(page, pageSize, category, ct);
}
