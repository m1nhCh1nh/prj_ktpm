using ElectroShop.Api.Shared.Contracts;
using Microsoft.Extensions.DependencyInjection.Extensions;

namespace ElectroShop.Api.Modules.OrderTracking;

public static class OrderTrackingServiceExtensions
{
    public static IServiceCollection AddOrderTrackingModule(this IServiceCollection services)
    {
        services.AddHttpContextAccessor();
        services.RemoveAll<IOrderLifecycleService>();
        services.AddScoped<OrderLifecycleService>();
        services.AddScoped<IOrderLifecycleService>(sp => sp.GetRequiredService<OrderLifecycleService>());
        services.AddScoped<OrderQueries>();
        services.AddScoped<IAdminOrderQueryService, AdminOrderQueryService>();
        services.AddScoped<OrderTrackingDataSeeder>();
        services.AddSingleton<IOrderState, PendingState>();
        services.AddSingleton<IOrderState, ConfirmedState>();
        services.AddSingleton<IOrderState, ShippingState>();
        services.AddSingleton<IOrderState, DeliveredState>();
        services.AddSingleton<IOrderState, CancelledState>();
        services.AddSingleton<OrderStateRegistry>();
        services.AddScoped<IOrderObserver, InventoryUpdateObserver>();
        services.AddScoped<IOrderObserver, OrderHistoryObserver>();
        services.AddScoped<IOrderObserver, EmailNotificationObserver>();
        return services;
    }
}
