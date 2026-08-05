using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;

namespace TicketHub.Api.Models;

public record CreateEventRequest(
    string Name, string Venue, string Category, DateTimeOffset StartsAt,
    decimal TicketPrice, int TicketCapacity,
    RefundPolicyKind RefundPolicy = RefundPolicyKind.Full);

public record EventResponse(
    Guid Id, string Name, string Venue, string Category, DateTimeOffset StartsAt,
    decimal TicketPrice, int TicketCapacity, int TicketsSold, int TicketsRemaining,
    RefundPolicyKind RefundPolicy)
{
    public static EventResponse FromEntity(Event e) => new(
        e.Id, e.Name, e.Venue, e.Category, e.StartsAt,
        e.TicketPrice, e.TicketCapacity, e.TicketsSold, e.TicketsRemaining, e.RefundPolicy);
}

public record PagedResponse<T>(IReadOnlyList<T> Items, int Page, int PageSize, int TotalCount, int TotalPages);
