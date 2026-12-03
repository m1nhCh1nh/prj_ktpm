namespace ElectroShop.Api.Modules.Checkout;

/// <summary>Cấu hình phí vận chuyển (section "Checkout"). Giá trị mặc định dùng cho môi trường học tập.</summary>
public sealed class CheckoutOptions
{
    public decimal StandardShippingFee { get; set; } = 30_000m;
    public decimal ExpressShippingFee { get; set; } = 60_000m;
    /// <summary>Giao tiêu chuẩn miễn phí khi tiền hàng sau giảm giá đạt ngưỡng này.</summary>
    public decimal FreeShippingThreshold { get; set; } = 5_000_000m;
}

/// <summary>
/// Thông tin nhận tiền VietQR (section "Payment:VietQr"). Ghi đè bằng biến môi trường
/// Payment__VietQr__AccountNo ... nếu không muốn dùng giá trị mặc định này.
/// </summary>
public sealed class VietQrOptions
{
    public string BankBin { get; set; } = "970422";
    public string BankName { get; set; } = "MB Bank";
    public string AccountNo { get; set; } = "0963653813";
    public string AccountName { get; set; } = "TRUONG DINH VINH TRONG";
    public string Template { get; set; } = "compact2";
    public int ExpiryMinutes { get; set; } = 30;
}

/// <summary>SePay webhook authentication, linked bank account, and optional virtual account.</summary>
public sealed class SePayOptions
{
    public bool Enabled { get; set; }
    public string WebhookApiKey { get; set; } = "";
    public string AccountNumber { get; set; } = "";
    public string VirtualAccountNumber { get; set; } = "";
}

/// <summary>Khóa ký cho trình giả lập VnPay/MoMo (chỉ dùng cho môi trường dev, không phải khóa thật).</summary>
public sealed class SandboxPaymentOptions
{
    public string VnPayTmnCode { get; set; } = "ELECTROSHOP";
    public string VnPaySecret { get; set; } = "sandbox-only-vnpay-secret";
    public string MoMoPartnerCode { get; set; } = "MOMO_SANDBOX";
    public string MoMoSecret { get; set; } = "sandbox-only-momo-secret";
}
