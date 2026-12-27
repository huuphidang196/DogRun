using System;
using GoogleMobileAds.Api;
using GoogleMobileAds.Common;
using GoogleMobileAds.Ump.Api;
using UnityEngine;

/// <summary>
/// Quảng cáo bằng Google AdMob. Xin phép người dùng trước (bắt buộc ở châu Âu, nơi khác thì tự bỏ qua),
/// rồi tải sẵn một quảng cáo có thưởng và một quảng cáo xen kẽ. Xem xong cái nào thì tải cái khác.
/// </summary>
public class AdMobService : IAdService
{
    private const float RETRY_FIRST = 8f;
    private const float RETRY_MAX = 120f;
    // Quảng cáo tải sẵn quá một giờ là hết hạn
    private const float EXPIRE_TIME = 3300f;

    private AdsConfigSO _Config;
    private RewardedAd _Rewarded;
    private InterstitialAd _Interstitial;
    private float _RewardedTime;
    private float _InterstitialTime;
    private float _RewardedRetry = RETRY_FIRST;
    private float _InterstitialRetry = RETRY_FIRST;
    private bool _IsStarted;

    public bool IsRewardedReady
    {
        get
        {
            if (this._Rewarded != null && Time.realtimeSinceStartup - this._RewardedTime > EXPIRE_TIME) this.LoadRewarded();
            return this._Rewarded != null && this._Rewarded.CanShowAd();
        }
    }

    public bool IsInterstitialReady
    {
        get
        {
            if (this._Interstitial != null && Time.realtimeSinceStartup - this._InterstitialTime > EXPIRE_TIME) this.LoadInterstitial();
            return this._Interstitial != null && this._Interstitial.CanShowAd();
        }
    }

    public void Init(AdsConfigSO config)
    {
        this._Config = config;

        // Google trả lời ở luồng phụ rồi xếp hàng chờ luồng chính. Phải dựng sẵn hàng đợi đó ngay từ đây,
        // không thì ở lần mở game đầu tiên câu trả lời xin phép nằm chờ mãi, không quảng cáo nào được tải
        MobileAdsEventExecutor.Initialize();
        this.AskConsent();

        // Lần chơi trước đã đồng ý thì khỏi chờ
        if (ConsentInformation.CanRequestAds()) this.StartAds();
    }

    private void AskConsent()
    {
        ConsentInformation.Update(new ConsentRequestParameters(), error => RunOnMain(() =>
        {
            if (error != null)
            {
                // Thường là đang không có mạng: lát nữa hỏi lại
                Debug.Log("AdMob: chưa hỏi được quyền, lát nữa thử lại. " + error.Message);
                if (!this._IsStarted) Delay(RETRY_MAX, this.AskConsent);
                return;
            }

            ConsentForm.LoadAndShowConsentFormIfRequired(formError => RunOnMain(() =>
            {
                if (formError != null) Debug.Log("AdMob: " + formError.Message);
                if (ConsentInformation.CanRequestAds()) this.StartAds();
            }));
        }));
    }

    public bool CanChangeChoices => ConsentInformation.PrivacyOptionsRequirementStatus == PrivacyOptionsRequirementStatus.Required;

    public void ShowChoices()
    {
        ConsentForm.ShowPrivacyOptionsForm(error => RunOnMain(() =>
        {
            if (error != null)
            {
                Debug.Log("AdMob: chưa mở được bảng lựa chọn. " + error.Message);
                UIToast.ShowKey("set.adchoices.fail");
                return;
            }

            if (!ConsentInformation.CanRequestAds()) return;

            // Quảng cáo tải sẵn theo lựa chọn cũ thì bỏ, tải lại theo lựa chọn mới
            if (!this._IsStarted) this.StartAds();
            else
            {
                this.LoadRewarded();
                this.LoadInterstitial();
            }
        }));
    }

    private void StartAds()
    {
        if (this._IsStarted) return;
        this._IsStarted = true;

        MobileAds.SetRequestConfiguration(new RequestConfiguration { MaxAdContentRating = GetRating(this._Config.MaxRating) });
        MobileAds.Initialize(status => RunOnMain(() =>
        {
            this.LoadRewarded();
            this.LoadInterstitial();
        }));
    }

    private static MaxAdContentRating GetRating(AdContentRating rating)
    {
        switch (rating)
        {
            case AdContentRating.G: return MaxAdContentRating.G;
            case AdContentRating.T: return MaxAdContentRating.T;
            case AdContentRating.MA: return MaxAdContentRating.MA;
            default: return MaxAdContentRating.PG;
        }
    }

    // =========================================================
    // TẢI SẴN
    // =========================================================

    private void LoadRewarded()
    {
        this._Rewarded?.Destroy();
        this._Rewarded = null;

        RewardedAd.Load(this._Config.RewardedId, new AdRequest(), (ad, error) => RunOnMain(() =>
        {
            if (error != null || ad == null)
            {
                Delay(this._RewardedRetry, this.LoadRewarded);
                this._RewardedRetry = Mathf.Min(RETRY_MAX, this._RewardedRetry * 2f);
                return;
            }

            this._Rewarded = ad;
            this._RewardedTime = Time.realtimeSinceStartup;
            this._RewardedRetry = RETRY_FIRST;
        }));
    }

    private void LoadInterstitial()
    {
        this._Interstitial?.Destroy();
        this._Interstitial = null;

        InterstitialAd.Load(this._Config.InterstitialId, new AdRequest(), (ad, error) => RunOnMain(() =>
        {
            if (error != null || ad == null)
            {
                Delay(this._InterstitialRetry, this.LoadInterstitial);
                this._InterstitialRetry = Mathf.Min(RETRY_MAX, this._InterstitialRetry * 2f);
                return;
            }

            this._Interstitial = ad;
            this._InterstitialTime = Time.realtimeSinceStartup;
            this._InterstitialRetry = RETRY_FIRST;
        }));
    }

    // =========================================================
    // HIỆN
    // =========================================================

    public void ShowRewarded(Action<bool> onDone)
    {
        RewardedAd ad = this._Rewarded;
        if (ad == null || !ad.CanShowAd())
        {
            onDone?.Invoke(false);
            return;
        }

        bool isEarned = false;
        bool isEnded = false;

        void End(bool isFailed) => RunOnMain(() =>
        {
            if (isEnded) return;
            isEnded = true;
            this.LoadRewarded();
            onDone?.Invoke(isEarned && !isFailed);
        });

        ad.OnAdFullScreenContentClosed += () => End(false);
        ad.OnAdFullScreenContentFailed += error => End(true);
        ad.Show(reward => isEarned = true);
    }

    public void ShowInterstitial(Action onDone)
    {
        InterstitialAd ad = this._Interstitial;
        if (ad == null || !ad.CanShowAd())
        {
            onDone?.Invoke();
            return;
        }

        bool isEnded = false;

        void End() => RunOnMain(() =>
        {
            if (isEnded) return;
            isEnded = true;
            this.LoadInterstitial();
            onDone?.Invoke();
        });

        ad.OnAdFullScreenContentClosed += End;
        ad.OnAdFullScreenContentFailed += error => End();
        ad.Show();
    }

    // Google báo sự kiện ở luồng phụ, đưa về luồng chính rồi mới đụng vào Unity
    private static void RunOnMain(Action action) => MobileAdsEventExecutor.ExecuteInUpdate(action);

    private static async void Delay(float seconds, Action action)
    {
        await System.Threading.Tasks.Task.Delay((int)(seconds * 1000f));
        if (Application.isPlaying) RunOnMain(action);
    }
}
