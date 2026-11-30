using ElectroShop.Api.Modules.Checkout.Strategies;
using Microsoft.Extensions.Configuration;

namespace ElectroShop.Api.Modules.Checkout.Pricing;

/// <summary>
/// Nguồn thuế VAT. Hiện đọc cùng khóa cấu hình "AppConfig:VatRate" mà AppConfigManager (TV1) dùng,
/// để module Checkout không phải tham chiếu module Catalog. Có thể thay bằng contract chung khi TV1 bổ sung.
/// </summary>
public interface IVatRateProvider { decimal Rate { get; } }

public sealed class ConfigVatRateProvider(IConfiguration configuration) : IVatRateProvider
{
    public decimal Rate
    {
        get
        {
            var rate = configuration.GetValue<decimal?>("AppConfig:VatRate") ?? 0.10m;
            return rate is < 0m or > 1m ? 0.10m : rate;
        }
    }
}

public sealed record PriceBreakdown(
    decimal SubTotal, decimal Discount, decimal TaxableAmount, decimal VatRate, decimal Vat,
    decimal ShippingFee, decimal FinalTotal);

/// <summary>
/// Công thức giá chuẩn của nhóm: giá gốc -> + dịch vụ Decorator (đã nằm trong SubTotal) -> trừ voucher
/// -> cộng VAT -> cộng phí ship. VAT tính trên tiền hàng SAU giảm, KHÔNG tính trên phí ship.
/// </summary>
public sealed class CheckoutPricingCalculator(IVatRateProvider vatRates)
{
    public PriceBreakdown Calculate(decimal subTotal, decimal discount, IShippingStrategy shipping)
    {
        subTotal = Math.Max(subTotal, 0m);
        discount = Math.Clamp(Math.Round(discount, 0, MidpointRounding.AwayFromZero), 0m, subTotal);
        var taxable = subTotal - discount;
        var rate = vatRates.Rate;
        var vat = Math.Round(taxable * rate, 0, MidpointRounding.AwayFromZero);
        var fee = subTotal == 0 ? 0m : shipping.CalculateFee(new ShippingContext(subTotal, taxable));
        return new PriceBreakdown(subTotal, discount, taxable, rate, vat, fee, taxable + vat + fee);
    }
}
