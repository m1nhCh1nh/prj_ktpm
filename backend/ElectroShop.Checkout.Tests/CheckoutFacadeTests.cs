using ElectroShop.Api.Modules.Checkout;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using Xunit;

namespace ElectroShop.Checkout.Tests;

public class CheckoutFacadeTests
{
    private static List<CartLineInput> Cart(int productId = 1, int quantity = 2, decimal surcharge = 0, string? addon = null) =>
        [new CartLineInput(productId, quantity, surcharge, addon)];

    [Fact]
    public void Facade_never_depends_on_stock_adjustment()
    {
        var parameters = typeof(CheckoutFacade).GetConstructors().Single().GetParameters();
        Assert.DoesNotContain(parameters, p => typeof(IProductCommandService).IsAssignableFrom(p.ParameterType));
    }

    [Fact]
    public async Task PlaceOrder_uses_server_price_and_ignores_surcharge_without_addon_description()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop(price: 1_000_000m));
        await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(surcharge: 999_999m)), FacadeFixture.Recipient(), null, null, CancellationToken.None);

        var created = Assert.Single(fixture.Lifecycle.Created);
        Assert.Equal(1_000_000m, created.Request.Items[0].UnitPriceAfterDecorator);
        Assert.Equal(2_000_000m, created.SubTotal);
    }

    [Fact]
    public async Task PlaceOrder_accepts_addon_surcharge_when_service_is_described()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop(price: 1_000_000m));
        await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(quantity: 1, surcharge: 200_000m, addon: "Bảo hành 24 tháng")), FacadeFixture.Recipient(), null, null, CancellationToken.None);

        var created = Assert.Single(fixture.Lifecycle.Created);
        Assert.Equal(1_200_000m, created.Request.Items[0].UnitPriceAfterDecorator);
        Assert.Equal("Bảo hành 24 tháng", created.Request.Items[0].AddonServicesSummary);
    }

    [Fact]
    public async Task PlaceOrder_uses_authenticated_user_and_canonical_methods()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop());
        await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(), shipping: "express", payment: "momo"), FacadeFixture.Recipient(), null, null, CancellationToken.None);

        var request = Assert.Single(fixture.Lifecycle.Created).Request;
        Assert.Equal(7, request.UserId);
        Assert.Equal("Express", request.ShippingMethod);
        Assert.Equal("MoMo", request.PaymentMethod);
        Assert.Equal(7, Assert.Single(fixture.Pipeline.Seen).UserId);
    }

    [Fact]
    public async Task PlaceOrder_follows_the_team_price_formula()
    {
        var fixture = new FacadeFixture();
        fixture.Vouchers.Add(FacadeFixture.Voucher("GIAM10", "Percent", 10m));
        var facade = fixture.Build(FacadeFixture.Laptop(price: 1_000_000m));
        var result = await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(), "giam10"), FacadeFixture.Recipient(), null, null, CancellationToken.None);

        var created = Assert.Single(fixture.Lifecycle.Created);
        Assert.Equal(2_000_000m, created.SubTotal);
        Assert.Equal(200_000m, created.Discount);
        Assert.Equal(180_000m, created.Vat);
        Assert.Equal(30_000m, created.ShippingFee);
        Assert.Equal(2_010_000m, result.Quote.FinalTotal);
        Assert.Equal(501, result.OrderId);
        Assert.Equal(1, fixture.Vouchers.Used("GIAM10"));
    }

    [Fact]
    public async Task PlaceOrder_releases_voucher_when_order_creation_fails()
    {
        var fixture = new FacadeFixture();
        fixture.Lifecycle.FailOnCreate = true;
        fixture.Vouchers.Add(FacadeFixture.Voucher("FIX200", "Fixed", 200_000m));
        var facade = fixture.Build(FacadeFixture.Laptop());

        await Assert.ThrowsAsync<InvalidOperationException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(), "FIX200"), FacadeFixture.Recipient(), null, null, CancellationToken.None));
        Assert.Equal(0, fixture.Vouchers.Used("FIX200"));
    }

    [Fact]
    public async Task PlaceOrder_rejects_exhausted_voucher_without_creating_order()
    {
        var fixture = new FacadeFixture();
        fixture.Vouchers.Add(FacadeFixture.Voucher("LAST", "Fixed", 100_000m, limit: 1, used: 1));
        var facade = fixture.Build(FacadeFixture.Laptop());

        var error = await Assert.ThrowsAsync<ApiException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(), "LAST"), FacadeFixture.Recipient(), null, null, CancellationToken.None));
        Assert.Equal(409, error.StatusCode);
        Assert.Empty(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task PlaceOrder_stops_when_validation_pipeline_rejects()
    {
        var fixture = new FacadeFixture();
        fixture.Pipeline.Result = new ValidationResult(false, "Sản phẩm #1 không đủ tồn kho.");
        var facade = fixture.Build(FacadeFixture.Laptop());

        var error = await Assert.ThrowsAsync<ApiException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient(), null, null, CancellationToken.None));
        Assert.Equal(400, error.StatusCode);
        Assert.Contains("tồn kho", error.Message);
        Assert.Empty(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task PlaceOrder_rejects_quantity_above_stock()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop(stock: 1));
        var error = await Assert.ThrowsAsync<ApiException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(quantity: 2)), FacadeFixture.Recipient(), null, null, CancellationToken.None));
        Assert.Equal(409, error.StatusCode);
        Assert.Empty(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task PlaceOrder_rejects_when_total_changed_since_customer_saw_it()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop(price: 1_000_000m));
        var error = await Assert.ThrowsAsync<ApiException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient(), 1_234m, null, CancellationToken.None));
        Assert.Equal(409, error.StatusCode);
        Assert.Empty(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task PlaceOrder_is_idempotent_for_the_same_key()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop());
        var first = await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient(), null, "abc", CancellationToken.None);
        var second = await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient(), null, "abc", CancellationToken.None);

        Assert.Equal(first.OrderId, second.OrderId);
        Assert.Single(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task PlaceOrder_rejects_unknown_payment_method()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop());
        var error = await Assert.ThrowsAsync<ApiException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(), payment: "Bitcoin"), FacadeFixture.Recipient(), null, null, CancellationToken.None));
        Assert.Equal(400, error.StatusCode);
        Assert.Empty(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task PlaceOrder_keeps_the_order_when_payment_instruction_fails()
    {
        var fixture = new FacadeFixture { GatewayOverride = [new ThrowingGateway()] };
        var facade = fixture.Build(FacadeFixture.Laptop());
        var result = await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient(), null, null, CancellationToken.None);

        Assert.Equal("Failed", result.Payment.Status);
        Assert.Single(fixture.Lifecycle.Created);
    }

    [Fact]
    public async Task Preview_with_invalid_voucher_does_not_throw_and_blocks_placing_order()
    {
        var fixture = new FacadeFixture { VoucherEligible = false };
        var facade = fixture.Build(FacadeFixture.Laptop(price: 1_000_000m));
        var quote = await facade.PreviewAsync(FacadeFixture.Input(Cart(), "BAD"), CancellationToken.None);

        Assert.False(quote.Voucher!.Applied);
        Assert.False(quote.CanPlaceOrder);
        Assert.Equal(0m, quote.Discount);
        Assert.Equal(2_000_000m + 200_000m + 30_000m, quote.FinalTotal);
    }

    [Fact]
    public async Task Preview_flags_unavailable_products_and_excludes_them_from_totals()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop(1, 1_000_000m));
        var quote = await facade.PreviewAsync(
            FacadeFixture.Input([new CartLineInput(1, 1, 0, null), new CartLineInput(99, 1, 0, null)]), CancellationToken.None);

        Assert.False(quote.CanPlaceOrder);
        Assert.Equal(1_000_000m, quote.SubTotal);
        Assert.Contains(quote.Lines, l => l.ProductId == 99 && !l.IsAvailable);
    }

    [Fact]
    public async Task PlaceOrder_normalizes_and_saves_recipient_for_the_order()
    {
        var fixture = new FacadeFixture();
        var facade = fixture.Build(FacadeFixture.Laptop());
        var result = await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient("+84 912.345.678"), null, null, CancellationToken.None);

        Assert.Equal("0912345678", result.Recipient.Phone);
        Assert.Equal("0912345678", fixture.Recipients.Saved[result.OrderId].Phone);
    }

    [Fact]
    public async Task PlaceOrder_rejects_invalid_phone_before_creating_anything()
    {
        var fixture = new FacadeFixture();
        fixture.Vouchers.Add(FacadeFixture.Voucher("V1", "Fixed", 1000m));
        var facade = fixture.Build(FacadeFixture.Laptop());
        var error = await Assert.ThrowsAsync<ApiException>(() =>
            facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart(), "V1"), FacadeFixture.Recipient("12345"), null, null, CancellationToken.None));

        Assert.Equal(400, error.StatusCode);
        Assert.Empty(fixture.Lifecycle.Created);
        Assert.Equal(0, fixture.Vouchers.Used("V1"));
    }

    [Fact]
    public async Task PlaceOrder_keeps_order_and_warns_when_recipient_cannot_be_saved()
    {
        var fixture = new FacadeFixture();
        fixture.Recipients.FailOnSave = true;
        var facade = fixture.Build(FacadeFixture.Laptop());
        var result = await facade.PlaceOrderAsync(7, FacadeFixture.Input(Cart()), FacadeFixture.Recipient(), null, null, CancellationToken.None);

        Assert.Single(fixture.Lifecycle.Created);
        Assert.Contains(result.Quote.Warnings, w => w.Contains("địa chỉ giao hàng"));
    }
}
