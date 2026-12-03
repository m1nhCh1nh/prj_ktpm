using ElectroShop.Api.Modules.Checkout.Payment;
using System.ComponentModel.DataAnnotations;

namespace ElectroShop.Api.Modules.Checkout;

public static class ShippingMethods
{
    public const string Standard = "Standard";
    public const string Express = "Express";
}

public static class PaymentMethods
{
    public const string VnPay = "VnPay";
    public const string MoMo = "MoMo";
    public const string VietQr = "VietQr";
    public const string SePay = "SePay";
}

// ---------- Request DTO (JSON camelCase). Không có UserId: luôn lấy từ JWT. ----------

public sealed record CartLineRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [Range(1, 99)] int Quantity,
    [Range(0, 1_000_000_000)] decimal AddonSurcharge = 0,
    [StringLength(300)] string? AddonServicesSummary = null);

public sealed record CartLinesRequest(
    [Required, MinLength(1), MaxLength(100)] List<CartLineRequest> Items);

public sealed record CheckoutPreviewRequest(
    [Required, MinLength(1), MaxLength(100)] List<CartLineRequest> Items,
    [StringLength(50)] string? VoucherCode,
    [Required, StringLength(20)] string ShippingMethod = ShippingMethods.Standard,
    [StringLength(20)] string? PaymentMethod = null);

public sealed record PlaceOrderRequest(
    [Required, MinLength(1), MaxLength(100)] List<CartLineRequest> Items,
    [StringLength(50)] string? VoucherCode,
    [Required, StringLength(20)] string ShippingMethod,
    [Required, StringLength(20)] string PaymentMethod,
    [Required] RecipientRequest Recipient,
    decimal? ExpectedFinalTotal = null);

/// <summary>Thông tin người nhận hàng. Kiểm tra chi tiết (SĐT, độ dài) nằm ở RecipientValidator.</summary>
public sealed record RecipientRequest(
    [Required, StringLength(100)] string FullName,
    [Required, StringLength(20)] string Phone,
    [Required, StringLength(100)] string Province,
    [Required, StringLength(100)] string District,
    [Required, StringLength(100)] string Ward,
    [Required, StringLength(200)] string AddressLine,
    [StringLength(300)] string? Note = null);

// ---------- Mô hình nghiệp vụ nội bộ ----------

public sealed record CartLineInput(int ProductId, int Quantity, decimal AddonSurcharge, string? AddonServicesSummary);

public sealed record CheckoutInput(
    IReadOnlyList<CartLineInput> Items, string? VoucherCode, string ShippingMethod, string? PaymentMethod);

// ---------- Response DTO ----------

public sealed record QuoteLine(
    int ProductId, string Name, string? ImageUrl, int Quantity,
    decimal UnitPrice, decimal BasePrice, decimal AddonSurcharge, string? AddonServicesSummary,
    decimal LineTotal, int StockQuantity, bool IsAvailable, string? Warning);

public sealed record VoucherQuote(
    string Code, bool Applied, string? Message, string? DiscountType, decimal? Value, decimal DiscountAmount);

public sealed record CheckoutQuote(
    IReadOnlyList<QuoteLine> Lines,
    decimal SubTotal, decimal Discount, decimal TaxableAmount,
    decimal VatRate, decimal Vat,
    string ShippingMethod, string ShippingLabel, string EstimatedDelivery,
    decimal ShippingFee, bool FreeShipping,
    decimal FinalTotal,
    VoucherQuote? Voucher, IReadOnlyList<string> Warnings, bool CanPlaceOrder);

public sealed record RecipientInfo(
    string FullName, string Phone, string Province, string District, string Ward, string AddressLine, string? Note);

public sealed record PlaceOrderResult(int OrderId, CheckoutQuote Quote, PaymentInstruction Payment, RecipientInfo Recipient);

public sealed record ShippingOptionDto(
    string Code, string Label, string EstimatedDelivery, decimal Fee, decimal? FreeShippingThreshold);

public sealed record PaymentOptionDto(string Method, string Label, string Description, bool IsSimulated);

public sealed record CheckoutOptionsDto(
    IReadOnlyList<ShippingOptionDto> Shipping, IReadOnlyList<PaymentOptionDto> Payment, decimal VatRate);
