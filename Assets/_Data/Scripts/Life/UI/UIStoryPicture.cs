using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Bảng tranh lớn kèm vài dòng kể: bố về, hội Trung thu, Tết.</summary>
public class UIStoryPicture : UIPanelBase
{
    [SerializeField] protected Image _Image;
    [SerializeField] protected TMP_Text _TextTitle;
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected Button _ButtonContinue;

    private Action _OnDone;

    protected override void Start()
    {
        base.Start();
        this._ButtonContinue.onClick.AddListener(this.Close);
    }

    public virtual void Show(Sprite picture, string titleKey, string textKey, Action onDone)
    {
        this._OnDone = onDone;
        this._Image.sprite = picture;
        this._TextTitle.text = LanguageManager.Get(titleKey);
        this._Text.text = LanguageManager.Get(textKey);
        this.OpenPanel();
        AudioManager.Play(SoundId.JINGLE_WIN);
        AudioManager.Play(SoundId.CHEER);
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
