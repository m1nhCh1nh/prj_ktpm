using ElectroShop.Api.Shared.Common;

namespace ElectroShop.Api.Modules.Checkout.Payment;

public sealed record PaymentRequest(int OrderId, decimal Amount, string Description);

public sealed record PaymentBankInfo(string BankName, string AccountNo, string AccountName);

/// <summary>Kết quả chuẩn hóa mà mọi cổng thanh toán đều trả về cho Facade/Frontend.</summary>
/// <param name="Kind">"QrImage" (hiển thị mã QR) hoặc "Simulated" (giao dịch giả lập, không có tiền thật).</param>
/// <param name="Status">"AwaitingPayment" | "Failed".</param>
public sealed record PaymentInstruction(
    string Method, string Kind, string Status, bool IsSimulated, string Reference, decimal Amount,
    string Message, string? QrImageUrl, PaymentBankInfo? Bank, string? TransferNote, DateTime? ExpiresAtUtc);

/// <summary>Target interface của Adapter: Facade chỉ biết giao diện này, không biết VnPay/MoMo/VietQR.</summary>
public interface IPaymentGateway
{
    string Method { get; }
    string DisplayName { get; }
    string Description { get; }
    bool IsSimulated { get; }
    Task<PaymentInstruction> CreatePaymentAsync(PaymentRequest request, CancellationToken cancellationToken);
}

public sealed class PaymentGatewayResolver(IEnumerable<IPaymentGateway> gateways)
{
    private readonly IReadOnlyList<IPaymentGateway> _gateways = gateways.ToList();
    public IReadOnlyList<IPaymentGateway> All => _gateways;

    public IPaymentGateway Resolve(string? method) =>
        _gateways.FirstOrDefault(g => g.Method.Equals(method?.Trim(), StringComparison.OrdinalIgnoreCase))
        ?? throw new ApiException(400, "Phương thức thanh toán không hợp lệ.");
}
