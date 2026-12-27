using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bảng mua thử: chỉ hiện khi IapConfig đang bật chế độ thử.</summary>
public class UITestBuyPanel : UIPanelBase
{
    [SerializeField] protected Image _Icon;
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected Button _ButtonYes;
    [SerializeField] protected Button _ButtonNo;

    private Action<bool> _OnAnswer;

    protected override void Start()
    {
        base.Start();
        this._ButtonYes.onClick.AddListener(() => this.Answer(true));
        this._ButtonNo.onClick.AddListener(() => this.Answer(false));
    }

    public virtual void Show(ShopItemSO item, Action<bool> onAnswer)
    {
        this._OnAnswer = onAnswer;
        this._Icon.sprite = item.Icon;
        this._Text.text = string.Format(LanguageManager.Get("iap.test"), LanguageManager.Get(item.TitleKey), ShopService.FormatVnd(item.VndPrice));
        this.OpenPanel();
    }

    protected virtual void Answer(bool isYes)
    {
        if (!this.IsOpen) return;
        this.ClosePanel();

        Action<bool> answer = this._OnAnswer;
        this._OnAnswer = null;
        answer?.Invoke(isYes);
    }
}
