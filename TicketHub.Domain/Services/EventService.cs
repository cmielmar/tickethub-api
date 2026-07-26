using TicketHub.Domain.Entities;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public class EventService(IEventRepository eventRepository, IUnitOfWork unitOfWork) : IEventService
{
    public async Task<Event> CreateEventAsync(
        string name, string venue, string category, DateTimeOffset startsAt,
        decimal ticketPrice, int ticketCapacity, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(name))
        {
            throw new DomainValidationException("Event name is required.");
        }

        if (string.IsNullOrWhiteSpace(venue))
        {
            throw new DomainValidationException("Venue is required.");
        }

        if (string.IsNullOrWhiteSpace(category))
        {
            throw new DomainValidationException("Category is required.");
        }

        if (ticketCapacity <= 0)
        {
            throw new DomainValidationException("Ticket capacity must be greater than zero.");
        }

        if (ticketPrice < 0)
        {
            throw new DomainValidationException("Ticket price cannot be negative.");
        }

        var evt = new Event
        {
            Id = Guid.NewGuid(),
            Name = name,
            Venue = venue,
            Category = category,
            StartsAt = startsAt,
            TicketPrice = ticketPrice,
            TicketCapacity = ticketCapacity,
            TicketsSold = 0,
            CreatedAt = DateTimeOffset.UtcNow,
        };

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
