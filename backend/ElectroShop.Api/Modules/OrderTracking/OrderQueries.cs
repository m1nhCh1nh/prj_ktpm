using System.Text.Json;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.OrderTracking;

public sealed class OrderQueries(AppDbContext db, OrderStateRegistry states)
{
    private string[] AllowedActions(OrderStatus status) =>
        states.Get(status).AllowedTransitions.Contains(OrderStatus.Cancelled) ? ["cancel"] : [];

    public async Task<IReadOnlyList<OrderSummaryDto>> GetMyOrdersAsync(int userId, CancellationToken ct)
    {
        var orders = await db.Set<Order>().AsNoTracking().Where(x => x.UserId == userId)
            .OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .Select(x => new { x.Id, x.OrderCode, x.Status, x.FinalTotal, x.CreatedAt,
                ItemCount = x.Items.Sum(i => i.Quantity) }).ToListAsync(ct);
        return orders.Select(x => new OrderSummaryDto(x.Id, x.OrderCode, x.Status.ToString(),
            x.FinalTotal, x.CreatedAt, x.ItemCount, AllowedActions(x.Status))).ToList();
    }

    public async Task<OrderDetailDto?> GetDetailAsync(int id, int userId, CancellationToken ct)
    {
        var order = await db.Set<Order>().AsNoTracking().Include(x => x.Items).Include(x => x.Histories)
            .AsSplitQuery().SingleOrDefaultAsync(x => x.Id == id && x.UserId == userId, ct);
        if (order is null) return null;
        return new OrderDetailDto(order.Id, order.OrderCode, order.Status.ToString(), order.SubTotal,
            order.DiscountAmount, order.VatAmount, order.ShippingFee, order.FinalTotal, order.PaymentMethod,
            order.CreatedAt, AllowedActions(order.Status),
            order.Items.OrderBy(x => x.Id).Select(x => new OrderItemDto(x.Id, x.ProductId, x.ProductName,
                x.Quantity, x.UnitPrice, ReadAddon(x.AddonServicesJson), x.LineTotal)).ToList(),
            order.Histories.OrderBy(x => x.ChangedAt).ThenBy(x => x.Id).Select(x =>
                new OrderHistoryDto(x.Id, x.OldStatus?.ToString(), x.NewStatus.ToString(), x.Note, x.ChangedAt)).ToList());
    }

    public async Task<IReadOnlyList<OrderNotificationDto>> GetNotificationsAsync(int userId, CancellationToken ct)
    {
        var entries = await (from h in db.Set<OrderStatusHistory>().AsNoTracking()
                             join order in db.Set<Order>().AsNoTracking() on h.OrderId equals order.Id
                             where order.UserId == userId
                             orderby h.ChangedAt descending, h.Id descending
                             select new { h.Id, OrderId = order.Id, order.OrderCode, h.NewStatus, h.ChangedAt })
            .Take(30).ToListAsync(ct);
        return entries.Select(x => new OrderNotificationDto(x.Id, x.OrderId, x.OrderCode,
            x.NewStatus.ToString(), x.ChangedAt)).ToList();
    }

    private static string? ReadAddon(string? json) =>
        json is null ? null : JsonSerializer.Deserialize<string>(json);
}
