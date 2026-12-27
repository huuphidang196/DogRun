using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Panel hoàn thành nhiệm vụ: đã trả món gì, được thưởng gì, còn mấy món nữa.
/// </summary>
public class UIMissionCompletePanel : UIPanelBase
{
    [SerializeField] protected Image _ImageItem;
    [SerializeField] protected TMP_Text _TextItem;
    [SerializeField] protected TMP_Text _TextMoney;
    [SerializeField] protected GameObject _RowSlipper;
    [SerializeField] protected TMP_Text _TextSlipper;
    [SerializeField] protected GameObject _RowBanana;
    [SerializeField] protected TMP_Text _TextBanana;
    [SerializeField] protected TMP_Text _TextProgress;
    [SerializeField] protected Button _ButtonContinue;

    [Header("Bản mới: ba sao và nhân đôi tiền (để trống nếu không dùng)")]
    [SerializeField] protected System.Collections.Generic.List<Image> _Stars = new System.Collections.Generic.List<Image>();
    [SerializeField] protected Sprite _StarOn;
    [SerializeField] protected Sprite _StarOff;
    [SerializeField] protected Button _ButtonDouble;

    private int _Money;

    private Action _OnDone;

    protected override void Start()
    {
        base.Start();
        this._ButtonContinue.onClick.AddListener(this.Close);
        if (this._ButtonDouble != null) this._ButtonDouble.onClick.AddListener(this.ClickDouble);
    }

    public virtual void Show(MissionSO mission, int index, int count, Action onDone, int stars = 0)
    {
        this._OnDone = onDone;
        this._Money = mission.RewardMoney;

        for (int i = 0; i < this._Stars.Count; i++) this._Stars[i].sprite = i < stars ? this._StarOn : this._StarOff;
        if (this._ButtonDouble != null) this._ButtonDouble.gameObject.SetActive(AdsManager.CanShowRewarded(AdPlace.DoubleReward));

        this._ImageItem.sprite = mission.ItemSprite;
        this._TextItem.text = string.Format(
            LanguageManager.Get("win.item"), LanguageManager.Get(mission.ItemNameKey));
        this._TextMoney.text = "+" + UITextMoney.Format(mission.RewardMoney);

        this._RowSlipper.SetActive(mission.RewardSlipper > 0);
        this._TextSlipper.text = "+" + mission.RewardSlipper;
        this._RowBanana.SetActive(mission.RewardBanana > 0);
        this._TextBanana.text = "+" + mission.RewardBanana;

        this._TextProgress.text = string.Format(LanguageManager.Get("win.progress"), index + 1, count);

        this.OpenPanel();
        AudioManager.Play(SoundId.JINGLE_WIN);
    }

    protected virtual void ClickDouble()
    {
        this._ButtonDouble.gameObject.SetActive(false);
        AdsManager.ShowRewarded(AdPlace.DoubleReward, () =>
        {
            PlayerCtrl.Instance.PlayerWallet.AddMoney(this._Money);
            this._TextMoney.text = "+" + UITextMoney.Format(this._Money * 2);
        });
    }

    protected virtual void Close()
    {
        if (!this.IsOpen) return;

        this.ClosePanel();

        Action done = this._OnDone;
        this._OnDone = null;
        done?.Invoke();
    }
}
