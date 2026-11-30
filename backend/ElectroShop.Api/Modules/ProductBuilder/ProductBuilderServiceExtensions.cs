using ElectroShop.Api.Modules.ProductBuilder.Builder;
using ElectroShop.Api.Modules.ProductBuilder.Factories;
using ElectroShop.Api.Modules.ProductBuilder.Pricing;
using ElectroShop.Api.Shared.Contracts;

namespace ElectroShop.Api.Modules.ProductBuilder;

public static class ProductBuilderServiceExtensions
{
    public static IServiceCollection AddProductBuilderModule(this IServiceCollection services)
    {
        // Factory Method: mỗi nhóm hàng một ConcreteCreator.
        services.AddSingleton<ProductFactory, LaptopFactory>();
        services.AddSingleton<ProductFactory, SmartphoneFactory>();
        services.AddSingleton<ProductFactory, ComponentFactory>();
        services.AddSingleton<ProductFactoryProvider>();

        // Decorator: giá sản phẩm + dịch vụ kèm theo.
        services.AddSingleton<AddonCatalog>();
        services.AddScoped<IProductPricingService, ProductPricingService>();

        // Builder + Director: Builder có trạng thái nên mỗi lần lắp tạo mới.
        services.AddTransient<IPcBuildBuilder, PcBuildBuilder>();
        services.AddTransient<Func<IPcBuildBuilder>>(sp => () => sp.GetRequiredService<IPcBuildBuilder>());
        services.AddSingleton<PcDirector>();
        services.AddScoped<PcPartCatalog>();
        services.AddScoped<PcBuildService>();
        return services;
    }
}
