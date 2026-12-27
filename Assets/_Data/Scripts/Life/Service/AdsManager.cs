using System;
using UnityEngine;

/// <summary>Nơi thật sự tải và hiện quảng cáo. AdMobService là bản dùng AdMob, kiểm thử thì thay bằng bản giả.</summary>
public interface IAdService
{
    bool IsRewardedReady { get; }
    bool IsInterstitialReady { get; }
    void Init(AdsConfigSO config);
    /// <summary>onDone(true) khi người chơi đã xem đủ để nhận thưởng.</summary>
    void ShowRewarded(Action<bool> onDone);
    void ShowInterstitial(Action onDone);
    /// <summary>Nơi người chơi đang ở có bắt buộc cho đổi lại lựa chọn quảng cáo không.</summary>
    bool CanChangeChoices { get; }
    void ShowChoices();
}

/// <summary>
/// Quyết định lúc nào được hiện quảng cáo, mỗi chỗ mấy lần một ngày, đã mua Tắt quảng cáo chưa.
/// Nơi khác chỉ cần gọi: AdsManager.ShowRewarded(AdPlace.Revive, () => { trao thưởng }).
/// Không có mạng hay chưa tải kịp thì nút xem quảng cáo tự ẩn, game vẫn chơi bình thường.
/// </summary>
public class AdsManager : Singleton<AdsManager>
{
    private const string CONFIG_PATH = "SO/Service/AdsConfig";
    private const string NO_ADS_ID = "no_ads";
    private const string INTERSTITIAL_COUNT = "ad_interstitial";

    private static AdsConfigSO _Config;
    private static float _LastInterstitial = -1000f;
    private static int _QuestsSince;
    private static float _SessionStart = -1f;
    private static bool _IsOfferWaiting;

    public static IAdService Service { get; set; }
    public static bool IsShowing { get; private set; }

    public static AdsConfigSO Config => _Config != null ? _Config : _Config = Resources.Load<AdsConfigSO>(CONFIG_PATH);

    /// <summary>Đã mua Tắt quảng cáo tự hiện. Quảng cáo có thưởng vẫn còn vì đó là người chơi tự bấm xem.</summary>
    public static bool IsNoAds => ShopService.IsOwned(NO_ADS_ID);

    protected override void Start()
    {
        base.Start();
        if (_SessionStart < 0f) _SessionStart = Time.realtimeSinceStartup;
        if (Config == null || !Config.IsEnabled || Service != null) return;

        Service = new AdMobService();
        Service.Init(Config);
    }

    // =========================================================
    // QUYỀN RIÊNG TƯ
    // =========================================================

    public static string PrivacyUrl => Config == null || string.IsNullOrWhiteSpace(Config.PrivacyUrl) ? "" : Config.PrivacyUrl.Trim();
    public static bool CanChangeAdChoices => Service != null && Service.CanChangeChoices;

    public static void ShowAdChoices()
    {
        if (CanChangeAdChoices) Service.ShowChoices();
    }

    // =========================================================
    // CÓ THƯỞNG
    // =========================================================

    public static bool CanShowRewarded(AdPlace place)
    {
        if (Config == null || !Config.IsEnabled || Service == null || IsShowing) return false;
        return Service.IsRewardedReady && Life.GetToday("ad_" + place) < Config.GetLimit(place);
    }

    public static void ShowRewarded(AdPlace place, Action onReward)
    {
        if (!CanShowRewarded(place))
        {
            UIToast.ShowKey("ad.none");
            return;
        }

        StartAd();
        Service.ShowRewarded(isDone =>
        {
            EndAd();
            if (!isDone) return;

            // Vừa tự nguyện xem một quảng cáo thì lâu lâu nữa mới tới quảng cáo tự hiện
            _LastInterstitial = Time.realtimeSinceStartup;
            _QuestsSince = 0;
            Life.AddToday("ad_" + place);
            onReward?.Invoke();
        });
    }

    // =========================================================
    // XEN KẼ
    // =========================================================

    /// <summary>Đủ điều kiện thì báo trước, hiện quảng cáo rồi mới chạy onDone, không thì chạy onDone luôn.</summary>
    /// <param name="isCalm">Lúc này có hợp để xen quảng cáo không. False: đang cao trào của truyện, hay vừa bị thua</param>
    public static void ShowInterstitial(Action onDone, bool isCalm = true)
    {
        _QuestsSince++;

        if (!isCalm || !CanShowInterstitial())
        {
            onDone?.Invoke();
            return;
        }

        UIAdNotice.Show(Config.NoticeSeconds, () => PlayInterstitial(onDone));
    }

    private static void PlayInterstitial(Action onDone)
    {
        if (!CanShowInterstitial())
        {
            onDone?.Invoke();
            return;
        }

        _QuestsSince = 0;
        _LastInterstitial = Time.realtimeSinceStartup;
        _IsOfferWaiting = true;
        Life.AddToday(INTERSTITIAL_COUNT);

        StartAd();
        Service.ShowInterstitial(() =>
        {
            // Đóng quảng cáo xong mới bắt đầu tính giờ nghỉ
            _LastInterstitial = Time.realtimeSinceStartup;
            EndAd();
            onDone?.Invoke();
        });
    }

    /// <summary>Vừa có quảng cáo tự hiện: đúng lúc để mời mua Tắt quảng cáo. Hỏi một lần là hết.</summary>
    public static bool TakeNoAdsOffer()
    {
        bool isWaiting = _IsOfferWaiting && !IsNoAds;
        _IsOfferWaiting = false;
        return isWaiting;
    }

    public static ShopItemSO NoAdsItem => ShopService.Find(NO_ADS_ID);

    private static bool CanShowInterstitial()
    {
        if (Config == null || !Config.IsEnabled || Service == null || IsShowing || IsNoAds) return false;
        if (!Service.IsInterstitialReady || _QuestsSince < Config.EveryQuests) return false;
        if (Time.realtimeSinceStartup - _LastInterstitial < Config.GapSeconds) return false;
        if (Time.realtimeSinceStartup - _SessionStart < Config.WarmUpMinutes * 60f) return false;
        if (GameSaver.Instance == null || GameSaver.Instance.Data.PlayTime < Config.FirstAfterMinutes * 60f) return false;
        return Life.GetToday(INTERSTITIAL_COUNT) < Config.PerDay;
    }

    // Đang xem quảng cáo thì làng đứng yên và im tiếng
    private static void StartAd()
    {
        IsShowing = true;
        GamePause.Push(typeof(AdsManager));
        AudioListener.volume = 0f;
    }

    private static void EndAd()
    {
        IsShowing = false;
        AudioListener.volume = 1f;
        GamePause.Pop(typeof(AdsManager));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Config = null;
        Service = null;
        IsShowing = false;
        _LastInterstitial = -1000f;
        _QuestsSince = 0;
        _SessionStart = -1f;
        _IsOfferWaiting = false;
    }
}
