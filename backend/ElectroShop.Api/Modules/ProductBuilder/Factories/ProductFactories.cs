using ElectroShop.Api.Shared.Contracts;

namespace ElectroShop.Api.Modules.ProductBuilder.Factories;

/// <summary>
/// Creator của Factory Method. Lớp con quyết định tạo loại CatalogItem nào và đọc thông số đặc thù ra sao;
/// phần chung (kiểm tra đầu vào) nằm ở Create.
/// </summary>
public abstract class ProductFactory
{
    public abstract string ProductType { get; }

    public CatalogItem Create(ProductDto product, string? categoryName = null)
    {
        ArgumentNullException.ThrowIfNull(product);
        if (!string.Equals(product.ProductType, ProductType, StringComparison.OrdinalIgnoreCase))
            throw new ArgumentException($"Factory {ProductType} không tạo được sản phẩm loại {product.ProductType}.", nameof(product));
        return CreateItem(product, categoryName);
    }

    /// <summary>Factory Method.</summary>
    protected abstract CatalogItem CreateItem(ProductDto product, string? categoryName);
}

public sealed class LaptopFactory : ProductFactory
{
    public override string ProductType => "Laptop";

    protected override CatalogItem CreateItem(ProductDto product, string? categoryName)
    {
        var specs = ComponentSpecParser.SpecificationText(product.SpecsJson);
        return new LaptopItem(product, FindValue(specs, "cpu", "bộ vi xử lý", "vi xử lý"), FindValue(specs, "ram", "bộ nhớ"));
    }

    internal static string? FindValue(string specText, params string[] keys)
    {
        foreach (var pair in specText.Split(" | ", StringSplitOptions.RemoveEmptyEntries))
        {
            var separator = pair.IndexOf(": ", StringComparison.Ordinal);
            if (separator <= 0) continue;
            var key = pair[..separator].Trim();
            if (keys.Any(k => key.Equals(k, StringComparison.OrdinalIgnoreCase))) return pair[(separator + 2)..].Trim();
        }
        return null;
    }
}

public sealed class SmartphoneFactory : ProductFactory
{
    public override string ProductType => "Phone";

    protected override CatalogItem CreateItem(ProductDto product, string? categoryName) =>
        new SmartphoneItem(product, LaptopFactory.FindValue(
            ComponentSpecParser.SpecificationText(product.SpecsJson), "memory", "bộ nhớ trong", "dung lượng"));
}

public sealed class ComponentFactory : ProductFactory
{
    public override string ProductType => "Component";

    protected override CatalogItem CreateItem(ProductDto product, string? categoryName)
    {
        var slot = ComponentSpecParser.ClassifySlot(categoryName, product.Name);
        return new ComponentItem(product, slot, ComponentSpecParser.Parse(slot, product.Name, product.SpecsJson));
    }
}

/// <summary>Chọn ConcreteCreator theo ProductType; mỗi loại hàng đăng ký một factory trong DI.</summary>
public sealed class ProductFactoryProvider(IEnumerable<ProductFactory> factories)
{
    private readonly Dictionary<string, ProductFactory> _factories =
        factories.ToDictionary(f => f.ProductType, StringComparer.OrdinalIgnoreCase);

    public CatalogItem Create(ProductDto product, string? categoryName = null) =>
        _factories.TryGetValue(product.ProductType, out var factory)
            ? factory.Create(product, categoryName)
            : throw new NotSupportedException($"Chưa có factory cho loại sản phẩm {product.ProductType}.");
}
