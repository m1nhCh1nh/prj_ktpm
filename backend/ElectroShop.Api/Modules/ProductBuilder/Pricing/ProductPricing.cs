using ElectroShop.Api.Modules.ProductBuilder.Factories;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;

namespace ElectroShop.Api.Modules.ProductBuilder.Pricing;

public sealed record AppliedAddon(string Code, string Name, string Description, decimal Price);

/// <summary>Component của Decorator: giá một đơn vị sản phẩm cùng các dịch vụ đã cộng thêm.</summary>
public interface IProductPricing
{
    decimal GetPrice();
    IReadOnlyList<AppliedAddon> GetAddons();
}

/// <summary>ConcreteComponent: giá gốc do server quyết định.</summary>
public sealed class BaseProductPricing(CatalogItem item) : IProductPricing
{
    public decimal GetPrice() => item.BasePrice;
    public IReadOnlyList<AppliedAddon> GetAddons() => [];
}

/// <summary>Decorator trừu tượng: bọc một IProductPricing và cộng thêm phụ phí dịch vụ.</summary>
public abstract class ProductPricingDecorator(IProductPricing inner, CatalogItem item) : IProductPricing
{
    protected CatalogItem Item { get; } = item;
    public abstract string Code { get; }
    public abstract string Name { get; }
    public abstract string Description { get; }
    public abstract decimal Surcharge { get; }

    public decimal GetPrice() => inner.GetPrice() + Surcharge;
    public IReadOnlyList<AppliedAddon> GetAddons() => [.. inner.GetAddons(), new AppliedAddon(Code, Name, Description, Surcharge)];
}

/// <summary>Bảo hành vàng: +12 tháng, 1 đổi 1. Phí 5% giá gốc, tối thiểu 199.000đ, làm tròn lên nghìn.</summary>
public sealed class WarrantyDecorator(IProductPricing inner, CatalogItem item) : ProductPricingDecorator(inner, item)
{
    public const decimal Rate = 0.05m;
    public const decimal Minimum = 199_000m;
    public override string Code => AddonCodes.GoldWarranty;
    public override string Name => "Bảo hành vàng +12 tháng";
    public override string Description => "Gia hạn thêm 12 tháng, 1 đổi 1 trong 30 ngày nếu lỗi do nhà sản xuất.";
    public override decimal Surcharge => Math.Max(Minimum, Math.Ceiling(Item.BasePrice * Rate / 1000m) * 1000m);
}

/// <summary>Dán màn hình cường lực: giá cố định theo nhóm thiết bị (do CatalogItem của Factory cung cấp).</summary>
public sealed class ScreenProtectorDecorator(IProductPricing inner, CatalogItem item) : ProductPricingDecorator(inner, item)
{
    public override string Code => AddonCodes.ScreenProtector;
    public override string Name => "Dán màn hình cường lực";
    public override string Description => "Dán kính cường lực/PPF tại cửa hàng, miễn phí dán lại 1 lần trong 6 tháng.";
    public override decimal Surcharge => Item.ScreenProtectorPrice
        ?? throw new InvalidOperationException("Sản phẩm không có màn hình để dán.");
}

/// <summary>Vệ sinh laptop tại cửa hàng với mức phí cố định.</summary>
public sealed class LaptopCleaningDecorator(IProductPricing inner, CatalogItem item) : ProductPricingDecorator(inner, item)
{
    public const decimal FixedPrice = 150_000m;
    public override string Code => AddonCodes.LaptopCleaning;
    public override string Name => "Vệ sinh laptop";
    public override string Description => "Vệ sinh bên ngoài và hệ thống tản nhiệt laptop tại cửa hàng.";
    public override decimal Surcharge => FixedPrice;
}

/// <summary>Danh mục dịch vụ: ánh xạ mã → cách bọc Decorator, theo thứ tự áp dụng cố định.</summary>
public sealed class AddonCatalog
{
    private static readonly (string Code, Func<IProductPricing, CatalogItem, ProductPricingDecorator> Wrap)[] Decorators =
    [
        (AddonCodes.GoldWarranty, (inner, item) => new WarrantyDecorator(inner, item)),
        (AddonCodes.LaptopCleaning, (inner, item) => new LaptopCleaningDecorator(inner, item)),
        (AddonCodes.ScreenProtector, (inner, item) => new ScreenProtectorDecorator(inner, item)),
    ];

    public IProductPricing Decorate(CatalogItem item, IEnumerable<string> addonCodes)
    {
        var requested = addonCodes.Select(c => c.Trim().ToLowerInvariant()).ToHashSet();
        var unknown = requested.Where(code => !item.SupportedAddonCodes.Contains(code)).ToList();
        if (unknown.Count > 0)
            throw new ApiException(StatusCodes.Status400BadRequest,
                $"Dịch vụ không áp dụng cho {item.DisplayType}: {string.Join(", ", unknown)}.");

        IProductPricing pricing = new BaseProductPricing(item);
        foreach (var (code, wrap) in Decorators)
            if (requested.Contains(code)) pricing = wrap(pricing, item);
        return pricing;
    }

    public IReadOnlyList<AppliedAddon> Options(CatalogItem item) =>
        Decorators.Where(d => item.SupportedAddonCodes.Contains(d.Code))
            .Select(d => d.Wrap(new BaseProductPricing(item), item))
            .Select(d => new AppliedAddon(d.Code, d.Name, d.Description, d.Surcharge))
            .ToList();
}

public sealed class ProductPricingService(
    IProductQueryService products,
    ProductFactoryProvider factories,
    AddonCatalog addons) : IProductPricingService
{
    public const int MaxSummaryLength = 300;

    public async Task<IReadOnlyList<AddonOptionDto>> GetAvailableAddonsAsync(int productId, CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(productId, cancellationToken);
        if (product is null) return [];
        return addons.Options(factories.Create(product)).Select(ToDto).ToList();
    }

    public async Task<ProductPriceQuoteDto?> QuoteAsync(
        int productId,
        IReadOnlyCollection<string> addonCodes,
        CancellationToken cancellationToken = default)
    {
        var product = await products.GetByIdAsync(productId, cancellationToken);
        if (product is null) return null;
        var pricing = addons.Decorate(factories.Create(product), addonCodes);
        var selected = pricing.GetAddons();
        var summary = selected.Count == 0 ? null : string.Join("; ", selected.Select(a => a.Name));
        if (summary?.Length > MaxSummaryLength) summary = summary[..MaxSummaryLength];
        return new ProductPriceQuoteDto(product.Id, product.BasePrice, pricing.GetPrice() - product.BasePrice,
            pricing.GetPrice(), summary, selected.Select(ToDto).ToList());
    }

    private static AddonOptionDto ToDto(AppliedAddon addon) => new(addon.Code, addon.Name, addon.Description, addon.Price);
}
