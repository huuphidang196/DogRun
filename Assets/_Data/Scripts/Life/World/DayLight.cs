using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Màu trời theo giờ: sáng trong, trưa nắng, chiều vàng, tối xanh nhẹ. Chỉ nhuộm sắc rất nhạt, màn hình vẫn sáng rõ.
/// Tối thì đèn lồng, cửa sổ và đom đóm sáng lên.
/// </summary>
public class DayLight : Singleton<DayLight>
{
    [Serializable]
    public class Key
    {
        [Range(0f, 24f)] public float Hour;
        [Tooltip("Màu nhân lên cả cảnh. Trắng là giữ nguyên")]
        public Color Tint = Color.white;
        [Tooltip("Đèn và đom đóm sáng bao nhiêu")]
        [Range(0f, 1f)] public float Lamp;
    }

    [SerializeField] protected SpriteRenderer _Overlay;
    [SerializeField] protected List<Key> _Keys = new List<Key>();
    [Tooltip("Ánh đèn chiếu lên cảnh quanh đèn lồng, cửa sổ")]
    [SerializeField] protected List<SpriteRenderer> _Lamps = new List<SpriteRenderer>();
    [SerializeField, Range(0f, 1f)] protected float _LampAlpha = 1f;
    [Tooltip("Quầng mờ rất nhẹ quanh bóng đèn. Để cao quá thì hình bị phủ đục")]
    [SerializeField] protected List<SpriteRenderer> _Halos = new List<SpriteRenderer>();
    [SerializeField, Range(0f, 1f)] protected float _HaloAlpha = .1f;
    [Header("Giờ nào chơi khác ở đâu")]
    [Tooltip("Buổi sáng hàng ở chợ còn chừng này phần giá")]
    [SerializeField, Range(.5f, 1f)] protected float _MorningMarketPrice = .8f;
    [Tooltip("Buổi trưa chó đang thảnh thơi chỉ thấy và nghe được chừng này phần tầm")]
    [SerializeField, Range(.4f, 1f)] protected float _NoonDogSense = .74f;
    [Tooltip("Buổi chiều các trò chơi thưởng gấp mấy lần")]
    [SerializeField] protected int _AfternoonGamePay = 2;

    [Header("Đom đóm")]
    [SerializeField] protected Transform _FireflyRoot;
    [SerializeField] protected int _FireflyCount = 14;

    [Header("Xem thử trong Unity")]
    [Tooltip("Gõ một ngày để xem thử, ví dụ 6/2/2027. Hoặc gõ Id ngày lễ: tet_tay, ong_tao, tet_truoc, giao_thua, mung, hoi_lang, ram_gieng, gio_to, thieu_nhi, doan_ngo, vu_lan, quoc_khanh, ram_trung_thu, nha_giao; hoặc mùa: tet, trungthu, he, gat, mua. Để trống là theo ngày thật. Bản cài trên điện thoại luôn theo ngày thật")]
    [SerializeField] protected string _ForceSeason = "";

    private readonly List<Transform> _Fireflies = new List<Transform>();
    private readonly List<SpriteRenderer> _FireflyViews = new List<SpriteRenderer>();
    private AudioManager.SoundLoop _Night;
    private AudioManager.SoundLoop _Noon;
    private float _Lamp = -1f;
    private bool _IsLampAdded;

    public float LampLevel => Mathf.Max(0f, this._Lamp);
    public float MorningMarketPrice => this._MorningMarketPrice;
    public float NoonDogSense => this._NoonDogSense;
    public int AfternoonGamePay => this._AfternoonGamePay;

    protected override void Awake()
    {
        base.Awake();
        if (Application.isEditor && !string.IsNullOrWhiteSpace(this._ForceSeason)) SeasonCalendar.Forced = this._ForceSeason.Trim();
    }

    protected override void Start()
    {
        base.Start();
        Sprite sprite = LifeArt.Asset != null ? LifeArt.Asset.Glow : null;

        for (int i = 0; i < this._FireflyCount && this._FireflyRoot != null; i++)
        {
            SpriteRenderer view = WorldProp.AddSprite(this._FireflyRoot, "Dom_Dom", sprite, WorldProp.UPRIGHT_LAYER, 70);
            view.transform.localScale = Vector3.one * .22f;
            view.color = new Color(.85f, 1f, .4f, 0f);
            this._Fireflies.Add(view.transform);
            this._FireflyViews.Add(view);
        }
    }

    protected virtual void LateUpdate()
    {
        this.Sample(DayPeriods.Hour, out Color tint, out float lamp);

        this._Overlay.color = tint;
        this._Overlay.enabled = tint.r < .995f || tint.g < .995f || tint.b < .995f;

        if (this._IsLampAdded || Mathf.Abs(lamp - this._Lamp) > .004f)
        {
            this._IsLampAdded = false;
            this._Lamp = lamp;
            SetAlpha(this._Lamps, this._LampAlpha * lamp);
            SetAlpha(this._Halos, this._HaloAlpha * lamp);
        }

        this.MoveFireflies(lamp);
        this.UpdateSound(lamp);
    }

    /// <summary>
    /// Thắp thêm một ngọn đèn đi theo vật đang di chuyển (đèn ông sao trên tay). Vật bị xoá thì đèn mất theo.
    /// Trả về null nếu cảnh không có đèn nào làm mẫu.
    /// </summary>
    public virtual Transform AddLamp(Transform parent, float size, Color color)
    {
        this._Lamps.RemoveAll(x => x == null);
        this._Halos.RemoveAll(x => x == null);
        if (this._Lamps.Count == 0 || this._Halos.Count == 0) return null;

        SpriteRenderer lamp = CopyLamp(this._Lamps[0], parent, size, color);
        this._Lamps.Add(lamp);
        this._Halos.Add(CopyLamp(this._Halos[0], lamp.transform, size * .7f, color * .4f));     // nhiều đèn đi sát nhau thì quầng chồng lên nhau
        this._IsLampAdded = true;
        return lamp.transform;
    }

    private static SpriteRenderer CopyLamp(SpriteRenderer from, Transform parent, float size, Color color)
    {
        SpriteRenderer lamp = new GameObject("Den_Di_Dong").AddComponent<SpriteRenderer>();
        lamp.transform.SetParent(parent, false);
        lamp.sprite = from.sprite;
        lamp.sharedMaterial = from.sharedMaterial;
        lamp.sortingLayerID = from.sortingLayerID;
        lamp.sortingOrder = from.sortingOrder;
        lamp.color = color;
        lamp.transform.localScale = Vector3.one * (size / Mathf.Max(.01f, from.sprite.bounds.size.x * parent.lossyScale.x));
        return lamp;
    }

    private static void SetAlpha(List<SpriteRenderer> views, float alpha)
    {
        foreach (SpriteRenderer view in views)
        {
            if (view == null) continue;
            view.enabled = alpha > .004f;
            Color color = view.color;
            color.a = alpha;
            view.color = color;
        }
    }

    protected virtual void Sample(float hour, out Color tint, out float lamp)
    {
        tint = Color.white;
        lamp = 0f;
        if (this._Keys.Count == 0) return;

        Key from = this._Keys[this._Keys.Count - 1];
        Key to = this._Keys[0];
        float start = from.Hour - 24f;
        float end = to.Hour;

        for (int i = 0; i < this._Keys.Count; i++)
        {
            if (this._Keys[i].Hour > hour) break;
            from = this._Keys[i];
            start = from.Hour;
            to = i + 1 < this._Keys.Count ? this._Keys[i + 1] : this._Keys[0];
            end = i + 1 < this._Keys.Count ? to.Hour : to.Hour + 24f;
        }

        float blend = Mathf.SmoothStep(0f, 1f, Mathf.InverseLerp(start, end, hour));
        tint = Color.Lerp(from.Tint, to.Tint, blend);
        lamp = Mathf.Lerp(from.Lamp, to.Lamp, blend);
    }

    // Đom đóm bay lơ lửng quanh khung hình, nhấp nháy mỗi con một nhịp
    protected virtual void MoveFireflies(float lamp)
    {
        if (this._Fireflies.Count == 0 || PlayerCtrl.Instance == null) return;

        Vector2 center = WorldProp.PlayerPosition;
        for (int i = 0; i < this._Fireflies.Count; i++)
        {
            float time = Time.time * .35f + i * 7.31f;
            float blink = Mathf.Clamp01(Mathf.Sin(Time.time * 1.7f + i * 2.1f) * 1.6f);
            this._FireflyViews[i].enabled = lamp > .2f && blink > 0f;
            if (!this._FireflyViews[i].enabled) continue;

            // Mỗi con ở yên trong một ô của làng, Tí đi tới đâu thì gặp những con ở đó
            Vector2 cell = new Vector2(Mathf.Repeat(i * 17.3f - center.x, 36f) - 18f, Mathf.Repeat(i * 11.7f - center.y, 20f) - 10f);
            Vector2 position = center + cell + new Vector2(Mathf.Sin(time * 1.3f), Mathf.Cos(time)) * 1.3f;
            this._Fireflies[i].position = new Vector3(position.x, position.y, 0f);

            Color color = this._FireflyViews[i].color;
            color.a = lamp * blink * .95f;
            this._FireflyViews[i].color = color;
        }
    }

    protected virtual void UpdateSound(float lamp)
    {
        if (lamp > .3f && (this._Night == null || !this._Night.IsAlive)) this._Night = AudioManager.LoopFlat(SoundId.NIGHT, .8f);
        else if (lamp < .15f && this._Night != null)
        {
            this._Night.Stop(2f);
            this._Night = null;
        }

        // Trưa ve kêu râm ran
        bool isNoon = DayPeriods.Now == DayPeriod.Noon;
        if (isNoon && (this._Noon == null || !this._Noon.IsAlive)) this._Noon = AudioManager.LoopFlat(SoundId.NOON, .7f);
        else if (!isNoon && this._Noon != null)
        {
            this._Noon.Stop(3f);
            this._Noon = null;
        }
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Night?.Stop();
        this._Noon?.Stop();
        this._Night = this._Noon = null;
    }
}
