using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Hiệu ứng bảng "Câu được": nền tối dần, bảng bật ra có nảy, hào quang xoay phía sau,
/// sao bung ra từ con cá, vệt sáng lướt qua bảng, số cá đếm tăng dần. Khi tắt: thu nhỏ và mờ đi.
/// UICenterFishingAchivement gọi Play / Hide; chạy theo thời gian thật nên không phụ thuộc Time.timeScale.
/// </summary>
public class UIFishingAchievementFx : StandMonoBehaviour
{
    [Header("Thành phần có sẵn")]
    [SerializeField] protected CanvasGroup _Group;
    [SerializeField] protected Image _Background;
    [SerializeField] protected RectTransform _Panel;
    [SerializeField] protected TextMeshProUGUI _Text;

    [Header("Hiệu ứng")]
    [SerializeField] protected RectTransform _Rays;
    [SerializeField] protected RectTransform _Glow;
    [SerializeField] protected RectTransform _Shine;
    [SerializeField] protected RectTransform _SparkleRoot;
    [SerializeField] protected Sprite _StarSprite;
    [SerializeField] protected Vector2 _FishPoint = new Vector2(41, 70);          // giữa con cá trên bảng (toạ độ của root)

    [Header("Thời gian (giây)")]
    [SerializeField] protected float _InTime = .45f;
    [SerializeField] protected float _OutTime = .25f;
    [SerializeField] protected float _CountTime = .6f;

    protected float _BackgroundAlpha = -1;
    protected Vector2 _PanelPos, _TextPos;
    protected readonly List<RectTransform> _Pool = new List<RectTransform>();
    protected int _Run;                                                           // lượt hiện bảng: sao, vệt sáng của lượt cũ tự dừng

    protected override void LoadComponents()
    {
        base.LoadComponents();
        if (this._Group == null) this._Group = GetComponent<CanvasGroup>();
        if (this._Background == null) this._Background = transform.Find("Image_Fishing_BG")?.GetComponent<Image>();
        if (this._Panel == null) this._Panel = transform.Find("Image_Panel_Fishing") as RectTransform;
        if (this._Text == null) this._Text = transform.Find("Text_Show_Count_Fish_Achivement")?.GetComponent<TextMeshProUGUI>();
        if (this._Rays == null) this._Rays = transform.Find("Fx_Rays") as RectTransform;
        if (this._Glow == null) this._Glow = transform.Find("Fx_Glow") as RectTransform;
        if (this._SparkleRoot == null) this._SparkleRoot = transform.Find("Fx_Sparkles") as RectTransform;
        if (this._Shine == null && this._Panel != null) this._Shine = this._Panel.Find("Fx_Shine") as RectTransform;
    }

    protected override void Start()
    {
        base.Start();
        if (this._Background != null) this._BackgroundAlpha = this._Background.color.a;
        if (this._Panel != null) this._PanelPos = this._Panel.anchoredPosition;
        if (this._Text != null) this._TextPos = this._Text.rectTransform.anchoredPosition;
    }

    // ================================================================= hiện
    public virtual void Play(int amount)
    {
        if (!isActiveAndEnabled) return;
        if (this._BackgroundAlpha < 0) Start();
        StopAllCoroutines(); this.ClearSparkles();
        StartCoroutine(this.Show(Mathf.Max(1, amount)));
    }

    protected virtual IEnumerator Show(int amount)
    {
        if (this._Group != null) this._Group.alpha = 1;
        this.SetText(1, 0);                                                       // chữ ẩn (cỡ 0) tới lúc bắt đầu đếm
        if (this._Shine != null) this._Shine.anchoredPosition = new Vector2(-2000, 0);

        float t = 0, countAt = .35f, burstAt = .30f; bool burst = false; int shown = 0;
        while (t < Mathf.Max(this._InTime, countAt + this._CountTime) + .05f)
        {
            t += Dt;
            float a = Mathf.Clamp01(t / this._InTime);
            if (this._Background != null) this.SetAlpha(this._Background, this._BackgroundAlpha * Mathf.Clamp01(t / .2f));
            if (this._Panel != null)
            {
                this._Panel.localScale = Vector3.one * Mathf.LerpUnclamped(.35f, 1, BackOut(a));
                this._Panel.localEulerAngles = new Vector3(0, 0, Mathf.LerpUnclamped(-8, 0, BackOut(a)));
                this._Panel.anchoredPosition = this._PanelPos + new Vector2(0, 80 * (1 - CubicOut(a)));
            }
            this.UpdateHalo(Mathf.Clamp01((t - .15f) / .35f));
            if (!burst && t >= burstAt) { burst = true; this.Burst(16); }

            // đếm tăng dần, mỗi lần tăng thì số nảy lên
            float c = Mathf.Clamp01((t - countAt) / this._CountTime); int n = t < countAt ? 0 : Mathf.Max(1, Mathf.CeilToInt(CubicOut(c) * amount));
            if (n != shown) { shown = n; this.SetText(n, n == amount ? 1.45f : 1.22f); }
            if (shown > 0) this.RelaxText();
            yield return null;
        }
        this.SetText(amount, this._Text != null ? this._Text.transform.localScale.x : 1);
        // khi bảng đang hiện: hào quang xoay, sao lấp lánh quanh bảng, vệt sáng lướt qua định kỳ
        int run = this._Run; float t2 = 0, nextStar = 0, nextShine = .1f;
        while (run == this._Run)
        {
            t2 += Dt; this.UpdateHalo(1); this.RelaxText();
            if (t2 >= nextStar) { nextStar = t2 + UnityEngine.Random.Range(.18f, .32f); this.Twinkle(); }
            if (t2 >= nextShine) { nextShine = t2 + 1.8f; StartCoroutine(this.Sweep(run)); }
            yield return null;
        }
    }

    // ================================================================= tắt
    public virtual void Hide(Action done)
    {
        if (!isActiveAndEnabled || this._Panel == null || !this._Panel.gameObject.activeInHierarchy) { done?.Invoke(); return; }
        StopAllCoroutines();
        StartCoroutine(this.Out(done));
    }

    protected virtual IEnumerator Out(Action done)
    {
        float t = 0;
        while (t < this._OutTime)
        {
            t += Dt; float a = Mathf.Clamp01(t / this._OutTime);
            if (this._Group != null) this._Group.alpha = 1 - a;
            if (this._Panel != null) this._Panel.localScale = Vector3.one * Mathf.Lerp(1, .82f, a * a);
            yield return null;
        }
        this.ClearSparkles();
        done?.Invoke();
        if (this._Group != null) this._Group.alpha = 1;
        if (this._Panel != null) { this._Panel.localScale = Vector3.one; this._Panel.localEulerAngles = Vector3.zero; this._Panel.anchoredPosition = this._PanelPos; }
    }

    // ================================================================= phần nhỏ
    protected virtual void UpdateHalo(float k)
    {
        float time = Time.unscaledTime;
        if (this._Rays != null)
        {
            this._Rays.localEulerAngles = new Vector3(0, 0, -time * 22);
            this._Rays.localScale = Vector3.one * Mathf.Lerp(.6f, 1, CubicOut(k)) * (1 + .04f * Mathf.Sin(time * 3.1f));
            this.SetAlpha(this._Rays.GetComponent<Graphic>(), .55f * k);
        }
        if (this._Glow != null)
        {
            this._Glow.localScale = Vector3.one * Mathf.Lerp(.5f, 1, CubicOut(k)) * (1 + .06f * Mathf.Sin(time * 4.3f));
            this.SetAlpha(this._Glow.GetComponent<Graphic>(), .38f * k);         // nhẹ thôi để con cá vẫn rõ
        }
    }

    protected virtual IEnumerator Sweep(int run)
    {
        if (this._Shine == null || this._Panel == null) yield break;
        float w = this._Panel.rect.width, t = 0;
        while (t < .7f && run == this._Run) { t += Dt; float a = SineInOut(Mathf.Clamp01(t / .7f)); this._Shine.anchoredPosition = new Vector2(Mathf.Lerp(-w * .65f, w * .65f, a), 0); yield return null; }
        this._Shine.anchoredPosition = new Vector2(-2000, 0);
    }

    protected virtual void SetText(int n, float punch)
    {
        if (this._Text == null) return;
        this._Text.text = "x " + n;
        this._Text.transform.localScale = Vector3.one * punch;
        if (punch > 1.3f) this._Text.color = new Color(1f, .93f, .55f);
    }

    protected virtual void RelaxText()
    {
        if (this._Text == null) return;
        float dt = Dt;
        this._Text.transform.localScale = Vector3.one * Mathf.Lerp(this._Text.transform.localScale.x, 1, 1 - Mathf.Exp(-dt * 12));
        this._Text.color = Color.Lerp(this._Text.color, Color.white, 1 - Mathf.Exp(-dt * 4));
    }

    // sao bung ra từ con cá, rơi nhẹ theo trọng lực
    protected virtual void Burst(int count)
    {
        for (int i = 0; i < count; i++)
        {
            float ang = (i / (float)count + UnityEngine.Random.Range(-.03f, .03f)) * Mathf.PI * 2, speed = UnityEngine.Random.Range(380f, 720f);
            StartCoroutine(this.Fly(this.Spawn(), this._FishPoint, new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * speed + Vector2.up * 160, UnityEngine.Random.Range(.7f, 1.1f), UnityEngine.Random.Range(.45f, 1f), 900));
        }
    }

    // sao lấp lánh ngẫu nhiên quanh bảng
    protected virtual void Twinkle()
    {
        if (this._Panel == null) return; var r = this._Panel.rect;
        var p = this._PanelPos + new Vector2(UnityEngine.Random.Range(-r.width * .48f, r.width * .48f), UnityEngine.Random.Range(-r.height * .45f, r.height * .5f));
        StartCoroutine(this.Fly(this.Spawn(), p, Vector2.zero, UnityEngine.Random.Range(.5f, .8f), UnityEngine.Random.Range(.35f, .7f), 0));
    }

    protected virtual IEnumerator Fly(RectTransform s, Vector2 from, Vector2 vel, float life, float size, float gravity)
    {
        if (s == null) yield break;
        var g = s.GetComponent<Image>(); float t = 0, spin = UnityEngine.Random.Range(-260f, 260f); var p = from; int run = this._Run;
        Color col = Color.Lerp(new Color(1f, .97f, .7f), new Color(1f, .82f, .35f), UnityEngine.Random.value);
        s.gameObject.SetActive(true);
        while (t < life && run == this._Run)
        {
            t += Dt; float k = t / life;
            vel += Vector2.down * gravity * Dt; vel *= 1 - 1.6f * Dt; p += vel * Dt;
            s.anchoredPosition = p; s.localEulerAngles = new Vector3(0, 0, spin * t);
            s.localScale = Vector3.one * size * (gravity > 0 ? Mathf.Lerp(1.2f, .4f, k) : Mathf.Sin(k * Mathf.PI));
            g.color = new Color(col.r, col.g, col.b, gravity > 0 ? 1 - k * k : Mathf.Sin(k * Mathf.PI));
            yield return null;
        }
        if (run == this._Run) s.gameObject.SetActive(false);
    }

    protected virtual RectTransform Spawn()
    {
        if (this._SparkleRoot == null || this._StarSprite == null) return null;
        foreach (var s in this._Pool) if (!s.gameObject.activeSelf) return s;
        var go = new GameObject("Star", typeof(RectTransform), typeof(Image)); var rt = (RectTransform)go.transform; rt.SetParent(this._SparkleRoot, false);
        rt.sizeDelta = new Vector2(90, 90); var im = go.GetComponent<Image>(); im.sprite = this._StarSprite; im.raycastTarget = false; go.SetActive(false);
        this._Pool.Add(rt); return rt;
    }

    protected virtual void ClearSparkles() { this._Run++; foreach (var s in this._Pool) s.gameObject.SetActive(false); if (this._Shine != null) this._Shine.anchoredPosition = new Vector2(-2000, 0); }

    protected void SetAlpha(Graphic g, float a) { if (g == null) return; var c = g.color; c.a = a; g.color = c; }

    // bước thời gian thật, tối đa 1/20 giây: khung đầu lúc bật bảng hay bị khựng, không giới hạn thì cả đoạn bật ra trôi mất trong một khung
    protected static float Dt => Mathf.Min(Time.unscaledDeltaTime, .05f);

    protected static float CubicOut(float x) => 1 - Mathf.Pow(1 - Mathf.Clamp01(x), 3);
    protected static float SineInOut(float x) => -(Mathf.Cos(Mathf.PI * x) - 1) / 2;
    protected static float BackOut(float x) { const float c1 = 1.70158f, c3 = c1 + 1; x = Mathf.Clamp01(x); return 1 + c3 * Mathf.Pow(x - 1, 3) + c1 * Mathf.Pow(x - 1, 2); }
}
