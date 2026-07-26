using TicketHub.Domain.Entities;
using TicketHub.Domain.Repositories;

namespace TicketHub.Domain.Services;

public interface IOrderService
{
    Task<Order> PlaceOrderAsync(string customerEmail, IReadOnlyList<OrderLineItem> lines, CancellationToken ct = default);

    Task<Order> GetOrderAsync(Guid orderId, CancellationToken ct = default);

    Task<PagedResult<Order>> GetOrdersForCustomerAsync(
        string customerEmail, int page, int pageSize, CancellationToken ct = default);

    Task<Order> CancelOrderAsync(Guid orderId, CancellationToken ct = default);
}
