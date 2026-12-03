using ElectroShop.Api.Modules.Checkout.Payment;
using ElectroShop.Api.Modules.Checkout.Pricing;
using ElectroShop.Api.Modules.Checkout.Strategies;

namespace ElectroShop.Api.Modules.Checkout;

public static class CheckoutServiceExtensions
{
    public static IServiceCollection AddCheckoutModule(this IServiceCollection services, IConfiguration configuration)
    {
        services.Configure<CheckoutOptions>(configuration.GetSection("Checkout"));
        services.Configure<VietQrOptions>(configuration.GetSection("Payment:VietQr"));
        services.Configure<SePayOptions>(configuration.GetSection("Payment:SePay"));
        services.Configure<SandboxPaymentOptions>(configuration.GetSection("Payment:Sandbox"));
        services.AddMemoryCache();
        services.AddSingleton(TimeProvider.System);

        // Strategy: vận chuyển + giảm giá
        services.AddSingleton<IShippingStrategy, StandardShippingStrategy>();
        services.AddSingleton<IShippingStrategy, ExpressShippingStrategy>();
        services.AddSingleton<IDiscountStrategy, PercentDiscountStrategy>();
        services.AddSingleton<IDiscountStrategy, FixedAmountDiscountStrategy>();
        services.AddSingleton<ShippingStrategyResolver>();
        services.AddSingleton<DiscountStrategyResolver>();

        // Adapter: cổng thanh toán
        services.AddSingleton<VnPaySandboxClient>();
        services.AddSingleton<MoMoSandboxClient>();
        services.AddSingleton<VietQrImageBuilder>();
        services.AddSingleton<IPaymentGateway, VnPayAdapter>();
        services.AddSingleton<IPaymentGateway, MoMoAdapter>();
        var sePay = configuration.GetSection("Payment:SePay").Get<SePayOptions>() ?? new SePayOptions();
        if (sePay.Enabled)
        {
            var vietQr = configuration.GetSection("Payment:VietQr").Get<VietQrOptions>() ?? new VietQrOptions();
            if (string.IsNullOrWhiteSpace(sePay.WebhookApiKey) || string.IsNullOrWhiteSpace(sePay.AccountNumber))
                throw new InvalidOperationException(
                    "Payment:SePay:WebhookApiKey and Payment:SePay:AccountNumber are required when SePay is enabled.");
            var qrAccountNumber = string.IsNullOrWhiteSpace(sePay.VirtualAccountNumber)
                ? sePay.AccountNumber
                : sePay.VirtualAccountNumber;
            if (!qrAccountNumber.Trim().Equals(vietQr.AccountNo.Trim(), StringComparison.Ordinal))
                throw new InvalidOperationException(
                    "Payment:VietQr:AccountNo must match the configured SePay account or virtual account.");

            services.AddSingleton<IPaymentGateway, SePayAdapter>();
        }
        else
        {
            services.AddSingleton<IPaymentGateway, VietQrAdapter>();
        }
        services.AddSingleton<PaymentGatewayResolver>();

        // Facade và phụ trợ
        services.AddSingleton<IVatRateProvider, ConfigVatRateProvider>();
        services.AddSingleton<CheckoutPricingCalculator>();
        services.AddSingleton<CheckoutGate>();
        services.AddScoped<IVoucherStore, VoucherStore>();
        services.AddScoped<IRecipientStore, RecipientStore>();
        services.AddScoped<ICheckoutFacade, CheckoutFacade>();
        return services;
    }
}
