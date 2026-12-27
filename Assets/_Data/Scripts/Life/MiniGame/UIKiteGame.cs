using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Thả diều: giữ nửa trái hoặc nửa phải màn hình để kéo diều lên và lái sang bên đó, thả tay thì dây chùng và diều tụt xuống từ từ.
/// Gió đổi hướng liên tục, kéo mãi không thả thì dây căng quá mà đứt. Tránh chim én, mây giông và cột điện.
/// </summary>
public class UIKiteGame : UIMiniGame
{
    private const int LIVES = 3;
    private const float HIT_DISTANCE = 74f;

    private class Thing
    {
        public RectTransform Rect;
        public bool IsRing;
        public float Drift;
        public float Radius;
    }

    [Header("Thả diều")]
    [SerializeField] protected RectTransform _Sky;
    [SerializeField] protected RectTransform _Kite;
    [SerializeField] protected UIRope _String;
    [SerializeField] protected UIHoldArea _HoldLeft;
    [SerializeField] protected UIHoldArea _HoldRight;
    [SerializeField] protected RectTransform _StrainFill;
    [SerializeField] protected Image _StrainImage;
    [SerializeField] protected float _StrainWidth = 300f;
    [SerializeField] protected Gradient _StrainColor = new Gradient();
    [SerializeField] protected RectTransform _WindArrow;
    [SerializeField] protected Sprite _BirdSprite;
    [SerializeField] protected Sprite _CloudSprite;
    [SerializeField] protected Sprite _PoleSprite;
    [SerializeField] protected Sprite _RingSprite;

    [SerializeField] protected float _HalfWidth = 600f;
    [Tooltip("Mỗi mét cao ứng với bao nhiêu điểm ảnh cuộn xuống")]
    [SerializeField] protected float _PixelsPerMeter = 15f;
    [SerializeField] protected float _SkyScroll = 2.4f;
    [SerializeField] protected float _RoundTime = 60f;

    private readonly List<Thing> _Things = new List<Thing>();
    private float _X;
    private float _SpeedX;
    private float _Height;
    private float _Strain;
    private float _Wind;
    private float _WindGoal;
    private float _WindTimer;
    private float _NextThing;
    private float _Left;
    private float _SafeTimer;
    private float _Top;
    private int _Lives;
    private AudioManager.SoundLoop _Sound;

    protected override void PrepareStage()
    {
        this.ClearThings();
        this._X = this._SpeedX = this._Height = this._Top = 0f;
        this._Strain = .2f;
        this._Wind = this._WindGoal = 0f;
        this._WindTimer = 1f;
        this._NextThing = 12f;
        this._Left = this._RoundTime;
        this._Lives = LIVES;
        this._SafeTimer = 0f;
        this.Draw();
    }

    protected override void StartRound()
    {
        this.PrepareStage();
        this._Sound = AudioManager.LoopFlat(SoundId.WIND, .8f);
    }

    protected override void EndRound()
    {
        this._Sound?.Stop(.6f);
        this._Sound = null;
        base.EndRound();
    }

    protected override void Close()
    {
        this._Sound?.Stop(.3f);
        this._Sound = null;
        this.ClearThings();
        base.Close();
    }

    protected virtual void ClearThings()
    {
        foreach (Thing thing in this._Things) if (thing.Rect != null) Destroy(thing.Rect.gameObject);
        this._Things.Clear();
    }

    protected override void TickRound(float deltaTime)
    {
        this._Left -= deltaTime;
        this._SafeTimer -= deltaTime;

        this.TickWind(deltaTime);

        bool isLeft = this._HoldLeft.IsHeld;
        bool isRight = this._HoldRight.IsHeld;
        bool isPull = isLeft || isRight;
        float steer = (isRight ? 1f : 0f) - (isLeft ? 1f : 0f);

        // Kéo: lên cao, dây căng dần. Thả: dây chùng, diều tụt xuống chút ít
        this._Strain = Mathf.Clamp01(this._Strain + (isPull ? .34f + Mathf.Abs(this._Wind) * .12f : -.62f) * deltaTime);
        float climb = isPull ? 7.4f : -1.6f;
        this._Height = Mathf.Max(0f, this._Height + climb * deltaTime);
        this._Top = Mathf.Max(this._Top, this._Height);

        this._SpeedX += (steer * 900f + this._Wind * 430f - this._SpeedX * 2.2f) * deltaTime;
        this._X = Mathf.Clamp(this._X + this._SpeedX * deltaTime, -this._HalfWidth, this._HalfWidth);
        if (Mathf.Abs(this._X) >= this._HalfWidth) this._SpeedX = 0f;

        this.SetScore(Mathf.FloorToInt(this._Top) + this._Bonus);
        this.TickThings(deltaTime, climb);
        this.Draw();

        if (this._Strain >= 1f) this.LoseLife("game.kite.snap");
        if (this._Left <= 0f || this._Lives <= 0) this.EndRound();
    }

    private int _Bonus;

    protected override void Begin()
    {
        this._Bonus = 0;
        base.Begin();
    }

    protected virtual void TickWind(float deltaTime)
    {
        this._WindTimer -= deltaTime;
        if (this._WindTimer <= 0f)
        {
            this._WindTimer = Random.Range(2.2f, 4.5f);
            this._WindGoal = Random.Range(-1f, 1f) * Mathf.Lerp(.5f, 1.3f, this._Height / 300f);
        }

        this._Wind = Mathf.MoveTowards(this._Wind, this._WindGoal, deltaTime * .8f);
        this._WindArrow.localScale = new Vector3(this._Wind >= 0f ? 1f : -1f, 1f, 1f) * Mathf.Lerp(.55f, 1.15f, Mathf.Abs(this._Wind));
    }

    // Càng lên cao đồ càng dày: thấp thì cột điện, giữa trời thì chim én, cao nữa thì mây giông
    protected virtual void TickThings(float deltaTime, float climb)
    {
        if (this._Height > this._NextThing)
        {
            this._NextThing = this._Height + Random.Range(5.5f, 9.5f) * Mathf.Lerp(1f, .62f, this._Height / 260f);
            this.SpawnThing();
        }

        Vector2 kite = this._Kite.anchoredPosition;
        for (int i = this._Things.Count - 1; i >= 0; i--)
        {
            Thing thing = this._Things[i];
            Vector2 position = thing.Rect.anchoredPosition;
            position.y -= climb * this._PixelsPerMeter * deltaTime;
            position.x += thing.Drift * deltaTime;
            if (thing.Drift != 0f && Mathf.Abs(position.x) > this._HalfWidth + 80f)
            {
                thing.Drift = -thing.Drift;
                thing.Rect.localScale = new Vector3(-thing.Rect.localScale.x, 1f, 1f);
            }

            thing.Rect.anchoredPosition = position;

            if ((position - kite).sqrMagnitude < (HIT_DISTANCE + thing.Radius) * (HIT_DISTANCE + thing.Radius) * .5f)
            {
                if (thing.IsRing)
                {
                    this._Bonus += 15;
                    AudioManager.Play(SoundId.STAR);
                    this.RemoveThing(i);
                    continue;
                }

                if (this._SafeTimer <= 0f)
                {
                    this.LoseLife("game.kite.hit");
                    this.RemoveThing(i);
                    continue;
                }
            }

            if (position.y < -640f) this.RemoveThing(i);
        }
    }

    protected virtual void RemoveThing(int index)
    {
        Destroy(this._Things[index].Rect.gameObject);
        this._Things.RemoveAt(index);
    }

    protected virtual void SpawnThing()
    {
        bool isRing = Random.value < .3f;
        Sprite sprite = isRing ? this._RingSprite : this._Height < 45f ? this._PoleSprite : this._Height < 150f || Random.value < .4f ? this._BirdSprite : this._CloudSprite;
        bool isBird = sprite == this._BirdSprite;
        float width = isRing ? 150f : isBird ? 120f : sprite == this._PoleSprite ? 170f : 190f;

        Image image = this.AddImage("Vat", sprite, new Vector2(Random.Range(-this._HalfWidth, this._HalfWidth), 620f), width);
        image.transform.SetSiblingIndex(this._Kite.GetSiblingIndex());

        Thing thing = new Thing { Rect = image.rectTransform, IsRing = isRing, Radius = width * .28f };
        if (isBird)
        {
            thing.Drift = (Random.value < .5f ? -1f : 1f) * Random.Range(130f, 240f);
            thing.Rect.localScale = new Vector3(thing.Drift > 0f ? 1f : -1f, 1f, 1f);
        }

        this._Things.Add(thing);
    }

    protected virtual void LoseLife(string key)
    {
        this._Lives--;
        this._SafeTimer = 1.6f;
        this._Strain = .3f;
        this._Height = Mathf.Max(0f, this._Height - 6f);
        this._TextInfo.text = LanguageManager.Get(key);
        AudioManager.Play(SoundId.SNAP);
        GameSettings.Tap(70);
    }

    protected virtual void Draw()
    {
        // Lên thấp thì diều nhích lên, cao rồi thì trời cuộn xuống
        float y = Mathf.Lerp(-250f, 60f, Mathf.Clamp01(this._Height / 28f));
        this._Kite.anchoredPosition = new Vector2(this._X, y);
        this._Kite.localRotation = Quaternion.Euler(0f, 0f, -this._SpeedX * .028f + Mathf.Sin(Time.unscaledTime * 3f) * 3f);

        bool isBlink = this._SafeTimer > 0f && Mathf.Repeat(Time.unscaledTime * 8f, 1f) < .5f;
        this._Kite.GetComponent<Image>().color = new Color(1f, 1f, 1f, isBlink ? .4f : 1f);

        float limit = Mathf.Max(0f, this._Sky.rect.height - ((RectTransform)this._Sky.parent).rect.height);
        this._Sky.anchoredPosition = new Vector2(0f, -Mathf.Min(limit, this._Height * this._SkyScroll));

        this._String.SetPoints(new Vector2(0f, -560f), this._Kite.anchoredPosition + Vector2.down * 40f);
        this._String.SetHeight(-Mathf.Lerp(.55f, .04f, this._Strain));

        this._StrainFill.sizeDelta = new Vector2(this._StrainWidth * this._Strain, this._StrainFill.sizeDelta.y);
        this._StrainImage.color = this._StrainColor.Evaluate(this._Strain);

        if (this.IsPlaying && this._SafeTimer <= 0f)
            this._TextInfo.text = string.Format(LanguageManager.Get("game.kite.info"), Mathf.FloorToInt(this._Height), QuestStepRunner.FormatTime(this._Left), this._Lives);
    }
}
