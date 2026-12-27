using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>Chỗ người chơi được mời xem quảng cáo có thưởng.</summary>
public enum AdPlace
{
    Revive = 0,         // bị chó cắn: đứng dậy chạy tiếp, còn nguyên món đồ
    DoubleReward = 1,   // xong việc: nhân đôi tiền thưởng
    NewJobs = 2,        // bảng tin: đổi cả ba việc
    TeaTv = 3,          // tivi ở quán nước: nhận hộp quà
    FastGrow = 4,       // ruộng: cây lớn nhanh
    FreeBait = 5        // bến câu: một gói mồi siêu đỉnh
}

public enum AdContentRating { G, PG, T, MA }

/// <summary>
/// CHỈNH QUẢNG CÁO Ở ĐÂY.
/// Đang chạy thử: để IsTestMode bật, game dùng mã thử của Google, không lo bị khoá tài khoản.
/// Khi ứng dụng đã được duyệt: dán ba mã của bạn vào các ô Real, tắt IsTestMode, rồi chạy menu
/// Tools/Village Natural/40 để ghi mã ứng dụng vào cài đặt của Google.
/// </summary>
[CreateAssetMenu(fileName = "AdsConfig", menuName = "SO/Service/Ads Config")]
public class AdsConfigSO : ScriptableObject
{
    // Mã thử công khai của Google, ai cũng dùng được
    public const string TEST_APP = "ca-app-pub-3940256099942544~3347511713";
    public const string TEST_REWARDED = "ca-app-pub-3940256099942544/5224354917";
    public const string TEST_INTERSTITIAL = "ca-app-pub-3940256099942544/1033173712";

    [Serializable]
    public class Limit
    {
        public AdPlace Place;
        [Tooltip("Mỗi ngày xem được bao nhiêu lần. 0 = tắt chỗ này")]
        public int PerDay = 5;
    }

    [Header("Chế độ")]
    public bool IsEnabled = true;
    [Tooltip("Bật: dùng mã thử của Google. Chỉ tắt khi đã dán mã thật")]
    public bool IsTestMode = true;

    [Header("Mã thật (AdMob, Android)")]
    [Tooltip("Mã ứng dụng, có dấu ~")]
    public string RealAppId = "";
    [Tooltip("Mã đơn vị quảng cáo có thưởng, có dấu /")]
    public string RealRewardedId = "";
    [Tooltip("Mã đơn vị quảng cáo xen kẽ, có dấu /")]
    public string RealInterstitialId = "";

    [Header("Đối tượng (hướng tới người từ 13 tuổi)")]
    public AdContentRating MaxRating = AdContentRating.PG;

    [Header("Quyền riêng tư")]
    [Tooltip("Trang chính sách quyền riêng tư. Nút trong Cài đặt mở trang này, phải trùng đường dẫn khai trên Play Console. Để trống thì nút ẩn")]
    public string PrivacyUrl = "https://sites.google.com/view/private-policy-kairoxstudio/trang-ch%E1%BB%A7";

    [Header("Quảng cáo có thưởng")]
    public List<Limit> Limits = new List<Limit>();

    [Header("Quảng cáo xen kẽ (hiện trước bảng xong việc)")]
    [Tooltip("Chơi tổng cộng chừng này phút rồi mới bắt đầu có")]
    public float FirstAfterMinutes = 15f;
    [Tooltip("Hai lần cách nhau ít nhất chừng này giây")]
    public float GapSeconds = 300f;
    [Tooltip("Cứ xong chừng này việc mới có một lần")]
    public int EveryQuests = 3;
    [Tooltip("Mỗi ngày tối đa mấy lần. 0 = không bao giờ tự hiện")]
    public int PerDay = 6;
    [Tooltip("Vừa mở game chừng này phút thì chưa hiện, để người chơi vào chơi cho đã")]
    public float WarmUpMinutes = 3f;
    [Tooltip("Báo trước chừng này giây rồi mới chiếu, để khỏi giật mình và khỏi bấm nhầm")]
    public float NoticeSeconds = 1.8f;

    public string AppId => this.IsTestMode || string.IsNullOrWhiteSpace(this.RealAppId) ? TEST_APP : this.RealAppId.Trim();
    public string RewardedId => this.IsTestMode || string.IsNullOrWhiteSpace(this.RealRewardedId) ? TEST_REWARDED : this.RealRewardedId.Trim();
    public string InterstitialId => this.IsTestMode || string.IsNullOrWhiteSpace(this.RealInterstitialId) ? TEST_INTERSTITIAL : this.RealInterstitialId.Trim();

    public int GetLimit(AdPlace place)
    {
        Limit limit = this.Limits.Find(x => x.Place == place);
        return limit != null ? limit.PerDay : 0;
    }
}
