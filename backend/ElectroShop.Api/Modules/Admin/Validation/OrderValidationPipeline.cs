using System.Security.Claims;
using ElectroShop.Api.Shared.Contracts;
using ValidationResult = ElectroShop.Api.Shared.Contracts.ValidationResult;

namespace ElectroShop.Api.Modules.Admin.Validation;

public abstract class OrderValidationHandler
{
    private OrderValidationHandler? _next;
    public OrderValidationHandler SetNext(OrderValidationHandler next) { _next = next; return next; }
    public async Task<ValidationResult> HandleAsync(CheckoutRequest request, CancellationToken ct)
    {
        var result = await CheckAsync(request, ct);
        return !result.IsValid || _next is null ? result : await _next.HandleAsync(request, ct);
    }
    protected abstract Task<ValidationResult> CheckAsync(CheckoutRequest request, CancellationToken ct);
}

public sealed class AuthCheckHandler(IHttpContextAccessor context) : OrderValidationHandler
{
    protected override Task<ValidationResult> CheckAsync(CheckoutRequest request, CancellationToken ct)
    {
        var principal = context.HttpContext?.User;
        var valid = principal?.Identity?.IsAuthenticated == true &&
            int.TryParse(principal.FindFirstValue(ClaimTypes.NameIdentifier), out var id) && id == request.UserId;
        return Task.FromResult(new ValidationResult(valid, valid ? null : "Thông tin người đặt hàng không hợp lệ."));
    }
}

public sealed class StockCheckHandler(IProductQueryService products) : OrderValidationHandler
{
    protected override async Task<ValidationResult> CheckAsync(CheckoutRequest request, CancellationToken ct)
    {
        if (request.Items is not { Count: > 0 and <= 100 } ||
            request.Items.Any(i => i.ProductId <= 0 || i.Quantity <= 0))
            return new(false, "Giỏ hàng không hợp lệ.");
        foreach (var group in request.Items.GroupBy(i => i.ProductId))
        {
            var quantity = group.Sum(i => (long)i.Quantity);
            if (quantity > int.MaxValue || !await products.HasStockAsync(group.Key, (int)quantity, ct))
                return new(false, $"Sản phẩm #{group.Key} không đủ tồn kho hoặc đã ngừng bán.");
        }
        return new(true);
    }
}

public sealed class VoucherCheckHandler(IProductQueryService products, IVoucherEligibilityService vouchers)
    : OrderValidationHandler
{
    protected override async Task<ValidationResult> CheckAsync(CheckoutRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.VoucherCode)) return new(true);
        var items = await products.GetByIdsAsync(request.Items.Select(i => i.ProductId), ct);
        // Never accept client-provided prices for voucher eligibility.
        var prices = items.ToDictionary(p => p.Id, p => p.BasePrice);
        decimal subtotal = 0;
        foreach (var item in request.Items)
        {
            if (!prices.TryGetValue(item.ProductId, out var price)) return new(false, "Sản phẩm không tồn tại.");
            subtotal += price * item.Quantity;
        }
        return await vouchers.ValidateAsync(request.VoucherCode.Trim(), subtotal, ct);
    }
}

public sealed class OrderValidationPipeline : IOrderValidationPipeline
{
    private readonly AuthCheckHandler _first;
    public OrderValidationPipeline(AuthCheckHandler auth, StockCheckHandler stock, VoucherCheckHandler voucher)
    { _first = auth; auth.SetNext(stock).SetNext(voucher); }
    public Task<ValidationResult> ValidateAsync(CheckoutRequest request, CancellationToken cancellationToken = default)
        => _first.HandleAsync(request, cancellationToken);
}
