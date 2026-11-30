using ElectroShop.Api.Modules.ProductBuilder.Factories;

namespace ElectroShop.Api.Modules.ProductBuilder.Builder;

public enum IssueSeverity { Warning, Error }

public sealed record PcBuildIssue(IssueSeverity Severity, ComponentSlot? Slot, string Message);

/// <summary>Product của Builder: cấu hình PC đã lắp, kèm tổng tiền và kết quả kiểm tra tương thích.</summary>
public sealed class PcBuild
{
    /// <summary>Phụ tải ước tính cho bo mạch chủ, RAM, ổ cứng, quạt (W).</summary>
    public const int BasePlatformPower = 75;

    public required IReadOnlyList<ComponentItem> Components { get; init; }
    public required IReadOnlyList<PcBuildIssue> Issues { get; init; }
    public int EstimatedPower { get; init; }
    public int RecommendedPsu { get; init; }

    public decimal TotalPrice => Components.Sum(c => c.BasePrice);
    public bool IsCompatible => Issues.All(i => i.Severity != IssueSeverity.Error);
    public bool IsComplete => PcBuildBuilder.RequiredSlots.All(slot => Components.Any(c => c.Slot == slot));
    public ComponentItem? Get(ComponentSlot slot) => Components.FirstOrDefault(c => c.Slot == slot);
}

/// <summary>Builder: lắp từng linh kiện. Mỗi bước kiểm tra với các linh kiện đã lắp ở bước trước.</summary>
public interface IPcBuildBuilder
{
    IPcBuildBuilder Reset();
    IPcBuildBuilder WithCpu(ComponentItem? cpu);
    IPcBuildBuilder WithMainboard(ComponentItem? mainboard);
    IPcBuildBuilder WithRam(ComponentItem? ram);
    IPcBuildBuilder WithVga(ComponentItem? vga);
    IPcBuildBuilder WithPsu(ComponentItem? psu);
    IPcBuildBuilder WithStorage(ComponentItem? storage);
    IPcBuildBuilder WithCase(ComponentItem? pcCase);
    IPcBuildBuilder WithCooler(ComponentItem? cooler);
    PcBuild Build();
}

public sealed class PcBuildBuilder : IPcBuildBuilder
{
    public static readonly ComponentSlot[] RequiredSlots =
        [ComponentSlot.Cpu, ComponentSlot.Mainboard, ComponentSlot.Ram, ComponentSlot.Psu, ComponentSlot.Storage];

    private readonly Dictionary<ComponentSlot, ComponentItem> _parts = [];
    private readonly List<PcBuildIssue> _issues = [];

    public IPcBuildBuilder Reset()
    {
        _parts.Clear();
        _issues.Clear();
        return this;
    }

    public IPcBuildBuilder WithCpu(ComponentItem? cpu)
    {
        if (!Place(ComponentSlot.Cpu, cpu)) return this;
        if (cpu!.Specs.Socket is null)
            Warn(ComponentSlot.Cpu, "Chưa xác định được socket của CPU, hãy kiểm tra thủ công với bo mạch chủ.");
        return this;
    }

    public IPcBuildBuilder WithMainboard(ComponentItem? mainboard)
    {
        if (!Place(ComponentSlot.Mainboard, mainboard)) return this;
        var cpu = Part(ComponentSlot.Cpu);
        var boardSocket = mainboard!.Specs.Socket;
        if (boardSocket is null)
            Warn(ComponentSlot.Mainboard, "Chưa xác định được socket của bo mạch chủ, hãy kiểm tra thủ công.");
        else if (cpu?.Specs.Socket is { } cpuSocket && !SameSocket(cpuSocket, boardSocket))
            Error(ComponentSlot.Mainboard, $"CPU dùng socket {cpuSocket} nhưng bo mạch chủ là socket {boardSocket}.");
        return this;
    }

    public IPcBuildBuilder WithRam(ComponentItem? ram)
    {
        if (!Place(ComponentSlot.Ram, ram)) return this;
        var board = Part(ComponentSlot.Mainboard);
        var ramType = ram!.Specs.MemoryType;
        if (ramType is null)
            Warn(ComponentSlot.Ram, "Chưa xác định được chuẩn RAM (DDR4/DDR5).");
        else if (board?.Specs.MemoryType is { } boardType && boardType != ramType)
            Error(ComponentSlot.Ram, $"Bo mạch chủ hỗ trợ {boardType} nhưng RAM là {ramType}.");
        else if (board is not null && board.Specs.MemoryType is null)
            Warn(ComponentSlot.Ram, "Chưa xác định được bo mạch chủ dùng DDR4 hay DDR5, hãy kiểm tra trước khi mua.");
        return this;
    }

    public IPcBuildBuilder WithVga(ComponentItem? vga)
    {
        if (vga is null)
        {
            var cpu = Part(ComponentSlot.Cpu);
            if (cpu?.Specs.HasIntegratedGraphics == false)
                Error(ComponentSlot.Vga, "CPU không có đồ họa tích hợp nên bắt buộc phải chọn card đồ họa.");
            return this;
        }
        if (!Place(ComponentSlot.Vga, vga)) return this;
        if (vga.Specs.PowerDraw is null)
            Warn(ComponentSlot.Vga, "Chưa có số liệu công suất của card đồ họa, đang ước tính 200W.");
        return this;
    }

    public IPcBuildBuilder WithPsu(ComponentItem? psu)
    {
        if (!Place(ComponentSlot.Psu, psu)) return this;
        var (load, recommended) = PowerBudget();
        if (psu!.Specs.Wattage is not { } wattage)
            Warn(ComponentSlot.Psu, "Chưa xác định được công suất bộ nguồn.");
        else if (wattage < load)
            Error(ComponentSlot.Psu, $"Bộ nguồn {wattage}W không đủ cho mức tiêu thụ ước tính {load}W.");
        else if (wattage < recommended)
            Warn(ComponentSlot.Psu, $"Nên dùng nguồn từ {recommended}W để dư tải (hiện {wattage}W).");
        return this;
    }

    public IPcBuildBuilder WithStorage(ComponentItem? storage) { Place(ComponentSlot.Storage, storage); return this; }
    public IPcBuildBuilder WithCase(ComponentItem? pcCase) { Place(ComponentSlot.Case, pcCase); return this; }
    public IPcBuildBuilder WithCooler(ComponentItem? cooler) { Place(ComponentSlot.Cooler, cooler); return this; }

    public PcBuild Build()
    {
        foreach (var slot in RequiredSlots.Where(slot => !_parts.ContainsKey(slot)))
            Warn(slot, $"Chưa chọn {SlotInfo.Label(slot)}.");
        var outOfStock = _parts.Values.Count(p => p.Product.StockQuantity <= 0);
        if (outOfStock > 0)
            Warn(null, $"{outOfStock} linh kiện đang tạm hết hàng, cửa hàng sẽ liên hệ xác nhận thời gian có hàng.");

        var (load, recommended) = PowerBudget();
        var order = Enum.GetValues<ComponentSlot>();
        return new PcBuild
        {
            Components = order.Where(_parts.ContainsKey).Select(slot => _parts[slot]).ToList(),
            Issues = _issues.OrderByDescending(i => i.Severity).ToList(),
            EstimatedPower = load,
            RecommendedPsu = recommended
        };
    }

    private (int Load, int Recommended) PowerBudget()
    {
        var cpu = Part(ComponentSlot.Cpu)?.Specs.PowerDraw ?? 65;
        var vga = Part(ComponentSlot.Vga) is { } card ? card.Specs.PowerDraw ?? 200 : 0;
        var load = cpu + vga + PcBuild.BasePlatformPower;
        // Giữ tải thực tế ≤ 75% công suất nguồn, làm tròn lên bội số 50W.
        var recommended = (int)Math.Ceiling(load / 0.75 / 50.0) * 50;
        return (load, Math.Max(recommended, 400));
    }

    private bool Place(ComponentSlot slot, ComponentItem? item)
    {
        if (item is null) return false;
        if (item.Slot != slot)
        {
            Error(slot, $"{item.Name} không phải {SlotInfo.Label(slot)}.");
            return false;
        }
        _parts[slot] = item;
        return true;
    }

    private ComponentItem? Part(ComponentSlot slot) => _parts.GetValueOrDefault(slot);
    private void Warn(ComponentSlot? slot, string message) => _issues.Add(new(IssueSeverity.Warning, slot, message));
    private void Error(ComponentSlot? slot, string message) => _issues.Add(new(IssueSeverity.Error, slot, message));
    private static bool SameSocket(string a, string b) => string.Equals(a, b, StringComparison.OrdinalIgnoreCase);
}
