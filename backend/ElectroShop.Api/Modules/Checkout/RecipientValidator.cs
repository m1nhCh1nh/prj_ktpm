using System.Text.RegularExpressions;
using ElectroShop.Api.Shared.Common;

namespace ElectroShop.Api.Modules.Checkout;

public static partial class RecipientValidator
{
    [GeneratedRegex(@"^0\d{9}$")]
    private static partial Regex PhonePattern();

    /// <summary>Chuẩn hóa (cắt khoảng trắng, +84 -> 0, bỏ dấu cách/chấm/gạch trong SĐT) rồi kiểm tra. Lỗi trả 400.</summary>
    public static RecipientInfo NormalizeAndValidate(RecipientInfo input)
    {
        var phone = new string(input.Phone.Where(c => !char.IsWhiteSpace(c) && c is not ('.' or '-')).ToArray());
        if (phone.StartsWith("+84", StringComparison.Ordinal)) phone = "0" + phone[3..];
        else if (phone.StartsWith("84", StringComparison.Ordinal) && phone.Length == 11) phone = "0" + phone[2..];

        var result = new RecipientInfo(
            input.FullName.Trim(), phone, input.Province.Trim(), input.District.Trim(), input.Ward.Trim(),
            input.AddressLine.Trim(), string.IsNullOrWhiteSpace(input.Note) ? null : input.Note.Trim());

        if (result.FullName.Length is < 2 or > 100) throw new ApiException(400, "Họ tên người nhận phải từ 2 đến 100 ký tự.");
        if (!PhonePattern().IsMatch(result.Phone)) throw new ApiException(400, "Số điện thoại người nhận không hợp lệ (10 số, bắt đầu bằng 0).");
        if (result.Province.Length < 2 || result.District.Length < 2 || result.Ward.Length < 2)
            throw new ApiException(400, "Vui lòng nhập đầy đủ Tỉnh/Thành, Quận/Huyện và Phường/Xã.");
        if (result.AddressLine.Length is < 5 or > 200) throw new ApiException(400, "Địa chỉ cụ thể phải từ 5 đến 200 ký tự.");
        if (result.Note?.Length > 300) throw new ApiException(400, "Ghi chú tối đa 300 ký tự.");
        return result;
    }
}
