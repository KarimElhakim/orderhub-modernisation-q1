using Microsoft.Extensions.DependencyInjection;
using OrderHub.Domain;

namespace OrderHub.Infrastructure;

public static class DependencyInjection
{
    public static IServiceCollection AddOrderHubInfrastructure(this IServiceCollection services)
    {
        services.AddSingleton<IClock, SystemClock>();
        return services;
    }

    public static IServiceCollection AddOrderHubFakes(this IServiceCollection services)
    {
        services.AddSingleton<FakeSchoolRepository>();
        services.AddSingleton<ISchoolRepository>(sp => sp.GetRequiredService<FakeSchoolRepository>());

        services.AddSingleton<FakeProductRepository>();
        services.AddSingleton<IProductRepository>(sp => sp.GetRequiredService<FakeProductRepository>());

        services.AddSingleton<FakeStockReservationService>();
        services.AddSingleton<IStockReservationService>(sp => sp.GetRequiredService<FakeStockReservationService>());

        services.AddSingleton<FakePaymentClient>();
        services.AddSingleton<IPaymentClient>(sp => sp.GetRequiredService<FakePaymentClient>());

        services.AddSingleton<FakeConfirmationSender>();
        services.AddSingleton<IConfirmationSender>(sp => sp.GetRequiredService<FakeConfirmationSender>());

        services.AddSingleton<FakeOrderStore>();
        services.AddSingleton<IOrderStore>(sp => sp.GetRequiredService<FakeOrderStore>());

        return services;
    }
}
