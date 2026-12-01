using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;

namespace ElectroShop.Api.Modules.ProductBuilder.Factories;

/// <summary>
/// Đọc thông số tương thích từ tên sản phẩm và SpecsJson (dữ liệu crawl không chuẩn hoá).
/// Ưu tiên: ghi rõ trong tên → ghi rõ trong thông số → suy ra từ model/chipset. Không chắc thì trả null.
/// </summary>
public static partial class ComponentSpecParser
{
    private static readonly Dictionary<string, string> ChipsetSockets = BuildChipsetMap();

    public static ComponentSlot ClassifySlot(string? categoryName, string productName)
    {
        productName = Normalize(productName);
        var category = (categoryName ?? string.Empty).Trim().ToLowerInvariant();
        var bySlotCategory = category switch
        {
            "bộ vi xử lý" or "cpu" => ComponentSlot.Cpu,
            "bo mạch chủ" or "mainboard" => ComponentSlot.Mainboard,
            "bộ nhớ ram" or "ram" => ComponentSlot.Ram,
            "card đồ họa" or "card đồ hoạ" or "vga" => ComponentSlot.Vga,
            "bộ nguồn" or "nguồn" or "nguồn máy tính" or "psu" => ComponentSlot.Psu,
            "ổ cứng ssd" or "ổ cứng" or "ssd" or "hdd" => ComponentSlot.Storage,
            "vỏ máy" or "vỏ case" or "case" => ComponentSlot.Case,
            "tản nhiệt" or "cooler" => ComponentSlot.Cooler,
            _ => ComponentSlot.Other
        };
        if ((bySlotCategory is ComponentSlot.Vga or ComponentSlot.Cooler) && Accessory().IsMatch(productName)) return ComponentSlot.Other;
        return bySlotCategory != ComponentSlot.Other ? bySlotCategory : ClassifyByName(productName);
    }

    private static ComponentSlot ClassifyByName(string name)
    {
        if (CpuName().IsMatch(name)) return ComponentSlot.Cpu;
        if (MainboardName().IsMatch(name)) return ComponentSlot.Mainboard;
        if (GpuName().IsMatch(name)) return ComponentSlot.Vga;
        if (PsuName().IsMatch(name)) return ComponentSlot.Psu;
        if (RamName().IsMatch(name)) return ComponentSlot.Ram;
        if (SsdName().IsMatch(name)) return ComponentSlot.Storage;
        return ComponentSlot.Other;
    }

    public static ComponentSpecs Parse(ComponentSlot slot, string name, string? specsJson)
    {
        name = Normalize(name);
        var specText = Normalize(SpecificationText(specsJson));
        return slot switch
        {
            ComponentSlot.Cpu => ParseCpu(name, specText),
            ComponentSlot.Mainboard => ParseMainboard(name, specText),
            ComponentSlot.Ram => new ComponentSpecs(
                MemoryType: MemoryType(name) ?? MemoryType(specText), CapacityGb: CapacityGb(name)),
            ComponentSlot.Vga => new ComponentSpecs(PowerDraw: GpuPower(name) ?? GpuPower(specText)),
            ComponentSlot.Psu => new ComponentSpecs(Wattage: Wattage(name) ?? Wattage(specText) ?? PsuModelWattage(name)),
            ComponentSlot.Storage => new ComponentSpecs(CapacityGb: CapacityGb(name)),
            _ => new ComponentSpecs()
        };
    }

    private static ComponentSpecs ParseCpu(string name, string specText)
    {
        var socket = ExplicitSocket(name) ?? ExplicitSocket(specText) ?? CpuSocketFromModel(name);
        var tdp = CpuTdp().Match(name) is { Success: true } m ? int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture) : (int?)null;
        return new ComponentSpecs(Socket: socket, PowerDraw: tdp ?? EstimateCpuPower(name),
            HasIntegratedGraphics: CpuHasIntegratedGraphics(name));
    }

    private static ComponentSpecs ParseMainboard(string name, string specText)
    {
        var socket = ExplicitSocket(name) ?? ChipsetSocket(name) ?? ExplicitSocket(specText) ?? ChipsetSocket(specText);
        var memory = MemoryType(name) ?? BoardMemorySuffix(name) ?? MemoryType(specText) ?? socket switch
        {
            "AM5" or "LGA1851" or "sTR5" => "DDR5",
            "AM4" or "LGA1200" or "LGA1151" or "LGA2011-3" => "DDR4",
            _ => null
        };
        return new ComponentSpecs(Socket: socket, MemoryType: memory);
    }

    public static string SpecificationText(string? specsJson)
    {
        if (string.IsNullOrWhiteSpace(specsJson)) return string.Empty;
        try
        {
            using var document = JsonDocument.Parse(specsJson);
            if (document.RootElement.ValueKind != JsonValueKind.Object) return string.Empty;
            var source = document.RootElement.TryGetProperty("specifications", out var nested) && nested.ValueKind == JsonValueKind.Object
                ? nested : document.RootElement;
            return string.Join(" | ", source.EnumerateObject()
                .Where(p => p.Value.ValueKind is JsonValueKind.String or JsonValueKind.Number)
                .Select(p => $"{p.Name}: {p.Value}"));
        }
        catch (JsonException)
        {
            return string.Empty;
        }
    }

    public static string? ExplicitSocket(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var amd = AmdSocket().Match(text);
        if (amd.Success) return amd.Groups[1].Value.ToUpperInvariant();
        var threadripper = ThreadripperSocket().Match(text);
        if (threadripper.Success) return "s" + threadripper.Groups[1].Value.ToUpperInvariant();
        var lga = LgaSocket().Match(text);
        if (lga.Success)
        {
            var number = lga.Groups[1].Value;
            return number.StartsWith("2011", StringComparison.Ordinal) ? "LGA2011-3" : "LGA" + number;
        }
        return null;
    }

    private static string? ChipsetSocket(string text)
    {
        foreach (Match match in Chipset().Matches(text))
            if (ChipsetSockets.TryGetValue(match.Groups[1].Value.ToUpperInvariant(), out var socket)) return socket;
        return null;
    }

    private static string? CpuSocketFromModel(string name)
    {
        if (CoreUltra200().IsMatch(name)) return "LGA1851";
        var intel = IntelCore().Match(name);
        if (intel.Success)
        {
            var model = intel.Groups[1].Value;
            if (model.Length == 5)
                return model[..2] switch { "12" or "13" or "14" => "LGA1700", "10" or "11" => "LGA1200", _ => null };
            return model[0] is >= '6' and <= '9' ? "LGA1151" : null;
        }
        if (name.Contains("Threadripper", StringComparison.OrdinalIgnoreCase))
            return ThreadripperModel().Match(name) is { Success: true } t && t.Groups[1].Value[0] is '7' or '9' ? "sTR5" : null;
        var ryzen = Ryzen().Match(name);
        if (!ryzen.Success) return null;
        return ryzen.Groups[1].Value[0] switch { >= '1' and <= '5' => "AM4", >= '7' and <= '9' => "AM5", _ => null };
    }

    private static bool? CpuHasIntegratedGraphics(string name)
    {
        var intel = IntelCore().Match(name);
        if (intel.Success) return !intel.Groups[2].Value.Contains('F', StringComparison.OrdinalIgnoreCase);
        if (CoreUltra200().IsMatch(name)) return !CoreUltraF().IsMatch(name);
        if (name.Contains("Threadripper", StringComparison.OrdinalIgnoreCase)) return false;
        var ryzen = Ryzen().Match(name);
        if (!ryzen.Success) return null;
        var suffix = ryzen.Groups[2].Value.ToUpperInvariant();
        if (suffix.Contains('G')) return true;
        if (suffix.Contains('F')) return false;
        return ryzen.Groups[1].Value[0] >= '7';
    }

    private static int EstimateCpuPower(string name) =>
        name.Contains("Threadripper", StringComparison.OrdinalIgnoreCase) ? 350
        : HighEndCpu().IsMatch(name) ? 170
        : MidHighCpu().IsMatch(name) ? 125
        : 65;

    public static string? MemoryType(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var types = MemoryTypePattern().Matches(text).Select(m => "DDR" + m.Groups[1].Value).Distinct().ToList();
        return types.Count == 1 ? types[0] : null;
    }

    private static string? BoardMemorySuffix(string name) =>
        BoardDdrSuffix().Match(name) is { Success: true } m ? "DDR" + m.Groups[1].Value : null;

    public static int? Wattage(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var values = WattagePattern().Matches(text)
            .Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
            .Where(w => w is >= 200 and <= 3000).ToList();
        // Tên có thể ghi nhiều mức ("750W 650W"): lấy mức thấp nhất cho an toàn.
        return values.Count > 0 ? values.Min() : null;
    }

    /// <summary>Tên nguồn chỉ ghi model, ví dụ "ROG STRIX 1000P", "PN850M".</summary>
    private static int? PsuModelWattage(string name) =>
        PsuModelNumber().Matches(name).Select(m => int.Parse(m.Groups[1].Value, CultureInfo.InvariantCulture))
            .Where(w => w is >= 300 and <= 2500).Select(w => (int?)w).FirstOrDefault();

    /// <summary>Bỏ ký hiệu ™ ® © mà dữ liệu crawl hay chèn giữa tên dòng và số model.</summary>
    private static string Normalize(string text) =>
        string.IsNullOrEmpty(text) ? string.Empty : TrademarkSymbols().Replace(text, string.Empty);

    public static int? CapacityGb(string name)
    {
        var kit = RamKit().Match(name);
        if (kit.Success)
            return int.Parse(kit.Groups[1].Value, CultureInfo.InvariantCulture) * int.Parse(kit.Groups[2].Value, CultureInfo.InvariantCulture);
        var tb = Terabytes().Match(name);
        if (tb.Success) return int.Parse(tb.Groups[1].Value, CultureInfo.InvariantCulture) * 1000;
        var gb = Gigabytes().Match(name);
        return gb.Success ? int.Parse(gb.Groups[1].Value, CultureInfo.InvariantCulture) : null;
    }

    /// <summary>Công suất tiêu thụ ước tính (W) theo dòng GPU phổ biến.</summary>
    public static int? GpuPower(string text)
    {
        if (string.IsNullOrEmpty(text)) return null;
        var nvidia = NvidiaModel().Match(text);
        if (nvidia.Success)
        {
            var model = nvidia.Groups[2].Value;
            var ti = nvidia.Groups[3].Success;
            int? power = (model, ti) switch
            {
                ("5090", _) => 575, ("5080", _) => 360, ("5070", true) => 300, ("5070", false) => 250,
                ("5060", true) => 180, ("5060", false) => 145, ("5050", _) => 130,
                ("4090", _) => 450, ("4080", _) => 320, ("4070", true) => 285, ("4070", false) => 200,
                ("4060", true) => 165, ("4060", false) => 115,
                ("3090", _) => 350, ("3080", _) => 320, ("3070", _) => 220, ("3060", true) => 200,
                ("3060", false) => 170, ("3050", _) => 130,
                ("1650", _) => 75, ("1660", _) => 125, ("1030", _) => 30,
                _ => null
            };
            if (power is not null) return power;
        }
        var amd = AmdGpuModel().Match(text);
        if (amd.Success)
        {
            var xt = amd.Groups[2].Value.ToUpperInvariant();
            return (amd.Groups[1].Value, xt) switch
            {
                ("9070", "XT") => 304, ("9070", _) => 220, ("9060", _) => 160,
                ("7900", "XTX") => 355, ("7900", _) => 315, ("7800", _) => 263, ("7700", _) => 245,
                ("7600", _) => 165, ("6600", _) => 132, ("6500", _) => 107,
                _ => null
            };
        }
        return null;
    }

    private static Dictionary<string, string> BuildChipsetMap()
    {
        var map = new Dictionary<string, string>(StringComparer.OrdinalIgnoreCase);
        void Add(string socket, params string[] chipsets) { foreach (var c in chipsets) map[c] = socket; }
        Add("AM4", "A320", "B350", "X370", "B450", "X470", "A520", "B550", "X570");
        Add("AM5", "A620", "B650", "X670", "B840", "B850", "X870");
        Add("LGA1700", "H610", "B660", "H670", "Z690", "B760", "H770", "Z790");
        Add("LGA1851", "H810", "B860", "Z890");
        Add("LGA1200", "H410", "B460", "H470", "Z490", "W480", "H510", "B560", "H570", "Z590");
        Add("LGA1151", "H310", "B360", "B365", "H370", "Z370", "Z390", "H110", "B150", "B250", "H270", "Z270");
        Add("LGA2011-3", "X99");
        Add("sTR5", "TRX50");
        return map;
    }

    [GeneratedRegex(@"(?<![A-Za-z0-9])(AM[45])(?![0-9])", RegexOptions.IgnoreCase)] private static partial Regex AmdSocket();
    [GeneratedRegex(@"\bs(TRX?[45]|WRX[89])\b", RegexOptions.IgnoreCase)] private static partial Regex ThreadripperSocket();
    [GeneratedRegex(@"(?:LGA\s?-?|socket\s+)(1700|1851|1200|1151|2066|2011(?:[-\s]?v?3)?)", RegexOptions.IgnoreCase)] private static partial Regex LgaSocket();
    [GeneratedRegex(@"\b(TRX50|X99|[ABHZWX]\d{3})E?(?:M|I)?(?=\b|-|_)", RegexOptions.IgnoreCase)] private static partial Regex Chipset();
    [GeneratedRegex(@"\bi[3579][\s-]+(\d{4,5})([A-Z]{0,2})\b", RegexOptions.IgnoreCase)] private static partial Regex IntelCore();
    [GeneratedRegex(@"Core\s+Ultra\s+[3579]\s+2\d{2}", RegexOptions.IgnoreCase)] private static partial Regex CoreUltra200();
    [GeneratedRegex(@"Core\s+Ultra\s+[3579]\s+2\d{2}K?F\b", RegexOptions.IgnoreCase)] private static partial Regex CoreUltraF();
    [GeneratedRegex(@"Ryzen\s+[3579]\s+(\d)\d{3}([A-Z0-9]*)", RegexOptions.IgnoreCase)] private static partial Regex Ryzen();
    [GeneratedRegex(@"Threadripper(?:\s+Pro)?\s+(\d)\d{3}", RegexOptions.IgnoreCase)] private static partial Regex ThreadripperModel();
    [GeneratedRegex(@"\b(\d{2,3})\s?W\b", RegexOptions.IgnoreCase)] private static partial Regex CpuTdp();
    [GeneratedRegex(@"\b(i9|Ryzen\s+9|Ultra\s+9)\b", RegexOptions.IgnoreCase)] private static partial Regex HighEndCpu();
    [GeneratedRegex(@"\b(i7|Ryzen\s+7|Ultra\s+7)\b", RegexOptions.IgnoreCase)] private static partial Regex MidHighCpu();
    [GeneratedRegex(@"(?<![A-Za-z])DDR\s?([345])(?![0-9])", RegexOptions.IgnoreCase)] private static partial Regex MemoryTypePattern();
    [GeneratedRegex(@"[\s\-/]D([45])\b")] private static partial Regex BoardDdrSuffix();
    [GeneratedRegex(@"\b(\d{3,4})\s?W\b", RegexOptions.IgnoreCase)] private static partial Regex WattagePattern();
    [GeneratedRegex(@"\b(\d)\s?x\s?(\d{1,3})\s?GB\b", RegexOptions.IgnoreCase)] private static partial Regex RamKit();
    [GeneratedRegex(@"\b(\d{1,2})\s?TB\b", RegexOptions.IgnoreCase)] private static partial Regex Terabytes();
    [GeneratedRegex(@"\b(\d{1,4})\s?GB\b", RegexOptions.IgnoreCase)] private static partial Regex Gigabytes();
    [GeneratedRegex(@"\b(RTX|GTX|GT)\s?(\d{4})(\s?Ti)?\b", RegexOptions.IgnoreCase)] private static partial Regex NvidiaModel();
    [GeneratedRegex(@"\bRX\s?(\d{4})\s?(XTX|XT|GRE)?\b", RegexOptions.IgnoreCase)] private static partial Regex AmdGpuModel();
    [GeneratedRegex(@"\b(CPU|Ryzen|Core\s+i[3579]|Core\s+Ultra|Threadripper|Xeon)\b", RegexOptions.IgnoreCase)] private static partial Regex CpuName();
    [GeneratedRegex(@"\b(Mainboard|Bo mạch chủ|Motherboard)\b", RegexOptions.IgnoreCase)] private static partial Regex MainboardName();
    [GeneratedRegex(@"\b(VGA|Card màn hình|Card đồ họa|RTX|GTX|Radeon)\b", RegexOptions.IgnoreCase)] private static partial Regex GpuName();
    [GeneratedRegex(@"\b(PSU|Nguồn|Power Supply)\b", RegexOptions.IgnoreCase)] private static partial Regex PsuName();
    [GeneratedRegex(@"\b(RAM)\b", RegexOptions.IgnoreCase)] private static partial Regex RamName();
    [GeneratedRegex(@"\b(SSD|NVMe)\b", RegexOptions.IgnoreCase)] private static partial Regex SsdName();
    [GeneratedRegex(@"(?<![\d.])(\d{3,4})[PGM]?\b")] private static partial Regex PsuModelNumber();
    [GeneratedRegex(@"[™®©]")] private static partial Regex TrademarkSymbols();
    [GeneratedRegex(@"(giá đỡ|bộ dựng|riser|holder|bracket|keo tản nhiệt|thermal paste)", RegexOptions.IgnoreCase)] private static partial Regex Accessory();
}
