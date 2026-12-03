using System.ComponentModel.DataAnnotations;

namespace ElectroShop.Api.Modules.Admin;

public sealed record ProductWriteRequest(
    [Required, StringLength(200)] string Name,
    [Required, StringLength(64)] string Sku,
    [Required, RegularExpression("^(Laptop|Phone|Component)$")] string ProductType,
    [Range(typeof(decimal), "0.01", "999999999999.99", ParseLimitsInInvariantCulture = true, ConvertValueInInvariantCulture = true)] decimal BasePrice,
    [Range(0, int.MaxValue)] int StockQuantity,
    [Range(1, int.MaxValue)] int CategoryId,
    [StringLength(20000)] string? SpecsJson,
    [StringLength(2000)] string? ImageUrl,
    bool IsActive = true);

public sealed record AdminProductDto(int Id, string Name, string Sku, string ProductType,
    decimal BasePrice, int StockQuantity, int CategoryId, string CategoryName,
    string? SpecsJson, string? ImageUrl, bool IsActive);
public sealed record PageResult<T>(IReadOnlyList<T> Items, int Total, int Page, int PageSize);
public sealed record StateChangeRequest([Required] string TargetState, [StringLength(500)] string? Note);

/// <summary>Confirms migration of existing local product images to Cloudinary.</summary>
public sealed record MigrateLocalProductImagesRequest
{
    public bool Confirm { get; init; }
}
public sealed record ReportPeriod(DateTime From, DateTime To)
{
    public static ReportPeriod Create(DateTime? from, DateTime? to)
    {
        var end = to?.Date ?? DateTime.UtcNow.Date;
        var start = from?.Date ?? end.AddDays(-29);
        if (start > end || end - start > TimeSpan.FromDays(366))
            throw new Shared.Common.ApiException(400, "Chọn khoảng ngày hợp lệ, tối đa 366 ngày.");
        return new(start, end.AddDays(1)); // Exclusive upper bound includes the complete selected day.
    }
}
