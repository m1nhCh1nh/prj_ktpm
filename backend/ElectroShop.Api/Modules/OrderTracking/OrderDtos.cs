namespace ElectroShop.Api.Modules.OrderTracking;

public sealed record OrderItemDto(int Id, int ProductId, string ProductName, int Quantity,
    decimal UnitPrice, string? AddonServicesSummary, decimal LineTotal);
public sealed record OrderHistoryDto(int Id, string? OldStatus, string NewStatus, string? Note, DateTime ChangedAt);
public sealed record OrderSummaryDto(int Id, string OrderCode, string Status, decimal FinalTotal,
    DateTime CreatedAt, int ItemCount, string[] AllowedActions);
public sealed record OrderDetailDto(int Id, string OrderCode, string Status, decimal SubTotal,
    decimal DiscountAmount, decimal VatAmount, decimal ShippingFee, decimal FinalTotal, string PaymentMethod,
    DateTime CreatedAt, string[] AllowedActions, IReadOnlyList<OrderItemDto> Items, IReadOnlyList<OrderHistoryDto> Histories);
public sealed record OrderNotificationDto(int Id, int OrderId, string OrderCode, string Status, DateTime ChangedAt);
