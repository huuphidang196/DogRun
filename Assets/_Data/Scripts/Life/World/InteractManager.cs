using System;
using UnityEngine;

/// <summary>
/// Tìm chỗ tương tác gần Tí nhất rồi báo cho nút hành động.
/// Đang mở bảng, đang câu cá, đang bị rượt thì thôi (trừ chỗ trốn).
/// </summary>
public class InteractManager : Singleton<InteractManager>
{
    private const float CHECK_TIME = .08f;

    public static event Action OnChanged;

    public Interactable Current { get; private set; }

    private float _Timer;

    protected virtual void Update()
    {
        this._Timer -= Time.unscaledDeltaTime;
        if (this._Timer > 0f) return;
        this._Timer = CHECK_TIME;

        Interactable best = this.FindBest();
        if (best == this.Current) return;

        this.Current = best;
        OnChanged?.Invoke();
    }

    protected virtual Interactable FindBest()
    {
        if (GamePause.IsPaused || PlayerCtrl.Instance == null || UILoadingScreen.IsLoading) return null;

        LakeFishingManager lake = AreaManager.Instance != null ? AreaManager.Instance.LakeFishingManager : null;
        if (lake != null && lake.IsAutoFishing) return null;

        Vector2 player = PlayerCtrl.Instance.transform.position;
        Interactable best = null;
        float bestScore = float.MaxValue;

        foreach (Interactable item in Interactable.All)
        {
            if (item == null) continue;

            float distance = Vector2.Distance(player, item.Point);
            if (distance > item.Radius || !item.IsAvailable) continue;

            float score = distance - item.Priority * 100f;
            if (score >= bestScore) continue;

            bestScore = score;
            best = item;
        }

        return best;
    }

    public virtual void UseCurrent()
    {
        if (this.Current == null || !this.Current.IsAvailable || GamePause.IsPaused) return;

        Interactable target = this.Current;
        if (target.IsRepeat)
        {
            target.Use();
            return;
        }

        this.Current = null;
        this._Timer = .25f;
        OnChanged?.Invoke();

        AudioManager.Play(SoundId.UI_CLICK);
        target.Use();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnChanged = null;
}
