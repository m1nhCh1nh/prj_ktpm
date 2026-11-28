namespace ElectroShop.Api.Shared.Contracts;

// Integration contracts: TV4 supplies the real order reader; TV3 supplies voucher eligibility.
public sealed record AdminOrderItemDto(int ProductId, string ProductName, int Quantity, decimal UnitPrice);
public sealed record AdminOrderHistoryDto(string Status, string? Note, DateTime ChangedAt);
public sealed record AdminOrderDto(
    int Id, string OrderCode, int UserId, string CustomerName, string Email,
    string Status, decimal FinalTotal, string PaymentMethod, DateTime CreatedAt,
    IReadOnlyList<AdminOrderItemDto> Items, IReadOnlyList<AdminOrderHistoryDto> History,
    IReadOnlyList<string> AllowedActions);

public interface IAdminOrderQueryService
{
    bool IsDemo { get; }
    Task<IReadOnlyList<AdminOrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default);
}

public interface IVoucherEligibilityService
{
    Task<ValidationResult> ValidateAsync(string code, decimal subtotal, CancellationToken cancellationToken);
}
