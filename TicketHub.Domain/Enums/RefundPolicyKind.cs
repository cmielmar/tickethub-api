namespace TicketHub.Domain.Enums;

/// <summary>Which refund rule applies to an event's lines when an order is cancelled.</summary>
public enum RefundPolicyKind
{
    Full = 0,
    Tiered = 1,
    NonRefundable = 2,
}
