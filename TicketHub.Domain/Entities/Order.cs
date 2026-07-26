using TicketHub.Domain.Enums;

namespace TicketHub.Domain.Entities;

public class Order
{
    public Guid Id { get; set; }
    public required string CustomerEmail { get; set; }
    public OrderStatus Status { get; set; } = OrderStatus.Placed;
    public decimal TotalAmount { get; set; }
    public DateTimeOffset CreatedAt { get; set; }
    public DateTimeOffset? CancelledAt { get; set; }

    public List<OrderLine> Lines { get; set; } = [];
}
