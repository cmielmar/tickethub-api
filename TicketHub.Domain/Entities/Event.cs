namespace TicketHub.Domain.Entities;

public class Event
{
    public Guid Id { get; set; }
    public required string Name { get; set; }
    public required string Venue { get; set; }
    public required string Category { get; set; }
    public DateTimeOffset StartsAt { get; set; }
    public decimal TicketPrice { get; set; }
    public int TicketCapacity { get; set; }
    public int TicketsSold { get; set; }
    public DateTimeOffset CreatedAt { get; set; }

    public int TicketsRemaining => TicketCapacity - TicketsSold;
}
