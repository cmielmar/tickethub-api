using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;

namespace TicketHub.Domain.Refunds;

/// <summary>
/// Works out what a single order line is worth back to the customer. Implementations are
/// stateless and pure, so they can be unit tested without a database or a clock.
/// </summary>
public interface IRefundPolicy
{
    /// <summary>The value of <see cref="Event.RefundPolicy"/> this implementation handles.</summary>
    RefundPolicyKind Kind { get; }

    decimal RefundFor(OrderLine line, Event evt, DateTimeOffset cancelledAt);
}
