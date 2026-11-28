using System.Text.Json;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using ElectroShop.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.Admin;

public sealed class ProductCommandService(AppDbContext db, ProductCacheVersion cache, IWebHostEnvironment environment) : IProductCommandService
{
    public async Task<int> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default)
    {
        // TV2 can replace this construction through its factory when integrated.
        return await CreateAsync(new ProductWriteRequest(request.Name, $"SP-{Guid.NewGuid():N}",
            request.ProductType, request.BasePrice, request.StockQuantity, request.CategoryId,
            request.SpecsJson, null), cancellationToken);
    }

    public async Task<int> CreateAsync(ProductWriteRequest request, CancellationToken ct)
    {
        await ValidateAsync(request, null, ct);
        var product = new Product { Name = request.Name.Trim(), Sku = request.Sku.Trim().ToUpperInvariant(),
            ProductType = request.ProductType };
        Apply(product, request);
        db.Products.Add(product);
        await SaveAsync(ct);
        return product.Id;
    }

    public async Task UpdateAsync(int id, ProductWriteRequest request, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct)
            ?? throw new ApiException(404, "Không tìm thấy sản phẩm.");
        await ValidateAsync(request, id, ct);
        Apply(product, request);
        await SaveAsync(ct);
    }

    public async Task DeleteAsync(int id, CancellationToken ct)
    {
        var product = await db.Products.FindAsync([id], ct)
            ?? throw new ApiException(404, "Không tìm thấy sản phẩm.");
        product.IsActive = false; // Preserve references from order items.
        await SaveAsync(ct);
    }

    public async Task<bool> AdjustStockAsync(int productId, int delta, CancellationToken cancellationToken = default)
    {
        // Atomic update, called only by TV4's InventoryUpdateObserver in the real order flow.
        var changed = await db.Products.Where(p => p.Id == productId &&
            (long)p.StockQuantity + delta >= 0 && (long)p.StockQuantity + delta <= int.MaxValue)
            .ExecuteUpdateAsync(setters => setters.SetProperty(p => p.StockQuantity,
                p => (int)((long)p.StockQuantity + delta)), cancellationToken);
        if (changed > 0) cache.Invalidate();
        return changed > 0;
    }

    private async Task ValidateAsync(ProductWriteRequest request, int? id, CancellationToken ct)
    {
        var errors = new List<System.ComponentModel.DataAnnotations.ValidationResult>();
        if (!System.ComponentModel.DataAnnotations.Validator.TryValidateObject(request,
            new(request), errors, true) || string.IsNullOrWhiteSpace(request.Name) || request.Name.Length > 200 ||
            string.IsNullOrWhiteSpace(request.Sku) || request.Sku.Length > 64 ||
            request.BasePrice < 0.01m || request.BasePrice > 999999999999.99m || request.StockQuantity < 0 ||
            request.ProductType is not ("Laptop" or "Phone" or "Component") ||
            request.SpecsJson?.Length > 20000 || request.ImageUrl?.Length > 2000)
            throw new ApiException(400, "Thông tin sản phẩm không hợp lệ.");
        if (decimal.Round(request.BasePrice, 2) != request.BasePrice)
            throw new ApiException(400, "Giá sản phẩm chỉ có tối đa 2 chữ số thập phân.");
        if (!System.Text.RegularExpressions.Regex.IsMatch(request.Sku.Trim(), @"^[A-Za-z0-9._-]+$"))
            throw new ApiException(400, "SKU chỉ gồm chữ, số, dấu chấm, gạch ngang hoặc gạch dưới.");
        if (!await db.Categories.AnyAsync(c => c.Id == request.CategoryId, ct))
            throw new ApiException(400, "Danh mục không tồn tại.");
        var sku = request.Sku.Trim().ToUpperInvariant();
        if (await db.Products.AnyAsync(p => p.Id != id && p.Sku == sku, ct))
            throw new ApiException(409, "SKU đã được sử dụng.");
        if (!string.IsNullOrWhiteSpace(request.ImageUrl))
        {
            var local = request.ImageUrl.StartsWith("/media/", StringComparison.Ordinal) &&
                !request.ImageUrl.Contains("..") &&
                System.Text.RegularExpressions.Regex.IsMatch(request.ImageUrl, @"^/media/[A-Za-z0-9/_\-.]+$");
            if (local)
            {
                var root = environment.WebRootPath ?? Path.Combine(environment.ContentRootPath, "wwwroot");
                if (!File.Exists(Path.Combine(root, request.ImageUrl.TrimStart('/'))))
                    throw new ApiException(400, "Ảnh local không tồn tại. Vui lòng tải ảnh lên lại.");
            }
            else if (!Uri.TryCreate(request.ImageUrl, UriKind.Absolute, out var image) ||
                (image.Scheme != "https" && image.Scheme != "http"))
                throw new ApiException(400, "Ảnh không hợp lệ. Hãy chọn file ảnh để tải lên.");
        }
        if (!string.IsNullOrWhiteSpace(request.SpecsJson))
        {
            try {
                using var json = JsonDocument.Parse(request.SpecsJson);
                if (json.RootElement.ValueKind != JsonValueKind.Object)
                    throw new ApiException(400, "Thông số kỹ thuật phải là đối tượng JSON.");
            }
            catch (JsonException) { throw new ApiException(400, "Thông số kỹ thuật phải là JSON hợp lệ."); }
        }
    }

    private static void Apply(Product product, ProductWriteRequest r)
    {
        product.Name = r.Name.Trim(); product.Sku = r.Sku.Trim().ToUpperInvariant();
        product.ProductType = r.ProductType; product.BasePrice = r.BasePrice;
        product.StockQuantity = r.StockQuantity; product.CategoryId = r.CategoryId;
        product.SpecsJson = r.SpecsJson; product.ImageUrl = r.ImageUrl; product.IsActive = r.IsActive;
    }

    private async Task SaveAsync(CancellationToken ct)
    {
        try { await db.SaveChangesAsync(ct); }
        catch (DbUpdateException ex) when (ex.InnerException is Microsoft.Data.Sqlite.SqliteException { SqliteErrorCode: 19 })
        { throw new ApiException(409, "Dữ liệu trùng hoặc tham chiếu không hợp lệ."); }
        cache.Invalidate();
    }
}
