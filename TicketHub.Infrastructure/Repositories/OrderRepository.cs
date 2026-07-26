using Microsoft.EntityFrameworkCore;
using TicketHub.Domain.Entities;
using TicketHub.Domain.Repositories;
using TicketHub.Infrastructure.Persistence;

namespace TicketHub.Infrastructure.Repositories;

public class OrderRepository(TicketHubDbContext dbContext) : IOrderRepository
{
    public Task<Order?> GetByIdAsync(Guid id, CancellationToken ct = default)
        => dbContext.Orders.Include(o => o.Lines).FirstOrDefaultAsync(o => o.Id == id, ct);

    public async Task<PagedResult<Order>> GetForCustomerAsync(
        string customerEmail, int page, int pageSize, CancellationToken ct = default)
    {
        var query = dbContext.Orders.Where(o => o.CustomerEmail == customerEmail);

        var totalCount = await query.CountAsync(ct);

        var items = await query
            .Include(o => o.Lines)
            .OrderByDescending(o => o.CreatedAt)
            .Skip((page - 1) * pageSize)
            .Take(pageSize)
            .ToListAsync(ct);

        return new PagedResult<Order>(items, page, pageSize, totalCount);
    }

    public async Task AddAsync(Order order, CancellationToken ct = default)
        => await dbContext.Orders.AddAsync(order, ct);
}
