using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork) : IOrderService
{
    public async Task<Order> PlaceOrderAsync(
        string customerEmail, IReadOnlyList<OrderLineItem> lines, CancellationToken ct = default)
    {
        if (string.IsNullOrWhiteSpace(customerEmail))
        {
            throw new DomainValidationException("Customer email is required.");
        }

        if (lines.Count == 0)
        {
            throw new DomainValidationException("An order must contain at least one line.");
        }

        if (lines.Any(line => line.Quantity <= 0))
        {
            throw new DomainValidationException("Line quantities must be greater than zero.");
        }

        var order = new Order
        {
            Id = Guid.NewGuid(),
            CustomerEmail = customerEmail,
            Status = OrderStatus.Placed,
            CreatedAt = DateTimeOffset.UtcNow,
        };

        foreach (var line in lines)
        {
            var evt = await eventRepository.GetByIdAsync(line.EventId, ct)
                ?? throw new NotFoundException(nameof(Event), line.EventId);

            if (evt.TicketsRemaining < line.Quantity)
            {
                throw new ConflictException(
                    $"Only {evt.TicketsRemaining} ticket(s) remaining for '{evt.Name}', but {line.Quantity} were requested.");
            }

            evt.TicketsSold += line.Quantity;

            order.Lines.Add(new OrderLine
            {
                Id = Guid.NewGuid(),
                OrderId = order.Id,
                EventId = evt.Id,
                Quantity = line.Quantity,
                UnitPrice = evt.TicketPrice,
            });
        }

        order.TotalAmount = order.Lines.Sum(line => line.UnitPrice * line.Quantity);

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

        if (order.Status == OrderStatus.Cancelled)
        {
            throw new ConflictException($"Order '{orderId}' has already been cancelled.");
        }

        foreach (var line in order.Lines)
        {
            var evt = await eventRepository.GetByIdAsync(line.EventId, ct)
                ?? throw new NotFoundException(nameof(Event), line.EventId);

            evt.TicketsSold -= line.Quantity;
        }

        order.Status = OrderStatus.Cancelled;
        order.CancelledAt = DateTimeOffset.UtcNow;

        await unitOfWork.SaveChangesAsync(ct);
        return order;
    }
}
