using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel End Game: bị chó cắn thì phải đi tiêm phòng dại.
/// </summary>
public class UIGameOverPanel : UIPanelBase
{
    [SerializeField] protected TMP_Text _TextBody;
    [SerializeField] protected TMP_Text _TextFee;
    [SerializeField] protected TMP_Text _TextTip;
    [SerializeField] protected Button _ButtonContinue;
    [SerializeField] protected Button _ButtonHome;
    [Tooltip("Xem quảng cáo để đứng dậy chạy tiếp, còn nguyên món đồ. Để trống thì không có nút này")]
    [SerializeField] protected Button _ButtonRevive;

    [Tooltip("Mỗi lần bị cắn hiện một mẹo khác nhau")]
    [SerializeField] protected string[] _TipKeys = { "over.tip1", "over.tip2", "over.tip3", "over.tip4" };

    private static int _TipIndex;

    private Action _OnContinue;
    private Action _OnHome;
    private Action _OnRevive;

    protected override void Start()
    {
        base.Start();

        this._ButtonContinue.onClick.AddListener(() => this.Choose(this._OnContinue));
        this._ButtonHome.onClick.AddListener(() => this.Choose(this._OnHome));
        if (this._ButtonRevive != null) this._ButtonRevive.onClick.AddListener(this.ClickRevive);
    }

    /// <param name="isCarrying">Lúc bị cắn đang ôm món đồ: món đồ bị chó tha về sân</param>
    /// <param name="onRevive">Đứng dậy ngay tại chỗ sau khi xem quảng cáo. Null là không cho</param>
    public virtual void Show(int fee, bool isCarrying, Action onContinue, Action onHome, Action onRevive = null)
    {
        this._OnRevive = onRevive;
        if (this._ButtonRevive != null) this._ButtonRevive.gameObject.SetActive(onRevive != null && AdsManager.CanShowRewarded(AdPlace.Revive));

        this._TextBody.text = LanguageManager.Get(isCarrying ? "over.body" : "over.body.empty");

        this._OnContinue = onContinue;
        this._OnHome = onHome;

        this._TextFee.text = fee > 0
            ? string.Format(LanguageManager.Get("over.fee"), UITextMoney.Format(fee))
            : LanguageManager.Get("over.free");

        if (this._TipKeys.Length > 0)
            this._TextTip.text = LanguageManager.Get(this._TipKeys[_TipIndex++ % this._TipKeys.Length]);

        this.OpenPanel();
        AudioManager.Play(SoundId.JINGLE_LOSE);
    }

    protected virtual void ClickRevive()
    {
        if (!this.IsOpen) return;
        AdsManager.ShowRewarded(AdPlace.Revive, () => this.Choose(this._OnRevive));
    }

    protected virtual void Choose(Action action)
    {
        if (!this.IsOpen) return;

        this.ClosePanel();
        action?.Invoke();
    }
}
