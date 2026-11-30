using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Modules.Checkout.Pricing;
using ElectroShop.Api.Modules.Checkout.Strategies;
using Microsoft.Extensions.Options;
using Xunit;

namespace ElectroShop.Checkout.Tests;

public class ShippingStrategyTests
{
    private static readonly IOptions<CheckoutOptions> Options = Microsoft.Extensions.Options.Options.Create(new CheckoutOptions());

    [Fact]
    public void Standard_charges_fee_below_threshold() =>
        Assert.Equal(30_000m, new StandardShippingStrategy(Options).CalculateFee(new ShippingContext(1_000_000m, 1_000_000m)));

    [Fact]
    public void Standard_free_shipping_uses_amount_after_discount()
    {
        var strategy = new StandardShippingStrategy(Options);
        Assert.Equal(30_000m, strategy.CalculateFee(new ShippingContext(5_500_000m, 4_900_000m)));
        Assert.Equal(0m, strategy.CalculateFee(new ShippingContext(5_000_000m, 5_000_000m)));
    }

    [Fact]
    public void Express_is_flat_even_for_large_orders() =>
        Assert.Equal(60_000m, new ExpressShippingStrategy(Options).CalculateFee(new ShippingContext(50_000_000m, 50_000_000m)));
}

public class DiscountStrategyTests
{
    [Fact]
    public void Percent_rounds_to_whole_dong() =>
        Assert.Equal(123_457m, new PercentDiscountStrategy().Calculate(1_234_567m, 10m));

    [Fact]
    public void Percent_never_exceeds_subtotal() =>
        Assert.Equal(1_000_000m, new PercentDiscountStrategy().Calculate(1_000_000m, 150m));

    [Fact]
    public void Fixed_is_capped_by_subtotal()
    {
        var strategy = new FixedAmountDiscountStrategy();
        Assert.Equal(200_000m, strategy.Calculate(1_000_000m, 200_000m));
        Assert.Equal(150_000m, strategy.Calculate(150_000m, 200_000m));
    }
}

public class PricingCalculatorTests
{
    private static readonly IOptions<CheckoutOptions> Options = Microsoft.Extensions.Options.Options.Create(new CheckoutOptions());

    [Fact]
    public void Applies_discount_then_vat_then_shipping_and_vat_excludes_shipping()
    {
        var result = new CheckoutPricingCalculator(new FixedVat()).Calculate(
            1_000_000m, 100_000m, new StandardShippingStrategy(Options));
        Assert.Equal(900_000m, result.TaxableAmount);
        Assert.Equal(90_000m, result.Vat);
        Assert.Equal(30_000m, result.ShippingFee);
        Assert.Equal(1_020_000m, result.FinalTotal);
    }

    [Fact]
    public void Free_standard_shipping_when_discounted_amount_reaches_threshold()
    {
        var result = new CheckoutPricingCalculator(new FixedVat()).Calculate(
            10_000_000m, 1_000_000m, new StandardShippingStrategy(Options));
        Assert.Equal(0m, result.ShippingFee);
        Assert.Equal(9_900_000m, result.FinalTotal);
    }

    [Fact]
    public void Discount_is_clamped_to_subtotal()
    {
        var result = new CheckoutPricingCalculator(new FixedVat()).Calculate(
            100_000m, 999_999m, new ExpressShippingStrategy(Options));
        Assert.Equal(100_000m, result.Discount);
        Assert.Equal(0m, result.Vat);
        Assert.Equal(60_000m, result.FinalTotal);
    }
}
