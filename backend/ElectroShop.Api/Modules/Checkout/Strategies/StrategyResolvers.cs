using ElectroShop.Api.Shared.Common;

namespace ElectroShop.Api.Modules.Checkout.Strategies;

public sealed class ShippingStrategyResolver(IEnumerable<IShippingStrategy> strategies)
{
    private readonly IReadOnlyList<IShippingStrategy> _strategies = strategies.ToList();
    public IReadOnlyList<IShippingStrategy> All => _strategies;

    public IShippingStrategy Resolve(string? code) =>
        _strategies.FirstOrDefault(s => s.Code.Equals(code?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ApiException(400, "Phương thức vận chuyển không hợp lệ.");
}

public sealed class DiscountStrategyResolver(IEnumerable<IDiscountStrategy> strategies)
{
    private readonly IReadOnlyList<IDiscountStrategy> _strategies = strategies.ToList();

    public IDiscountStrategy? TryResolve(string? discountType) =>
        _strategies.FirstOrDefault(s => s.DiscountType.Equals(discountType?.Trim(), StringComparison.OrdinalIgnoreCase));
}
