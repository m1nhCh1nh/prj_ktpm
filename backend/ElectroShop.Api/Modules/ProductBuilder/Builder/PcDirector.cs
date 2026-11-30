using ElectroShop.Api.Modules.ProductBuilder.Factories;

namespace ElectroShop.Api.Modules.ProductBuilder.Builder;

public sealed record PcPartSet(
    ComponentItem? Cpu = null,
    ComponentItem? Mainboard = null,
    ComponentItem? Ram = null,
    ComponentItem? Vga = null,
    ComponentItem? Psu = null,
    ComponentItem? Storage = null,
    ComponentItem? Case = null,
    ComponentItem? Cooler = null);

public enum PcBuildProfile { Office, Gaming }

/// <summary>
/// Director: nắm thứ tự lắp ráp chuẩn CPU → Main → RAM → VGA → PSU (→ SSD, vỏ, tản nhiệt),
/// nhờ đó mỗi bước của Builder luôn kiểm tra được với linh kiện đã lắp trước.
/// </summary>
public sealed class PcDirector
{
    public PcBuild Construct(IPcBuildBuilder builder, PcPartSet parts) =>
        builder.Reset()
            .WithCpu(parts.Cpu)
            .WithMainboard(parts.Mainboard)
            .WithRam(parts.Ram)
            .WithVga(parts.Vga)
            .WithPsu(parts.Psu)
            .WithStorage(parts.Storage)
            .WithCase(parts.Case)
            .WithCooler(parts.Cooler)
            .Build();

    /// <summary>Gợi ý cấu hình rẻ nhất mà vẫn tương thích cho từng nhu cầu.</summary>
    public PcBuild ConstructSuggested(IPcBuildBuilder builder, PcBuildProfile profile,
        IReadOnlyDictionary<ComponentSlot, IReadOnlyList<ComponentItem>> catalog)
    {
        IReadOnlyList<ComponentItem> Parts(ComponentSlot slot) =>
            catalog.TryGetValue(slot, out var items) ? items : [];
        static IEnumerable<ComponentItem> Cheapest(IEnumerable<ComponentItem> items) =>
            items.OrderBy(i => i.Product.StockQuantity > 0 ? 0 : 1).ThenBy(i => i.BasePrice);

        var cpus = Parts(ComponentSlot.Cpu).Where(c => c.Specs.Socket is not null);
        cpus = profile == PcBuildProfile.Office
            ? cpus.Where(c => c.Specs.HasIntegratedGraphics == true)
            : cpus.Where(c => c.BasePrice >= 3_000_000m && !c.Name.Contains("Threadripper", StringComparison.OrdinalIgnoreCase));

        foreach (var cpu in Cheapest(cpus))
        {
            var board = Cheapest(Parts(ComponentSlot.Mainboard).Where(b =>
                string.Equals(b.Specs.Socket, cpu.Specs.Socket, StringComparison.OrdinalIgnoreCase) && b.Specs.MemoryType is not null))
                .FirstOrDefault();
            if (board is null) continue;
            var ram = Cheapest(Parts(ComponentSlot.Ram).Where(r =>
                r.Specs.MemoryType == board.Specs.MemoryType && (r.Specs.CapacityGb ?? 0) >= 16)).FirstOrDefault();
            if (ram is null) continue;

            var vga = profile == PcBuildProfile.Gaming || cpu.Specs.HasIntegratedGraphics != true
                ? Cheapest(Parts(ComponentSlot.Vga).Where(v => v.Specs.PowerDraw is not null &&
                    (profile == PcBuildProfile.Office || v.BasePrice >= 8_000_000m))).FirstOrDefault()
                : null;

            // Chạy thử Builder tới bước VGA để biết công suất nguồn khuyến nghị rồi mới chọn PSU.
            var draft = builder.Reset().WithCpu(cpu).WithMainboard(board).WithRam(ram).WithVga(vga).Build();
            var psu = Cheapest(Parts(ComponentSlot.Psu).Where(p => p.Specs.Wattage >= draft.RecommendedPsu)).FirstOrDefault();
            var storage = Cheapest(Parts(ComponentSlot.Storage).Where(s => (s.Specs.CapacityGb ?? 0) >= 480)).FirstOrDefault();
            var pcCase = Cheapest(Parts(ComponentSlot.Case)).FirstOrDefault();
            var cooler = profile == PcBuildProfile.Gaming ? Cheapest(Parts(ComponentSlot.Cooler)).FirstOrDefault() : null;

            return Construct(builder, new PcPartSet(cpu, board, ram, vga, psu, storage, pcCase, cooler));
        }

        return Construct(builder, new PcPartSet());
    }
}
