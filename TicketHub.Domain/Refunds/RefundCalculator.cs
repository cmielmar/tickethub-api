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
    private readonly IReadOnlyDictionary<RefundPolicyKind, IRefundPolicy> policies;

    public RefundCalculator(IEnumerable<IRefundPolicy> policies)
    {
        // Two policies claiming one kind: ToDictionary throws, rather than letting registration
        // order quietly decide which of them wins.
        this.policies = policies.ToDictionary(p => p.Kind);

        // No policy claiming a kind: the mirror of the same problem, and the one that would
        // otherwise wait to be discovered by whoever cancelled the first order for an event
        // using it. Checking here fails as soon as the container builds this.
        var unhandled = Enum.GetValues<RefundPolicyKind>().Except(this.policies.Keys).ToList();

        if (unhandled.Count > 0)
        {
            throw new InvalidOperationException(
                $"No refund policy registered for: {string.Join(", ", unhandled)}.");
        }
    }

    public decimal CalculateRefund(
        IEnumerable<(OrderLine Line, Event Evt)> lines, DateTimeOffset cancelledAt)
        => lines.Sum(pair => For(pair.Evt.RefundPolicy).RefundFor(pair.Line, pair.Evt, cancelledAt));

    /// <summary>
    /// Defensive: the constructor already refuses a set of policies with a gap in it, so this
    /// throw is unreachable through the wired-up application.
    /// </summary>
    private IRefundPolicy For(RefundPolicyKind kind)
        => policies.TryGetValue(kind, out var policy)
            ? policy
            : throw new NotSupportedException($"Unsupported refund policy {kind}");
}
