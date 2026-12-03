using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Modules.Admin;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using SkiaSharp;

namespace ElectroShop.Api.Controllers;

[ApiController, Route("api/admin/assets"), Authorize(Roles = "Admin")]
public sealed class AdminAssetsController(
    IProductImageStorage imageStorage,
    IProductImageMigrationService imageMigration) : ControllerBase
{
    private const int MaxBytes = 6 * 1024 * 1024;

    [HttpPost("products"), Consumes("multipart/form-data")]
    [RequestSizeLimit(MaxBytes + 65536), RequestFormLimits(MultipartBodyLengthLimit = MaxBytes)]
    public async Task<IActionResult> UploadProductImage(IFormFile file, CancellationToken ct)
    {
        if (file.Length == 0 || file.Length > MaxBytes)
            throw new ApiException(400, "Chọn ảnh có dung lượng từ 1 byte đến 6 MB.");
        var extension = Path.GetExtension(file.FileName).ToLowerInvariant();
        if (extension is not (".jpg" or ".jpeg" or ".png" or ".webp"))
            throw new ApiException(400, "Chỉ hỗ trợ ảnh JPG, PNG hoặc WebP.");
        using var input = new MemoryStream();
        await file.CopyToAsync(input, ct);
        using var encoded = SKData.CreateCopy(input.ToArray());
        using var codec = SKCodec.Create(encoded);
        if (codec is null || codec.EncodedFormat is not (SKEncodedImageFormat.Jpeg or SKEncodedImageFormat.Png or SKEncodedImageFormat.Webp))
            throw new ApiException(400, "Nội dung file không phải ảnh JPG, PNG hoặc WebP hợp lệ.");
        var info = codec.Info;
        if (info.Width < 32 || info.Height < 32 || info.Width > 12000 || info.Height > 12000 ||
            (long)info.Width * info.Height > 40_000_000)
                throw new ApiException(400, "Ảnh không hợp lệ hoặc độ phân giải quá lớn (tối đa 40 megapixel).");
        ct.ThrowIfCancellationRequested();
        using var bitmap = new SKBitmap(new SKImageInfo(info.Width, info.Height, SKColorType.Rgba8888, SKAlphaType.Premul));
        var result = codec.GetPixels(bitmap.Info, bitmap.GetPixels());
        if (result != SKCodecResult.Success) throw new ApiException(400, "File ảnh bị hỏng hoặc không đọc được.");
        var swap = codec.EncodedOrigin is SKEncodedOrigin.LeftTop or SKEncodedOrigin.RightTop or SKEncodedOrigin.RightBottom or SKEncodedOrigin.LeftBottom;
        var orientedWidth = swap ? info.Height : info.Width;
        var orientedHeight = swap ? info.Width : info.Height;
        var scale = Math.Min(1d, 1600d / Math.Max(orientedWidth, orientedHeight));
        var width = Math.Max(1, (int)Math.Round(orientedWidth * scale));
        var height = Math.Max(1, (int)Math.Round(orientedHeight * scale));
        using var surface = SKSurface.Create(new SKImageInfo(width, height));
        var canvas = surface.Canvas;
        canvas.Clear(SKColors.Transparent); canvas.Scale((float)scale);
        switch (codec.EncodedOrigin)
        {
            case SKEncodedOrigin.TopRight: canvas.Translate(info.Width, 0); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.BottomRight: canvas.Translate(info.Width, info.Height); canvas.RotateDegrees(180); break;
            case SKEncodedOrigin.BottomLeft: canvas.Translate(0, info.Height); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.LeftTop: canvas.RotateDegrees(90); canvas.Scale(1, -1); break;
            case SKEncodedOrigin.RightTop: canvas.Translate(info.Height, 0); canvas.RotateDegrees(90); break;
            case SKEncodedOrigin.RightBottom: canvas.Translate(info.Height, info.Width); canvas.RotateDegrees(90); canvas.Scale(-1, 1); break;
            case SKEncodedOrigin.LeftBottom: canvas.Translate(0, info.Width); canvas.RotateDegrees(-90); break;
        }
        using var paint = new SKPaint { IsAntialias = true };
        canvas.DrawBitmap(bitmap, 0, 0, paint);
        using var image = surface.Snapshot();
        using var output = image.Encode(SKEncodedImageFormat.Webp, 88);
        if (output is null) throw new ApiException(400, "Không thể xử lý ảnh này.");
        var bytes = output.ToArray();
        using var stream = new MemoryStream(bytes, writable: false);
        var imageUrl = await imageStorage.UploadAsync(stream, "product.webp", ct);
        return StatusCode(201, ApiResponse<object>.Ok(new {
            imageUrl, width, height, size = bytes.Length
        }, "Đã tải ảnh lên."));
    }

    /// <summary>Di chuyển ảnh sản phẩm đang lưu local lên Cloudinary sau khi xác nhận.</summary>
    [HttpPost("products/migrate-local")]
    [ProducesResponseType(typeof(ApiResponse<LocalProductImageMigrationResult>), StatusCodes.Status200OK)]
    [ProducesResponseType(StatusCodes.Status400BadRequest)]
    [ProducesResponseType(StatusCodes.Status409Conflict)]
    [ProducesResponseType(StatusCodes.Status502BadGateway)]
    [ProducesResponseType(StatusCodes.Status503ServiceUnavailable)]
    public async Task<IActionResult> MigrateLocalProductImages(
        [FromBody] MigrateLocalProductImagesRequest request,
        CancellationToken ct)
    {
        if (!request.Confirm)
            throw new ApiException(400, "Đặt confirm thành true để bắt đầu di chuyển ảnh.");

        var result = await imageMigration.MigrateAsync(ct);
        return Ok(ApiResponse<LocalProductImageMigrationResult>.Ok(result, "Đã di chuyển ảnh local lên Cloudinary."));
    }
}
