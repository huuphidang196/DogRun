using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tấm ảnh nhỏ trượt vào khi vừa nhặt được kỷ niệm mới. Sổ đã đầy thì báo là cất vào hộp bánh quy.
/// </summary>
public class UIMemoryPopup : StandMonoBehaviour
{
    [SerializeField] protected RectTransform _Root;
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected Image _Image;
    [SerializeField] protected TMP_Text _TextTitle;
    [SerializeField] protected TMP_Text _TextNote;
    [SerializeField] protected float _ShowTime = 3.4f;
    [SerializeField] protected float _SlideDistance = 420f;

    private readonly Queue<MemorySO> _Queue = new Queue<MemorySO>();
    private Vector2 _Home;
    private float _Timer;
    private float _Shown;

    protected override void Awake()
    {
        base.Awake();
        this._Home = this._Root.anchoredPosition;
        this._Group.alpha = 0f;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        MemoryBook.OnAdded += this.HandleAdded;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        MemoryBook.OnAdded -= this.HandleAdded;
    }

    protected virtual void HandleAdded(MemorySO memory, bool isShown)
    {
        if (isShown) this._Queue.Enqueue(memory);
    }

    protected virtual void Update()
    {
        if (this._Timer <= 0f && this._Shown <= 0f)
        {
            if (this._Queue.Count == 0 || GamePause.IsPaused) return;
            this.ShowNext(this._Queue.Dequeue());
        }

        this._Timer -= Time.unscaledDeltaTime;
        this._Shown = Mathf.MoveTowards(this._Shown, this._Timer > 0f ? 1f : 0f, Time.unscaledDeltaTime * 3.5f);

        float smooth = Mathf.SmoothStep(0f, 1f, this._Shown);
        this._Group.alpha = smooth;
        this._Root.anchoredPosition = this._Home + Vector2.right * this._SlideDistance * (1f - smooth);
    }

    protected virtual void ShowNext(MemorySO memory)
    {
        this._Image.sprite = memory.Icon;
        this._TextTitle.text = LanguageManager.Get(memory.TitleKey);
        this._TextNote.text = LanguageManager.Get(MemoryBook.InTin > 0 ? "book.intin" : "book.new");
        this._Timer = this._ShowTime;
        AudioManager.Play(SoundId.JINGLE_MEMORY);
    }
}
