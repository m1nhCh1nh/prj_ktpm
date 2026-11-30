using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.Checkout;

public sealed class RecipientRow
{
    public string FullName { get; set; } = "";
    public string Phone { get; set; } = "";
    public string Province { get; set; } = "";
    public string District { get; set; } = "";
    public string Ward { get; set; } = "";
    public string AddressLine { get; set; } = "";
    public string? Note { get; set; }
}

/// <summary>
/// Bảng OrderShippingInfos (OrderId, UserId, FullName, Phone, Province, District, Ward, AddressLine, Note, CreatedAt)
/// được tạo bằng CREATE TABLE IF NOT EXISTS ở lần dùng đầu tiên, nên không cần sửa AppDbContext hay thêm migration.
/// TV4/TV5 có thể đọc bảng này theo OrderId để hiển thị địa chỉ giao hàng.
/// </summary>
public sealed class RecipientStore(AppDbContext db) : IRecipientStore
{
    private static readonly SemaphoreSlim EnsureLock = new(1, 1);
    private static volatile bool _tableReady;

    private async Task EnsureTableAsync(CancellationToken cancellationToken)
    {
        if (_tableReady) return;
        await EnsureLock.WaitAsync(cancellationToken);
        try
        {
            if (_tableReady) return;
            await db.Database.ExecuteSqlRawAsync(
                "CREATE TABLE IF NOT EXISTS OrderShippingInfos (OrderId INTEGER NOT NULL PRIMARY KEY, UserId INTEGER NOT NULL, " +
                "FullName TEXT NOT NULL, Phone TEXT NOT NULL, Province TEXT NOT NULL, District TEXT NOT NULL, Ward TEXT NOT NULL, " +
                "AddressLine TEXT NOT NULL, Note TEXT NULL, CreatedAt TEXT NOT NULL)", cancellationToken);
            await db.Database.ExecuteSqlRawAsync(
                "CREATE INDEX IF NOT EXISTS IX_OrderShippingInfos_UserId ON OrderShippingInfos (UserId)", cancellationToken);
            _tableReady = true;
        }
        finally { EnsureLock.Release(); }
    }

    public async Task SaveAsync(int orderId, int userId, RecipientInfo r, CancellationToken cancellationToken)
    {
        await EnsureTableAsync(cancellationToken);
        var createdAt = DateTime.UtcNow.ToString("O");
        await db.Database.ExecuteSqlInterpolatedAsync($@"
            INSERT OR REPLACE INTO OrderShippingInfos
                (OrderId, UserId, FullName, Phone, Province, District, Ward, AddressLine, Note, CreatedAt)
            VALUES ({orderId}, {userId}, {r.FullName}, {r.Phone}, {r.Province}, {r.District}, {r.Ward}, {r.AddressLine}, {r.Note}, {createdAt})",
            cancellationToken);
    }

    public async Task<RecipientInfo?> FindLatestAsync(int userId, CancellationToken cancellationToken)
    {
        await EnsureTableAsync(cancellationToken);
        var rows = await db.Database.SqlQuery<RecipientRow>($@"
            SELECT FullName, Phone, Province, District, Ward, AddressLine, Note
            FROM OrderShippingInfos WHERE UserId = {userId} ORDER BY OrderId DESC LIMIT 1").ToListAsync(cancellationToken);
        var row = rows.FirstOrDefault();
        return row is null ? null : new RecipientInfo(row.FullName, row.Phone, row.Province, row.District, row.Ward, row.AddressLine, row.Note);
    }
}
