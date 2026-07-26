namespace TicketHub.Domain.Services;

/// <summary>Input for placing an order: a requested quantity of one event's tickets.</summary>
public record OrderLineItem(Guid EventId, int Quantity);
