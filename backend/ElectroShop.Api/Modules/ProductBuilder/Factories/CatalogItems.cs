using ElectroShop.Api.Shared.Contracts;

namespace ElectroShop.Api.Modules.ProductBuilder.Factories;

/// <summary>Vị trí linh kiện trong cấu hình PC, theo thứ tự lắp ráp của PcDirector.</summary>
public enum ComponentSlot
{
    Other = 0,
    Cpu,
    Mainboard,
    Ram,
    Vga,
    Psu,
    Storage,
    Case,
    Cooler
}

public static class AddonCodes
{
    public const string GoldWarranty = "gold-warranty";
    public const string ScreenProtector = "screen-protector";
}

/// <summary>
/// Product của Factory Method: một sản phẩm đã được "hiểu" theo nhóm hàng (Laptop, Smartphone, Component)
/// với thông số đặc thù và danh sách dịch vụ kèm theo được phép.
/// </summary>
public abstract class CatalogItem(ProductDto product)
{
    public ProductDto Product { get; } = product;
    public int Id => Product.Id;
    public string Name => Product.Name;
    public decimal BasePrice => Product.BasePrice;

    public abstract string Kind { get; }
    public abstract string DisplayType { get; }

    /// <summary>Mã các gói dịch vụ (Decorator) áp dụng được cho nhóm hàng này.</summary>
    public abstract IReadOnlyList<string> SupportedAddonCodes { get; }

    /// <summary>Giá dán màn hình theo kích thước thiết bị; null nếu không có màn hình để dán.</summary>
    public virtual decimal? ScreenProtectorPrice => null;
}

public sealed class LaptopItem(ProductDto product, string? cpu, string? ram) : CatalogItem(product)
{
    public string? Cpu { get; } = cpu;
    public string? Ram { get; } = ram;
    public override string Kind => "Laptop";
    public override string DisplayType => "Laptop";
    public override IReadOnlyList<string> SupportedAddonCodes { get; } = [AddonCodes.GoldWarranty, AddonCodes.ScreenProtector];
    public override decimal? ScreenProtectorPrice => 250_000m;
}

public sealed class SmartphoneItem(ProductDto product, string? memory) : CatalogItem(product)
{
    public string? Memory { get; } = memory;
    public override string Kind => "Phone";
    public override string DisplayType => "Điện thoại";
    public override IReadOnlyList<string> SupportedAddonCodes { get; } = [AddonCodes.GoldWarranty, AddonCodes.ScreenProtector];
    public override decimal? ScreenProtectorPrice => 150_000m;
}

/// <summary>Thông số dùng để kiểm tra tương thích khi lắp PC. null = chưa xác định được từ dữ liệu.</summary>
public sealed record ComponentSpecs(
    string? Socket = null,
    string? MemoryType = null,
    int? Wattage = null,
    int? PowerDraw = null,
    bool? HasIntegratedGraphics = null,
    int? CapacityGb = null);

public sealed class ComponentItem(ProductDto product, ComponentSlot slot, ComponentSpecs specs) : CatalogItem(product)
{
    public ComponentSlot Slot { get; } = slot;
    public ComponentSpecs Specs { get; } = specs;
    public override string Kind => "Component";
    public override string DisplayType => Slot == ComponentSlot.Other ? "Thiết bị & linh kiện" : SlotInfo.Label(Slot);
    public override IReadOnlyList<string> SupportedAddonCodes { get; } = [AddonCodes.GoldWarranty];
}

public static class SlotInfo
{
    public static string Key(ComponentSlot slot) => slot.ToString().ToLowerInvariant();

    public static string Label(ComponentSlot slot) => slot switch
    {
        ComponentSlot.Cpu => "CPU",
        ComponentSlot.Mainboard => "Bo mạch chủ",
        ComponentSlot.Ram => "RAM",
        ComponentSlot.Vga => "Card đồ họa (VGA)",
        ComponentSlot.Psu => "Bộ nguồn (PSU)",
        ComponentSlot.Storage => "Ổ cứng SSD",
        ComponentSlot.Case => "Vỏ máy",
        ComponentSlot.Cooler => "Tản nhiệt",
        _ => "Khác"
    };

    public static bool TryParse(string? value, out ComponentSlot slot) =>
        Enum.TryParse(value, ignoreCase: true, out slot) && slot != ComponentSlot.Other && Enum.IsDefined(slot);
}
