using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.OrderTracking;

// TV5 reads TV4 orders through the shared contract, including the same allowed transitions.
public sealed class AdminOrderQueryService(AppDbContext db, OrderStateRegistry states) : IAdminOrderQueryService
{
    public bool IsDemo => false;

    public async Task<IReadOnlyList<AdminOrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        var orders = await db.Set<Order>().AsNoTracking().Include(x => x.Items).Include(x => x.Histories)
            .AsSplitQuery().OrderByDescending(x => x.CreatedAt).ThenByDescending(x => x.Id)
            .ToListAsync(cancellationToken);
        var userIds = orders.Select(x => x.UserId).Distinct().ToArray();
        var users = await db.Users.AsNoTracking().Where(x => userIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id, cancellationToken);

        return orders.Select(order => new AdminOrderDto(
            order.Id, order.OrderCode, order.UserId, users[order.UserId].FullName, users[order.UserId].Email,
            order.Status.ToString(), order.FinalTotal, order.PaymentMethod, order.CreatedAt,
            order.Items.OrderBy(x => x.Id).Select(x => new AdminOrderItemDto(
                x.ProductId, x.ProductName, x.Quantity, x.UnitPrice)).ToList(),
            order.Histories.OrderBy(x => x.ChangedAt).ThenBy(x => x.Id).Select(x => new AdminOrderHistoryDto(
                x.NewStatus.ToString(), x.Note, x.ChangedAt)).ToList(),
            states.Get(order.Status).AllowedTransitions.Select(x => x.ToString()).ToList())).ToList();
    }
}
