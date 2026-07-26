namespace TicketHub.Domain.Entities;

/// <summary>Transport-agnostic input for placing an order — one requested quantity of one event's tickets.</summary>
public record OrderLineItem(Guid EventId, int Quantity);
