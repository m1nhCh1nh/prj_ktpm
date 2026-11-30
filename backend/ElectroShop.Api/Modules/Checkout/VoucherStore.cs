using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.Checkout;

public sealed class VoucherRow
{
    public int Id { get; set; }
    public string Code { get; set; } = "";
    public string DiscountType { get; set; } = "";
    public decimal Value { get; set; }
    public decimal MinOrderValue { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public bool IsActive { get; set; }
}

/// <summary>
/// Dùng SQL thô thay vì tham chiếu entity AdminVoucher của module Admin (cấm tham chiếu chéo module)
/// và không thêm entity mới vào model nên không cần migration.
/// </summary>
public sealed class VoucherStore(AppDbContext db) : IVoucherStore
{
    public async Task<VoucherInfo?> FindAsync(string code, CancellationToken cancellationToken)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var rows = await db.Database.SqlQuery<VoucherRow>($"""
            SELECT Id, Code, DiscountType, Value, MinOrderValue, ExpiryDate, UsageLimit, UsedCount, IsActive
            FROM Vouchers WHERE Code = {normalized}
            """).ToListAsync(cancellationToken);
        var row = rows.FirstOrDefault();
        return row is null ? null : new VoucherInfo(row.Id, row.Code, row.DiscountType, row.Value,
            row.MinOrderValue, row.ExpiryDate, row.UsageLimit, row.UsedCount, row.IsActive);
    }

    public async Task<bool> TryConsumeAsync(int voucherId, CancellationToken cancellationToken) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE Vouchers SET UsedCount = UsedCount + 1
            WHERE Id = {voucherId} AND IsActive = 1 AND UsedCount < UsageLimit
            """, cancellationToken) == 1;

    public async Task ReleaseAsync(int voucherId, CancellationToken cancellationToken) =>
        await db.Database.ExecuteSqlInterpolatedAsync($"""
            UPDATE Vouchers SET UsedCount = UsedCount - 1 WHERE Id = {voucherId} AND UsedCount > 0
            """, cancellationToken);
}
