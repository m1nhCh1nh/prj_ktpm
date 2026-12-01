using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;

namespace ElectroShop.Api.Modules.Checkout.Payment;

// Các "Adaptee" dưới đây mô phỏng SDK của từng nhà cung cấp, cố ý có chữ ký phương thức và kiểu dữ liệu
// KHÁC NHAU. Chúng chạy cục bộ (sandbox giả lập), không gọi mạng và không phát sinh giao dịch thật.

public sealed record VnPayCreateResult(string ResponseCode, string TxnRef, string SecureHash, string Message);

/// <summary>Mô phỏng VNPay: số tiền tính theo "đồng x 100", ký HMAC-SHA512, mã phản hồi "00" là thành công.</summary>
public sealed class VnPaySandboxClient(IOptions<SandboxPaymentOptions> options)
{
    private readonly SandboxPaymentOptions _options = options.Value;

    public VnPayCreateResult CreateTransaction(string txnRef, long vnpAmount, string orderInfo, DateTime createDate)
    {
        if (vnpAmount <= 0) return new("04", txnRef, "", "Số tiền không hợp lệ.");
        var raw = $"vnp_Amount={vnpAmount}&vnp_CreateDate={createDate:yyyyMMddHHmmss}&vnp_OrderInfo={orderInfo}" +
                  $"&vnp_TmnCode={_options.VnPayTmnCode}&vnp_TxnRef={txnRef}";
        using var hmac = new HMACSHA512(Encoding.UTF8.GetBytes(_options.VnPaySecret));
        var hash = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
        return new("00", txnRef, hash, "Giao dịch được tạo thành công (giả lập).");
    }
}

public sealed record MoMoCollectionResponse(int ResultCode, string Message, string RequestId, string OrderId, string Signature);

/// <summary>Mô phỏng MoMo: orderId kiểu chuỗi, số tiền kiểu long, ký HMAC-SHA256, resultCode 0 là thành công.</summary>
public sealed class MoMoSandboxClient(IOptions<SandboxPaymentOptions> options)
{
    private readonly SandboxPaymentOptions _options = options.Value;

    public MoMoCollectionResponse CreateCollectionLink(string requestId, string orderId, long amount, string orderInfo)
    {
        if (amount <= 0) return new(1003, "Số tiền không hợp lệ.", requestId, orderId, "");
        var raw = $"accessKey={_options.MoMoPartnerCode}&amount={amount}&orderId={orderId}&orderInfo={orderInfo}&requestId={requestId}";
        using var hmac = new HMACSHA256(Encoding.UTF8.GetBytes(_options.MoMoSecret));
        var signature = Convert.ToHexString(hmac.ComputeHash(Encoding.UTF8.GetBytes(raw))).ToLowerInvariant();
        return new(0, "Thành công (giả lập).", requestId, orderId, signature);
    }
}

/// <summary>Dịch vụ dựng ảnh QR chuyển khoản VietQR (img.vietqr.io). Chỉ tạo URL, không gọi mạng từ server.</summary>
public sealed class VietQrImageBuilder
{
    public string BuildImageUrl(string bankBin, string accountNo, string template, long amount, string addInfo, string accountName) =>
        $"https://img.vietqr.io/image/{Uri.EscapeDataString(bankBin)}-{Uri.EscapeDataString(accountNo)}-{Uri.EscapeDataString(template)}.png" +
        $"?amount={amount}&addInfo={Uri.EscapeDataString(addInfo)}&accountName={Uri.EscapeDataString(accountName)}";
}
