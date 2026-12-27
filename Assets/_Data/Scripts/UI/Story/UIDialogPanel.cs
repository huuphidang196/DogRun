using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Khung hội thoại ở cạnh dưới: người nói bên trái, Tí bên phải, chữ hiện dần.
/// Chạm một cái thì hiện hết câu, chạm nữa thì sang câu sau.
/// </summary>
public class UIDialogPanel : UIPanelBase
{
    [SerializeField] protected Image _ImageLeft;
    [SerializeField] protected Image _ImageRight;
    [SerializeField] protected RectTransform _NameBox;
    [SerializeField] protected TMP_Text _TextName;
    [SerializeField] protected TMP_Text _TextContent;
    [SerializeField] protected Button _ButtonNext;
    [SerializeField] protected GameObject _NextMark;
    [Tooltip("Số chữ hiện ra mỗi giây")]
    [SerializeField] protected float _TypeSpeed = 42f;
    [Tooltip("Tên người nói nằm lệch về phía người đó chừng này")]
    [SerializeField] protected float _NameOffset = 470f;

    // Vừa mở câu mới thì bỏ qua chạm trong chừng này giây, tránh lướt mất câu vì đang bấm dở
    private const float TOUCH_GUARD = .18f;

    private readonly List<MissionLine> _Lines = new List<MissionLine>();
    private Action _OnDone;
    private int _LineIndex;
    private float _Shown;
    private float _LineTime;
    private int _Length;

    protected bool IsTyping => this._Shown < this._Length;

    protected override void Start()
    {
        base.Start();
        this._ButtonNext.onClick.AddListener(this.Next);
    }

    public virtual void Show(List<MissionLine> lines, Action onDone)
    {
        this._Lines.Clear();
        if (lines != null) this._Lines.AddRange(lines);
        this._OnDone = onDone;

        if (this._Lines.Count == 0)
        {
            onDone?.Invoke();
            return;
        }

        this._LineIndex = 0;
        this.OpenPanel();
        this.ShowLine();
    }

    protected virtual void ShowLine()
    {
        MissionLine line = this._Lines[this._LineIndex];

        this.ShowPortrait(line);

        this._TextName.text = LanguageManager.Get(line.SpeakerKey);
        this._TextContent.text = LanguageManager.Get(line.TextKey);
        this._TextContent.ForceMeshUpdate();
        this._Length = this._TextContent.textInfo.characterCount;
        this._TextContent.maxVisibleCharacters = 0;

        this._Shown = 0f;
        this._LineTime = 0f;
        this._NextMark.SetActive(false);
    }

    // Người đang nói sáng rõ, người nghe tối đi một chút
    protected virtual void ShowPortrait(MissionLine line)
    {
        Image speaker = line.IsPlayer ? this._ImageRight : this._ImageLeft;
        Image listener = line.IsPlayer ? this._ImageLeft : this._ImageRight;

        speaker.sprite = line.Portrait;
        speaker.enabled = line.Portrait != null;
        speaker.color = Color.white;
        speaker.transform.localScale = Vector3.one;

        listener.enabled = listener.sprite != null && this._LineIndex > 0;
        listener.color = new Color(.62f, .58f, .55f, 1f);
        listener.transform.localScale = Vector3.one * .92f;

        this._NameBox.anchoredPosition = new Vector2(
            line.IsPlayer ? this._NameOffset : -this._NameOffset,
            this._NameBox.anchoredPosition.y
        );
    }

    protected virtual void Update()
    {
        if (!this.IsOpen) return;

        float step = Mathf.Min(Time.unscaledDeltaTime, .05f);
        this._LineTime += step;
        if (!this.IsTyping) return;

        int before = (int)this._Shown;
        this._Shown = Mathf.Min(this._Length, this._Shown + this._TypeSpeed * step);
        this._TextContent.maxVisibleCharacters = (int)this._Shown;

        if ((int)this._Shown / 3 != before / 3) AudioManager.Play(SoundId.UI_TYPE);
        if (!this.IsTyping) this._NextMark.SetActive(true);
    }

    protected virtual void Next()
    {
        if (this._LineTime < TOUCH_GUARD) return;

        if (this.IsTyping)
        {
            this._Shown = this._Length;
            this._TextContent.maxVisibleCharacters = this._Length;
            this._NextMark.SetActive(true);
            return;
        }

        this._LineIndex++;
        if (this._LineIndex < this._Lines.Count)
        {
            AudioManager.Play(SoundId.UI_CLICK);
            this.ShowLine();
            return;
        }

        this._ImageLeft.sprite = null;
        this._ImageRight.sprite = null;
        this.ClosePanel();

        Action done = this._OnDone;
        this._OnDone = null;
        done?.Invoke();
    }
}
