namespace ElectroShop.Api.Shared.Contracts;

// Integration contract: TV2 (ProductBuilder) supplies add-on service pricing (Decorator).
// TV3 (Checkout) should call QuoteAsync with the selected add-on codes instead of trusting a client surcharge.
public sealed record AddonOptionDto(string Code, string Name, string Description, decimal Price);

public sealed record ProductPriceQuoteDto(
    int ProductId,
    decimal BasePrice,
    decimal AddonSurcharge,
    decimal UnitPrice,
    string? AddonServicesSummary,
    IReadOnlyList<AddonOptionDto> SelectedAddons);

public interface IProductPricingService
{
    /// <summary>Các gói dịch vụ có thể chọn cho sản phẩm, kèm giá tính sẵn. Trả về rỗng nếu không có sản phẩm.</summary>
    Task<IReadOnlyList<AddonOptionDto>> GetAvailableAddonsAsync(int productId, CancellationToken cancellationToken = default);

    /// <summary>
    /// Giá gốc + dịch vụ Decorator. Trả về null nếu sản phẩm không tồn tại/ngừng bán.
    /// Ném ApiException 400 nếu mã dịch vụ không hợp lệ với loại sản phẩm.
    /// </summary>
    Task<ProductPriceQuoteDto?> QuoteAsync(
        int productId,
        IReadOnlyCollection<string> addonCodes,
        CancellationToken cancellationToken = default);
}
