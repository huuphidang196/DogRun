using System.Collections.Generic;
using TMPro;
using UnityEngine;

/// <summary>
/// Bong bóng thoại hiện trên đầu một người trong làng. Gọi: SpeechBubble.Say(người, cao bao nhiêu, câu nói, mấy giây).
/// Object mẫu nằm sẵn trong cảnh, cần thêm thì tự nhân ra.
/// </summary>
public class SpeechBubble : StandMonoBehaviour
{
    private static SpeechBubble _Template;
    private static readonly List<SpeechBubble> _Pool = new List<SpeechBubble>();

    [SerializeField] protected bool _IsTemplate;
    [SerializeField] protected Transform _Root;
    [SerializeField] protected SpriteRenderer _Background;
    [SerializeField] protected TMP_Text _Text;
    [SerializeField] protected float _MaxWidth = 6.4f;
    [SerializeField] protected Vector2 _Padding = new Vector2(.5f, .3f);
    [Tooltip("X: tâm khung lệch so với đuôi. Y: mép dưới của khung")]
    [SerializeField] protected Vector2 _BodyOffset = new Vector2(0f, .42f);
    [SerializeField] protected float _PopTime = .18f;

    private Transform _Target;
    private float _Height;
    private float _Timer;
    private float _Scale;

    protected override void Awake()
    {
        base.Awake();
        if (!this._IsTemplate) return;

        _Template = this;
        _Pool.Clear();
        this._Root.gameObject.SetActive(false);
    }

    public static void Say(Transform target, float height, string text, float time)
    {
        if (_Template == null || target == null || string.IsNullOrEmpty(text)) return;

        SpeechBubble bubble = _Pool.Find(x => x != null && x._Target == target) ?? _Pool.Find(x => x != null && x._Target == null && x._Scale <= 0f);

        if (bubble == null)
        {
            bubble = Instantiate(_Template, _Template.transform.parent);
            bubble._IsTemplate = false;
            bubble.name = "Bong_Thoai_" + _Pool.Count;
            _Pool.Add(bubble);
        }

        bubble.Show(target, height, text, time);
    }

    protected virtual void Show(Transform target, float height, string text, float time)
    {
        this._Target = target;
        this._Height = height;
        this._Timer = time;

        Vector2 size = this._Text.GetPreferredValues(text, this._MaxWidth, 0f);
        size.x = Mathf.Min(size.x, this._MaxWidth);
        this._Text.rectTransform.sizeDelta = size;
        this._Text.text = text;

        Vector2 body = size + this._Padding * 2f;
        this._Background.size = body;
        this._Background.transform.localPosition = new Vector3(this._BodyOffset.x, this._BodyOffset.y + body.y * .5f, 0f);
        this._Text.transform.localPosition = this._Background.transform.localPosition;

        this._Root.gameObject.SetActive(true);
        this.Follow();
    }

    protected virtual void LateUpdate()
    {
        if (this._IsTemplate) return;

        this._Timer -= Time.deltaTime;
        if (this._Timer <= 0f || this._Target == null || !this._Target.gameObject.activeInHierarchy) this._Target = null;

        this._Scale = Mathf.MoveTowards(this._Scale, this._Target != null ? 1f : 0f, Time.deltaTime / this._PopTime);
        float bounce = this._Scale + Mathf.Sin(this._Scale * Mathf.PI) * .16f;
        this._Root.localScale = new Vector3(bounce, bounce, 1f);

        if (this._Scale <= 0f)
        {
            if (this._Root.gameObject.activeSelf) this._Root.gameObject.SetActive(false);
            return;
        }

        this.Follow();
    }

    protected virtual void Follow()
    {
        if (this._Target == null) return;
        Vector3 position = this._Target.position;
        this.transform.position = new Vector3(position.x, position.y + this._Height, 0f);
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Template = null;
        _Pool.Clear();
    }
}
