using Microsoft.Extensions.DependencyInjection;

namespace OrderHub.Application;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderHubApplication(this IServiceCollection services)
    {
        services.AddScoped<IPricingService, PricingService>();
        services.AddScoped<IOrderProcessor, OrderProcessor>();
        return services;
    }
}
