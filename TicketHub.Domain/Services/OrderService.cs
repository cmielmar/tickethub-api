using TicketHub.Domain.Entities;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Refunds;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IEventRepository eventRepository,
    IRefundCalculator refundCalculator,
    IUnitOfWork unitOfWork) : IOrderService
{
    public async Task<Order> PlaceOrderAsync(
        string customerEmail, IReadOnlyList<OrderLineItem> lines, CancellationToken ct = default)
    {
        if (lines.Count == 0)
        {
            throw new DomainValidationException("An order must contain at least one line.");
        }

        // Rejects the whole request before any event is touched; Order and Event validate again
        // for their own sakes, since they're reachable from anywhere in the domain.
        if (lines.Any(line => line.Quantity <= 0))
        {
            throw new DomainValidationException("Line quantities must be greater than zero.");
        }

        var order = new Order(customerEmail, DateTimeOffset.UtcNow);

        foreach (var line in lines)
        {
            var evt = await eventRepository.GetByIdAsync(line.EventId, ct)
                ?? throw new NotFoundException(nameof(Event), line.EventId);

            evt.SellTickets(line.Quantity);
            order.AddLine(evt.Id, line.Quantity, evt.TicketPrice);
        }

        orderRepository.Add(order);

        // One SaveChangesAsync commits the new order and every event's updated TicketsSold together.
        await unitOfWork.SaveChangesAsync(ct);
        return order;
    }

    public async Task<Order> GetOrderAsync(Guid orderId, CancellationToken ct = default)
        => await orderRepository.GetByIdAsync(orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

    public Task<PagedResult<Order>> GetOrdersForCustomerAsync(
        string customerEmail, int page, int pageSize, CancellationToken ct = default)
        => orderRepository.GetForCustomerAsync(customerEmail, page, pageSize, ct);

    public async Task<Order> CancelOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        var order = await orderRepository.GetByIdAsync(orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

        var cancelledAt = DateTimeOffset.UtcNow;

        // Loading and pricing are both read-only, so Cancel still runs before anything mutates:
        // an already-cancelled order is rejected before a single ticket is released, and a double
        // cancel can't hand stock back twice.
        var refundable = new List<(OrderLine Line, Event Evt)>(order.Lines.Count);

        foreach (var line in order.Lines)
        {
            var evt = await eventRepository.GetByIdAsync(line.EventId, ct)
                ?? throw new NotFoundException(nameof(Event), line.EventId);

            refundable.Add((line, evt));
        }

        order.Cancel(cancelledAt, refundCalculator.CalculateRefund(refundable, cancelledAt));

        // Tickets go back to the pool whatever the events refunded in money.
        foreach (var (line, evt) in refundable)
        {
            evt.ReleaseTickets(line.Quantity);
        }

        await unitOfWork.SaveChangesAsync(ct);
        return order;
    }
}
