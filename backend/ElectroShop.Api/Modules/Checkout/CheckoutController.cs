using System.Security.Claims;
using ElectroShop.Api.Shared.Common;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElectroShop.Api.Modules.Checkout;

[ApiController]
[Route("api/checkout")]
public sealed class CheckoutController(ICheckoutFacade facade) : ControllerBase
{
    /// <summary>Danh sách phương thức vận chuyển/thanh toán và thuế VAT để giao diện hiển thị.</summary>
    [AllowAnonymous, HttpGet("options")]
    [ProducesResponseType(typeof(ApiResponse<CheckoutOptionsDto>), StatusCodes.Status200OK)]
    public IActionResult Options() => Ok(ApiResponse<CheckoutOptionsDto>.Ok(facade.GetOptions()));

    /// <summary>Đồng bộ giá/tồn kho cho giỏ hàng (cả khách chưa đăng nhập). Không xử lý voucher.</summary>
    [AllowAnonymous, HttpPost("cart-lines")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<QuoteLine>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> CartLines([FromBody] CartLinesRequest request, CancellationToken cancellationToken)
    {
        var lines = await facade.PriceLinesAsync(ToInputs(request.Items), cancellationToken);
        return Ok(ApiResponse<IReadOnlyList<QuoteLine>>.Ok(lines));
    }

    /// <summary>Tính tạm tiền hàng, voucher, VAT, phí ship. Voucher sai không làm lỗi cả request.</summary>
    [Authorize, HttpPost("preview")]
    [ProducesResponseType(typeof(ApiResponse<CheckoutQuote>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview([FromBody] CheckoutPreviewRequest request, CancellationToken cancellationToken)
    {
        var quote = await facade.PreviewAsync(
            new CheckoutInput(ToInputs(request.Items), request.VoucherCode, request.ShippingMethod, request.PaymentMethod),
            cancellationToken);
        return Ok(ApiResponse<CheckoutQuote>.Ok(quote));
    }

    /// <summary>Chốt đơn. Gửi header Idempotency-Key (chuỗi ngẫu nhiên mỗi lần thanh toán) để chống tạo đơn trùng.</summary>
    [Authorize, HttpPost("place-order")]
    [ProducesResponseType(typeof(ApiResponse<PlaceOrderResult>), StatusCodes.Status201Created)]
    public async Task<IActionResult> PlaceOrder(
        [FromBody] PlaceOrderRequest request,
        [FromHeader(Name = "Idempotency-Key")] string? idempotencyKey,
        CancellationToken cancellationToken)
    {
        // UserId luôn lấy từ JWT, không bao giờ nhận từ body.
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || userId <= 0)
            return Unauthorized();
        if (idempotencyKey is { Length: > 100 })
            throw new ApiException(400, "Idempotency-Key quá dài.");

        var recipient = new RecipientInfo(request.Recipient.FullName, request.Recipient.Phone, request.Recipient.Province,
            request.Recipient.District, request.Recipient.Ward, request.Recipient.AddressLine, request.Recipient.Note);
        var result = await facade.PlaceOrderAsync(
            userId,
            new CheckoutInput(ToInputs(request.Items), request.VoucherCode, request.ShippingMethod, request.PaymentMethod),
            recipient, request.ExpectedFinalTotal, idempotencyKey, cancellationToken);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<PlaceOrderResult>.Ok(result, "Đặt hàng thành công."));
    }

    /// <summary>Địa chỉ của đơn gần nhất để điền sẵn vào form (null nếu khách chưa đặt đơn nào).</summary>
    [Authorize, HttpGet("last-recipient")]
    [ProducesResponseType(typeof(ApiResponse<RecipientInfo>), StatusCodes.Status200OK)]
    public async Task<IActionResult> LastRecipient(CancellationToken cancellationToken)
    {
        if (!int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var userId) || userId <= 0)
            return Unauthorized();
        var recipient = await facade.GetLastRecipientAsync(userId, cancellationToken);
        return Ok(new ApiResponse<RecipientInfo>(true, recipient));
    }

    private static List<CartLineInput> ToInputs(IEnumerable<CartLineRequest> items) =>
        items.Select(i => new CartLineInput(i.ProductId, i.Quantity, i.AddonSurcharge, i.AddonServicesSummary)).ToList();
}
