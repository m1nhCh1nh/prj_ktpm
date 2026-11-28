using System.ComponentModel.DataAnnotations;
using System.Security.Claims;
using ElectroShop.Api.Modules.Admin.Data;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Data;
using ElectroShop.Api.Shared.Domain;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Controllers;

public sealed record CategoryWriteRequest([Required, StringLength(100)] string Name, int? ParentCategoryId);
public sealed record UserWriteRequest([Required, StringLength(120)] string FullName,
    [Required, EmailAddress, StringLength(256)] string Email,
    [Required, RegularExpression("^(Admin|Customer)$")] string Role,
    [StringLength(128, MinimumLength = 8)] string? Password, bool IsActive = true);
public sealed record VoucherWriteRequest([Required, RegularExpression("^[A-Za-z0-9_-]{2,50}$")] string Code,
    [Required, RegularExpression("^(Percent|Fixed)$")] string DiscountType,
    decimal Value, decimal MinOrderValue, DateTime ExpiryDate, int UsageLimit, bool IsActive = true);

[ApiController, Route("api/admin"), Authorize(Roles = "Admin")]
public sealed class AdminManagementController(AppDbContext db, IPasswordHasher<User> hasher) : ControllerBase
{
    [HttpGet("categories/manage")]
    public async Task<IActionResult> Categories(CancellationToken ct) => Ok(ApiResponse<object>.Ok(
        await db.Categories.AsNoTracking().OrderBy(c => c.Name).Select(c => new {
            c.Id, c.Name, c.ParentCategoryId, productCount = c.Products.Count, childCount = c.Children.Count }).ToArrayAsync(ct)));

    [HttpPost("categories")]
    public async Task<IActionResult> CreateCategory(CategoryWriteRequest request, CancellationToken ct)
    {
        await CheckCategoryAsync(request, null, ct);
        var category = new Category { Name = request.Name.Trim(), ParentCategoryId = request.ParentCategoryId };
        db.Categories.Add(category); await db.SaveChangesAsync(ct);
        return StatusCode(201, ApiResponse<object>.Ok(new { category.Id }));
    }

    [HttpPut("categories/{id:int}")]
    public async Task<IActionResult> UpdateCategory(int id, CategoryWriteRequest request, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct) ?? throw new ApiException(404, "Không tìm thấy danh mục.");
        await CheckCategoryAsync(request, id, ct);
        category.Name = request.Name.Trim(); category.ParentCategoryId = request.ParentCategoryId;
        await db.SaveChangesAsync(ct); return Ok(ApiResponse<object>.Ok(new { id }));
    }

    [HttpDelete("categories/{id:int}")]
    public async Task<IActionResult> DeleteCategory(int id, CancellationToken ct)
    {
        var category = await db.Categories.FindAsync([id], ct) ?? throw new ApiException(404, "Không tìm thấy danh mục.");
        if (await db.Products.AnyAsync(p => p.CategoryId == id, ct) || await db.Categories.AnyAsync(c => c.ParentCategoryId == id, ct))
            throw new ApiException(409, "Chuyển sản phẩm và danh mục con trước khi xóa danh mục này.");
        db.Categories.Remove(category); await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { id }));
    }

    private async Task CheckCategoryAsync(CategoryWriteRequest request, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Name)) throw new ApiException(400, "Nhập tên danh mục.");
        var all = await db.Categories.AsNoTracking().ToListAsync(ct);
        if (all.Any(c => c.Id != id && c.ParentCategoryId == request.ParentCategoryId && c.Name.Equals(request.Name.Trim(), StringComparison.OrdinalIgnoreCase)))
            throw new ApiException(409, "Tên danh mục đã tồn tại trong cùng cấp.");
        var cursor = request.ParentCategoryId;
        var visited = new HashSet<int>();
        while (cursor is int parentId)
        {
            if (parentId == id || !visited.Add(parentId)) throw new ApiException(400, "Danh mục cha tạo vòng lặp.");
            cursor = (all.SingleOrDefault(c => c.Id == parentId) ?? throw new ApiException(400, "Danh mục cha không tồn tại.")).ParentCategoryId;
        }
    }

    [HttpGet("users")]
    public async Task<IActionResult> Users(CancellationToken ct) => Ok(ApiResponse<object>.Ok(
        await db.Users.AsNoTracking().OrderByDescending(u => u.Id)
            .Select(u => new { u.Id, u.FullName, u.Email, u.Role, u.IsActive, u.CreatedAt }).ToArrayAsync(ct)));

    [HttpPost("users")]
    public async Task<IActionResult> CreateUser(UserWriteRequest request, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.Password)) throw new ApiException(400, "Nhập mật khẩu tối thiểu 8 ký tự.");
        await CheckUserAsync(request, null, ct);
        var user = new User { FullName = request.FullName.Trim(), Email = request.Email.Trim().ToLowerInvariant(),
            Role = request.Role, IsActive = request.IsActive, PasswordHash = "" };
        user.PasswordHash = hasher.HashPassword(user, request.Password);
        db.Users.Add(user); await db.SaveChangesAsync(ct);
        return StatusCode(201, ApiResponse<object>.Ok(new { user.Id }));
    }

    [HttpPut("users/{id:int}")]
    public async Task<IActionResult> UpdateUser(int id, UserWriteRequest request, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct) ?? throw new ApiException(404, "Không tìm thấy tài khoản.");
        await CheckUserAsync(request, id, ct);
        user.FullName = request.FullName.Trim(); user.Email = request.Email.Trim().ToLowerInvariant();
        user.Role = request.Role; user.IsActive = request.IsActive;
        if (!string.IsNullOrEmpty(request.Password)) user.PasswordHash = hasher.HashPassword(user, request.Password);
        await db.SaveChangesAsync(ct); return Ok(ApiResponse<object>.Ok(new { id }));
    }

    [HttpDelete("users/{id:int}")]
    public async Task<IActionResult> DisableUser(int id, CancellationToken ct)
    {
        var user = await db.Users.FindAsync([id], ct) ?? throw new ApiException(404, "Không tìm thấy tài khoản.");
        await CheckUserAsync(new(user.FullName, user.Email, user.Role, null, false), id, ct);
        user.IsActive = false; await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { id }, "Đã khóa tài khoản."));
    }

    private async Task CheckUserAsync(UserWriteRequest request, int? id, CancellationToken ct)
    {
        if (string.IsNullOrWhiteSpace(request.FullName)) throw new ApiException(400, "Nhập họ tên.");
        var email = request.Email.Trim().ToLowerInvariant();
        if (await db.Users.AnyAsync(u => u.Id != id && u.Email == email, ct)) throw new ApiException(409, "Email đã được sử dụng.");
        var actor = int.Parse(User.FindFirstValue(ClaimTypes.NameIdentifier)!);
        if (id == actor && (!request.IsActive || request.Role != "Admin"))
            throw new ApiException(400, "Không thể tự khóa hoặc hạ quyền tài khoản đang đăng nhập.");
    }

    [HttpGet("vouchers")]
    public async Task<IActionResult> Vouchers(CancellationToken ct) => Ok(ApiResponse<object>.Ok(
        await db.Set<AdminVoucher>().AsNoTracking().OrderByDescending(v => v.Id).ToArrayAsync(ct)));

    [HttpPost("vouchers")]
    public async Task<IActionResult> CreateVoucher(VoucherWriteRequest request, CancellationToken ct)
    {
        await CheckVoucherAsync(request, null, 0, ct);
        var voucher = new AdminVoucher { Code = "", DiscountType = "" }; Apply(voucher, request);
        db.Add(voucher); await db.SaveChangesAsync(ct);
        return StatusCode(201, ApiResponse<object>.Ok(new { voucher.Id }));
    }

    [HttpPut("vouchers/{id:int}")]
    public async Task<IActionResult> UpdateVoucher(int id, VoucherWriteRequest request, CancellationToken ct)
    {
        var voucher = await db.Set<AdminVoucher>().FindAsync([id], ct) ?? throw new ApiException(404, "Không tìm thấy voucher.");
        await CheckVoucherAsync(request, id, voucher.UsedCount, ct); Apply(voucher, request);
        await db.SaveChangesAsync(ct); return Ok(ApiResponse<object>.Ok(new { id }));
    }

    [HttpDelete("vouchers/{id:int}")]
    public async Task<IActionResult> DisableVoucher(int id, CancellationToken ct)
    {
        var voucher = await db.Set<AdminVoucher>().FindAsync([id], ct) ?? throw new ApiException(404, "Không tìm thấy voucher.");
        voucher.IsActive = false; await db.SaveChangesAsync(ct);
        return Ok(ApiResponse<object>.Ok(new { id }, "Đã vô hiệu hóa voucher."));
    }

    private async Task CheckVoucherAsync(VoucherWriteRequest request, int? id, int used, CancellationToken ct)
    {
        if (request.Value <= 0 || request.Value > 999999999999.99m || request.MinOrderValue < 0 ||
            request.MinOrderValue > 999999999999.99m || (request.DiscountType == "Percent" && request.Value > 100) ||
            request.UsageLimit <= 0 || request.UsageLimit < used || request.ExpiryDate <= DateTime.UtcNow)
            throw new ApiException(400, "Giá trị, thời hạn hoặc giới hạn sử dụng voucher không hợp lệ.");
        var code = request.Code.Trim().ToUpperInvariant();
        if (await db.Set<AdminVoucher>().AnyAsync(v => v.Id != id && v.Code == code, ct))
            throw new ApiException(409, "Mã voucher đã tồn tại.");
    }
    private static void Apply(AdminVoucher voucher, VoucherWriteRequest request)
    {
        voucher.Code = request.Code.Trim().ToUpperInvariant(); voucher.DiscountType = request.DiscountType;
        voucher.Value = request.Value; voucher.MinOrderValue = request.MinOrderValue; voucher.ExpiryDate = request.ExpiryDate;
        voucher.UsageLimit = request.UsageLimit; voucher.IsActive = request.IsActive;
    }
}
