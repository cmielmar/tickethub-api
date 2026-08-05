using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;

namespace TicketHub.Domain.Refunds;

/// <summary>Refunds the whole line, however late the cancellation arrives.</summary>
public sealed class FullRefundPolicy : IRefundPolicy
{
    public RefundPolicyKind Kind => RefundPolicyKind.Full;

    public decimal RefundFor(OrderLine line, Event evt, DateTimeOffset cancelledAt)
        => RefundMath.LineTotal(line);
}

/// <summary>
/// Refunds less the closer the cancellation lands to the event: everything up to a week
/// before, half up to 48 hours before, nothing after that.
/// </summary>
public sealed class TieredRefundPolicy : IRefundPolicy
{
    public RefundPolicyKind Kind => RefundPolicyKind.Tiered;

    public decimal RefundFor(OrderLine line, Event evt, DateTimeOffset cancelledAt)
    {
        var notice = evt.StartsAt - cancelledAt;

        var rate = notice switch
        {
            _ when notice >= TimeSpan.FromDays(7) => 1.00m,
            _ when notice >= TimeSpan.FromHours(48) => 0.50m,
            _ => 0.00m,
        };

        return RefundMath.Apply(RefundMath.LineTotal(line), rate);
    }
}

/// <summary>Refunds nothing. The tickets still go back into the event's pool.</summary>
public sealed class NonRefundablePolicy : IRefundPolicy
{
    public RefundPolicyKind Kind => RefundPolicyKind.NonRefundable;

    public decimal RefundFor(OrderLine line, Event evt, DateTimeOffset cancelledAt) => 0m;
}

internal static class RefundMath
{
    public static decimal LineTotal(OrderLine line) => line.UnitPrice * line.Quantity;

    /// <summary>Rounds to the two decimals the money columns store, so a half rate never
    /// produces a third decimal the database would silently truncate.</summary>
    public static decimal Apply(decimal amount, decimal rate)
        => Math.Round(amount * rate, 2, MidpointRounding.AwayFromZero);
}
