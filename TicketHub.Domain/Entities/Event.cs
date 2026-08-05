using TicketHub.Domain.Enums;
using TicketHub.Domain.Exceptions;

namespace TicketHub.Domain.Entities;

public class Event
{
    /// <summary>For EF Core materialisation only.</summary>
    private Event()
    {
    }

    public Event(
        string name,
        string venue,
        string category,
        DateTimeOffset startsAt,
        decimal ticketPrice,
        int ticketCapacity,
        RefundPolicyKind refundPolicy,
        DateTimeOffset createdAt)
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

        // Model binding will hand over an undefined enum value from a raw JSON number quite
        // happily, and an event whose policy no strategy handles could never be cancelled.
        if (!Enum.IsDefined(refundPolicy))
        {
            throw new DomainValidationException($"'{refundPolicy}' is not a valid refund policy.");
        }

        Id = Guid.NewGuid();
        Name = name;
        Venue = venue;
        Category = category;
        StartsAt = startsAt;
        TicketPrice = ticketPrice;
        TicketCapacity = ticketCapacity;
        RefundPolicy = refundPolicy;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string Name { get; private set; } = string.Empty;
    public string Venue { get; private set; } = string.Empty;
    public string Category { get; private set; } = string.Empty;
    public DateTimeOffset StartsAt { get; private set; }
    public decimal TicketPrice { get; private set; }
    public int TicketCapacity { get; private set; }
    public DateTimeOffset CreatedAt { get; private set; }

    /// <summary>
    /// Fixed at construction: which rule decides what a cancelled line is worth back. Selecting
    /// the matching strategy is <see cref="Refunds.IRefundCalculator"/>'s job, not the entity's.
    /// </summary>
    public RefundPolicyKind RefundPolicy { get; private set; }

    /// <summary>
    /// Changed only through <see cref="SellTickets"/> and <see cref="ReleaseTickets"/>, so the
    /// capacity rule can't be skipped by a caller that forgets to check it first.
    /// </summary>
    public int TicketsSold { get; private set; }

    public int TicketsRemaining => TicketCapacity - TicketsSold;

    public void SellTickets(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainValidationException("Quantity must be greater than zero.");
        }

        if (quantity > TicketsRemaining)
        {
            throw new ConflictException(
                $"Only {TicketsRemaining} ticket(s) remaining for '{Name}', but {quantity} were requested.");
        }

        TicketsSold += quantity;
    }

    public void ReleaseTickets(int quantity)
    {
        if (quantity <= 0)
        {
            throw new DomainValidationException("Quantity must be greater than zero.");
        }

        if (quantity > TicketsSold)
        {
            throw new DomainValidationException(
                $"Cannot release {quantity} ticket(s) for '{Name}'; only {TicketsSold} were sold.");
        }

        TicketsSold -= quantity;
    }
}
