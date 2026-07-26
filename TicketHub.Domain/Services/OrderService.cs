using TicketHub.Domain.Entities;
using TicketHub.Domain.Enums;
using TicketHub.Domain.Exceptions;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public class OrderService(
    IOrderRepository orderRepository,
    IEventRepository eventRepository,
    IUnitOfWork unitOfWork,
    TimeProvider timeProvider) : IOrderService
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

        if (lines.Any(l => l.Quantity <= 0))
        {
            throw new DomainValidationException("Line quantities must be greater than zero.");
        }

        return await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var now = timeProvider.GetUtcNow();
            var order = new Order
            {
                Id = Guid.NewGuid(),
                CustomerEmail = customerEmail,
                Status = OrderStatus.Placed,
                CreatedAt = now,
            };

            decimal total = 0;

            // Fetch-for-update serializes concurrent purchases against the same event so two
            // requests can't both read "5 remaining" and oversell past capacity.
            foreach (var line in lines)
            {
                var @event = await eventRepository.GetForUpdateAsync(line.EventId, ct)
                    ?? throw new NotFoundException(nameof(Event), line.EventId);

                if (@event.TicketsRemaining < line.Quantity)
                {
                    throw new ConflictException(
                        $"Only {@event.TicketsRemaining} ticket(s) remaining for '{@event.Name}', but {line.Quantity} were requested.");
                }

                @event.TicketsSold += line.Quantity;

                var lineTotal = @event.TicketPrice * line.Quantity;
                total += lineTotal;

                order.Lines.Add(new OrderLine
                {
                    Id = Guid.NewGuid(),
                    OrderId = order.Id,
                    EventId = @event.Id,
                    Quantity = line.Quantity,
                    UnitPrice = @event.TicketPrice,
                });
            }

            order.TotalAmount = total;

            await orderRepository.AddAsync(order, ct);
            await unitOfWork.SaveChangesAsync(ct);
            return order;
        }, ct);
    }

    public async Task<Order> GetOrderAsync(Guid orderId, CancellationToken ct = default)
        => await orderRepository.GetByIdAsync(orderId, ct)
            ?? throw new NotFoundException(nameof(Order), orderId);

    public Task<PagedResult<Order>> GetOrdersForCustomerAsync(
        string customerEmail, int page, int pageSize, CancellationToken ct = default)
        => orderRepository.GetForCustomerAsync(customerEmail, page, pageSize, ct);

    public async Task<Order> CancelOrderAsync(Guid orderId, CancellationToken ct = default)
    {
        return await unitOfWork.ExecuteInTransactionAsync(async () =>
        {
            var order = await orderRepository.GetByIdAsync(orderId, ct)
                ?? throw new NotFoundException(nameof(Order), orderId);

            if (order.Status == OrderStatus.Cancelled)
            {
                throw new ConflictException($"Order '{orderId}' has already been cancelled.");
            }

            foreach (var line in order.Lines)
            {
                var @event = await eventRepository.GetForUpdateAsync(line.EventId, ct)
                    ?? throw new NotFoundException(nameof(Event), line.EventId);
                @event.TicketsSold -= line.Quantity;
            }

            order.Status = OrderStatus.Cancelled;
            order.CancelledAt = timeProvider.GetUtcNow();

            await unitOfWork.SaveChangesAsync(ct);
            return order;
        }, ct);
    }
}
