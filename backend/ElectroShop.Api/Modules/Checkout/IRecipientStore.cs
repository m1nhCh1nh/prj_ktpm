namespace ElectroShop.Api.Modules.Checkout;

/// <summary>Lưu địa chỉ giao hàng theo đơn. Hợp đồng chung (CheckoutRequest) chưa có trường địa chỉ nên Checkout giữ riêng.</summary>
public interface IRecipientStore
{
    Task SaveAsync(int orderId, int userId, RecipientInfo recipient, CancellationToken cancellationToken);
    Task<RecipientInfo?> FindLatestAsync(int userId, CancellationToken cancellationToken);
}
