using TicketHub.Domain.Entities;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public class EventService(IEventRepository eventRepository, IUnitOfWork unitOfWork, TimeProvider timeProvider)
    : IEventService
{
    public async Task<Event> CreateEventAsync(
        string name, string venue, string category, DateTimeOffset startsAt,
        decimal ticketPrice, int ticketCapacity, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("Event name is required.");
        }

        if (ticketCapacity <= 0)
        {
            throw new DomainValidationException("Ticket capacity must be greater than zero.");
        }

        if (ticketPrice < 0)
        {
            throw new DomainValidationException("Ticket price cannot be negative.");
        }

        var @event = new Event
        {
            Id = Guid.NewGuid(),
            Name = name,
            Venue = venue,
            Category = category,
            StartsAt = startsAt,
            TicketPrice = ticketPrice,
            TicketCapacity = ticketCapacity,
            TicketsSold = 0,
            CreatedAt = timeProvider.GetUtcNow(),
        };

        await eventRepository.AddAsync(@event, ct);
        await unitOfWork.SaveChangesAsync(ct);
        return @event;
    }

    public async Task<Event> GetEventAsync(Guid eventId, CancellationToken ct = default)
        => await eventRepository.GetByIdAsync(eventId, ct)
            ?? throw new NotFoundException(nameof(Event), eventId);

    public Task<PagedResult<Event>> GetEventsAsync(
        int page, int pageSize, string? category, CancellationToken ct = default)
        => eventRepository.GetPagedAsync(page, pageSize, category, ct);
}
