using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using TicketHub.Domain.Refunds;
using TicketHub.Domain.Repositories;
using TicketHub.Domain.Services;
using TicketHub.Infrastructure.Persistence;
using TicketHub.Infrastructure.Repositories;

namespace TicketHub.Infrastructure;

public static class ServiceExtensions
{
    public static IServiceCollection AddTicketHubInfrastructure(
        this IServiceCollection services, IConfiguration configuration)
    {
        services.AddDbContext<TicketHubDbContext>(options =>
            options.UseNpgsql(configuration.GetConnectionString("TicketHubDb")));

        services.AddScoped<IEventRepository, EventRepository>();
        services.AddScoped<IOrderRepository, OrderRepository>();
        services.AddScoped<IUnitOfWork, UnitOfWork>();

        // Registering every policy under the same interface and letting RefundCalculator take
        // IEnumerable<IRefundPolicy> keeps this portable: multiple registrations and IEnumerable
        // injection work in any mainstream container, unlike keyed services. Adding a policy
        // means adding a class and one line here — no switch anywhere else changes.
        // Singleton because the policies are stateless; see RefundCalculator.
        services.AddSingleton<IRefundPolicy, FullRefundPolicy>();
        services.AddSingleton<IRefundPolicy, TieredRefundPolicy>();
        services.AddSingleton<IRefundPolicy, NonRefundablePolicy>();
        services.AddSingleton<IRefundCalculator, RefundCalculator>();

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IOrderService, OrderService>();

        return services;
    }
}
