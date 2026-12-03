using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Modules.Checkout.Payment;
using ElectroShop.Api.Modules.Checkout.Pricing;
using ElectroShop.Api.Modules.Checkout.Strategies;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging.Abstractions;
using Microsoft.Extensions.Options;

namespace ElectroShop.Checkout.Tests;

internal sealed class FakeProducts(params ProductDto[] items) : IProductQueryService
{
    private readonly Dictionary<int, ProductDto> _items = items.ToDictionary(p => p.Id);
    public Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.GetValueOrDefault(id));
    public Task<bool> HasStockAsync(int productId, int quantity, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.TryGetValue(productId, out var p) && p.StockQuantity >= quantity);
    public Task<List<ProductDto>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default) =>
        Task.FromResult(ids.Where(_items.ContainsKey).Select(id => _items[id]).ToList());
    public Task<List<ProductDto>> SearchAsync(int? categoryId, string? query, CancellationToken cancellationToken = default) =>
        Task.FromResult(_items.Values.ToList());
}

internal sealed class FakePipeline : IOrderValidationPipeline
{
    public ValidationResult Result { get; set; } = new(true);
    public List<CheckoutRequest> Seen { get; } = [];
    public Task<ValidationResult> ValidateAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
    {
        Seen.Add(request);
        return Task.FromResult(Result);
    }
}

internal sealed record CreatedOrder(CheckoutRequest Request, decimal SubTotal, decimal Discount, decimal Vat, decimal ShippingFee);

internal sealed class FakeLifecycle : IOrderLifecycleService
{
    public bool FailOnCreate { get; set; }
    public List<CreatedOrder> Created { get; } = [];
    public Task<int> CreatePendingOrderAsync(CheckoutRequest request, decimal subTotal, decimal discount, decimal vat,
        decimal shippingFee, CancellationToken cancellationToken = default)
    {
        if (FailOnCreate) throw new InvalidOperationException("Không thể tạo đơn.");
        Created.Add(new CreatedOrder(request, subTotal, discount, vat, shippingFee));
        return Task.FromResult(500 + Created.Count);
    }
    public Task<bool> TransitionStateAsync(int orderId, string targetState, string? note = null,
        CancellationToken cancellationToken = default) => Task.FromResult(true);
    public Task<bool> TryConfirmSePayPaymentAsync(int orderId, decimal amount, DateTimeOffset transactionDate, string transactionId,
        CancellationToken cancellationToken = default) => Task.FromResult(false);
}

internal sealed class FakeEligibility(bool valid = true) : IVoucherEligibilityService
{
    public Task<ValidationResult> ValidateAsync(string code, decimal subtotal, CancellationToken cancellationToken) =>
        Task.FromResult(valid ? new ValidationResult(true) : new ValidationResult(false, "Voucher không hợp lệ."));
}

internal sealed class MemoryVoucherStore : IVoucherStore
{
    private readonly Dictionary<string, VoucherInfo> _vouchers = [];
    public int Used(string code) => _vouchers[code].UsedCount;
    public void Add(VoucherInfo voucher) => _vouchers[voucher.Code] = voucher;

    public Task<VoucherInfo?> FindAsync(string code, CancellationToken cancellationToken) =>
        Task.FromResult(_vouchers.GetValueOrDefault(code.Trim().ToUpperInvariant()));

    public Task<bool> TryConsumeAsync(int voucherId, CancellationToken cancellationToken)
    {
        var entry = _vouchers.Values.Single(v => v.Id == voucherId);
        if (!entry.IsActive || entry.UsedCount >= entry.UsageLimit) return Task.FromResult(false);
        _vouchers[entry.Code] = entry with { UsedCount = entry.UsedCount + 1 };
        return Task.FromResult(true);
    }

    public Task ReleaseAsync(int voucherId, CancellationToken cancellationToken)
    {
        var entry = _vouchers.Values.Single(v => v.Id == voucherId);
        if (entry.UsedCount > 0) _vouchers[entry.Code] = entry with { UsedCount = entry.UsedCount - 1 };
        return Task.CompletedTask;
    }
}

internal sealed class MemoryRecipientStore : IRecipientStore
{
    public Dictionary<int, RecipientInfo> Saved { get; } = [];
    public bool FailOnSave { get; set; }
    public Task SaveAsync(int orderId, int userId, RecipientInfo recipient, CancellationToken cancellationToken)
    {
        if (FailOnSave) throw new InvalidOperationException("db");
        Saved[orderId] = recipient;
        return Task.CompletedTask;
    }
    public Task<RecipientInfo?> FindLatestAsync(int userId, CancellationToken cancellationToken) =>
        Task.FromResult(Saved.Values.LastOrDefault());
}

internal sealed class FixedVat(decimal rate = 0.10m) : IVatRateProvider { public decimal Rate => rate; }

internal sealed class ThrowingGateway : IPaymentGateway
{
    public string Method => PaymentMethods.VietQr;
    public string DisplayName => "Lỗi";
    public string Description => "";
    public bool IsSimulated => false;
    public Task<PaymentInstruction> CreatePaymentAsync(PaymentRequest request, CancellationToken cancellationToken) =>
        throw new InvalidOperationException("Gateway down");
}

internal sealed class FacadeFixture
{
    public FakePipeline Pipeline { get; } = new();
    public FakeLifecycle Lifecycle { get; } = new();
    public MemoryVoucherStore Vouchers { get; } = new();
    public MemoryRecipientStore Recipients { get; } = new();
    public bool VoucherEligible { get; set; } = true;
    public IPaymentGateway[]? GatewayOverride { get; set; }

    public static ProductDto Laptop(int id = 1, decimal price = 1_000_000m, int stock = 5) =>
        new(id, $"Sản phẩm {id}", "Laptop", price, stock, null);

    public ICheckoutFacade Build(params ProductDto[] products)
    {
        var checkout = Options.Create(new CheckoutOptions());
        var sandbox = Options.Create(new SandboxPaymentOptions());
        IPaymentGateway[] gateways = GatewayOverride ??
        [
            new VnPayAdapter(new VnPaySandboxClient(sandbox), TimeProvider.System),
            new MoMoAdapter(new MoMoSandboxClient(sandbox), TimeProvider.System),
            new VietQrAdapter(new VietQrImageBuilder(), Options.Create(new VietQrOptions()), TimeProvider.System)
        ];
        var vat = new FixedVat();
        return new CheckoutFacade(
            new FakeProducts(products), Pipeline, Lifecycle, new FakeEligibility(VoucherEligible), Vouchers, Recipients,
            new ShippingStrategyResolver([new StandardShippingStrategy(checkout), new ExpressShippingStrategy(checkout)]),
            new DiscountStrategyResolver([new PercentDiscountStrategy(), new FixedAmountDiscountStrategy()]),
            new PaymentGatewayResolver(gateways), new CheckoutPricingCalculator(vat), vat, new CheckoutGate(),
            new MemoryCache(new MemoryCacheOptions()), NullLogger<CheckoutFacade>.Instance);
    }

    public static CheckoutInput Input(
        IReadOnlyList<CartLineInput> items, string? voucher = null,
        string shipping = ShippingMethods.Standard, string? payment = PaymentMethods.VietQr) =>
        new(items, voucher, shipping, payment);

    public static RecipientInfo Recipient(string phone = "0912345678") =>
        new("Nguyễn Văn A", phone, "Đà Nẵng", "Hải Châu", "Hòa Cường", "12 Nguyễn Văn Linh", null);

    public static VoucherInfo Voucher(string code, string type, decimal value, int id = 1, int limit = 10, int used = 0) =>
        new(id, code, type, value, 0m, DateTime.UtcNow.AddDays(30), limit, used, true);
}
