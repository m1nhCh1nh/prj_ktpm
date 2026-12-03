using Xunit;
using ElectroShop.Api.Modules.ProductBuilder.Builder;
using ElectroShop.Api.Modules.ProductBuilder.Factories;
using ElectroShop.Api.Modules.ProductBuilder.Pricing;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;

namespace ElectroShop.ProductBuilder.Tests;

internal static class Parts
{
    private static int _nextId = 100;
    private static readonly ProductFactoryProvider Factories =
        new([new LaptopFactory(), new SmartphoneFactory(), new ComponentFactory()]);

    public static ComponentItem Component(string category, string name, decimal price = 1_000_000m, int stock = 5, string? specs = null) =>
        (ComponentItem)Factories.Create(
            new ProductDto(Interlocked.Increment(ref _nextId), name, "Component", price, stock, null, specs), category);

    public static CatalogItem Product(string type, string name, decimal price) =>
        Factories.Create(new ProductDto(Interlocked.Increment(ref _nextId), name, type, price, 5, null));

    public static ComponentItem Cpu(string name) => Component("Bộ vi xử lý", name, 4_000_000m);
    public static ComponentItem Board(string name) => Component("Bo mạch chủ", name, 3_000_000m);
    public static ComponentItem Ram(string name) => Component("Bộ nhớ RAM", name, 2_000_000m);
    public static ComponentItem Vga(string name) => Component("Card đồ họa", name, 12_000_000m);
    public static ComponentItem Psu(string name) => Component("Bộ nguồn", name, 1_500_000m);
    public static ComponentItem Ssd(string name) => Component("Ổ cứng SSD", name, 1_200_000m);
}

public class FactoryMethodTests
{
    [Theory]
    [InlineData("HDD", "Seagate Barracuda 2TB", ComponentSlot.Storage)]
    [InlineData("Nguồn máy tính", "Corsair RM750e 750W", ComponentSlot.Psu)]
    [InlineData("Vỏ case", "Corsair 4000D Airflow", ComponentSlot.Case)]
    [InlineData("Tản nhiệt", "DeepCool AK620", ComponentSlot.Cooler)]
    public void Build_pc_recognizes_store_category_names(string category, string productName, ComponentSlot expected) =>
        Assert.Equal(expected, Parts.Component(category, productName).Slot);

    [Theory]
    [InlineData("Laptop", typeof(LaptopItem))]
    [InlineData("Phone", typeof(SmartphoneItem))]
    [InlineData("Component", typeof(ComponentItem))]
    public void Provider_picks_concrete_creator_by_product_type(string type, Type expected) =>
        Assert.IsType(expected, Parts.Product(type, "Sản phẩm", 1_000_000m));

    [Fact]
    public void Creator_rejects_wrong_product_type() =>
        Assert.Throws<ArgumentException>(() => new LaptopFactory().Create(new ProductDto(1, "Phone", "Phone", 1, 1, null)));

    [Theory]
    [InlineData("CPU AMD Ryzen 5 5600G 3.9GHz Boost 4.4GHz 6 nhân 12 luồng 19MB (Socket AM4)", "AM4", true)]
    [InlineData("CPU AMD Ryzen 5 7500F 6 Core - 12 Thread - Base 3.7Ghz - Turbo 5.0Ghz - Cache 38MB (Socket AM5)", "AM5", false)]
    [InlineData("CPU Intel Core i5-14400F (Up to 4.7Ghz, 10 nhân 16 luồng, 20MB Cache, 65W)", "LGA1700", false)]
    [InlineData("CPU Intel Core i3 12100", "LGA1700", true)]
    [InlineData("CPU AMD Ryzen™ 5 9600X 3.9 GHz Up to 5.4 GHz 6 Cores 12 Theards ( Socket AM5)", "AM5", true)]
    [InlineData("AMD Ryzen Threadripper 9970X (Up 5.4 GHz, 32 Nhân 64 Luồng, 128MB Cache, sTR5)", "sTR5", false)]
    public void Cpu_socket_and_integrated_graphics_are_read_from_name(string name, string socket, bool igpu)
    {
        var cpu = Parts.Cpu(name);
        Assert.Equal(ComponentSlot.Cpu, cpu.Slot);
        Assert.Equal(socket, cpu.Specs.Socket);
        Assert.Equal(igpu, cpu.Specs.HasIntegratedGraphics);
    }

    [Theory]
    [InlineData("ASROCK A520M-HVS DDR4 (Socket AM4)", "AM4", "DDR4")]
    [InlineData("GIGABYTE X870E AORUS XTREME X3D AI TOP", "AM5", "DDR5")]
    [InlineData("Mainboard ASUS PRIME B760M-A D4", "LGA1700", "DDR4")]
    [InlineData("GIGABYTE W480 VISION W (W480, socket 1200, ATX, 4 khe RAM DDR4)", "LGA1200", "DDR4")]
    [InlineData("HUANANZHI X99-TFQ (LGA2011 V3, DDR4)", "LGA2011-3", "DDR4")]
    public void Mainboard_socket_and_memory_are_inferred(string name, string socket, string memory)
    {
        var board = Parts.Board(name);
        Assert.Equal(socket, board.Specs.Socket);
        Assert.Equal(memory, board.Specs.MemoryType);
    }

    [Fact]
    public void Lga1700_board_without_memory_hint_stays_unknown() =>
        Assert.Null(Parts.Board("Mainboard MSI PRO B760M-P").Specs.MemoryType);

    [Theory]
    [InlineData("CORSAIR Dominator Titanium 64GB (2x32GB) DDR5 6600Mhz", "DDR5", 64)]
    [InlineData("G.SKILL Ripjaws V 8GB DDR4 3200Mhz", "DDR4", 8)]
    public void Ram_type_and_capacity(string name, string type, int capacity)
    {
        var ram = Parts.Ram(name);
        Assert.Equal(type, ram.Specs.MemoryType);
        Assert.Equal(capacity, ram.Specs.CapacityGb);
    }

    [Theory]
    [InlineData("ASUS ROG Strix GeForce RTX 5070 Ti 16GB GDDR7 (ROG-STRIX-RTX5070TI-16G-GAMING)", 300)]
    [InlineData("Card Màn Hình ASROCK AMD Radeon™ RX 9060 XT Challenger 16GB OC", 160)]
    [InlineData("ASUS GT 1030 SL 2G BRK (GDDR5/ 64 bit)", 30)]
    [InlineData("Card Màn Hình ASUS TUF Gaming GeForce RTX™ 5090 32GB GDDR7 OC Edition", 575)]
    public void Gpu_power_comes_from_model_table(string name, int watts) =>
        Assert.Equal(watts, Parts.Vga(name).Specs.PowerDraw);

    [Fact]
    public void Gpu_memory_type_is_not_mistaken_for_ram() => Assert.Null(ComponentSpecParser.MemoryType("RTX 5070 12GB GDDR7"));

    [Theory]
    [InlineData("CORSAIR SF850 - ATX 3.1 & PCIe 5.1 80 Plus Platinum - Full Modul (CP-9020256-NA) 850W", 850)]
    [InlineData("Nguồn Máy Tính ANTEC G850 850w (80+ Plus Gold)", 850)]
    [InlineData("Nguồn Máy Tính ASUS ROG STRIX 1000P GAMING", 1000)]
    [InlineData("Nguồn Máy Tính COOLER MASTER 750W 650W MWE V3 (80+ Plus Bronze)", 650)]
    public void Psu_wattage(string name, int watts) => Assert.Equal(watts, Parts.Psu(name).Specs.Wattage);

    [Fact]
    public void Vga_accessory_in_vga_category_is_not_a_graphics_card() =>
        Assert.Equal(ComponentSlot.Other, Parts.Component("Card đồ họa",
            "Bộ dựng đứng VGA kèm Riser COOLER MASTER vertical graphics card holder kit V3 (PCIE 4.0)").Slot);

    [Fact]
    public void Thermal_paste_is_not_a_cooler() =>
        Assert.Equal(ComponentSlot.Other, Parts.Component("Tản nhiệt", "Keo Tản Nhiệt ARCTIC MX-6 2G").Slot);

    [Fact]
    public void Specs_json_is_used_when_name_has_no_socket()
    {
        var cpu = Parts.Component("Bộ vi xử lý", "CPU Demo", specs: """{"specifications":{"Socket":"AM4","Số nhân":"6"}}""");
        Assert.Equal("AM4", cpu.Specs.Socket);
    }
}

public class DecoratorTests
{
    private readonly AddonCatalog _addons = new();

    [Fact]
    public void No_addon_keeps_base_price()
    {
        var pricing = _addons.Decorate(Parts.Product("Phone", "Điện thoại", 12_500_000m), []);
        Assert.Equal(12_500_000m, pricing.GetPrice());
        Assert.Empty(pricing.GetAddons());
    }

    [Fact]
    public void Decorators_stack_in_fixed_order()
    {
        var pricing = _addons.Decorate(Parts.Product("Laptop", "Laptop", 20_000_000m),
            [AddonCodes.LaptopCleaning, AddonCodes.GoldWarranty]);
        // 5% của 20tr = 1.000.000 + vệ sinh laptop 150.000
        Assert.Equal(21_150_000m, pricing.GetPrice());
        Assert.Equal([AddonCodes.GoldWarranty, AddonCodes.LaptopCleaning], pricing.GetAddons().Select(a => a.Code));
    }

    [Fact]
    public void Laptop_offers_cleaning_instead_of_screen_protector()
    {
        var options = _addons.Options(Parts.Product("Laptop", "Laptop", 20_000_000m));

        Assert.Equal([AddonCodes.GoldWarranty, AddonCodes.LaptopCleaning], options.Select(option => option.Code));
        Assert.Equal(LaptopCleaningDecorator.FixedPrice, options.Single(option => option.Code == AddonCodes.LaptopCleaning).Price);
    }

    [Fact]
    public void Laptop_cleaning_is_rejected_for_components()
    {
        var error = Assert.Throws<ApiException>(() =>
            _addons.Decorate(Parts.Ram("RAM DDR5 16GB"), [AddonCodes.LaptopCleaning]));
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public void Warranty_has_minimum_and_rounds_up_to_thousand()
    {
        Assert.Equal(199_000m, new WarrantyDecorator(new BaseProductPricing(Parts.Ram("RAM DDR4 8GB")), Parts.Ram("RAM DDR4 8GB")).Surcharge);
        var item = Parts.Product("Phone", "Điện thoại", 12_345_678m);
        Assert.Equal(618_000m, new WarrantyDecorator(new BaseProductPricing(item), item).Surcharge);
    }

    [Fact]
    public void Screen_protector_is_rejected_for_components()
    {
        var error = Assert.Throws<ApiException>(() =>
            _addons.Decorate(Parts.Ram("RAM DDR5 16GB"), [AddonCodes.ScreenProtector]));
        Assert.Equal(400, error.StatusCode);
    }

    [Fact]
    public void Options_list_only_supported_addons() =>
        Assert.Equal([AddonCodes.GoldWarranty], _addons.Options(Parts.Ssd("SSD 512GB")).Select(o => o.Code));
}

public class BuilderTests
{
    private readonly PcDirector _director = new();

    private static PcPartSet Compatible(ComponentItem? vga = null, ComponentItem? psu = null) => new(
        Parts.Cpu("CPU AMD Ryzen 5 7500F (Socket AM5)"),
        Parts.Board("Mainboard ASROCK B650M-HDV DDR5 (Socket AM5)"),
        Parts.Ram("G.SKILL Trident Z5 RGB 32GB (2x16GB) DDR5 6000Mhz"),
        vga ?? Parts.Vga("Card Màn Hình ASUS Dual GeForce RTX 5070 12GB OC Edition"),
        psu ?? Parts.Psu("DEEPCOOL Gamer Storm PN850M 80 Plus Gold 850W ATX 3.1"),
        Parts.Ssd("KINGSTON KC3000 1TB M.2 2280 PCIe NVMe (Gen 4x4)"));

    [Fact]
    public void Director_builds_compatible_pc_in_order_with_total()
    {
        var parts = Compatible();
        var build = _director.Construct(new PcBuildBuilder(), parts);
        Assert.True(build.IsComplete);
        Assert.True(build.IsCompatible, string.Join("; ", build.Issues.Select(i => i.Message)));
        Assert.Equal([ComponentSlot.Cpu, ComponentSlot.Mainboard, ComponentSlot.Ram, ComponentSlot.Vga, ComponentSlot.Psu, ComponentSlot.Storage],
            build.Components.Select(c => c.Slot));
        Assert.Equal(4_000_000m + 3_000_000m + 2_000_000m + 12_000_000m + 1_500_000m + 1_200_000m, build.TotalPrice);
        Assert.Equal(65 + 250 + PcBuild.BasePlatformPower, build.EstimatedPower);
    }

    [Fact]
    public void Socket_mismatch_is_an_error()
    {
        var build = _director.Construct(new PcBuildBuilder(),
            Compatible() with { Mainboard = Parts.Board("ASROCK A520M-HVS DDR4 (Socket AM4)") });
        Assert.False(build.IsCompatible);
        Assert.Contains(build.Issues, i => i.Slot == ComponentSlot.Mainboard && i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void Ram_type_mismatch_is_an_error()
    {
        var build = _director.Construct(new PcBuildBuilder(), Compatible() with { Ram = Parts.Ram("APACER 32GB DDR4 3200Mhz") });
        Assert.Contains(build.Issues, i => i.Slot == ComponentSlot.Ram && i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void Weak_psu_is_an_error()
    {
        var build = _director.Construct(new PcBuildBuilder(), Compatible(
            vga: Parts.Vga("ASUS ROG Astral GeForce RTX 5090 32GB"), psu: Parts.Psu("Nguồn Demo 450W")));
        Assert.Contains(build.Issues, i => i.Slot == ComponentSlot.Psu && i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void Missing_vga_with_cpu_without_igpu_is_an_error()
    {
        var parts = Compatible() with { Vga = null };
        var build = _director.Construct(new PcBuildBuilder(), parts);
        Assert.Contains(build.Issues, i => i.Slot == ComponentSlot.Vga && i.Severity == IssueSeverity.Error);
    }

    [Fact]
    public void Part_in_wrong_step_is_rejected()
    {
        var build = new PcBuildBuilder().WithCpu(Parts.Ram("RAM DDR5 16GB")).Build();
        Assert.Empty(build.Components);
        Assert.False(build.IsCompatible);
    }

    [Fact]
    public void Builder_can_be_reused_after_reset()
    {
        var builder = new PcBuildBuilder();
        _director.Construct(builder, Compatible() with { Ram = Parts.Ram("APACER 32GB DDR4 3200Mhz") });
        Assert.True(_director.Construct(builder, Compatible()).IsCompatible);
    }

    [Fact]
    public void Suggested_office_build_skips_vga_and_matches_socket()
    {
        var catalog = new Dictionary<ComponentSlot, IReadOnlyList<ComponentItem>>
        {
            [ComponentSlot.Cpu] = [Parts.Cpu("CPU AMD Ryzen 5 5600G (Socket AM4)"), Parts.Cpu("CPU Intel Core i3 12100")],
            [ComponentSlot.Mainboard] = [Parts.Board("ASROCK A520M-HVS DDR4 (Socket AM4)")],
            [ComponentSlot.Ram] = [Parts.Ram("APACER 16GB DDR4 3200Mhz"), Parts.Ram("RAM 16GB DDR5")],
            [ComponentSlot.Vga] = [Parts.Vga("Card Màn Hình ASUS Dual GeForce RTX 3060 V2 Edition 12GB GDDR6")],
            [ComponentSlot.Psu] = [Parts.Psu("Nguồn 350W"), Parts.Psu("ANTEC G750EC 750W 80 Plus Gold Semi Modular ATX")],
            [ComponentSlot.Storage] = [Parts.Ssd("KINGSPEC 512GB Sata3")],
        };
        var build = _director.ConstructSuggested(new PcBuildBuilder(), PcBuildProfile.Office, catalog);
        Assert.True(build.IsComplete);
        Assert.True(build.IsCompatible, string.Join("; ", build.Issues.Select(i => i.Message)));
        Assert.Null(build.Get(ComponentSlot.Vga));
        Assert.Equal("AM4", build.Get(ComponentSlot.Cpu)!.Specs.Socket);
        Assert.Equal("DDR4", build.Get(ComponentSlot.Ram)!.Specs.MemoryType);
    }
}
