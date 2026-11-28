namespace ElectroShop.Api.Shared.Contracts;

public sealed record ProductDto(
    int Id,
    string Name,
    string ProductType,
    decimal BasePrice,
    int StockQuantity,
    string? ImageUrl,
    string? SpecsJson = null,
    string? Sku = null,
    int? CategoryId = null);

public sealed record CategoryTreeDto(
    int Id,
    string Name,
    IReadOnlyList<CategoryTreeDto> Children,
    IReadOnlyList<ProductDto> Products);

public sealed record CartItemDto(
    int ProductId,
    int Quantity,
    decimal UnitPriceAfterDecorator,
    string? AddonServicesSummary);

public sealed record CheckoutRequest(
    int UserId,
    List<CartItemDto> Items,
    string? VoucherCode,
    string ShippingMethod,
    string PaymentMethod);

public sealed record ValidationResult(bool IsValid, string? ErrorMessage = null);

public sealed record CreateProductRequest(
    string Name,
    string ProductType,
    decimal BasePrice,
    int StockQuantity,
    int CategoryId,
    string? SpecsJson);

public sealed record RegisterRequest(string FullName, string Email, string Password);

public sealed record LoginRequest(string Email, string Password);

public sealed record UserDto(int Id, string FullName, string Email, string Role);

public sealed record AuthResponse(string AccessToken, DateTime ExpiresAtUtc, UserDto User);
