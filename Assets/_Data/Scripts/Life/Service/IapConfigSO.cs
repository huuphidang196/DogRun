using System;
using UnityEngine;

/// <summary>
/// CHỈNH MUA HÀNG Ở ĐÂY.
/// Đang chạy thử: để IsTestMode bật. Bấm mua thì hiện bảng "Mua thử", không trừ tiền thật.
/// Khi đã tạo sản phẩm trên CH Play: dán khoá công khai vào GooglePlayKey rồi tắt IsTestMode.
/// Mã sản phẩm của từng món nằm trong các SO ở Resources/SO/Shop (ô ProductId), phải trùng với mã trên CH Play.
/// </summary>
[CreateAssetMenu(fileName = "IapConfig", menuName = "SO/Service/Iap Config")]
public class IapConfigSO : ScriptableObject
{
    [Tooltip("Bật: mua thử, không gọi CH Play. Tắt khi sản phẩm đã có trên CH Play")]
    public bool IsTestMode = true;

    [Tooltip("Khoá công khai (Base64) lấy ở Play Console > Kiếm tiền > Thiết lập kiếm tiền > Cấp phép.\nĐể trống thì bỏ qua bước kiểm tra biên nhận trên máy")]
    [TextArea(3, 6)] public string GooglePlayKey = "";

    [Tooltip("Máy tự ghi lúc dựng bản đưa lên CH Play (AAB). Bản đó mà còn bật mua thử thì nút mua chỉ hiện Sắp mở bán, không phát đồ miễn phí")]
    public bool IsStoreBuild;

    /// <summary>Khoá RSA của Google là một chuỗi Base64 dài gần 400 ký tự. Để trống cũng được tính là ổn.</summary>
    public bool IsKeyFormatRight
    {
        get
        {
            if (string.IsNullOrWhiteSpace(this.GooglePlayKey)) return true;

            try
            {
                return Convert.FromBase64String(this.GooglePlayKey.Trim()).Length > 200;
            }
            catch (FormatException)
            {
                return false;
            }
        }
    }
}
