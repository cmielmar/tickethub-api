using TicketHub.Domain.Entities;

namespace TicketHub.Api.Models;

public record CreateEventRequest(
    string Name, string Venue, string Category, DateTimeOffset StartsAt,
    decimal TicketPrice, int TicketCapacity);

public record EventResponse(
    Guid Id, string Name, string Venue, string Category, DateTimeOffset StartsAt,
    decimal TicketPrice, int TicketCapacity, int TicketsSold, int TicketsRemaining)
{
    public static EventResponse FromEntity(Event e) => new(
        e.Id, e.Name, e.Venue, e.Category, e.StartsAt,
        e.TicketPrice, e.TicketCapacity, e.TicketsSold, e.TicketsRemaining);
}

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
