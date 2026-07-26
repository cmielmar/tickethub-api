using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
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

        services.AddScoped<IEventService, EventService>();
        services.AddScoped<IOrderService, OrderService>();
        services.AddSingleton(TimeProvider.System);

        return services;
    }
}
