using System.ComponentModel.DataAnnotations;

namespace ElectroShop.Api.Modules.ProductBuilder;

public sealed record PcBuildSelectionRequest(
    [Range(1, int.MaxValue)] int? CpuId = null,
    [Range(1, int.MaxValue)] int? MainboardId = null,
    [Range(1, int.MaxValue)] int? RamId = null,
    [Range(1, int.MaxValue)] int? VgaId = null,
    [Range(1, int.MaxValue)] int? PsuId = null,
    [Range(1, int.MaxValue)] int? StorageId = null,
    [Range(1, int.MaxValue)] int? CaseId = null,
    [Range(1, int.MaxValue)] int? CoolerId = null);

public sealed record SavePcBuildRequest(
    [Required(ErrorMessage = "Vui lòng đặt tên cấu hình."),
               StringLength(100, MinimumLength = 1, ErrorMessage = "Tên cấu hình tối đa 100 ký tự.")] string BuildName,
    [Required] PcBuildSelectionRequest Selection);

public sealed record AddonQuoteRequest(
    [Range(1, int.MaxValue)] int ProductId,
    [MaxLength(10)] List<string>? AddonCodes);

public sealed record PcBuildSlotDto(string Slot, string Label, bool Required, int Step);

public sealed record PcPartDto(
    int ProductId, string Slot, string Name, decimal Price, int StockQuantity, string? ImageUrl,
    string? Socket, string? MemoryType, int? Wattage, int? PowerDraw, bool? HasIntegratedGraphics, int? CapacityGb);

public sealed record PcBuildLineDto(string Slot, string Label, int ProductId, string Name, decimal Price, int StockQuantity, string? ImageUrl);

public sealed record PcBuildIssueDto(string Severity, string? Slot, string Message);

public sealed record PcBuildPreviewDto(
    IReadOnlyList<PcBuildLineDto> Components,
    decimal TotalPrice,
    int EstimatedPower,
    int RecommendedPsu,
    bool IsComplete,
    bool IsCompatible,
    IReadOnlyList<PcBuildIssueDto> Issues,
    PcBuildSelectionRequest Selection);

public sealed record SavedPcBuildDto(
    int Id, string BuildName, decimal TotalPrice, DateTime CreatedAt,
    IReadOnlyList<PcBuildLineDto> Components, PcBuildSelectionRequest Selection);
