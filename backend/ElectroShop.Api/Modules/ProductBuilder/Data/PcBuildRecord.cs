using ElectroShop.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ElectroShop.Api.Modules.ProductBuilder.Data;

/// <summary>Bảng PcBuilds (TV2): cấu hình PC khách đã lưu.</summary>
public sealed class PcBuildRecord
{
    public int Id { get; set; }
    public int UserId { get; set; }
    public required string BuildName { get; set; }
    /// <summary>Ảnh chụp linh kiện lúc lưu: [{ slot, productId, name, price }].</summary>
    public required string ComponentsJson { get; set; }
    public decimal TotalPrice { get; set; }
    public DateTime CreatedAt { get; set; }
}

public sealed class PcBuildRecordConfiguration : IEntityTypeConfiguration<PcBuildRecord>
{
    public void Configure(EntityTypeBuilder<PcBuildRecord> builder)
    {
        builder.ToTable("PcBuilds");
        builder.HasKey(b => b.Id);
        builder.Property(b => b.BuildName).HasMaxLength(100).IsRequired();
        builder.Property(b => b.ComponentsJson).IsRequired();
        builder.Property(b => b.TotalPrice).HasPrecision(18, 2);
        builder.HasOne<User>().WithMany().HasForeignKey(b => b.UserId).OnDelete(DeleteBehavior.Cascade);
        builder.HasIndex(b => new { b.UserId, b.CreatedAt });
    }
}
