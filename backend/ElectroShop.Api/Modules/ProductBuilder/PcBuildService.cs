using System.Text.Json;
using ElectroShop.Api.Modules.ProductBuilder.Builder;
using ElectroShop.Api.Modules.ProductBuilder.Data;
using ElectroShop.Api.Modules.ProductBuilder.Factories;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.ProductBuilder;

/// <summary>Đọc linh kiện qua IProductQueryService (TV1) và dựng chúng thành ComponentItem bằng Factory.</summary>
public sealed class PcPartCatalog(IProductQueryService products, AppDbContext db, ProductFactoryProvider factories)
{
    public async Task<IReadOnlyList<ComponentItem>> GetPartsAsync(ComponentSlot slot, string? query, CancellationToken ct)
    {
        var all = await GetAllAsync(ct);
        var parts = all.TryGetValue(slot, out var items) ? items : [];
        var q = query?.Trim();
        return string.IsNullOrEmpty(q) ? parts : parts.Where(p => p.Name.Contains(q, StringComparison.OrdinalIgnoreCase)).ToList();
    }

    public async Task<IReadOnlyDictionary<ComponentSlot, IReadOnlyList<ComponentItem>>> GetAllAsync(CancellationToken ct)
    {
        var categories = await CategoryNamesAsync(ct);
        var summaries = await products.SearchAsync(null, null, ct);
        var result = new Dictionary<ComponentSlot, List<ComponentItem>>();
        foreach (var summary in summaries.Where(IsComponent))
        {
            var category = summary.CategoryId is int id ? categories.GetValueOrDefault(id) : null;
            if (ComponentSpecParser.ClassifySlot(category, summary.Name) == ComponentSlot.Other) continue;
            // Danh sách tìm kiếm không kèm SpecsJson; lấy bản chi tiết (đã cache ở proxy của TV1).
            var detail = await products.GetByIdAsync(summary.Id, ct) ?? summary;
            if (factories.Create(detail, category) is ComponentItem item)
                (result.TryGetValue(item.Slot, out var list) ? list : result[item.Slot] = []).Add(item);
        }
        return result.ToDictionary(pair => pair.Key,
            pair => (IReadOnlyList<ComponentItem>)pair.Value.OrderBy(i => i.BasePrice).ToList());
    }

    public async Task<ComponentItem?> GetAsync(int productId, CancellationToken ct)
    {
        var product = await products.GetByIdAsync(productId, ct);
        if (product is null || !IsComponent(product)) return null;
        var category = product.CategoryId is int id ? (await CategoryNamesAsync(ct)).GetValueOrDefault(id) : null;
        return factories.Create(product, category) as ComponentItem;
    }

    private Task<Dictionary<int, string>> CategoryNamesAsync(CancellationToken ct) =>
        db.Categories.AsNoTracking().ToDictionaryAsync(c => c.Id, c => c.Name, ct);

    private static bool IsComponent(ProductDto product) =>
        string.Equals(product.ProductType, "Component", StringComparison.OrdinalIgnoreCase);
}

public sealed class PcBuildService(
    PcPartCatalog catalog,
    PcDirector director,
    Func<IPcBuildBuilder> builderFactory,
    AppDbContext db)
{
    public const int MaxSavedBuildsPerUser = 20;
    private static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web);

    public static IReadOnlyList<PcBuildSlotDto> Slots { get; } =
        new[] { ComponentSlot.Cpu, ComponentSlot.Mainboard, ComponentSlot.Ram, ComponentSlot.Vga, ComponentSlot.Psu,
                ComponentSlot.Storage, ComponentSlot.Case, ComponentSlot.Cooler }
            .Select((slot, index) => new PcBuildSlotDto(SlotInfo.Key(slot), SlotInfo.Label(slot),
                PcBuildBuilder.RequiredSlots.Contains(slot), index + 1))
            .ToList();

    public async Task<IReadOnlyList<PcPartDto>> GetPartsAsync(ComponentSlot slot, string? query, CancellationToken ct) =>
        (await catalog.GetPartsAsync(slot, query, ct)).Select(ToPartDto).ToList();

    public async Task<PcBuildPreviewDto> PreviewAsync(PcBuildSelectionRequest selection, CancellationToken ct)
    {
        var missing = new List<PcBuildIssueDto>();
        async Task<ComponentItem?> Load(int? id, ComponentSlot slot)
        {
            if (id is not int productId) return null;
            var item = await catalog.GetAsync(productId, ct);
            if (item is null)
                missing.Add(new("error", SlotInfo.Key(slot), $"Sản phẩm #{productId} không tồn tại hoặc đã ngừng bán."));
            return item;
        }

        var parts = new PcPartSet(
            await Load(selection.CpuId, ComponentSlot.Cpu), await Load(selection.MainboardId, ComponentSlot.Mainboard),
            await Load(selection.RamId, ComponentSlot.Ram), await Load(selection.VgaId, ComponentSlot.Vga),
            await Load(selection.PsuId, ComponentSlot.Psu), await Load(selection.StorageId, ComponentSlot.Storage),
            await Load(selection.CaseId, ComponentSlot.Case), await Load(selection.CoolerId, ComponentSlot.Cooler));
        return ToDto(director.Construct(builderFactory(), parts), missing);
    }

    public async Task<PcBuildPreviewDto> SuggestAsync(PcBuildProfile profile, CancellationToken ct) =>
        ToDto(director.ConstructSuggested(builderFactory(), profile, await catalog.GetAllAsync(ct)), []);

    public async Task<SavedPcBuildDto> SaveAsync(int userId, SavePcBuildRequest request, CancellationToken ct)
    {
        var preview = await PreviewAsync(request.Selection, ct);
        if (preview.Components.Count == 0)
            throw new ApiException(StatusCodes.Status400BadRequest, "Cấu hình chưa có linh kiện nào.");
        if (!preview.IsCompatible)
            throw new ApiException(StatusCodes.Status400BadRequest, "Cấu hình có linh kiện không tương thích, hãy sửa trước khi lưu.");
        if (await db.Set<PcBuildRecord>().CountAsync(b => b.UserId == userId, ct) >= MaxSavedBuildsPerUser)
            throw new ApiException(StatusCodes.Status400BadRequest, $"Mỗi tài khoản lưu tối đa {MaxSavedBuildsPerUser} cấu hình.");

        var record = new PcBuildRecord
        {
            UserId = userId,
            BuildName = request.BuildName.Trim(),
            ComponentsJson = JsonSerializer.Serialize(preview.Components, Json),
            TotalPrice = preview.TotalPrice,
            CreatedAt = DateTime.UtcNow
        };
        db.Add(record);
        await db.SaveChangesAsync(ct);
        return ToSavedDto(record);
    }

    public async Task<IReadOnlyList<SavedPcBuildDto>> ListAsync(int userId, CancellationToken ct)
    {
        var records = await db.Set<PcBuildRecord>().AsNoTracking().Where(b => b.UserId == userId)
            .OrderByDescending(b => b.CreatedAt).ThenByDescending(b => b.Id).ToListAsync(ct);
        return records.Select(ToSavedDto).ToList();
    }

    public async Task<bool> DeleteAsync(int userId, int id, CancellationToken ct) =>
        await db.Set<PcBuildRecord>().Where(b => b.Id == id && b.UserId == userId).ExecuteDeleteAsync(ct) > 0;

    private static SavedPcBuildDto ToSavedDto(PcBuildRecord record)
    {
        var lines = JsonSerializer.Deserialize<List<PcBuildLineDto>>(record.ComponentsJson, Json) ?? [];
        return new SavedPcBuildDto(record.Id, record.BuildName, record.TotalPrice, record.CreatedAt, lines, ToSelection(lines));
    }

    private static PcBuildPreviewDto ToDto(PcBuild build, IReadOnlyList<PcBuildIssueDto> extraIssues)
    {
        var lines = build.Components.Select(c => new PcBuildLineDto(SlotInfo.Key(c.Slot), SlotInfo.Label(c.Slot),
            c.Id, c.Name, c.BasePrice, c.Product.StockQuantity, c.Product.ImageUrl)).ToList();
        var issues = extraIssues.Concat(build.Issues.Select(i => new PcBuildIssueDto(
            i.Severity == IssueSeverity.Error ? "error" : "warning", i.Slot is { } s ? SlotInfo.Key(s) : null, i.Message))).ToList();
        return new PcBuildPreviewDto(lines, build.TotalPrice, build.EstimatedPower, build.RecommendedPsu,
            build.IsComplete, build.IsCompatible && extraIssues.Count == 0, issues, ToSelection(lines));
    }

    private static PcBuildSelectionRequest ToSelection(IReadOnlyList<PcBuildLineDto> lines)
    {
        int? Id(ComponentSlot slot) => lines.FirstOrDefault(l => l.Slot == SlotInfo.Key(slot))?.ProductId;
        return new PcBuildSelectionRequest(Id(ComponentSlot.Cpu), Id(ComponentSlot.Mainboard), Id(ComponentSlot.Ram),
            Id(ComponentSlot.Vga), Id(ComponentSlot.Psu), Id(ComponentSlot.Storage), Id(ComponentSlot.Case), Id(ComponentSlot.Cooler));
    }

    private static PcPartDto ToPartDto(ComponentItem item) => new(item.Id, SlotInfo.Key(item.Slot), item.Name, item.BasePrice,
        item.Product.StockQuantity, item.Product.ImageUrl, item.Specs.Socket, item.Specs.MemoryType, item.Specs.Wattage,
        item.Specs.PowerDraw, item.Specs.HasIntegratedGraphics, item.Specs.CapacityGb);
}
