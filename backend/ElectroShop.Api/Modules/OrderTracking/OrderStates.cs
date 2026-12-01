namespace ElectroShop.Api.Modules.OrderTracking;

public interface IOrderState
{
    OrderStatus Status { get; }
    IReadOnlyList<OrderStatus> AllowedTransitions { get; }
    void Transition(Order order, OrderStatus target);
}

public abstract class OrderState : IOrderState
{
    public abstract OrderStatus Status { get; }
    public abstract IReadOnlyList<OrderStatus> AllowedTransitions { get; }

    public void Transition(Order order, OrderStatus target)
    {
        if (order.Status != Status || !AllowedTransitions.Contains(target))
            throw new OrderRuleException("Không thể chuyển trạng thái đơn hàng theo yêu cầu.");
        order.Status = target;
    }
}

public sealed class PendingState : OrderState
{
    public override OrderStatus Status => OrderStatus.Pending;
    public override IReadOnlyList<OrderStatus> AllowedTransitions => [OrderStatus.Confirmed, OrderStatus.Cancelled];
}
public sealed class ConfirmedState : OrderState
{
    public override OrderStatus Status => OrderStatus.Confirmed;
    public override IReadOnlyList<OrderStatus> AllowedTransitions => [OrderStatus.Shipping, OrderStatus.Cancelled];
}
public sealed class ShippingState : OrderState
{
    public override OrderStatus Status => OrderStatus.Shipping;
    public override IReadOnlyList<OrderStatus> AllowedTransitions => [OrderStatus.Delivered];
}
public sealed class DeliveredState : OrderState
{
    public override OrderStatus Status => OrderStatus.Delivered;
    public override IReadOnlyList<OrderStatus> AllowedTransitions => [];
}
public sealed class CancelledState : OrderState
{
    public override OrderStatus Status => OrderStatus.Cancelled;
    public override IReadOnlyList<OrderStatus> AllowedTransitions => [];
}

public sealed class OrderStateRegistry(IEnumerable<IOrderState> states)
{
    private readonly Dictionary<OrderStatus, IOrderState> _states = states.ToDictionary(x => x.Status);
    public IOrderState Get(OrderStatus status) => _states[status];
}

public sealed class OrderRuleException(string message) : Exception(message);
