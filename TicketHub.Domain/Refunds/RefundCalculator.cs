using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;

namespace TicketHub.Domain.Refunds;

public interface IRefundCalculator
{
    /// <summary>
    /// Totals what an order is worth back to the customer. Each line is priced by the policy
    /// of the event it belongs to, so an order spanning several events can refund partially.
    /// </summary>
    decimal CalculateRefund(IEnumerable<(OrderLine Line, Event Evt)> lines, DateTimeOffset cancelledAt);
}

public sealed class RefundCalculator : IRefundCalculator
{
    // ToDictionary throws on a duplicate Kind, so two policies claiming the same enum value
    // fail at startup rather than letting registration order decide which one wins.
    private readonly IReadOnlyDictionary<RefundPolicyKind, IRefundPolicy> policies;

    public RefundCalculator(IEnumerable<IRefundPolicy> policies)
        => this.policies = policies.ToDictionary(p => p.Kind);

    public decimal CalculateRefund(
        IEnumerable<(OrderLine Line, Event Evt)> lines, DateTimeOffset cancelledAt)
        => lines.Sum(pair => For(pair.Evt.RefundPolicy).RefundFor(pair.Line, pair.Evt, cancelledAt));

    private IRefundPolicy For(RefundPolicyKind kind)
        => policies.TryGetValue(kind, out var policy)
            ? policy
            : throw new NotSupportedException($"Unsupported refund policy {kind}");
}
