using System;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Chỗ có thể bấm nút hành động: dân làng để nói chuyện, bảng tin, đống rơm để trốn, xe đồ chơi...
/// Tí lại gần thì nút hành động hiện lên với hình và chữ của chỗ đó.
/// </summary>
public class Interactable : StandMonoBehaviour
{
    public static readonly List<Interactable> All = new List<Interactable>();

    [Tooltip("Key chữ dưới nút")]
    [SerializeField] protected string _LabelKey = "act.talk";
    [SerializeField] protected Sprite _Icon;
    [Tooltip("Tâm Tí tới gần chừng này thì hiện nút")]
    [SerializeField] protected float _Radius = 2.6f;
    [Tooltip("Lệch bao nhiêu so với object")]
    [SerializeField] protected Vector2 _Offset;
    [Tooltip("Hai chỗ sát nhau thì số lớn được chọn trước")]
    [SerializeField] protected int _Priority;
    [SerializeField] protected UnityEvent _OnUse = new UnityEvent();

    /// <summary>Bấm liên tục được (khều dế): bấm xong nút không ẩn đi.</summary>
    public bool IsRepeat { get; set; }

    /// <summary>Điều kiện thêm lúc chạy. Để trống là luôn dùng được.</summary>
    public Func<bool> Condition { get; set; }

    /// <summary>Đổi chữ lúc chạy (VD: "Xem bảng tin (3)"). Để trống thì dùng _LabelKey.</summary>
    public Func<string> Label { get; set; }

    public event Action OnUsed;

    public Sprite Icon => this._Icon;
    public float Radius => this._Radius;
    public int Priority => this._Priority;
    public Vector2 Point => (Vector2)this.transform.position + this._Offset;
    public string LabelText => this.Label != null ? this.Label() : LanguageManager.Get(this._LabelKey);
    public virtual bool IsAvailable => this.Condition == null || this.Condition();

    public virtual void SetUp(string labelKey, Sprite icon, float radius, Vector2 offset, int priority = 0)
    {
        this._LabelKey = labelKey;
        this._Icon = icon;
        this._Radius = radius;
        this._Offset = offset;
        this._Priority = priority;
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        if (!All.Contains(this)) All.Add(this);
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        All.Remove(this);
    }

    public virtual void Use()
    {
        this._OnUse.Invoke();
        this.OnUsed?.Invoke();
    }

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = new Color(1f, .8f, .2f);
        Gizmos.DrawWireSphere(this.Point, this._Radius);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => All.Clear();
}
