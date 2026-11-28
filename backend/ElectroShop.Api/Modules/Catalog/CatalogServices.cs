using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Data;
using ElectroShop.Api.Shared.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Caching.Memory;

namespace ElectroShop.Api.Modules.Catalog;

public sealed class CategoryNode(int id, string name)
{
    private readonly List<CategoryNode> _children = [];
    private readonly List<ProductLeaf> _products = [];

    public int Id { get; } = id;
    public string Name { get; } = name;
    public IReadOnlyList<CategoryNode> Children => _children;
    public IReadOnlyList<ProductLeaf> Products => _products;

    public void Add(CategoryNode child) => _children.Add(child);
    public void Add(ProductLeaf product) => _products.Add(product);
}

public sealed record ProductLeaf(ProductDto Product);

public sealed class CategoryTreeService(AppDbContext dbContext)
{
    public async Task<IReadOnlyList<CategoryTreeDto>> GetTreeAsync(CancellationToken cancellationToken)
    {
        var categories = await dbContext.Categories
            .AsNoTracking()
            .Include(category => category.Products.Where(product => product.IsActive))
            .OrderBy(category => category.Name)
            .ToListAsync(cancellationToken);

        var nodes = categories.ToDictionary(category => category.Id,
            category => new CategoryNode(category.Id, category.Name));

        foreach (var category in categories)
        {
            var node = nodes[category.Id];
            foreach (var product in category.Products)
            {
                node.Add(new ProductLeaf(ToDto(product)));
            }

            if (category.ParentCategoryId is int parentId && nodes.TryGetValue(parentId, out var parent))
            {
                parent.Add(node);
            }
        }

        return categories
            .Where(category => category.ParentCategoryId is null)
            .Select(category => ToDto(nodes[category.Id]))
            .ToList();
    }

    private static CategoryTreeDto ToDto(CategoryNode node) =>
        new(node.Id, node.Name, node.Children.Select(ToDto).ToList(),
            node.Products.Select(product => product.Product).ToList());

    private static ProductDto ToDto(Product product) =>
        new(product.Id, product.Name, product.ProductType, product.BasePrice, product.StockQuantity, product.ImageUrl);
}

public sealed class CachedProductRepositoryProxy(
    AppDbContext dbContext,
    IMemoryCache cache,
    ProductCacheVersion cacheVersion) : IProductQueryService
{
    private static readonly TimeSpan CacheDuration = TimeSpan.FromMinutes(2);

    public async Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default)
    {
        var key = $"catalog:{cacheVersion.Value}:product:{id}";
        if (cache.TryGetValue(key, out ProductDto? cached))
        {
            return cached;
        }

        var product = await dbContext.Products.AsNoTracking()
            .Where(item => item.Id == id && item.IsActive)
            .Select(item => new ProductDto(item.Id, item.Name, item.ProductType,
                item.BasePrice, item.StockQuantity, item.ImageUrl, item.SpecsJson, item.Sku, item.CategoryId))
            .FirstOrDefaultAsync(cancellationToken);

        if (product is not null)
        {
            cache.Set(key, product, CacheDuration);
        }

        return product;
    }

    public async Task<bool> HasStockAsync(
        int productId,
        int quantity,
        CancellationToken cancellationToken = default)
    {
        if (quantity <= 0)
        {
            return false;
        }

        return await dbContext.Products.AsNoTracking()
            .AnyAsync(product => product.Id == productId && product.IsActive &&
                                 product.StockQuantity >= quantity, cancellationToken);
    }

    public async Task<List<ProductDto>> GetByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
    {
        var requestedIds = ids.Distinct().ToArray();
        return await dbContext.Products.AsNoTracking()
            .Where(product => requestedIds.Contains(product.Id) && product.IsActive)
            .Select(product => new ProductDto(product.Id, product.Name, product.ProductType,
                product.BasePrice, product.StockQuantity, product.ImageUrl, null, product.Sku, product.CategoryId))
            .ToListAsync(cancellationToken);
    }

    public async Task<List<ProductDto>> SearchAsync(
        int? categoryId,
        string? query,
        CancellationToken cancellationToken = default)
    {
        var normalizedQuery = query?.Trim();
        var key = $"catalog:{cacheVersion.Value}:search:{categoryId}:{normalizedQuery?.ToLowerInvariant()}";
        if (cache.TryGetValue(key, out List<ProductDto>? cached))
        {
            return cached!;
        }

        var products = dbContext.Products.AsNoTracking().Where(product => product.IsActive);
        if (categoryId is not null)
        {
            var categories = await dbContext.Categories.AsNoTracking()
                .Select(category => new { category.Id, category.ParentCategoryId }).ToListAsync(cancellationToken);
            var ids = new HashSet<int> { categoryId.Value };
            var pending = new Queue<int>(); pending.Enqueue(categoryId.Value);
            while (pending.TryDequeue(out var parent))
                foreach (var child in categories.Where(c => c.ParentCategoryId == parent))
                    if (ids.Add(child.Id)) pending.Enqueue(child.Id);
            products = products.Where(product => ids.Contains(product.CategoryId));
        }

        if (!string.IsNullOrWhiteSpace(normalizedQuery))
        {
            products = products.Where(product => product.Name.Contains(normalizedQuery));
        }

        var results = await products
            .OrderBy(product => product.Name)
            .Select(product => new ProductDto(product.Id, product.Name, product.ProductType,
                product.BasePrice, product.StockQuantity, product.ImageUrl, null, product.Sku, product.CategoryId))
            .ToListAsync(cancellationToken);
        cache.Set(key, results, CacheDuration);
        return results;
    }
}

public sealed class AppConfigManager
{
    private readonly Lazy<decimal> _vatRate;

    public AppConfigManager(IConfiguration configuration)
    {
        _vatRate = new Lazy<decimal>(() =>
            configuration.GetValue<decimal?>("AppConfig:VatRate") ?? 0.10m);
    }

    public decimal VatRate => _vatRate.Value;
}

public static class CatalogServiceExtensions
{
    public static IServiceCollection AddCatalogModule(this IServiceCollection services)
    {
        services.AddScoped<IProductQueryService, CachedProductRepositoryProxy>();
        services.AddScoped<CategoryTreeService>();
        services.AddSingleton<AppConfigManager>();
        services.AddScoped<IAuthService, AuthService>();
        return services;
    }
}
