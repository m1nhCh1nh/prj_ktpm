using System.Text.RegularExpressions;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.Admin;

public sealed class LocalProductImageMigrationService(
    AppDbContext db,
    IProductImageStorage imageStorage,
    ProductCacheVersion cache,
    IWebHostEnvironment environment) : IProductImageMigrationService
{
    private static readonly Regex LocalMediaUrl = new(@"^/media/[A-Za-z0-9/_\-.]+$", RegexOptions.Compiled);

    public async Task<LocalProductImageMigrationResult> MigrateAsync(CancellationToken cancellationToken)
    {
        var imageUrls = await db.Products.AsNoTracking()
            .Where(product => product.ImageUrl != null && product.ImageUrl.StartsWith("/media/"))
            .Select(product => product.ImageUrl!)
            .Distinct()
            .ToListAsync(cancellationToken);

        var webRoot = Path.GetFullPath(environment.WebRootPath ??
            Path.Combine(environment.ContentRootPath, "wwwroot"));
        var mediaRoot = Path.GetFullPath(Path.Combine(webRoot, "media"));
        var mediaPrefix = mediaRoot.EndsWith(Path.DirectorySeparatorChar)
            ? mediaRoot
            : mediaRoot + Path.DirectorySeparatorChar;
        var uploadedImages = 0;
        var updatedProducts = 0;

        try
        {
            foreach (var imageUrl in imageUrls)
            {
                if (!LocalMediaUrl.IsMatch(imageUrl) || imageUrl.Contains("..", StringComparison.Ordinal))
                    throw new ApiException(400, "Không thể di chuyển đường dẫn ảnh local không hợp lệ.");

                var filePath = Path.GetFullPath(Path.Combine(webRoot,
                    imageUrl.TrimStart('/').Replace('/', Path.DirectorySeparatorChar)));
                if (!filePath.StartsWith(mediaPrefix, StringComparison.OrdinalIgnoreCase))
                    throw new ApiException(400, "Đường dẫn ảnh nằm ngoài thư mục media.");
                if (!File.Exists(filePath))
                    throw new ApiException(409, $"Không tìm thấy file ảnh local: {Path.GetFileName(filePath)}.");

                await using var stream = File.OpenRead(filePath);
                var cloudinaryUrl = await imageStorage.UploadAsync(stream, Path.GetFileName(filePath), cancellationToken);
                var affected = await db.Products
                    .Where(product => product.ImageUrl == imageUrl)
                    .ExecuteUpdateAsync(update => update.SetProperty(product => product.ImageUrl, cloudinaryUrl),
                        cancellationToken);
                if (affected == 0)
                    throw new ApiException(409, "Sản phẩm đã thay đổi trong lúc di chuyển ảnh. Hãy chạy lại để kiểm tra.");

                uploadedImages++;
                updatedProducts += affected;
            }
        }
        finally
        {
            if (updatedProducts > 0) cache.Invalidate();
        }

        return new LocalProductImageMigrationResult(uploadedImages, updatedProducts);
    }
}
