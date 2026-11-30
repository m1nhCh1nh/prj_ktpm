using Microsoft.Extensions.Options;

namespace ElectroShop.Api.Modules.Checkout.Strategies;

/// <param name="SubTotal">Tiền hàng (đã gồm dịch vụ Decorator), trước giảm giá.</param>
/// <param name="AmountAfterDiscount">Tiền hàng sau khi trừ voucher, trước VAT.</param>
public sealed record ShippingContext(decimal SubTotal, decimal AmountAfterDiscount);

/// <summary>Strategy: cách tính phí vận chuyển.</summary>
public interface IShippingStrategy
{
    string Code { get; }
    string DisplayName { get; }
    string EstimatedDelivery { get; }
    /// <summary>Phí cơ bản của phương thức (trước khi áp dụng miễn phí).</summary>
    decimal BaseFee { get; }
    /// <summary>Ngưỡng miễn phí vận chuyển (null nếu phương thức này không có miễn phí).</summary>
    decimal? FreeShippingThreshold { get; }
    decimal CalculateFee(ShippingContext context);
}

public sealed class StandardShippingStrategy(IOptions<CheckoutOptions> options) : IShippingStrategy
{
    private readonly CheckoutOptions _options = options.Value;
    public string Code => ShippingMethods.Standard;
    public string DisplayName => "Giao tiêu chuẩn";
    public string EstimatedDelivery => "Dự kiến 3–5 ngày";
    public decimal BaseFee => _options.StandardShippingFee;
    public decimal? FreeShippingThreshold => _options.FreeShippingThreshold;

    public decimal CalculateFee(ShippingContext context) =>
        context.AmountAfterDiscount >= _options.FreeShippingThreshold ? 0m : _options.StandardShippingFee;
}

public sealed class ExpressShippingStrategy(IOptions<CheckoutOptions> options) : IShippingStrategy
{
    private readonly CheckoutOptions _options = options.Value;
    public string Code => ShippingMethods.Express;
    public string DisplayName => "Giao hỏa tốc";
    public string EstimatedDelivery => "Dự kiến trong 24 giờ";
    public decimal BaseFee => _options.ExpressShippingFee;
    public decimal? FreeShippingThreshold => null;

    public decimal CalculateFee(ShippingContext context) => _options.ExpressShippingFee;
}
