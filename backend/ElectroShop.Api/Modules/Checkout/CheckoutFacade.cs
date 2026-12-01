using ElectroShop.Api.Modules.Checkout.Payment;
using ElectroShop.Api.Modules.Checkout.Pricing;
using ElectroShop.Api.Modules.Checkout.Strategies;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using ValidationResult = ElectroShop.Api.Shared.Contracts.ValidationResult;

namespace ElectroShop.Api.Modules.Checkout;

public interface ICheckoutFacade
{
    Task<IReadOnlyList<QuoteLine>> PriceLinesAsync(IReadOnlyList<CartLineInput> lines, CancellationToken cancellationToken);
    Task<CheckoutQuote> PreviewAsync(CheckoutInput input, CancellationToken cancellationToken);
    Task<PlaceOrderResult> PlaceOrderAsync(
        int userId, CheckoutInput input, RecipientInfo recipient, decimal? expectedFinalTotal, string? idempotencyKey,
        CancellationToken cancellationToken);
    Task<RecipientInfo?> GetLastRecipientAsync(int userId, CancellationToken cancellationToken);
    CheckoutOptionsDto GetOptions();
}

/// <summary>
/// Facade: gom validate (TV5) -> tính giá chuẩn (Strategy) -> tạo đơn Pending (TV4) -> khởi tạo thanh toán (Adapter).
/// QUY TẮC: Facade KHÔNG trừ kho. Việc trừ/hoàn kho chỉ do InventoryUpdateObserver của TV4 thực hiện.
/// Giá luôn lấy từ máy chủ (IProductQueryService); client chỉ được gửi phụ phí dịch vụ kèm mô tả.
/// </summary>
public sealed class CheckoutFacade(
    IProductQueryService products,
    IOrderValidationPipeline validationPipeline,
    IOrderLifecycleService orders,
    IVoucherEligibilityService voucherEligibility,
    IVoucherStore vouchers,
    IRecipientStore recipients,
    ShippingStrategyResolver shippingStrategies,
    DiscountStrategyResolver discountStrategies,
    PaymentGatewayResolver paymentGateways,
    CheckoutPricingCalculator pricing,
    IVatRateProvider vatRates,
    CheckoutGate gate,
    IMemoryCache cache,
    ILogger<CheckoutFacade> logger) : ICheckoutFacade
{
    private static readonly TimeSpan IdempotencyWindow = TimeSpan.FromMinutes(10);

    public CheckoutOptionsDto GetOptions() => new(
        shippingStrategies.All.Select(s => new ShippingOptionDto(
            s.Code, s.DisplayName, s.EstimatedDelivery, s.BaseFee, s.FreeShippingThreshold)).ToList(),
        paymentGateways.All.Select(g => new PaymentOptionDto(g.Method, g.DisplayName, g.Description, g.IsSimulated)).ToList(),
        vatRates.Rate);

    public async Task<IReadOnlyList<QuoteLine>> PriceLinesAsync(
        IReadOnlyList<CartLineInput> lines, CancellationToken cancellationToken)
    {
        var catalog = (await products.GetByIdsAsync(lines.Select(l => l.ProductId).Distinct(), cancellationToken))
            .ToDictionary(p => p.Id);
        var requested = lines.GroupBy(l => l.ProductId).ToDictionary(g => g.Key, g => g.Sum(l => (long)l.Quantity));

        return lines.Select(line =>
        {
            if (!catalog.TryGetValue(line.ProductId, out var product))
                return new QuoteLine(line.ProductId, "Sản phẩm không còn được bán", null, line.Quantity,
                    0m, 0m, 0m, null, 0m, 0, false, "Sản phẩm không tồn tại hoặc đã ngừng bán.");

            // Giá gốc do server quyết định. Phụ phí dịch vụ (Decorator) chỉ được chấp nhận khi có mô tả dịch vụ kèm theo.
            var hasAddon = !string.IsNullOrWhiteSpace(line.AddonServicesSummary);
            var surcharge = hasAddon ? Math.Max(line.AddonSurcharge, 0m) : 0m;
            var unitPrice = product.BasePrice + surcharge;
            var stockProblem = requested[line.ProductId] > product.StockQuantity;
            var warning = !stockProblem ? null
                : product.StockQuantity <= 0 ? "Sản phẩm đã hết hàng."
                : $"Chỉ còn {product.StockQuantity} sản phẩm trong kho.";
            return new QuoteLine(product.Id, product.Name, product.ImageUrl, line.Quantity, unitPrice,
                product.BasePrice, surcharge, hasAddon ? line.AddonServicesSummary!.Trim() : null,
                unitPrice * line.Quantity, product.StockQuantity, !stockProblem, warning);
        }).ToList();
    }

    public Task<CheckoutQuote> PreviewAsync(CheckoutInput input, CancellationToken cancellationToken) =>
        BuildQuoteAsync(input, cancellationToken);

    public Task<RecipientInfo?> GetLastRecipientAsync(int userId, CancellationToken cancellationToken) =>
        recipients.FindLatestAsync(userId, cancellationToken);

    public async Task<PlaceOrderResult> PlaceOrderAsync(
        int userId, CheckoutInput input, RecipientInfo recipientInput, decimal? expectedFinalTotal, string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        if (userId <= 0) throw new ApiException(401, "Bạn cần đăng nhập để đặt hàng.");
        var recipient = RecipientValidator.NormalizeAndValidate(recipientInput);
        var gateway = paymentGateways.Resolve(input.PaymentMethod);

        using var _ = await gate.EnterAsync(userId, cancellationToken);
        var cacheKey = string.IsNullOrWhiteSpace(idempotencyKey) ? null : $"checkout:idem:{userId}:{idempotencyKey.Trim()}";
        if (cacheKey is not null && cache.TryGetValue(cacheKey, out PlaceOrderResult? previous) && previous is not null)
            return previous;

        var quote = await BuildQuoteAsync(input, cancellationToken);
        if (quote.Lines.Any(l => !l.IsAvailable))
            throw new ApiException(409, quote.Lines.First(l => !l.IsAvailable).Warning ?? "Giỏ hàng có sản phẩm không khả dụng.");
        if (quote.Voucher is { Applied: false } rejected)
            throw new ApiException(400, rejected.Message ?? "Voucher không hợp lệ.");
        if (!quote.CanPlaceOrder)
            throw new ApiException(400, "Giỏ hàng không hợp lệ.");
        if (expectedFinalTotal is { } expected && expected != quote.FinalTotal)
            throw new ApiException(409, $"Giá đơn hàng đã thay đổi thành {quote.FinalTotal:N0}đ. Vui lòng kiểm tra lại trước khi đặt.");

        var request = new CheckoutRequest(
            userId,
            quote.Lines.Select(l => new CartItemDto(l.ProductId, l.Quantity, l.UnitPrice, l.AddonServicesSummary)).ToList(),
            quote.Voucher?.Code, quote.ShippingMethod, gateway.Method);

        // Chuỗi validate của TV5 (AuthCheck -> StockCheck -> VoucherCheck). Chỉ KIỂM TRA tồn kho, không trừ.
        ValidationResult validation = await validationPipeline.ValidateAsync(request, cancellationToken);
        if (!validation.IsValid)
            throw new ApiException(400, validation.ErrorMessage ?? "Đơn hàng không hợp lệ.");

        VoucherInfo? voucher = null;
        if (quote.Voucher is { Applied: true } applied)
        {
            voucher = await vouchers.FindAsync(applied.Code, cancellationToken)
                ?? throw new ApiException(409, "Voucher không còn khả dụng. Vui lòng bỏ mã và thử lại.");
        }
        if (voucher is not null && !await vouchers.TryConsumeAsync(voucher.Id, cancellationToken))
            throw new ApiException(409, "Voucher vừa hết lượt sử dụng. Vui lòng bỏ mã và thử lại.");

        int orderId;
        try
        {
            orderId = await orders.CreatePendingOrderAsync(
                request, quote.SubTotal, quote.Discount, quote.Vat, quote.ShippingFee, cancellationToken);
        }
        catch (Exception ex)
        {
            if (voucher is not null) await vouchers.ReleaseAsync(voucher.Id, CancellationToken.None);
            // Module TV4 ném lỗi nghiệp vụ riêng (OrderRuleException). Không tham chiếu chéo module nên nhận diện theo tên.
            if (ex is not (ApiException or OperationCanceledException) && ex.GetType().Name.EndsWith("RuleException", StringComparison.Ordinal))
                throw new ApiException(400, ex.Message);
            throw;
        }

        PaymentInstruction payment;
        try
        {
            payment = await gateway.CreatePaymentAsync(
                new PaymentRequest(orderId, quote.FinalTotal, $"Thanh toán đơn hàng DH{orderId}"), cancellationToken);
        }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            // Đơn đã được tạo hợp lệ; không rollback để tránh lệch dữ liệu. Khách có thể hủy hoặc thanh toán lại từ trang Đơn hàng.
            logger.LogError(ex, "Không tạo được hướng dẫn thanh toán {Method} cho đơn {OrderId}", gateway.Method, orderId);
            payment = new PaymentInstruction(gateway.Method, "Simulated", "Failed", gateway.IsSimulated, $"ERR{orderId}",
                quote.FinalTotal, $"Đơn #{orderId} đã được tạo nhưng chưa tạo được hướng dẫn thanh toán. Vui lòng liên hệ cửa hàng hoặc xem lại trong mục Đơn hàng.",
                null, null, null, null);
        }

        // Địa chỉ giao hàng lưu riêng theo mã đơn. Nếu lưu lỗi, đơn vẫn hợp lệ nên chỉ cảnh báo để cửa hàng liên hệ khách.
        try { await recipients.SaveAsync(orderId, userId, recipient, cancellationToken); }
        catch (Exception ex) when (ex is not OperationCanceledException)
        {
            logger.LogError(ex, "Không lưu được địa chỉ giao hàng của đơn {OrderId}", orderId);
            quote = quote with { Warnings = [.. quote.Warnings, "Chưa lưu được địa chỉ giao hàng, cửa hàng sẽ liên hệ bạn qua số điện thoại để xác nhận."] };
        }

        var result = new PlaceOrderResult(orderId, quote, payment, recipient);
        if (cacheKey is not null) cache.Set(cacheKey, result, IdempotencyWindow);
        return result;
    }

    // ---------- Nội bộ ----------

    private async Task<CheckoutQuote> BuildQuoteAsync(CheckoutInput input, CancellationToken cancellationToken)
    {
        if (input.Items is not { Count: > 0 }) throw new ApiException(400, "Giỏ hàng đang trống.");
        var shipping = shippingStrategies.Resolve(input.ShippingMethod);
        var lines = await PriceLinesAsync(input.Items, cancellationToken);
        var warnings = lines.Where(l => l.Warning is not null).Select(l => $"{l.Name}: {l.Warning}").ToList();

        var available = lines.Where(l => l.IsAvailable).ToList();
        var subTotal = available.Sum(l => l.LineTotal);

        var voucher = await EvaluateVoucherAsync(input.VoucherCode, available, subTotal, cancellationToken);
        if (voucher is { Applied: false, Message: not null }) warnings.Add(voucher.Message);

        var price = pricing.Calculate(subTotal, voucher?.DiscountAmount ?? 0m, shipping);
        var canPlace = available.Count == lines.Count && lines.Count > 0 && voucher is not { Applied: false };
        return new CheckoutQuote(lines, price.SubTotal, price.Discount, price.TaxableAmount, price.VatRate, price.Vat,
            shipping.Code, shipping.DisplayName, shipping.EstimatedDelivery, price.ShippingFee,
            price.ShippingFee == 0 && subTotal > 0, price.FinalTotal, voucher, warnings, canPlace);
    }

    private async Task<VoucherQuote?> EvaluateVoucherAsync(
        string? rawCode, IReadOnlyList<QuoteLine> available, decimal subTotal, CancellationToken cancellationToken)
    {
        var code = rawCode?.Trim().ToUpperInvariant();
        if (string.IsNullOrEmpty(code)) return null;

        // Điều kiện áp dụng dùng GIÁ GỐC tại server, giống VoucherCheckHandler của TV5, để hai nơi luôn cho cùng kết quả.
        var baseSubTotal = available.Sum(l => l.BasePrice * l.Quantity);
        var eligibility = await voucherEligibility.ValidateAsync(code, baseSubTotal, cancellationToken);
        if (!eligibility.IsValid)
            return new VoucherQuote(code, false, eligibility.ErrorMessage ?? "Voucher không hợp lệ.", null, null, 0m);

        var info = await vouchers.FindAsync(code, cancellationToken);
        var strategy = info is null ? null : discountStrategies.TryResolve(info.DiscountType);
        if (info is null || strategy is null)
            return new VoucherQuote(code, false, "Voucher không hợp lệ.", null, null, 0m);

        var discount = strategy.Calculate(subTotal, info.Value);
        return new VoucherQuote(info.Code, true, null, info.DiscountType, info.Value, discount);
    }
}
