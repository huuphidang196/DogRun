using UnityEngine;

/// <summary>
/// Hiện một ActorSO trong làng: tự chọn khung đứng hay chạy theo quãng đường thật đi được mỗi giây,
/// tự quay mặt theo hướng đi. Con chó thì dùng Animator sẵn có.
/// </summary>
public class ActorView : MonoBehaviour
{
    private const float MOVE_SPEED = .35f;
    private const float FLIP_TIME = .18f;
    private static readonly int ANIM_STATE = Animator.StringToHash("AnimState");

    [SerializeField] protected ActorSO _Actor;
    [SerializeField] protected SpriteRenderer _Renderer;
    [SerializeField] protected Animator _Animator;

    private Vector2 _LastPosition;
    private bool _HasLast;
    private float _Speed;
    private float _FrameTime;
    private float _FlipTimer;
    private float _BaseScale = 1f;
    private bool _IsSpecial;
    private float _SpecialTimer;
    private int _DogState = -1;
    private int _HoldFrame = -1;

    public ActorSO Actor => this._Actor;
    public SpriteRenderer Renderer => this._Renderer;
    public float Speed => this._Speed;

    /// <summary>1 = nhìn sang phải, -1 = sang trái.</summary>
    public int FaceDir { get; private set; } = 1;

    /// <summary>Nảy lên khỏi mặt đất chừng này unit (nhảy, bay). Bóng vẫn nằm dưới đất.</summary>
    public float Lift { get; set; }

    public static ActorView Create(ActorSO actor, Vector2 foot, Transform parent = null, string name = null)
    {
        GameObject root = WorldProp.Root(name ?? (actor != null ? actor.Id : "Nhan_Vat"), foot, parent);
        ActorView view = root.AddComponent<ActorView>();
        view.SetUp(actor);
        return view;
    }

    public virtual void SetUp(ActorSO actor)
    {
        this._Actor = actor;
        if (actor == null) return;

        Sprite first = actor.Idle != null && actor.Idle.Length > 0 ? actor.Idle[0]
            : actor.Move != null && actor.Move.Length > 0 ? actor.Move[0] : null;

        if (this._Renderer == null)
        {
            this._Renderer = WorldProp.AddSprite(this.transform, "Hinh", first, WorldProp.UPRIGHT_LAYER, WorldProp.UPRIGHT_ORDER);
            if (actor.Shadow.x > 0f) WorldProp.AddShadow(this.transform, actor.Shadow);
        }

        if (actor.Animator != null)
        {
            if (this._Animator == null) this._Animator = this._Renderer.gameObject.AddComponent<Animator>();
            this._Animator.runtimeAnimatorController = actor.Animator;
        }

        float height = first != null ? first.bounds.size.y : 1f;
        this._BaseScale = actor.Height / Mathf.Max(.01f, height);
        this._DogState = -1;
        this.Apply();
    }

    /// <summary>Diễn động tác riêng (mổ, khịt mũi, choáng) trong time giây.</summary>
    public virtual void PlaySpecial(float time)
    {
        this._IsSpecial = true;
        this._SpecialTimer = time;
        this._HoldFrame = -1;
    }

    /// <summary>Giữ đúng một khung của động tác riêng (trâu cào đất, gà nằm thở) trong time giây.</summary>
    public virtual void ShowSpecial(int frame, float time)
    {
        this.PlaySpecial(time);
        this._HoldFrame = frame;
    }

    public virtual void StopSpecial()
    {
        this._IsSpecial = false;
        this._HoldFrame = -1;
    }

    public virtual void Face(float directionX)
    {
        if (Mathf.Abs(directionX) < .01f) return;
        this.FaceDir = directionX > 0f ? 1 : -1;
    }

    protected virtual void OnEnable() => this._HasLast = false;

    protected virtual void LateUpdate()
    {
        if (this._Actor == null || Time.deltaTime <= 0f) return;

        this.Measure();

        if (this._IsSpecial)
        {
            this._SpecialTimer -= Time.deltaTime;
            if (this._SpecialTimer <= 0f) this.StopSpecial();
        }

        if (this._Animator != null) this.PlayAnimator();
        else this.PlayFrames();

        this.Apply();
    }

    protected virtual void Measure()
    {
        Vector2 position = this.transform.position;

        if (this._HasLast)
        {
            Vector2 move = position - this._LastPosition;
            float speed = move.magnitude / Time.deltaTime;

            // Dịch chuyển tức thời thì không tính là chạy
            if (speed < 25f) this._Speed = Mathf.Lerp(this._Speed, speed, 1f - Mathf.Exp(-12f * Time.deltaTime));

            this._FlipTimer -= Time.deltaTime;
            if (!this._IsSpecial && this._FlipTimer <= 0f && speed > .6f && Mathf.Abs(move.x) > move.magnitude * .3f)
            {
                int dir = move.x > 0f ? 1 : -1;
                if (dir != this.FaceDir) this._FlipTimer = FLIP_TIME;
                this.FaceDir = dir;
            }
        }

        this._LastPosition = position;
        this._HasLast = true;
    }

    protected virtual void PlayFrames()
    {
        Sprite[] frames;
        float rate;
        bool isMoving = this._Speed > MOVE_SPEED;

        if (this._IsSpecial && this._Actor.Special != null && this._Actor.Special.Length > 0)
        {
            frames = this._Actor.Special;
            rate = this._Actor.SpecialRate;

            if (this._HoldFrame >= 0)
            {
                this._Renderer.sprite = frames[Mathf.Min(this._HoldFrame, frames.Length - 1)];
                return;
            }
        }
        else if (isMoving && this._Actor.Move != null && this._Actor.Move.Length > 0)
        {
            frames = this._Actor.Move;
            rate = this._Actor.MoveRate * Mathf.Clamp(this._Speed / Mathf.Max(.1f, this._Actor.MoveSpeed), .45f, 1.8f);
        }
        else
        {
            frames = this._Actor.Idle;
            rate = this._Actor.IdleRate;
        }

        if (frames == null || frames.Length == 0) return;

        this._FrameTime += Time.deltaTime * rate;
        this._Renderer.sprite = frames[(int)this._FrameTime % frames.Length];
    }

    protected virtual void PlayAnimator()
    {
        DogAnimationState state = this._IsSpecial ? DogAnimationState.Special
            : this._Speed < MOVE_SPEED ? DogAnimationState.Idle
            : this._Speed < 3f ? DogAnimationState.Walk : DogAnimationState.Run;

        if ((int)state != this._DogState)
        {
            this._DogState = (int)state;
            this._Animator.SetInteger(ANIM_STATE, this._DogState);
        }

        this._Animator.speed = state == DogAnimationState.Run ? Mathf.Clamp(this._Speed / this._Actor.MoveSpeed, .6f, 1.8f)
            : state == DogAnimationState.Walk ? Mathf.Clamp(this._Speed / 1.5f, .6f, 1.8f) : 1f;
    }

    protected virtual void Apply()
    {
        if (this._Renderer == null || this._Renderer.sprite == null) return;

        Transform body = this._Renderer.transform;
        body.localScale = new Vector3(this._BaseScale * this.FaceDir, this._BaseScale, 1f);
        body.localPosition = new Vector3(0f, -this._Renderer.sprite.bounds.min.y * this._BaseScale + this.Lift, 0f);
    }
}
