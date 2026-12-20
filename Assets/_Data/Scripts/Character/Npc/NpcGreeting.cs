using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// NPC lâu lâu cất lời chào bằng bong bóng thoại khi Player ở gần.
/// Lời chào là Key trong LanguageConfigSO nên đổi ngôn ngữ là đổi theo.
/// </summary>
public class NpcGreeting : StandMonoBehaviour
{
    private static readonly int PARAM_GREET = Animator.StringToHash("Greet");

    [Header("Lời chào (Key trong LanguageConfigSO)")]
    [SerializeField] private List<string> _TextKeys = new List<string>();

    [Header("Khi nào chào")]
    [SerializeField] private float _HearRadius = 14f;
    [SerializeField] private Vector2 _Interval = new Vector2(5f, 9f);
    [SerializeField] private float _ShowTime = 3.2f;

    [Header("Bong bóng thoại")]
    [SerializeField] private Transform _Bubble;
    [SerializeField] private SpriteRenderer _Background;
    [SerializeField] private TMP_Text _Text;
    [SerializeField] private float _MaxWidth = 5.4f;
    [SerializeField] private Vector2 _Padding = new Vector2(0.55f, 0.32f);

    [Tooltip("X: tâm khung lệch so với mũi đuôi. Y: mép dưới của khung")]
    [SerializeField] private Vector2 _BodyOffset = new Vector2(-1.5f, 0.42f);

    [SerializeField] private float _PopTime = 0.2f;

    [Header("References")]
    [SerializeField] private Animator _Animator;

    private int _KeyIndex;
    private float _Timer;
    private float _Scale;
    private bool _IsShowing;

    protected override void OnEnable()
    {
        base.OnEnable();

        LanguageManager.OnLanguageChanged += this.RefreshText;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        LanguageManager.OnLanguageChanged -= this.RefreshText;
    }

    // Gọi trong OnEnable
    protected override void ResetValue()
    {
        base.ResetValue();

        this._IsShowing = false;
        this._Timer = 0f;
        this._Scale = 0f;
        this.ApplyScale();
    }

    protected virtual void Update()
    {
        this._Timer -= Time.deltaTime;

        if (this._IsShowing)
        {
            if (this._Timer <= 0f) this.Hide();
        }
        else if (this._Timer <= 0f && this.CanGreet())
        {
            this.Show();
        }

        this.UpdateScale();
    }

    protected virtual bool CanGreet()
    {
        if (this._TextKeys.Count == 0 || PlayerCtrl.Instance == null) return false;

        // Đang mở bảng mua bán thì thôi chào
        if (AreaManager.Instance != null &&
            AreaManager.Instance.MarketAreaManager != null &&
            AreaManager.Instance.MarketAreaManager.IsPurchasing)
            return false;

        Vector2 toPlayer = PlayerCtrl.Instance.transform.position - this.transform.position;

        return toPlayer.sqrMagnitude <= this._HearRadius * this._HearRadius;
    }

    protected virtual void Show()
    {
        this._IsShowing = true;
        this._Timer = this._ShowTime;

        this.RefreshText();

        if (this._Animator != null)
            this._Animator.SetTrigger(PARAM_GREET);
    }

    protected virtual void Hide()
    {
        this._IsShowing = false;
        this._Timer = Random.Range(this._Interval.x, this._Interval.y);
        this._KeyIndex = (this._KeyIndex + 1) % this._TextKeys.Count;
    }

    /// <summary>
    /// Đặt chữ rồi co giãn khung bong bóng vừa với chữ (tiếng Việt và tiếng Anh dài ngắn khác nhau).
    /// </summary>
    protected virtual void RefreshText()
    {
        if (this._Text == null || this._TextKeys.Count == 0) return;

        string content = LanguageManager.Get(this._TextKeys[this._KeyIndex]);

        Vector2 size = this._Text.GetPreferredValues(content, this._MaxWidth, 0f);
        size.x = Mathf.Min(size.x, this._MaxWidth);

        this._Text.rectTransform.sizeDelta = size;
        this._Text.text = content;

        if (this._Background == null) return;

        Vector2 bodySize = size + this._Padding * 2f;

        this._Background.size = bodySize;
        this._Background.transform.localPosition = new Vector3(
            this._BodyOffset.x,
            this._BodyOffset.y + bodySize.y * 0.5f,
            0f
        );
    }

    // =========================================================
    // POP
    // =========================================================

    protected virtual void UpdateScale()
    {
        float target = this._IsShowing ? 1f : 0f;

        if (Mathf.Approximately(this._Scale, target)) return;

        this._Scale = Mathf.MoveTowards(
            this._Scale,
            target,
            Time.deltaTime / Mathf.Max(0.01f, this._PopTime)
        );

        this.ApplyScale();
    }

    protected virtual void ApplyScale()
    {
        if (this._Bubble == null) return;

        // Nảy nhẹ quá 1 rồi về 1
        float bounce = this._Scale + Mathf.Sin(this._Scale * Mathf.PI) * 0.18f;

        this._Bubble.localScale = new Vector3(bounce, bounce, 1f);
        this._Bubble.gameObject.SetActive(this._Scale > 0f);
    }
}
