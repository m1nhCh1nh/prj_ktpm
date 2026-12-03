using ElectroShop.Api.Shared.Common;
using Microsoft.Extensions.Options;

namespace ElectroShop.Api.Modules.Checkout.Payment;

internal static class PaymentText
{
    public static long ToWholeVnd(decimal amount) => (long)Math.Round(amount, 0, MidpointRounding.AwayFromZero);

    /// <summary>Nội dung chuyển khoản/ghi chú: ASCII, không dấu, ngắn gọn để ngân hàng không cắt.</summary>
    public static string TransferNote(int orderId) => $"ELECTROSHOP DH{orderId}";
}

/// <summary>Adapter: VnPaySandboxClient -> IPaymentGateway.</summary>
public sealed class VnPayAdapter(VnPaySandboxClient client, TimeProvider time) : IPaymentGateway
{
    public string Method => PaymentMethods.VnPay;
    public string DisplayName => "VNPay";
    public string Description => "Thanh toán qua cổng VNPay (môi trường giả lập).";
    public bool IsSimulated => true;

    public Task<PaymentInstruction> CreatePaymentAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var txnRef = $"VNP{request.OrderId}{now:yyyyMMddHHmmss}";
        var note = PaymentText.TransferNote(request.OrderId);
        var result = client.CreateTransaction(txnRef, PaymentText.ToWholeVnd(request.Amount) * 100, note, now);
        if (result.ResponseCode != "00")
            throw new ApiException(502, $"VNPay từ chối giao dịch: {result.Message}");
        return Task.FromResult(new PaymentInstruction(
            Method, "Simulated", "AwaitingPayment", true, result.TxnRef, request.Amount,
            "Đã tạo giao dịch VNPay giả lập. Không có tiền thật bị trừ; cửa hàng sẽ xác nhận đơn sau.",
            null, null, note, now.AddMinutes(15)));
    }
}

/// <summary>Adapter: MoMoSandboxClient -> IPaymentGateway.</summary>
public sealed class MoMoAdapter(MoMoSandboxClient client, TimeProvider time) : IPaymentGateway
{
    public string Method => PaymentMethods.MoMo;
    public string DisplayName => "Ví MoMo";
    public string Description => "Thanh toán bằng ví MoMo (môi trường giả lập).";
    public bool IsSimulated => true;

    public Task<PaymentInstruction> CreatePaymentAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var now = time.GetUtcNow().UtcDateTime;
        var requestId = $"MM{request.OrderId}{now:yyyyMMddHHmmss}";
        var note = PaymentText.TransferNote(request.OrderId);
        var result = client.CreateCollectionLink(requestId, $"DH{request.OrderId}", PaymentText.ToWholeVnd(request.Amount), note);
        if (result.ResultCode != 0)
            throw new ApiException(502, $"MoMo từ chối giao dịch: {result.Message}");
        return Task.FromResult(new PaymentInstruction(
            Method, "Simulated", "AwaitingPayment", true, result.RequestId, request.Amount,
            "Đã tạo giao dịch MoMo giả lập. Không có tiền thật bị trừ; cửa hàng sẽ xác nhận đơn sau.",
            null, null, note, now.AddMinutes(15)));
    }
}

/// <summary>Adapter: VietQrImageBuilder -> IPaymentGateway. Đây là chuyển khoản thật tới tài khoản cấu hình.</summary>
public sealed class VietQrAdapter(VietQrImageBuilder builder, IOptions<VietQrOptions> options, TimeProvider time) : IPaymentGateway
{
    private readonly VietQrOptions _options = options.Value;
    public string Method => PaymentMethods.VietQr;
    public string DisplayName => "Chuyển khoản VietQR";
    public string Description => $"Quét mã QR bằng app ngân hàng để chuyển khoản tới {_options.BankName}.";
    public bool IsSimulated => false;

    public Task<PaymentInstruction> CreatePaymentAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var note = PaymentText.TransferNote(request.OrderId);
        var url = builder.BuildImageUrl(_options.BankBin, _options.AccountNo, _options.Template,
            PaymentText.ToWholeVnd(request.Amount), note, _options.AccountName);
        return Task.FromResult(new PaymentInstruction(
            Method, "QrImage", "AwaitingPayment", false, $"VQR{request.OrderId}", request.Amount,
            "Quét mã QR hoặc chuyển khoản đúng số tiền và nội dung. Cửa hàng sẽ xác nhận đơn sau khi nhận tiền.",
            url, new PaymentBankInfo(_options.BankName, _options.AccountNo, _options.AccountName), note,
            time.GetUtcNow().UtcDateTime.AddMinutes(_options.ExpiryMinutes)));
    }
}

/// <summary>Creates a bank QR whose incoming transfers are reconciled through a SePay webhook.</summary>
public sealed class SePayAdapter(VietQrImageBuilder builder, IOptions<VietQrOptions> options, TimeProvider time) : IPaymentGateway
{
    private readonly VietQrOptions _options = options.Value;
    public string Method => PaymentMethods.SePay;
    public string DisplayName => "SePay - chuyển khoản tự động";
    public string Description => $"Quét QR chuyển khoản tới {_options.BankName}; SePay sẽ tự xác nhận khi nhận được tiền.";
    public bool IsSimulated => false;

    public Task<PaymentInstruction> CreatePaymentAsync(PaymentRequest request, CancellationToken cancellationToken)
    {
        var note = PaymentText.TransferNote(request.OrderId);
        var url = builder.BuildImageUrl(_options.BankBin, _options.AccountNo, _options.Template,
            PaymentText.ToWholeVnd(request.Amount), note, _options.AccountName);
        return Task.FromResult(new PaymentInstruction(
            Method, "QrImage", "AwaitingPayment", false, $"SEP{request.OrderId}", request.Amount,
            "Chuyển đúng số tiền và nội dung. SePay tự gửi xác nhận giao dịch; trạng thái đơn sẽ được cập nhật tự động.",
            url, new PaymentBankInfo(_options.BankName, _options.AccountNo, _options.AccountName), note,
            time.GetUtcNow().UtcDateTime.AddMinutes(_options.ExpiryMinutes)));
    }
}
