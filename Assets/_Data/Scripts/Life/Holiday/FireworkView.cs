using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Pháo hoa của tỉnh bắn phía xa: từng chùm nở ở phần trên khung hình rồi tàn, tiếng nổ vọng lại sau một nhịp.
/// Tự bắn vào đêm giao thừa của làng, hoặc khi nhiệm vụ gọi Play.
/// </summary>
public class FireworkView : Singleton<FireworkView>
{
    protected class Burst
    {
        public SpriteRenderer View;
        public float Time;
        public float Size;
        public float SoundTime;
    }

    [SerializeField] protected List<Sprite> _Sprites = new List<Sprite>();
    [SerializeField] protected Material _Material;
    [Tooltip("Ngày lễ nào thì tự bắn (Id trong HolidaySO)")]
    [SerializeField] protected string _HolidayId = "giao_thua";
    [Tooltip("Bắn từ giờ này của làng")]
    [SerializeField] protected float _FromHour = 21f;
    [SerializeField] protected Vector2 _Gap = new Vector2(.35f, 1.3f);
    [SerializeField] protected Vector2 _Size = new Vector2(3.2f, 6.2f);
    [SerializeField] protected float _LifeTime = 1.7f;
    [SerializeField] protected int _SortingOrder = 405;

    private readonly List<Burst> _Bursts = new List<Burst>();
    private float _Left;
    private float _Timer;

    public bool IsPlaying => this._Left > 0f || this.IsHolidayNight;
    protected bool IsHolidayNight => HolidayCalendar.IsOn(this._HolidayId) && DayPeriods.Hour >= this._FromHour;

    public virtual void Play(float seconds) => this._Left = Mathf.Max(this._Left, seconds);
    public virtual void Stop() => this._Left = 0f;

    protected virtual void LateUpdate()
    {
        this._Left -= Time.deltaTime;
        this._Timer -= Time.deltaTime;

        if (this._Timer <= 0f && this._Sprites.Count > 0 && this.IsPlaying)
        {
            this._Timer = Random.Range(this._Gap.x, this._Gap.y);
            this.Shoot();
        }

        foreach (Burst burst in this._Bursts) this.TickBurst(burst);
    }

    protected virtual void Shoot()
    {
        Camera view = Camera.main;
        if (view == null) return;

        Burst burst = this._Bursts.Find(x => !x.View.enabled);
        if (burst == null)
        {
            SpriteRenderer renderer = WorldProp.AddSprite(this.transform, "Chum_Phao_Hoa", null, WorldProp.UPRIGHT_LAYER, this._SortingOrder);
            if (this._Material != null) renderer.sharedMaterial = this._Material;
            burst = new Burst { View = renderer };
            this._Bursts.Add(burst);
        }

        // Dính theo khung hình cho ra vẻ ở rất xa
        float height = view.orthographicSize;
        burst.View.transform.SetParent(view.transform, false);
        burst.View.transform.localPosition = new Vector3(Random.Range(-.85f, .85f) * height * view.aspect, Random.Range(.28f, .78f) * height, 18f);
        burst.View.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(0f, 360f));
        burst.View.sprite = this._Sprites[Random.Range(0, this._Sprites.Count)];
        burst.Size = Random.Range(this._Size.x, this._Size.y) / Mathf.Max(.01f, burst.View.sprite.bounds.size.x);
        burst.Time = 0f;
        burst.SoundTime = Random.Range(.25f, .5f);
        burst.View.enabled = true;
        this.TickBurst(burst);
    }

    protected virtual void TickBurst(Burst burst)
    {
        if (!burst.View.enabled) return;

        float before = burst.Time;
        burst.Time += Time.deltaTime;
        if (before < burst.SoundTime && burst.Time >= burst.SoundTime) AudioManager.Play(SoundId.FIREWORK);

        float progress = burst.Time / this._LifeTime;
        if (progress >= 1f)
        {
            burst.View.enabled = false;
            return;
        }

        burst.View.transform.localScale = Vector3.one * (burst.Size * (1f - Mathf.Pow(1f - Mathf.Clamp01(progress * 1.6f), 3f)));
        burst.View.color = new Color(1f, 1f, 1f, 1f - Mathf.InverseLerp(.45f, 1f, progress));
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        foreach (Burst burst in this._Bursts) if (burst.View != null) burst.View.enabled = false;
    }
}
