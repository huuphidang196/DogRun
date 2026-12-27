using TMPro;
using UnityEngine;

/// <summary>
/// Dòng nhắc ngắn hiện dưới thanh trên rồi tự mờ đi. Gọi: UIToast.Show("...") hoặc UIToast.ShowKey("farm.nowater").
/// Scene không có UIToast thì lời gọi được bỏ qua.
/// </summary>
public class UIToast : StandMonoBehaviour
{
    private static UIToast _Instance;

    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected float _ShowTime = 2.2f;
    [SerializeField] protected float _FadeTime = .3f;

    private float _Timer;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        if (this._Group == null) this._Group = GetComponent<CanvasGroup>();
        if (this._Text == null) this._Text = GetComponentInChildren<TMP_Text>(true);
    }

    protected override void OnEnable()
    {
        base.OnEnable();

        _Instance = this;
        this._Timer = 0f;
        this._Group.alpha = 0f;
    }

    protected override void OnDisable()
    {
        base.OnDisable();

        if (_Instance == this) _Instance = null;
    }

    public static void ShowKey(string key) => Show(LanguageManager.Get(key));

    public static void Show(string message)
    {
        if (_Instance == null) return;

        _Instance._Text.text = message;
        _Instance._Timer = _Instance._ShowTime + _Instance._FadeTime;
    }

    protected virtual void Update()
    {
        if (this._Timer <= 0f) return;

        this._Timer -= Time.unscaledDeltaTime;
        this._Group.alpha = Mathf.Clamp01(this._Timer / this._FadeTime);
    }
}
