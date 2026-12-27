using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Nhảy dây: hai bạn quay dây, bấm đúng lúc dây sắp quét qua chân thì Tí nhảy lên. Dây quay nhanh dần, vấp ba lần thì thôi.
/// </summary>
public class UIRopeGame : UIMiniGame
{
    private const int LIVES = 3;

    [Header("Nhảy dây")]
    [SerializeField] protected Button _ButtonJump;
    [SerializeField] protected RectTransform _Boy;
    [SerializeField] protected RectTransform _BoyShadow;
    [SerializeField] protected Image _Left;
    [SerializeField] protected Image _Right;
    [Tooltip("Tay giơ lên, tay ngang, tay hạ xuống, reo hò")]
    [SerializeField] protected List<Sprite> _LeftFrames = new List<Sprite>();
    [SerializeField] protected List<Sprite> _RightFrames = new List<Sprite>();
    [SerializeField] protected UIRope _RopeBack;
    [SerializeField] protected UIRope _RopeFront;
    [SerializeField] protected float _JumpHeight = 120f;
    [SerializeField] protected float _JumpTime = .5f;
    [Tooltip("Số vòng dây mỗi giây lúc đầu và lúc nhanh nhất")]
    [SerializeField] protected Vector2 _Speed = new Vector2(.62f, 1.25f);
    [Tooltip("Nhảy chừng này cái thì dây quay nhanh nhất")]
    [SerializeField] protected int _FastAt = 45;

    private Vector2 _Home;
    private float _Phase;
    private float _JumpTimer = -1f;
    private float _TripTimer;
    private int _Lives;

    protected override void Awake()
    {
        base.Awake();
        this._Home = this._Boy.anchoredPosition;
    }

    protected override void Start()
    {
        base.Start();
        this._ButtonJump.onClick.AddListener(this.Jump);
    }

    protected override void PrepareStage()
    {
        this._Phase = 0f;
        this._JumpTimer = -1f;
        this._Boy.anchoredPosition = this._Home;
        this._Lives = LIVES;
        this.ShowLives();
        this.DrawRope();
    }

    protected override void StartRound()
    {
        this.PrepareStage();
        this._TripTimer = .6f;
    }

    protected virtual void ShowLives() => this._TextInfo.text = string.Format(LanguageManager.Get("game.lives"), this._Lives);

    protected virtual void Jump()
    {
        if (!this.IsPlaying || this._JumpTimer >= 0f || this._TripTimer > 0f) return;
        this._JumpTimer = 0f;
        AudioManager.Play(SoundId.POP, .6f);
    }

    protected virtual float JumpLevel
    {
        get
        {
            if (this._JumpTimer < 0f) return 0f;
            float progress = this._JumpTimer / this._JumpTime;
            return 4f * progress * (1f - progress);
        }
    }

    protected override void TickRound(float deltaTime)
    {
        if (this._JumpTimer >= 0f)
        {
            this._JumpTimer += deltaTime;
            if (this._JumpTimer >= this._JumpTime) this._JumpTimer = -1f;
        }

        float level = this.JumpLevel;
        this._Boy.anchoredPosition = this._Home + Vector2.up * this._JumpHeight * level;
        this._Boy.localScale = new Vector3(1f - .05f * level, 1f + .06f * level, 1f);
        this._BoyShadow.localScale = Vector3.one * (1f - .35f * level);

        if (this._TripTimer > 0f)
        {
            this._TripTimer -= deltaTime;
            return;
        }

        // Quá mốc nhanh nhất thì vẫn nhích dần, nhảy giỏi tới mấy rồi cũng có lúc vấp
        float speed = Mathf.Lerp(this._Speed.x, this._Speed.y, this.Score / (float)this._FastAt) + Mathf.Max(0, this.Score - this._FastAt) * .009f;
        float before = this._Phase;
        this._Phase += deltaTime * speed;
        this.DrawRope();

        // Dây chạm đất ở nửa vòng (0,5): lúc đó chân phải đang ở trên cao
        if (before < .5f && this._Phase >= .5f)
        {
            if (level > .22f)
            {
                this.SetScore(this.Score + 1);
                AudioManager.Play(SoundId.ROPE);
            }
            else this.Trip();
        }

        if (this._Phase >= 1f) this._Phase -= 1f;
    }

    protected virtual void Trip()
    {
        this._Lives--;
        this._TripTimer = 1f;
        this._Phase = 0f;
        this.ShowLives();
        AudioManager.Play(SoundId.OUCH);
        GameSettings.Tap(70);
        this.StartCoroutine(this.TripRoutine());
        if (this._Lives <= 0) this.EndRound();
    }

    protected virtual IEnumerator TripRoutine()
    {
        for (float passed = 0f; passed < .5f; passed += DeltaTime)
        {
            this._Boy.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(passed * 34f) * 9f * (1f - passed / .5f));
            yield return null;
        }

        this._Boy.localRotation = Quaternion.identity;
        this.DrawRope();
    }

    // Pha 0: dây ở trên cao. 0,5: dây sát đất. Nửa đầu dây đi phía trước, nửa sau vòng ra phía sau
    protected virtual void DrawRope()
    {
        float angle = this._Phase * Mathf.PI * 2f;
        float height = Mathf.Cos(angle);
        bool isFront = Mathf.Sin(angle) >= 0f;
        int frame = height > .35f ? 0 : height > -.35f ? 1 : 2;

        this._Left.sprite = this._LeftFrames[frame];
        this._Right.sprite = this._RightFrames[frame];

        this._RopeFront.enabled = isFront;
        this._RopeBack.enabled = !isFront;
        (isFront ? this._RopeFront : this._RopeBack).SetHeight(height);
    }
}
