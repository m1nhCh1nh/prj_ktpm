namespace ElectroShop.Api.Shared.Contracts.Fakes;

public sealed class FakeProductQueryService : IProductQueryService
{
    private static readonly List<ProductDto> Products =
    [
        new(1, "Laptop Gaming Demo", "Laptop", 18_000_000m, 10, null),
        new(2, "Điện thoại Demo", "Phone", 12_500_000m, 8, null),
        new(3, "Linh kiện Demo", "Component", 3_000_000m, 10, null)
    ];

    public Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default) =>
        Task.FromResult(Products.FirstOrDefault(product => product.Id == id));

    public Task<bool> HasStockAsync(
        int productId,
        int quantity,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Products.Any(product =>
            product.Id == productId && quantity > 0 && product.StockQuantity >= quantity));

    public Task<List<ProductDto>> GetByIdsAsync(
        IEnumerable<int> ids,
        CancellationToken cancellationToken = default)
    {
        var idSet = ids.ToHashSet();
        return Task.FromResult(Products.Where(product => idSet.Contains(product.Id)).ToList());
    }

    public Task<List<ProductDto>> SearchAsync(
        int? categoryId,
        string? query,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Products
            .Where(product => string.IsNullOrWhiteSpace(query) ||
                              product.Name.Contains(query, StringComparison.OrdinalIgnoreCase))
            .ToList());
}

public sealed class FakeProductCommandService : IProductCommandService
{
    private int _nextId = 999;

    public Task<int> CreateProductAsync(
        CreateProductRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Interlocked.Increment(ref _nextId));

    public Task<bool> AdjustStockAsync(
        int productId,
        int delta,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(productId > 0);
}

public sealed class FakeOrderValidationPipeline : IOrderValidationPipeline
{
    public Task<ValidationResult> ValidateAsync(
        CheckoutRequest request,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(request.Items.Count > 0 && request.Items.All(item => item.Quantity > 0)
            ? new ValidationResult(true)
            : new ValidationResult(false, "Giỏ hàng không hợp lệ."));
}

public sealed class FakeOrderLifecycleService : IOrderLifecycleService
{
    private int _nextOrderId = 1000;

    public Task<int> CreatePendingOrderAsync(
        CheckoutRequest request,
        decimal subTotal,
        decimal discount,
        decimal vat,
        decimal shippingFee,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(Interlocked.Increment(ref _nextOrderId));

    public Task<bool> TransitionStateAsync(
        int orderId,
        string targetState,
        string? note = null,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(orderId > 0 && !string.IsNullOrWhiteSpace(targetState));

    public Task<bool> TryConfirmSePayPaymentAsync(
        int orderId,
        decimal amount,
        DateTimeOffset transactionDate,
        string transactionId,
        CancellationToken cancellationToken = default) =>
        Task.FromResult(false);
}
