using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElectroShop.Api.Modules.Admin.Data;

public sealed class AdminVoucher
{
    public int Id { get; set; }
    public required string Code { get; set; }
    public required string DiscountType { get; set; }
    public decimal Value { get; set; }
    public decimal MinOrderValue { get; set; }
    public DateTime ExpiryDate { get; set; }
    public int UsageLimit { get; set; }
    public int UsedCount { get; set; }
    public bool IsActive { get; set; } = true;
}

public sealed class AdminVoucherConfiguration : IEntityTypeConfiguration<AdminVoucher>
{
    public void Configure(EntityTypeBuilder<AdminVoucher> builder)
    {
        builder.ToTable("Vouchers"); builder.HasKey(v => v.Id);
        builder.Property(v => v.Code).HasMaxLength(50).IsRequired(); builder.HasIndex(v => v.Code).IsUnique();
        builder.Property(v => v.DiscountType).HasMaxLength(10).IsRequired();
        builder.Property(v => v.Value).HasPrecision(18, 2); builder.Property(v => v.MinOrderValue).HasPrecision(18, 2);
    }
}

public sealed class VoucherEligibilityService(AppDbContext db) : IVoucherEligibilityService
{
    public async Task<ValidationResult> ValidateAsync(string code, decimal subtotal, CancellationToken ct)
    {
        var normalized = code.Trim().ToUpperInvariant();
        var voucher = await db.Set<AdminVoucher>().AsNoTracking().SingleOrDefaultAsync(v => v.Code == normalized, ct);
        return voucher is not null && voucher.IsActive && voucher.ExpiryDate > DateTime.UtcNow &&
            voucher.UsedCount < voucher.UsageLimit && subtotal >= voucher.MinOrderValue
            ? new(true) : new(false, "Voucher không hợp lệ, đã hết hạn/lượt dùng hoặc đơn chưa đạt giá trị tối thiểu.");
    }
}
