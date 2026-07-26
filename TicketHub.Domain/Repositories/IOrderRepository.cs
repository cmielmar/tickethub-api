using TicketHub.Domain.Entities;

namespace TicketHub.Domain.Repositories;

public interface IOrderRepository
{
    Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default);

    Task<PagedResult<Order>> GetForCustomerAsync(
        string customerEmail, int page, int pageSize, CancellationToken ct = default);

    Task AddAsync(Order order, CancellationToken ct = default);
}
