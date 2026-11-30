namespace ElectroShop.Api.Modules.Checkout;

public sealed record VoucherInfo(
    int Id, string Code, string DiscountType, decimal Value, decimal MinOrderValue,
    DateTime ExpiryDate, int UsageLimit, int UsedCount, bool IsActive);

/// <summary>
/// Truy cập bảng Vouchers (do TV5/Admin tạo và quản lý). Checkout chỉ đọc thông tin để tính giảm giá
/// và tiêu thụ/hoàn lượt dùng. Kiểm tra tính hợp lệ vẫn đi qua IVoucherEligibilityService (contract chung).
/// </summary>
public interface IVoucherStore
{
    Task<VoucherInfo?> FindAsync(string code, CancellationToken cancellationToken);
    /// <summary>Tăng UsedCount nguyên tử. Trả false nếu voucher đã hết lượt hoặc bị vô hiệu.</summary>
    Task<bool> TryConsumeAsync(int voucherId, CancellationToken cancellationToken);
    /// <summary>Hoàn lại 1 lượt dùng (bù trừ khi tạo đơn thất bại).</summary>
    Task ReleaseAsync(int voucherId, CancellationToken cancellationToken);
}
