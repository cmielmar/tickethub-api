namespace TicketHub.Domain.Entities;

public class OrderLine
{
    public Guid Id { get; set; }
    public Guid OrderId { get; set; }
    public Guid EventId { get; set; }
    public int Quantity { get; set; }

    /// <summary>Ticket price at the time the order was placed (events may reprice later).</summary>
    public decimal UnitPrice { get; set; }
}
