using ElectroShop.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Shared.Data;

public static class DatabaseSeeder
{
    public static async Task SeedAsync(AppDbContext dbContext, CancellationToken cancellationToken = default)
    {
        if (await dbContext.Categories.AnyAsync(cancellationToken))
        {
            return;
        }

        var laptops = new Category { Name = "Laptop" };
        var phones = new Category { Name = "Điện thoại" };
        var components = new Category { Name = "Linh kiện" };
        dbContext.Categories.AddRange(laptops, phones, components);
        dbContext.Products.AddRange(
            new Product
            {
                Name = "Laptop Gaming Demo",
                Sku = "DEMO-LAPTOP-001",
                ProductType = "Laptop",
                BasePrice = 18_000_000m,
                StockQuantity = 10,
                Category = laptops,
                ImageUrl = "https://placehold.co/600x400?text=Laptop",
                SpecsJson = """{"cpu":"Intel Core i7","ram":"16GB","storage":"512GB SSD"}"""
            },
            new Product
            {
                Name = "Điện thoại Demo",
                Sku = "DEMO-PHONE-001",
                ProductType = "Phone",
                BasePrice = 12_500_000m,
                StockQuantity = 8,
                Category = phones,
                ImageUrl = "https://placehold.co/600x400?text=Phone",
                SpecsJson = """{"memory":"256GB","color":"Đen"}"""
            },
            new Product
            {
                Name = "Linh kiện Demo",
                Sku = "DEMO-COMPONENT-001",
                ProductType = "Component",
                BasePrice = 3_000_000m,
                StockQuantity = 10,
                Category = components,
                ImageUrl = "https://placehold.co/600x400?text=Component",
                SpecsJson = """{"type":"Demo"}"""
            });

        await dbContext.SaveChangesAsync(cancellationToken);
    }
}
