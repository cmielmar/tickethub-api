using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;

namespace TicketHub.Api.Models;

public record OrderLineRequest(Guid EventId, int Quantity);

public record PlaceOrderRequest(string CustomerEmail, IReadOnlyList<OrderLineRequest>? Lines);

public record OrderLineResponse(Guid Id, Guid EventId, int Quantity, decimal UnitPrice)
{
    public static OrderLineResponse FromEntity(OrderLine l) => new(l.Id, l.EventId, l.Quantity, l.UnitPrice);
}

public record OrderResponse(
    Guid Id, string CustomerEmail, OrderStatus Status, decimal TotalAmount, decimal? RefundAmount,
    DateTimeOffset CreatedAt, DateTimeOffset? CancelledAt, IReadOnlyList<OrderLineResponse> Lines)
{
    public static OrderResponse FromEntity(Order o) => new(
        o.Id, o.CustomerEmail, o.Status, o.TotalAmount, o.RefundAmount, o.CreatedAt, o.CancelledAt,
        o.Lines.Select(OrderLineResponse.FromEntity).ToList());
}
