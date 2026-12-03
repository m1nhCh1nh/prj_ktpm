using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Modules.Checkout.Payment;
using ElectroShop.Api.Shared.Common;
using Microsoft.Extensions.Options;
using Xunit;

namespace ElectroShop.Checkout.Tests;

public class PaymentAdapterTests
{
    private static readonly PaymentRequest Request = new(42, 1_020_000m, "Thanh toán đơn hàng DH42");

    [Fact]
    public async Task VietQr_builds_real_qr_url_for_configured_account()
    {
        var gateway = new VietQrAdapter(new VietQrImageBuilder(), Options.Create(new VietQrOptions()), TimeProvider.System);
        var result = await gateway.CreatePaymentAsync(Request, CancellationToken.None);
        Assert.False(gateway.IsSimulated);
        Assert.Equal("QrImage", result.Kind);
        Assert.Equal("AwaitingPayment", result.Status);
        Assert.Contains("970422-0963653813-compact2.png", result.QrImageUrl!);
        Assert.Contains("amount=1020000", result.QrImageUrl!);
        Assert.Contains("ELECTROSHOP%20DH42", result.QrImageUrl!);
        Assert.Equal("ELECTROSHOP DH42", result.TransferNote);
        Assert.Equal("TRUONG DINH VINH TRONG", result.Bank!.AccountName);
    }

    [Fact]
    public async Task SePay_adapter_builds_qr_with_order_reference_for_auto_reconciliation()
    {
        var gateway = new SePayAdapter(new VietQrImageBuilder(), Options.Create(new VietQrOptions()), TimeProvider.System);
        var result = await gateway.CreatePaymentAsync(Request, CancellationToken.None);
        Assert.False(gateway.IsSimulated);
        Assert.Equal("SePay", result.Method);
        Assert.Equal("QrImage", result.Kind);
        Assert.Equal("SEP42", result.Reference);
        Assert.Equal("ELECTROSHOP DH42", result.TransferNote);
        Assert.Contains("amount=1020000", result.QrImageUrl!);
    }

    [Fact]
    public async Task VnPay_adapter_returns_simulated_unified_instruction()
    {
        var gateway = new VnPayAdapter(new VnPaySandboxClient(Options.Create(new SandboxPaymentOptions())), TimeProvider.System);
        var result = await gateway.CreatePaymentAsync(Request, CancellationToken.None);
        Assert.True(result.IsSimulated);
        Assert.Equal("Simulated", result.Kind);
        Assert.StartsWith("VNP42", result.Reference);
        Assert.Null(result.QrImageUrl);
    }

    [Fact]
    public async Task MoMo_adapter_returns_simulated_unified_instruction()
    {
        var gateway = new MoMoAdapter(new MoMoSandboxClient(Options.Create(new SandboxPaymentOptions())), TimeProvider.System);
        var result = await gateway.CreatePaymentAsync(Request, CancellationToken.None);
        Assert.True(result.IsSimulated);
        Assert.StartsWith("MM42", result.Reference);
    }

    [Fact]
    public async Task Provider_rejection_is_reported_as_bad_gateway()
    {
        var gateway = new VnPayAdapter(new VnPaySandboxClient(Options.Create(new SandboxPaymentOptions())), TimeProvider.System);
        var error = await Assert.ThrowsAsync<ApiException>(() =>
            gateway.CreatePaymentAsync(Request with { Amount = 0m }, CancellationToken.None));
        Assert.Equal(502, error.StatusCode);
    }

    [Fact]
    public void Resolver_rejects_unknown_method()
    {
        var resolver = new PaymentGatewayResolver([]);
        var error = Assert.Throws<ApiException>(() => resolver.Resolve("Bitcoin"));
        Assert.Equal(400, error.StatusCode);
    }
}
