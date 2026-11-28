using ElectroShop.Api.Modules.Admin;
using ElectroShop.Api.Modules.Admin.Reports;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Controllers;

[ApiController, Route("api/admin"), Authorize(Roles = "Admin")]
public sealed class AdminController(AppDbContext db, ProductCommandService products,
    IAdminOrderQueryService orders, IOrderLifecycleService lifecycle) : ControllerBase
{
    [HttpGet("products")]
    public async Task<IActionResult> Products(string? q, string? productType, bool? isActive, int? categoryId, int page = 1, int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        CheckPage(page, pageSize);
        var query = db.Products.AsNoTracking();
        if (!string.IsNullOrWhiteSpace(q)) query = query.Where(p => p.Name.Contains(q.Trim()) || p.Sku.Contains(q.Trim()));
        if (!string.IsNullOrWhiteSpace(productType)) query = query.Where(p => p.ProductType == productType);
        if (isActive is not null) query = query.Where(p => p.IsActive == isActive);
        if (categoryId is not null) query = query.Where(p => p.CategoryId == categoryId);
        var total = await query.CountAsync(cancellationToken);
        var items = await query.OrderByDescending(p => p.Id).Skip((page - 1) * pageSize).Take(pageSize)
            .Select(p => new AdminProductDto(p.Id, p.Name, p.Sku, p.ProductType, p.BasePrice, p.StockQuantity,
                p.CategoryId, p.Category!.Name, p.SpecsJson, p.ImageUrl, p.IsActive)).ToListAsync(cancellationToken);
        return Ok(ApiResponse<PageResult<AdminProductDto>>.Ok(new(items, total, page, pageSize)));
    }

    [HttpGet("products/{id:int}")]
    public async Task<IActionResult> Product(int id, CancellationToken ct)
    {
        var p = await db.Products.AsNoTracking().Include(p => p.Category).SingleOrDefaultAsync(p => p.Id == id, ct)
            ?? throw new ApiException(404, "Không tìm thấy sản phẩm.");
        return Ok(ApiResponse<AdminProductDto>.Ok(new(p.Id, p.Name, p.Sku, p.ProductType, p.BasePrice,
            p.StockQuantity, p.CategoryId, p.Category!.Name, p.SpecsJson, p.ImageUrl, p.IsActive)));
    }

    [HttpGet("categories")]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(ApiResponse<object>.Ok(
        await db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new { c.Id, c.Name }).ToListAsync(ct)));

    [HttpPost("products")]
    public async Task<IActionResult> CreateProduct(ProductWriteRequest request, CancellationToken ct)
    {
        var id = await products.CreateAsync(request, ct);
        return CreatedAtAction(nameof(Product), new { id }, ApiResponse<object>.Ok(new { id }, "Đã thêm sản phẩm."));
    }

    [HttpPut("products/{id:int}")]
    public async Task<IActionResult> UpdateProduct(int id, ProductWriteRequest request, CancellationToken ct)
    { await products.UpdateAsync(id, request, ct); return Ok(ApiResponse<object>.Ok(new { id }, "Đã lưu sản phẩm.")); }

    [HttpDelete("products/{id:int}")]
    public async Task<IActionResult> DeleteProduct(int id, CancellationToken ct)
    { await products.DeleteAsync(id, ct); return Ok(ApiResponse<object>.Ok(new { id }, "Đã ngừng bán sản phẩm.")); }

    [HttpGet("dashboard")]
    public async Task<IActionResult> Dashboard(DateTime? from, DateTime? to, CancellationToken ct)
    {
        var period = ReportPeriod.Create(from, to);
        var all = await orders.GetOrdersAsync(ct);
        var filtered = all.Where(o => o.CreatedAt >= period.From && o.CreatedAt < period.To).ToArray();
        return Ok(ApiResponse<object>.Ok(new {
            isDemo = orders.IsDemo, from = period.From, to = period.To.AddDays(-1),
            revenue = filtered.Where(o => o.Status == "Delivered").Sum(o => o.FinalTotal),
            orderCount = filtered.Length, pendingOrders = all.Count(o => o.Status == "Pending"),
            productCount = await db.Products.CountAsync(p => p.IsActive, ct),
            lowStockProducts = await db.Products.CountAsync(p => p.IsActive && p.StockQuantity <= 5, ct),
            dailyRevenue = filtered.Where(o => o.Status == "Delivered").GroupBy(o => o.CreatedAt.Date)
                .OrderBy(g => g.Key).Select(g => new { date = g.Key, revenue = g.Sum(o => o.FinalTotal) }),
            dailyActivity = filtered.GroupBy(o => o.CreatedAt.Date).OrderBy(g => g.Key)
                .Select(g => new { date = g.Key, revenue = g.Where(o => o.Status == "Delivered").Sum(o => o.FinalTotal), orders = g.Count(), pending = g.Count(o => o.Status == "Pending") }),
            productCategories = await db.Products.Where(p => p.IsActive).GroupBy(p => p.Category!.Name)
                .Select(g => new { name = g.Key, count = g.Count() }).ToListAsync(ct),
            statusCounts = filtered.GroupBy(o => o.Status).Select(g => new { status = g.Key, count = g.Count() }),
            recentOrders = all.Take(5)
        }));
    }

    [HttpGet("orders")]
    public async Task<IActionResult> Orders(string? q, string? status, int page = 1, int pageSize = 10,
        CancellationToken cancellationToken = default)
    {
        CheckPage(page, pageSize);
        var data = (await orders.GetOrdersAsync(cancellationToken)).AsEnumerable();
        if (!string.IsNullOrWhiteSpace(q)) data = data.Where(o => o.OrderCode.Contains(q, StringComparison.OrdinalIgnoreCase) ||
            o.CustomerName.Contains(q, StringComparison.OrdinalIgnoreCase));
        if (!string.IsNullOrWhiteSpace(status)) data = data.Where(o => o.Status == status);
        var filtered = data.OrderByDescending(o => o.CreatedAt).ToArray();
        return Ok(ApiResponse<object>.Ok(new { orders.IsDemo,
            items = filtered.Skip((page - 1) * pageSize).Take(pageSize), total = filtered.Length, page, pageSize }));
    }

    [HttpGet("orders/{id:int}")]
    public async Task<IActionResult> Order(int id, CancellationToken ct) => Ok(ApiResponse<AdminOrderDto>.Ok(
        (await orders.GetOrdersAsync(ct)).SingleOrDefault(o => o.Id == id) ?? throw new ApiException(404, "Không tìm thấy đơn hàng.")));

    [HttpPatch("orders/{id:int}/state")]
    public async Task<IActionResult> ChangeState(int id, StateChangeRequest request, CancellationToken ct)
    {
        if (!await lifecycle.TransitionStateAsync(id, request.TargetState, request.Note, ct))
            throw new ApiException(400, "Không thể chuyển trạng thái đơn hàng.");
        return Ok(ApiResponse<object>.Ok(new { id }, "Đã cập nhật trạng thái."));
    }

    [HttpPost("orders/validate")]
    public async Task<IActionResult> ValidateOrder(CheckoutRequest request, [FromServices] IOrderValidationPipeline pipeline, CancellationToken ct)
        => Ok(ApiResponse<ElectroShop.Api.Shared.Contracts.ValidationResult>.Ok(await pipeline.ValidateAsync(request, ct)));

    [HttpGet("reports/export")]
    public async Task<IActionResult> Export(string format, DateTime? from, DateTime? to,
        [FromServices] ExcelReportExporter excel, [FromServices] PdfReportExporter pdf, CancellationToken ct)
    {
        ReportExporterBase exporter = format.ToLowerInvariant() switch {
            "excel" => excel, "pdf" => pdf, _ => throw new ApiException(400, "Định dạng phải là excel hoặc pdf.") };
        var result = await exporter.ExportAsync(ReportPeriod.Create(from, to), ct);
        return File(new MemoryStream(result.Bytes), result.ContentType, result.FileName);
    }

    private static void CheckPage(int page, int pageSize)
    {
        if (page < 1 || page > 100000 || pageSize < 1 || pageSize > 100)
            throw new ApiException(400, "Phân trang không hợp lệ (page >= 1, pageSize từ 1 đến 100).");
    }
}
