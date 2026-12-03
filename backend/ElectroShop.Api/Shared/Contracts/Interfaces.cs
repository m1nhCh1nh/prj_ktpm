namespace ElectroShop.Api.Shared.Contracts;

public interface IProductQueryService
{
    Task<ProductDto?> GetByIdAsync(int id, CancellationToken cancellationToken = default);
    Task<bool> HasStockAsync(int productId, int quantity, CancellationToken cancellationToken = default);
    Task<List<ProductDto>> GetByIdsAsync(IEnumerable<int> ids, CancellationToken cancellationToken = default);
    Task<List<ProductDto>> SearchAsync(
        int? categoryId,
        string? query,
        CancellationToken cancellationToken = default);
}

public interface IProductCommandService
{
    Task<int> CreateProductAsync(CreateProductRequest request, CancellationToken cancellationToken = default);
    Task<bool> AdjustStockAsync(int productId, int delta, CancellationToken cancellationToken = default);
}

public interface IOrderValidationPipeline
{
    Task<ValidationResult> ValidateAsync(
        CheckoutRequest request,
        CancellationToken cancellationToken = default);
}

public interface IOrderLifecycleService
{
    Task<int> CreatePendingOrderAsync(
        CheckoutRequest request,
        decimal subTotal,
        decimal discount,
        decimal vat,
        decimal shippingFee,
        CancellationToken cancellationToken = default);

    Task<bool> TransitionStateAsync(
        int orderId,
        string targetState,
        string? note = null,
        CancellationToken cancellationToken = default);

    Task<bool> TryConfirmSePayPaymentAsync(
        int orderId,
        decimal amount,
        DateTimeOffset transactionDate,
        string transactionId,
        CancellationToken cancellationToken = default);
}

public interface IAuthService
{
    Task<AuthResponse?> RegisterAsync(
        RegisterRequest request,
        CancellationToken cancellationToken = default);
    Task<AuthResponse?> LoginAsync(LoginRequest request, CancellationToken cancellationToken = default);
}
