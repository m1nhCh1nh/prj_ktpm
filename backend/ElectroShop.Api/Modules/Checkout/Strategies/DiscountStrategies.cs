namespace ElectroShop.Api.Modules.Checkout.Strategies;

/// <summary>Strategy: cách tính tiền giảm của voucher theo DiscountType.</summary>
public interface IDiscountStrategy
{
    /// <summary>Khớp với cột Vouchers.DiscountType ("Percent" | "Fixed").</summary>
    string DiscountType { get; }
    /// <summary>Trả về số tiền giảm (đã làm tròn đồng, không vượt quá tiền hàng).</summary>
    decimal Calculate(decimal subTotal, decimal voucherValue);
}

public sealed class PercentDiscountStrategy : IDiscountStrategy
{
    public string DiscountType => "Percent";

    public decimal Calculate(decimal subTotal, decimal voucherValue)
    {
        var percent = Math.Clamp(voucherValue, 0m, 100m);
        var amount = Math.Round(subTotal * percent / 100m, 0, MidpointRounding.AwayFromZero);
        return Math.Clamp(amount, 0m, Math.Max(subTotal, 0m));
    }
}

public sealed class FixedAmountDiscountStrategy : IDiscountStrategy
{
    public string DiscountType => "Fixed";

    public decimal Calculate(decimal subTotal, decimal voucherValue) =>
        Math.Clamp(Math.Round(voucherValue, 0, MidpointRounding.AwayFromZero), 0m, Math.Max(subTotal, 0m));
}
