using System.Net;
using System.Net.Mail;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.OrderTracking;

public sealed record OrderStateChanged(Order Order, OrderStatus? Previous, OrderStatus Current, string? Note);

public interface IOrderObserver
{
    Task OnStateChangedAsync(OrderStateChanged change, CancellationToken cancellationToken);
}

// Transactional observers run before commit; external notifications run only after commit.
public interface IPostCommitOrderObserver : IOrderObserver { }

public sealed class InventoryUpdateObserver(IProductCommandService products) : IOrderObserver
{
    public async Task OnStateChangedAsync(OrderStateChanged change, CancellationToken cancellationToken)
    {
        var multiplier = change switch
        {
            { Previous: OrderStatus.Pending, Current: OrderStatus.Confirmed } => -1,
            { Previous: OrderStatus.Confirmed, Current: OrderStatus.Cancelled } => 1,
            _ => 0
        };
        if (multiplier == 0) return;

        foreach (var group in change.Order.Items.GroupBy(x => x.ProductId).OrderBy(x => x.Key))
        {
            var quantity = checked(group.Sum(x => x.Quantity) * multiplier);
            if (!await products.AdjustStockAsync(group.Key, quantity, cancellationToken))
                throw new OrderRuleException("Không thể cập nhật tồn kho. Vui lòng kiểm tra số lượng sản phẩm.");
        }
    }
}

public sealed class OrderHistoryObserver : IOrderObserver
{
    public Task OnStateChangedAsync(OrderStateChanged change, CancellationToken cancellationToken)
    {
        change.Order.Histories.Add(new OrderStatusHistory
        {
            OldStatus = change.Previous,
            NewStatus = change.Current,
            Note = change.Note,
            ChangedAt = DateTime.UtcNow
        });
        return Task.CompletedTask;
    }
}

public sealed class EmailNotificationObserver(
    AppDbContext db, IConfiguration configuration, ILogger<EmailNotificationObserver> logger) : IPostCommitOrderObserver
{
    public async Task OnStateChangedAsync(OrderStateChanged change, CancellationToken cancellationToken)
    {
        var host = configuration["OrderTracking:Smtp:Host"];
        var sender = configuration["OrderTracking:Smtp:From"];
        if (string.IsNullOrWhiteSpace(host) || string.IsNullOrWhiteSpace(sender))
        {
            logger.LogInformation("Email notification for order {OrderCode}: {Status} (SMTP not configured)",
                change.Order.OrderCode, change.Current);
            return;
        }

        var email = await db.Users.AsNoTracking().Where(x => x.Id == change.Order.UserId)
            .Select(x => x.Email).SingleOrDefaultAsync(cancellationToken);
        if (email is null) return;

        using var client = new SmtpClient(host, configuration.GetValue("OrderTracking:Smtp:Port", 587))
        {
            EnableSsl = configuration.GetValue("OrderTracking:Smtp:EnableSsl", true)
        };
        var username = configuration["OrderTracking:Smtp:Username"];
        if (!string.IsNullOrWhiteSpace(username))
            client.Credentials = new NetworkCredential(username, configuration["OrderTracking:Smtp:Password"]);
        using var message = new MailMessage(sender, email,
            $"ElectroShop - Đơn hàng {change.Order.OrderCode}",
            $"Trạng thái đơn hàng: {OrderStatusLabels.Get(change.Current)}.");
        await client.SendMailAsync(message, cancellationToken);
    }
}

public static class OrderStatusLabels
{
    public static string Get(OrderStatus status) => status switch
    {
        OrderStatus.Pending => "Chờ xác nhận",
        OrderStatus.Confirmed => "Đã xác nhận",
        OrderStatus.Shipping => "Đang giao",
        OrderStatus.Delivered => "Đã giao",
        OrderStatus.Cancelled => "Đã hủy",
        _ => status.ToString()
    };
}
