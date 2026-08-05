using TicketHub.Domain.Enums;
using TicketHub.Domain.Exceptions;

namespace TicketHub.Domain.Entities;

public class Order
{
    private readonly List<OrderLine> lines = [];

    /// <summary>For EF Core materialisation only.</summary>
    private Order()
    {
    }

    public Order(string customerEmail, DateTimeOffset createdAt)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
        {
            throw new DomainValidationException("Customer email is required.");
        }

        Id = Guid.NewGuid();
        CustomerEmail = customerEmail;
        Status = OrderStatus.Placed;
        CreatedAt = createdAt;
    }

    public Guid Id { get; private set; }
    public string CustomerEmail { get; private set; } = string.Empty;
    public OrderStatus Status { get; private set; } = OrderStatus.Placed;
    public DateTimeOffset CreatedAt { get; private set; }
    public DateTimeOffset? CancelledAt { get; private set; }

    /// <summary>
    /// Persisted rather than computed so it can be aggregated in SQL, but recalculated on every
    /// line change so it can't drift from <see cref="Lines"/>.
    /// </summary>
    public decimal TotalAmount { get; private set; }

    /// <summary>Null until the order is cancelled; then what the refund policies awarded back.</summary>
    public decimal? RefundAmount { get; private set; }

    public IReadOnlyList<OrderLine> Lines => lines;

    public void AddLine(Guid eventId, int quantity, decimal unitPrice)
    {
        if (Status != OrderStatus.Placed)
        {
            throw new ConflictException($"Order '{Id}' is {Status} and cannot be modified.");
        }

        if (quantity <= 0)
        {
            throw new DomainValidationException("Line quantities must be greater than zero.");
        }

        if (unitPrice < 0)
        {
            throw new DomainValidationException("Unit price cannot be negative.");
        }

        lines.Add(new OrderLine(Id, eventId, quantity, unitPrice));
        TotalAmount = lines.Sum(line => line.UnitPrice * line.Quantity);
    }

    public void Cancel(DateTimeOffset cancelledAt, decimal refundAmount)
    {
        if (Status == OrderStatus.Cancelled)
        {
            throw new ConflictException($"Order '{Id}' has already been cancelled.");
        }

        if (refundAmount < 0)
        {
            throw new DomainValidationException("Refund amount cannot be negative.");
        }

        // A policy that returned more than the customer paid is a bug in the policy, and the
        // entity is the last place that can still catch it before it reaches the ledger.
        if (refundAmount > TotalAmount)
        {
            throw new DomainValidationException(
                $"Refund of {refundAmount} exceeds the order total of {TotalAmount}.");
        }

        Status = OrderStatus.Cancelled;
        CancelledAt = cancelledAt;
        RefundAmount = refundAmount;
    }
}
