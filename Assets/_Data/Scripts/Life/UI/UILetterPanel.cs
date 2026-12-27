using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>Lá thư bố gửi về: tờ giấy viết tay hiện giữa màn hình, chữ hiện dần.</summary>
public class UILetterPanel : UIPanelBase
{
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected Button _ButtonClose;
    [SerializeField] protected float _TypeSpeed = 70f;

    private Action _OnDone;
    private float _Shown;
    private int _Length;

    protected override void Start()
    {
        base.Start();
        this._ButtonClose.onClick.AddListener(this.Click);
    }

    public virtual void Show(string textKey, Action onDone)
    {
        this._OnDone = onDone;
        this._Text.text = LanguageManager.Get(textKey);

        this.OpenPanel();
        this._Text.ForceMeshUpdate();
        this._Length = this._Text.textInfo.characterCount;
        this._Shown = 0f;
        this._Text.maxVisibleCharacters = 0;
        AudioManager.Play(SoundId.JINGLE_LETTER);
    }

    protected virtual void Update()
    {
        if (!this.IsOpen || this._Shown >= this._Length) return;

        this._Shown = Mathf.Min(this._Length, this._Shown + this._TypeSpeed * Mathf.Min(Time.unscaledDeltaTime, .05f));
        this._Text.maxVisibleCharacters = (int)this._Shown;
    }

    protected virtual void Click()
    {
        if (!this.IsOpen) return;

        if (this._Shown < this._Length)
        {
            this._Shown = this._Length;
            this._Text.maxVisibleCharacters = this._Length;
            return;
        }

        this.ClosePanel();
        Action done = this._OnDone;
        this._OnDone = null;
        done?.Invoke();
    }
}
