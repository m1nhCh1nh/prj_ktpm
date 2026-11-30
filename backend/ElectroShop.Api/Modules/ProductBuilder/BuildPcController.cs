using System.Security.Claims;
using ElectroShop.Api.Modules.ProductBuilder.Builder;
using ElectroShop.Api.Modules.ProductBuilder.Factories;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ElectroShop.Api.Modules.ProductBuilder;

[ApiController]
[Route("api/build-pc")]
public sealed class BuildPcController(PcBuildService builds) : ControllerBase
{
    /// <summary>Các bước lắp ráp theo thứ tự của PcDirector.</summary>
    [AllowAnonymous, HttpGet("slots")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PcBuildSlotDto>>), StatusCodes.Status200OK)]
    public IActionResult Slots() => Ok(ApiResponse<IReadOnlyList<PcBuildSlotDto>>.Ok(PcBuildService.Slots));

    /// <summary>Linh kiện của một bước (cpu, mainboard, ram, vga, psu, storage, case, cooler) kèm thông số tương thích.</summary>
    [AllowAnonymous, HttpGet("parts")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<PcPartDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Parts([FromQuery] string slot, [FromQuery] string? q, CancellationToken ct)
    {
        if (!SlotInfo.TryParse(slot, out var parsed))
            throw new ApiException(StatusCodes.Status400BadRequest, "Bước lắp ráp không hợp lệ.");
        if (q?.Length > 100) throw new ApiException(StatusCodes.Status400BadRequest, "Từ khóa tối đa 100 ký tự.");
        return Ok(ApiResponse<IReadOnlyList<PcPartDto>>.Ok(await builds.GetPartsAsync(parsed, q, ct)));
    }

    /// <summary>Tính tổng tiền và kiểm tra tương thích. Giá luôn lấy từ server.</summary>
    [AllowAnonymous, HttpPost("preview")]
    [ProducesResponseType(typeof(ApiResponse<PcBuildPreviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Preview([FromBody] PcBuildSelectionRequest selection, CancellationToken ct) =>
        Ok(ApiResponse<PcBuildPreviewDto>.Ok(await builds.PreviewAsync(selection, ct)));

    /// <summary>Gợi ý cấu hình rẻ nhất tương thích: office (văn phòng) hoặc gaming.</summary>
    [AllowAnonymous, HttpGet("suggest")]
    [ProducesResponseType(typeof(ApiResponse<PcBuildPreviewDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Suggest([FromQuery] string profile, CancellationToken ct)
    {
        if (!Enum.TryParse<PcBuildProfile>(profile, ignoreCase: true, out var parsed) || !Enum.IsDefined(parsed))
            throw new ApiException(StatusCodes.Status400BadRequest, "Nhu cầu không hợp lệ (office hoặc gaming).");
        return Ok(ApiResponse<PcBuildPreviewDto>.Ok(await builds.SuggestAsync(parsed, ct)));
    }

    [Authorize, HttpGet("builds")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<SavedPcBuildDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> MyBuilds(CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<SavedPcBuildDto>>.Ok(await builds.ListAsync(CurrentUserId(), ct)));

    [Authorize, HttpPost("builds")]
    [ProducesResponseType(typeof(ApiResponse<SavedPcBuildDto>), StatusCodes.Status201Created)]
    public async Task<IActionResult> Save([FromBody] SavePcBuildRequest request, CancellationToken ct)
    {
        var saved = await builds.SaveAsync(CurrentUserId(), request, ct);
        return StatusCode(StatusCodes.Status201Created, ApiResponse<SavedPcBuildDto>.Ok(saved, "Đã lưu cấu hình."));
    }

    [Authorize, HttpDelete("builds/{id:int}")]
    [ProducesResponseType(StatusCodes.Status204NoContent)]
    public async Task<IActionResult> Delete(int id, CancellationToken ct) =>
        await builds.DeleteAsync(CurrentUserId(), id, ct)
            ? NoContent()
            : throw new ApiException(StatusCodes.Status404NotFound, "Không tìm thấy cấu hình.");

    private int CurrentUserId() =>
        int.TryParse(User.FindFirstValue(ClaimTypes.NameIdentifier), out var id)
            ? id : throw new ApiException(StatusCodes.Status401Unauthorized, "Phiên đăng nhập không hợp lệ.");
}

/// <summary>Widget dịch vụ kèm theo ở trang chi tiết sản phẩm (Decorator).</summary>
[ApiController]
[Route("api/product-addons")]
public sealed class ProductAddonsController(IProductPricingService pricing) : ControllerBase
{
    [AllowAnonymous, HttpGet("{productId:int}")]
    [ProducesResponseType(typeof(ApiResponse<IReadOnlyList<AddonOptionDto>>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Options(int productId, CancellationToken ct) =>
        Ok(ApiResponse<IReadOnlyList<AddonOptionDto>>.Ok(await pricing.GetAvailableAddonsAsync(productId, ct)));

    [AllowAnonymous, HttpPost("quote")]
    [ProducesResponseType(typeof(ApiResponse<ProductPriceQuoteDto>), StatusCodes.Status200OK)]
    public async Task<IActionResult> Quote([FromBody] AddonQuoteRequest request, CancellationToken ct)
    {
        var quote = await pricing.QuoteAsync(request.ProductId, request.AddonCodes ?? [], ct)
            ?? throw new ApiException(StatusCodes.Status404NotFound, "Không tìm thấy sản phẩm.");
        return Ok(ApiResponse<ProductPriceQuoteDto>.Ok(quote));
    }
}
