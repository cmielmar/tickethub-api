namespace TicketHub.Domain.Entities;

public class OrderLine
{
    /// <summary>For EF Core materialisation only.</summary>
    private OrderLine()
    {
    }

    /// <summary>
    /// Internal so lines can only be created through <see cref="Order.AddLine"/>, which keeps
    /// <see cref="Order.TotalAmount"/> in step.
    /// </summary>
    internal OrderLine(Guid orderId, Guid eventId, int quantity, decimal unitPrice)
    {
        Id = Guid.NewGuid();
        OrderId = orderId;
        EventId = eventId;
        Quantity = quantity;
        UnitPrice = unitPrice;
    }

    public Guid Id { get; private set; }
    public Guid OrderId { get; private set; }
    public Guid EventId { get; private set; }
    public int Quantity { get; private set; }

    /// <summary>Ticket price at the time the order was placed (events may reprice later).</summary>
    public decimal UnitPrice { get; private set; }
}
