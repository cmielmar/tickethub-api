using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Refunds;
using Xunit;

namespace TicketHub.Tests.Refunds;

/// <summary>
/// The policies are pure functions over (line, event, cancelledAt), so these need no database,
/// no HTTP pipeline and no real clock — the cancellation time is just an argument.
/// </summary>
public class RefundPolicyTests
{
    private static readonly DateTimeOffset Now = new(2026, 6, 1, 12, 0, 0, TimeSpan.Zero);

    private static Event EventStartingIn(TimeSpan notice, RefundPolicyKind policy) => new(
        "Test Concert", "Test Hall", "Music", Now + notice,
        ticketPrice: 25.00m, ticketCapacity: 100, refundPolicy: policy, createdAt: Now);

    /// <summary>
    /// OrderLine's constructor is internal to the domain, so lines are built the only way the
    /// domain allows — through an order.
    /// </summary>
    private static OrderLine Line(Guid eventId, int quantity = 2, decimal unitPrice = 25.00m)
    {
        var order = new Order("fan@example.com", Now);
        order.AddLine(eventId, quantity, unitPrice);
        return order.Lines[^1];
    }

    [Fact]
    public void FullRefund_ReturnsWholeLine_EvenAfterTheEventStarted()
    {
        var policy = new FullRefundPolicy();
        var evt = EventStartingIn(TimeSpan.FromHours(-1), RefundPolicyKind.Full);

        Assert.Equal(50.00m, policy.RefundFor(Line(evt.Id), evt, Now));
    }

    [Fact]
    public void NonRefundable_ReturnsNothing_EvenWithMonthsOfNotice()
    {
        var policy = new NonRefundablePolicy();
        var evt = EventStartingIn(TimeSpan.FromDays(90), RefundPolicyKind.NonRefundable);

        Assert.Equal(0m, policy.RefundFor(Line(evt.Id), evt, Now));
    }

    [Theory]
    [InlineData(30, 50.00)]   // comfortably outside the week
    [InlineData(7, 50.00)]    // exactly a week: still full
    [InlineData(6, 25.00)]    // inside the week: half
    [InlineData(3, 25.00)]
    [InlineData(1, 0.00)]     // inside 48 hours: nothing
    [InlineData(-1, 0.00)]    // already started
    public void Tiered_ScalesWithNotice(int daysOfNotice, decimal expected)
    {
        var policy = new TieredRefundPolicy();
        var evt = EventStartingIn(TimeSpan.FromDays(daysOfNotice), RefundPolicyKind.Tiered);

        Assert.Equal(expected, policy.RefundFor(Line(evt.Id), evt, Now));
    }

    [Fact]
    public void Tiered_RoundsHalfRefundsToTheCentTheColumnStores()
    {
        var policy = new TieredRefundPolicy();
        var evt = EventStartingIn(TimeSpan.FromDays(3), RefundPolicyKind.Tiered);

        // 33.33 halved is 16.665, which numeric(10,2) could not hold.
        Assert.Equal(16.67m, policy.RefundFor(Line(evt.Id, quantity: 1, unitPrice: 33.33m), evt, Now));
    }

    [Fact]
    public void Calculator_AddsUpEachLineUnderItsOwnEventsPolicy()
    {
        var calculator = new RefundCalculator(
            [new FullRefundPolicy(), new TieredRefundPolicy(), new NonRefundablePolicy()]);

        var full = EventStartingIn(TimeSpan.FromDays(1), RefundPolicyKind.Full);
        var tiered = EventStartingIn(TimeSpan.FromDays(3), RefundPolicyKind.Tiered);
        var none = EventStartingIn(TimeSpan.FromDays(30), RefundPolicyKind.NonRefundable);

        var refund = calculator.CalculateRefund(
            [(Line(full.Id), full), (Line(tiered.Id), tiered), (Line(none.Id), none)], Now);

        Assert.Equal(75.00m, refund); // 50.00 + 25.00 + 0.00
    }

    /// <summary>
    /// A kind with no policy behind it is caught when the calculator is built, not on the first
    /// cancellation that happens to need it — so a missing registration can't lie dormant.
    /// </summary>
    [Fact]
    public void Calculator_RefusesToBeBuiltWithAKindLeftUnhandled()
    {
        var ex = Assert.Throws<InvalidOperationException>(
            () => new RefundCalculator([new FullRefundPolicy(), new TieredRefundPolicy()]));

        Assert.Contains(nameof(RefundPolicyKind.NonRefundable), ex.Message);
    }

    [Fact]
    public void Calculator_RefusesTwoPoliciesClaimingTheSameKind()
    {
        Assert.Throws<ArgumentException>(
            () => new RefundCalculator([new FullRefundPolicy(), new FullRefundPolicy()]));
    }

    [Fact]
    public void Event_RejectsARefundPolicyOutsideTheEnum()
    {
        Assert.Throws<DomainValidationException>(
            () => EventStartingIn(TimeSpan.FromDays(10), (RefundPolicyKind)99));
    }

    [Fact]
    public void Order_RefusesARefundLargerThanWhatWasPaid()
    {
        var order = new Order("fan@example.com", Now);
        order.AddLine(Guid.NewGuid(), quantity: 1, unitPrice: 10.00m);

        Assert.Throws<DomainValidationException>(() => order.Cancel(Now, refundAmount: 10.01m));
    }

    [Fact]
    public void Order_RecordsTheRefundOnCancellation()
    {
        var order = new Order("fan@example.com", Now);
        order.AddLine(Guid.NewGuid(), quantity: 2, unitPrice: 10.00m);

        Assert.Null(order.RefundAmount);

        order.Cancel(Now, refundAmount: 12.50m);

        Assert.Equal(12.50m, order.RefundAmount);
        Assert.Equal(OrderStatus.Cancelled, order.Status);
    }
}
