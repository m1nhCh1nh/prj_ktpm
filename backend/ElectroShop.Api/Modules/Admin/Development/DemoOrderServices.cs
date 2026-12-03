using System.Text.Json;
using ElectroShop.Api.Shared.Common;
using ElectroShop.Api.Shared.Contracts;

namespace ElectroShop.Api.Modules.Admin.Development;

// Development fixture only. No inventory changes: the real TV4 observer owns those.
public sealed class DemoOrderServices : IAdminOrderQueryService, IOrderLifecycleService
{
    private readonly string _path;
    private readonly SemaphoreSlim _gate = new(1, 1);
    private static readonly JsonSerializerOptions JsonOptions = new() { WriteIndented = true };
    public bool IsDemo => true;

    public DemoOrderServices(IWebHostEnvironment environment)
    {
        _path = Path.Combine(environment.ContentRootPath, "App_Data", "admin-demo-orders.json");
    }

    public async Task<IReadOnlyList<AdminOrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try { return (await ReadAsync(cancellationToken)).OrderByDescending(o => o.CreatedAt).ToArray(); }
        finally { _gate.Release(); }
    }

    public async Task<int> CreatePendingOrderAsync(CheckoutRequest request, decimal subTotal, decimal discount,
        decimal vat, decimal shippingFee, CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var orders = await ReadAsync(cancellationToken);
            var id = orders.Max(o => o.Id) + 1;
            orders.Add(new(id, $"DH-{id}", request.UserId, "Khách hàng mẫu", "demo@example.test", "Pending",
                subTotal - discount + vat + shippingFee, request.PaymentMethod, DateTime.UtcNow,
                request.Items.Select(i => new AdminOrderItemDto(i.ProductId, $"Sản phẩm #{i.ProductId}",
                    i.Quantity, i.UnitPriceAfterDecorator)).ToArray(),
                [new("Pending", "Đơn mẫu; chưa kết nối TV4.", DateTime.UtcNow)], Actions("Pending")));
            await WriteAsync(orders, cancellationToken);
            return id;
        }
        finally { _gate.Release(); }
    }

    public async Task<bool> TransitionStateAsync(int orderId, string targetState, string? note = null,
        CancellationToken cancellationToken = default)
    {
        await _gate.WaitAsync(cancellationToken);
        try
        {
            var orders = await ReadAsync(cancellationToken);
            var index = orders.FindIndex(o => o.Id == orderId);
            if (index < 0) throw new ApiException(404, "Không tìm thấy đơn hàng.");
            var order = orders[index];
            if (!Actions(order.Status).Contains(targetState))
                throw new ApiException(400, "Không thể chuyển sang trạng thái này.");
            orders[index] = order with { Status = targetState, AllowedActions = Actions(targetState),
                History = [..order.History, new(targetState, note, DateTime.UtcNow)] };
            await WriteAsync(orders, cancellationToken);
            return true;
        }
        finally { _gate.Release(); }
    }

    public Task<bool> TryConfirmSePayPaymentAsync(int orderId, decimal amount, DateTimeOffset transactionDate, string transactionId,
        CancellationToken cancellationToken = default) => Task.FromResult(false);

    private async Task<List<AdminOrderDto>> ReadAsync(CancellationToken ct)
    {
        if (File.Exists(_path))
            return JsonSerializer.Deserialize<List<AdminOrderDto>>(await File.ReadAllTextAsync(_path, ct)) ?? [];
        var orders = Enumerable.Range(1, 8).Select(index =>
        {
            var status = index <= 3 ? "Pending" : index == 4 ? "Confirmed" : index == 5 ? "Shipping" : "Delivered";
            var created = DateTime.UtcNow.Date.AddDays(1 - index).AddHours(3);
            return new AdminOrderDto(1000 + index, $"DH-{1000 + index}", 100 + index,
                $"Khách hàng mẫu {index}", $"khach{index}@example.test", status,
                18_000_000m, "VietQr", created,
                [new(1, "Laptop Gaming Demo", 1, 18_000_000m)],
                [new(status, "Dữ liệu mẫu cho giao diện admin.", created)], Actions(status));
        }).ToList();
        await WriteAsync(orders, ct);
        return orders;
    }

    private async Task WriteAsync(List<AdminOrderDto> orders, CancellationToken ct)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(_path)!);
        var temp = _path + ".tmp";
        await File.WriteAllTextAsync(temp, JsonSerializer.Serialize(orders, JsonOptions), ct);
        File.Move(temp, _path, overwrite: true);
    }

    private static string[] Actions(string status) => status switch
    {
        "Pending" => ["Confirmed", "Cancelled"],
        "Confirmed" => ["Shipping", "Cancelled"],
        "Shipping" => ["Delivered"],
        _ => []
    };
}

public sealed class UnavailableOrderServices : IAdminOrderQueryService, IOrderLifecycleService
{
    public bool IsDemo => false;
    private static ApiException Missing() => new(503, "Chưa tích hợp dịch vụ đơn hàng TV4.");
    public Task<IReadOnlyList<AdminOrderDto>> GetOrdersAsync(CancellationToken cancellationToken = default) => throw Missing();
    public Task<int> CreatePendingOrderAsync(CheckoutRequest request, decimal subTotal, decimal discount, decimal vat,
        decimal shippingFee, CancellationToken cancellationToken = default) => throw Missing();
    public Task<bool> TransitionStateAsync(int orderId, string targetState, string? note = null,
        CancellationToken cancellationToken = default) => throw Missing();
    public Task<bool> TryConfirmSePayPaymentAsync(int orderId, decimal amount, DateTimeOffset transactionDate, string transactionId,
        CancellationToken cancellationToken = default) => throw Missing();
}

