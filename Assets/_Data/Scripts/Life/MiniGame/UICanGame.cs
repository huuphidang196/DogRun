using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tạt lon: con trỏ chạy qua lại trên thanh lực, bấm một cái là ném. Lực vừa đúng thì dép trúng chồng lon.
/// Đổ hết chồng này thì chồng sau xếp xa hơn. Mỗi ván năm chiếc dép.
/// </summary>
public class UICanGame : UIMiniGame
{
    private const int SHOTS = 5;
    private const int CANS = 6;

    [Header("Tạt lon")]
    [SerializeField] protected Button _ButtonThrow;
    [SerializeField] protected Image _Boy;
    [SerializeField] protected Sprite _BoyIdle;
    [SerializeField] protected List<Sprite> _BoyThrow = new List<Sprite>();
    [SerializeField] protected Sprite _CanSprite;
    [SerializeField] protected Sprite _SlipperSprite;
    [SerializeField] protected Sprite _DustSprite;
    [SerializeField] protected RectTransform _PowerPointer;
    [SerializeField] protected RectTransform _PowerZone;
    [SerializeField] protected float _PowerWidth = 620f;
    [Tooltip("Mặt đất trong khung chơi")]
    [SerializeField] protected float _GroundY = -230f;
    [SerializeField] protected float _HandX = -470f;
    [Tooltip("Chồng lon gần nhất và xa nhất")]
    [SerializeField] protected Vector2 _StackX = new Vector2(20f, 560f);
    [SerializeField] protected float _PointerSpeed = .95f;

    private readonly List<RectTransform> _Cans = new List<RectTransform>();
    private int _Left;
    private int _Round;
    private float _Phase;
    private float _Target;
    private bool _IsFlying;

    protected override void Start()
    {
        base.Start();
        this._ButtonThrow.onClick.AddListener(this.Throw);
    }

    protected override void PrepareStage()
    {
        this._Left = SHOTS;
        this._Round = 0;
        this.BuildStack();
        this._Boy.sprite = this._BoyIdle;
        this.ShowLeft();
    }

    protected override void StartRound()
    {
        this._Left = SHOTS;
        this._Round = 0;
        this._Phase = 0f;
        this._IsFlying = false;
        this.BuildStack();
        this.ShowLeft();
    }

    protected virtual void ShowLeft() => this._TextInfo.text = string.Format(LanguageManager.Get("game.slippers"), this._Left);

    // Chồng thứ mấy thì xa chừng ấy, vùng xanh trên thanh lực nằm đúng chỗ cần dừng
    protected virtual void BuildStack()
    {
        foreach (RectTransform can in this._Cans) if (can != null) Destroy(can.gameObject);
        this._Cans.Clear();

        this._Target = Mathf.Clamp01(.18f + .2f * this._Round + Random.Range(-.06f, .06f));
        float x = Mathf.Lerp(this._StackX.x, this._StackX.y, this._Target);
        const float SIZE = 62f;

        for (int row = 0; row < 3; row++)
        {
            for (int i = 0; i < 3 - row; i++)
            {
                Vector2 position = new Vector2(x + (i - (2 - row) * .5f) * SIZE, this._GroundY + SIZE * .55f + row * SIZE * .98f);
                this._Cans.Add(this.AddImage("Lon", this._CanSprite, position, SIZE).rectTransform);
            }
        }

        this._PowerZone.anchoredPosition = new Vector2((this._Target - .5f) * this._PowerWidth, 0f);
        this._PowerZone.sizeDelta = new Vector2(this._PowerWidth * this.Tolerance * 2f, this._PowerZone.sizeDelta.y);
    }

    protected virtual float Tolerance => Mathf.Max(.055f, .095f - .008f * this._Round);

    protected override void TickRound(float deltaTime)
    {
        if (this._IsFlying) return;

        this._Phase += deltaTime * (this._PointerSpeed + .1f * this._Round);
        this._PowerPointer.anchoredPosition = new Vector2((Mathf.PingPong(this._Phase, 1f) - .5f) * this._PowerWidth, this._PowerPointer.anchoredPosition.y);
    }

    protected virtual void Throw()
    {
        if (!this.IsPlaying || this._IsFlying || this._Left <= 0) return;

        this._IsFlying = true;
        this._Left--;
        this.ShowLeft();
        this.StartCoroutine(this.ThrowRoutine(Mathf.PingPong(this._Phase, 1f)));
    }

    protected virtual IEnumerator ThrowRoutine(float power)
    {
        for (int i = 0; i < this._BoyThrow.Count; i++)
        {
            this._Boy.sprite = this._BoyThrow[i];
            if (i == this._BoyThrow.Count / 2) break;
            yield return new WaitForSecondsRealtime(.05f);
        }

        AudioManager.Play(SoundId.THROW);
        float miss = power - this._Target;
        float reach = Mathf.Lerp(this._StackX.x, this._StackX.y, power);
        bool isHit = Mathf.Abs(miss) <= this.Tolerance;

        RectTransform slipper = this.AddImage("Dep", this._SlipperSprite, new Vector2(this._HandX, this._GroundY + 190f), 88f).rectTransform;
        Vector2 from = slipper.anchoredPosition;
        Vector2 to = new Vector2(reach, this._GroundY + (isHit ? 70f : 14f));
        float time = Mathf.Lerp(.42f, .72f, power);

        for (float passed = 0f; passed < time; passed += DeltaTime)
        {
            float progress = passed / time;
            slipper.anchoredPosition = Vector2.Lerp(from, to, progress) + Vector2.up * Mathf.Sin(progress * Mathf.PI) * 170f;
            slipper.localRotation = Quaternion.Euler(0f, 0f, -progress * 620f);
            yield return null;
        }

        this._Boy.sprite = this._BoyIdle;
        this.StartCoroutine(this.DustRoutine(to));

        if (isHit) yield return this.HitRoutine(Mathf.Abs(miss) / this.Tolerance);
        else AudioManager.Play(SoundId.HIT_DOG, .5f);

        yield return new WaitForSecondsRealtime(.35f);
        Destroy(slipper.gameObject);

        if (this._Cans.Count == 0)
        {
            this._Round++;
            this.BuildStack();
        }

        this._IsFlying = false;
        if (this._Left <= 0) this.EndRound();
    }

    // Trúng giữa thì đổ cả chồng, trúng mép thì đổ vài lon trên cùng
    protected virtual IEnumerator HitRoutine(float offset)
    {
        int fall = offset < .45f ? CANS : offset < .75f ? 4 : 2;
        List<RectTransform> flying = new List<RectTransform>();
        List<Vector3> speeds = new List<Vector3>();

        for (int i = 0; i < fall && this._Cans.Count > 0; i++)
        {
            RectTransform can = this._Cans[this._Cans.Count - 1];
            this._Cans.RemoveAt(this._Cans.Count - 1);
            flying.Add(can);
            speeds.Add(new Vector3(Random.Range(60f, 420f), Random.Range(260f, 620f), Random.Range(-720f, 720f)));
        }

        this.SetScore(this.Score + flying.Count);
        AudioManager.Play(SoundId.CAN);
        GameSettings.Tap(30);

        for (float passed = 0f; passed < .8f; passed += DeltaTime)
        {
            for (int i = 0; i < flying.Count; i++)
            {
                Vector3 speed = speeds[i];
                speed.y -= 1900f * DeltaTime;
                Vector2 position = flying[i].anchoredPosition + new Vector2(speed.x, speed.y) * DeltaTime;

                if (position.y < this._GroundY + 18f && speed.y < 0f)
                {
                    position.y = this._GroundY + 18f;
                    speed = new Vector3(speed.x * .5f, -speed.y * .35f, speed.z * .5f);
                }

                speeds[i] = speed;
                flying[i].anchoredPosition = position;
                flying[i].Rotate(0f, 0f, speed.z * DeltaTime);
            }

            yield return null;
        }

        foreach (RectTransform can in flying) Destroy(can.gameObject);
    }

    protected virtual IEnumerator DustRoutine(Vector2 position)
    {
        Image dust = this.AddImage("Bui", this._DustSprite, position, 90f);
        for (float passed = 0f; passed < .4f; passed += DeltaTime)
        {
            float progress = passed / .4f;
            dust.rectTransform.localScale = Vector3.one * (.5f + progress);
            dust.color = new Color(1f, 1f, 1f, 1f - progress);
            yield return null;
        }

        Destroy(dust.gameObject);
    }
}
