using System.Security.Claims;
using ElectroShop.Api.Shared.Contracts;
using ElectroShop.Api.Shared.Data;
using Microsoft.EntityFrameworkCore;

namespace ElectroShop.Api.Modules.OrderTracking;

public sealed class OrderLifecycleService(
    AppDbContext db, IProductQueryService products, OrderStateRegistry states,
    IEnumerable<IOrderObserver> observers, ILogger<OrderLifecycleService> logger,
    IHttpContextAccessor httpContextAccessor) : IOrderLifecycleService
{
    public async Task<int> CreatePendingOrderAsync(CheckoutRequest request, decimal subTotal,
        decimal discount, decimal vat, decimal shippingFee, CancellationToken cancellationToken = default)
    {
        // Checkout must populate UserId from JWT, never from client JSON. Guard this boundary too.
        if (httpContextAccessor.HttpContext is { } context &&
            (context.User.Identity?.IsAuthenticated != true ||
             !int.TryParse(context.User.FindFirstValue(ClaimTypes.NameIdentifier), out var callerId) ||
             callerId != request.UserId))
            throw new OrderRuleException("Tài khoản đặt hàng không hợp lệ.");

        if (request.UserId <= 0 || request.Items is not { Count: > 0 } ||
            request.Items.Any(x => x.ProductId <= 0 || x.Quantity <= 0 || x.UnitPriceAfterDecorator < 0) ||
            subTotal < 0 || discount < 0 || discount > subTotal || vat < 0 || shippingFee < 0 ||
            string.IsNullOrWhiteSpace(request.PaymentMethod) || request.PaymentMethod.Length > 30 ||
            request.VoucherCode?.Length > 100)
            throw new OrderRuleException("Thông tin đặt hàng không hợp lệ.");
        if (!await db.Users.AnyAsync(x => x.Id == request.UserId, cancellationToken))
            throw new OrderRuleException("Không tìm thấy tài khoản đặt hàng.");
        if (request.Items.Sum(x => x.UnitPriceAfterDecorator * x.Quantity) != subTotal)
            throw new OrderRuleException("Tổng tiền sản phẩm không khớp.");

        var productIds = request.Items.Select(x => x.ProductId).Distinct().ToArray();
        var catalog = (await products.GetByIdsAsync(productIds, cancellationToken)).ToDictionary(x => x.Id);
        if (productIds.Any(id => !catalog.ContainsKey(id)))
            throw new OrderRuleException("Sản phẩm không tồn tại.");

        var order = new Order
        {
            UserId = request.UserId,
            OrderCode = $"ES-{Guid.NewGuid():N}",
            PaymentMethod = request.PaymentMethod,
            VoucherCode = request.VoucherCode,
            SubTotal = subTotal,
            DiscountAmount = discount,
            VatAmount = vat,
            ShippingFee = shippingFee,
            FinalTotal = subTotal - discount + vat + shippingFee,
            Items = request.Items.Select(x => new OrderItem
            {
                ProductId = x.ProductId, ProductName = catalog[x.ProductId].Name,
                Quantity = x.Quantity, UnitPrice = x.UnitPriceAfterDecorator,
                AddonServicesJson = x.AddonServicesSummary is null ? null :
                    System.Text.Json.JsonSerializer.Serialize(x.AddonServicesSummary),
                LineTotal = x.UnitPriceAfterDecorator * x.Quantity
            }).ToList()
        };
        var change = new OrderStateChanged(order, null, OrderStatus.Pending, "Đơn hàng đã được tạo.");
        db.Set<Order>().Add(order);
        await NotifyBeforeCommitAsync(change, cancellationToken);
        await db.SaveChangesAsync(cancellationToken);
        if (db.Database.CurrentTransaction is null)
            await NotifyAfterCommitAsync(change, cancellationToken);
        return order.Id;
    }

    // The shared contract returns false for a missing order or a business-rule rejection.
    // Admin should translate false into 400/404 ProblemDetails, not a successful response.
    public async Task<bool> TransitionStateAsync(int orderId, string targetState, string? note = null,
        CancellationToken cancellationToken = default)
    {
        // TV5 exposes this shared operation only through admin-authorized endpoints.
        if (httpContextAccessor.HttpContext is { } context &&
            (context.User.Identity?.IsAuthenticated != true || !context.User.IsInRole("Admin")))
            return false;
        try
        {
            return await TransitionAsync(orderId, null, targetState, note, cancellationToken);
        }
        catch (OrderRuleException) { return false; }
    }

    public Task<bool> CancelForCustomerAsync(int orderId, int userId, CancellationToken cancellationToken) =>
        TransitionAsync(orderId, userId, nameof(OrderStatus.Cancelled), "Khách hàng yêu cầu hủy đơn.", cancellationToken);

    public async Task<bool> TryConfirmSePayPaymentAsync(
        int orderId, decimal amount, DateTimeOffset transactionDate, string transactionId,
        CancellationToken cancellationToken = default)
    {
        if (orderId <= 0 || amount <= 0 || string.IsNullOrWhiteSpace(transactionId) || transactionId.Length > 100)
            return false;

        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        OrderStateChanged change;
        try
        {
            var historyNote = $"SePay xác nhận giao dịch {transactionId}.";
            if (await db.Set<OrderStatusHistory>().AnyAsync(x => x.Note == historyNote, cancellationToken))
                return false;

            var order = await db.Set<Order>().Include(x => x.Items)
                .SingleOrDefaultAsync(x => x.Id == orderId, cancellationToken);
            if (order is null || order.Status != OrderStatus.Pending ||
                !(order.PaymentMethod.Equals("SePay", StringComparison.OrdinalIgnoreCase) ||
                  order.PaymentMethod.Equals("VietQr", StringComparison.OrdinalIgnoreCase)) ||
                transactionDate.UtcDateTime < order.CreatedAt ||
                Math.Round(order.FinalTotal, 0, MidpointRounding.AwayFromZero) != amount)
                return false;

            states.Get(order.Status).Transition(order, OrderStatus.Confirmed);
            change = new OrderStateChanged(order, OrderStatus.Pending, OrderStatus.Confirmed,
                historyNote);
            await NotifyBeforeCommitAsync(change, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            return false;
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            throw;
        }

        await NotifyAfterCommitAsync(change, cancellationToken);
        return true;
    }

    private async Task<bool> TransitionAsync(int orderId, int? userId, string targetState, string? note,
        CancellationToken cancellationToken)
    {
        if (!Enum.TryParse<OrderStatus>(targetState, true, out var target) ||
            !Enum.GetNames<OrderStatus>().Any(x => x.Equals(targetState, StringComparison.OrdinalIgnoreCase)) ||
            note?.Length > 500)
            throw new OrderRuleException("Trạng thái hoặc ghi chú không hợp lệ.");

        // Inventory updates must enlist in this same scoped AppDbContext transaction.
        await using var transaction = await db.Database.BeginTransactionAsync(cancellationToken);
        OrderStateChanged change;
        try
        {
            var order = await db.Set<Order>().Include(x => x.Items)
                .SingleOrDefaultAsync(x => x.Id == orderId && (!userId.HasValue || x.UserId == userId.Value), cancellationToken);
            if (order is null) return false;
            var oldStatus = order.Status;
            states.Get(oldStatus).Transition(order, target);
            change = new OrderStateChanged(order, oldStatus, target, note);
            await NotifyBeforeCommitAsync(change, cancellationToken);
            await db.SaveChangesAsync(cancellationToken);
            await transaction.CommitAsync(cancellationToken);
        }
        catch (DbUpdateConcurrencyException)
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            throw new OrderRuleException("Đơn hàng vừa được cập nhật. Vui lòng tải lại.");
        }
        catch
        {
            await transaction.RollbackAsync(CancellationToken.None);
            db.ChangeTracker.Clear();
            throw;
        }

        await NotifyAfterCommitAsync(change, cancellationToken);
        return true;
    }

    private async Task NotifyBeforeCommitAsync(OrderStateChanged change, CancellationToken ct)
    {
        foreach (var observer in observers.Where(x => x is not IPostCommitOrderObserver))
            await observer.OnStateChangedAsync(change, ct);
    }

    private async Task NotifyAfterCommitAsync(OrderStateChanged change, CancellationToken ct)
    {
        foreach (var observer in observers.OfType<IPostCommitOrderObserver>())
        {
            try { await observer.OnStateChangedAsync(change, ct); }
            catch (Exception ex)
            {
                logger.LogWarning(ex, "Post-commit notification failed for order {OrderId}", change.Order.Id);
            }
        }
    }
}
