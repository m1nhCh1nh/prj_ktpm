namespace ElectroShop.Api.Shared.Domain;

public sealed class Product : BaseEntity
{
    public required string Name { get; set; }
    public required string Sku { get; set; }
    public required string ProductType { get; set; }
    public decimal BasePrice { get; set; }
    public int StockQuantity { get; set; }
    public int CategoryId { get; set; }
    public string? SpecsJson { get; set; }
    public string? ImageUrl { get; set; }
    public bool IsActive { get; set; } = true;
    public Category? Category { get; set; }
}
