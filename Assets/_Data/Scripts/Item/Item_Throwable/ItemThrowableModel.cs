using UnityEngine;

/// <summary>
/// Hình của vật ném: nâng lên theo độ cao, xoay, kéo vệt bay ngắn, đổ bóng, rồi diễn lúc chạm đất và lúc biến mất.
/// Gắn ở object con Model. Bóng, vệt bay, sao va chạm là các object anh em nên không bị xoay theo.
/// </summary>
public class ItemThrowableModel : ObjModel
{
    public ItemThrowableCtrl ItemThrowableCtrl => this._ObjCtrl as ItemThrowableCtrl;

    private enum Phase
    {
        Fly,
        Land,
        Rest,
        Leave
    }

    [Header("Sprites")]
    [SerializeField] protected SpriteRenderer _Renderer;
    [SerializeField] protected Sprite _SpriteFly;
    [Tooltip("Mặt sau, hiện ra khi vật lật lúc bay. Để trống nếu không lật")]
    [SerializeField] protected Sprite _SpriteBack;
    [Tooltip("Lúc nằm trên đất. Để trống thì giữ hình lúc bay")]
    [SerializeField] protected Sprite _SpriteGround;
    [Tooltip("Lúc bị chó giẫm trượt đi")]
    [SerializeField] protected Sprite _SpriteTrampled;

    [Header("Flight")]
    [Tooltip("Tốc độ xoay (độ / giây)")]
    [SerializeField] protected float _SpinSpeed = 640f;
    [Tooltip("Số vòng lật mặt mỗi giây. 0 = không lật")]
    [SerializeField] protected float _FlipSpeed = 0f;
    [SerializeField] protected Transform _Shadow;
    [SerializeField] protected TrailRenderer _Trail;

    [Header("Effects")]
    [SerializeField] protected SpriteRenderer _HitBurst;
    [SerializeField] protected ParticleSystem _Dust;

    [Tooltip("Phóng to thu nhỏ hình (khúc xương, trống bỏi dùng hình to hơn cỡ thật)")]
    [SerializeField] protected float _ViewScale = 1f;
    private float _SkinScale = 1f;

    private const float LAND_TIME = .42f;
    private const float WARNING_TIME = 1.6f;      // sắp hết giờ thì nhấp nháy chừng này giây
    private const float BURST_TIME = .3f;
    private const float FALL_GRAVITY = 15f;

    private Phase _Phase;
    private float _Timer;
    private float _Angle;
    private float _SpinSide = 1f;

    private float _Height;
    private float _OffsetX;
    private Vector2 _LeaveVelocity;
    private float _LeaveGravity;
    private float _LeaveSpin;
    private float _LeaveTime = .45f;
    private float _BurstTimer = BURST_TIME;

    private Vector3 _ShadowScale = Vector3.one;
    private Color _ShadowColor = Color.white;
    private SpriteRenderer _ShadowRenderer;

    private ItemThrowableInputMovement Movement => this.ItemThrowableCtrl.ItemThrowableInputMovement;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadRenderer();
        this.LoadShadow();
    }

    protected virtual void LoadRenderer()
    {
        if (this._Renderer != null) return;

        this._Renderer = GetComponent<SpriteRenderer>();
    }

    protected virtual void LoadShadow()
    {
        if (this._Shadow == null || this._ShadowRenderer != null) return;

        this._ShadowRenderer = this._Shadow.GetComponent<SpriteRenderer>();
        this._ShadowScale = this._Shadow.localScale;

        if (this._ShadowRenderer != null) this._ShadowColor = this._ShadowRenderer.color;
    }

    // =========================================================
    // CÁC GIAI ĐOẠN
    // =========================================================

    public virtual void PlayFly()
    {
        this._Phase = Phase.Fly;
        this._Timer = 0f;
        this._OffsetX = 0f;
        this._Angle = 0f;

        // Ném sang phải thì xoay theo chiều kim đồng hồ, sang trái thì ngược lại
        this._SpinSide = this.Movement.FlightDirection.x >= 0f ? -1f : 1f;

        this.SetSprite(this._SpriteFly);
        this.SetAlpha(1f);

        this._BurstTimer = BURST_TIME;
        if (this._HitBurst != null) this._HitBurst.enabled = false;

        this.UpdateFly();

        // Object lấy lại từ pool còn nhớ vệt của lần ném trước
        if (this._Trail != null)
        {
            this._Trail.Clear();
            this._Trail.emitting = true;
        }
    }

    public virtual void PlayLand()
    {
        this._Phase = Phase.Land;
        this._Timer = 0f;
        this._Angle = 0f;

        this.SetSprite(this._SpriteGround != null ? this._SpriteGround : this._SpriteFly);
        this.StopTrail();
        this.PlayDust(.6f);
    }

    /// <summary>
    /// Bắt đầu biến mất. direction: hướng của cú va chạm.
    /// </summary>
    public virtual void PlayLeave(ThrowEndReason reason, Vector2 direction, float time)
    {
        this._Phase = Phase.Leave;
        this._Timer = 0f;
        this._LeaveTime = Mathf.Max(.05f, time);
        this._LeaveSpin = 0f;
        this._LeaveGravity = 0f;
        this._LeaveVelocity = Vector2.zero;

        this.StopTrail();

        float side = Mathf.Abs(direction.x) < .2f ? 0f : Mathf.Sign(direction.x);
        bool isTrap = this.ItemThrowableCtrl.ItemThrowableInteraction.IsTrap;

        switch (reason)
        {
            case ThrowEndReason.HitDog when isTrap:
                // Vỏ chuối bị giẫm trượt vèo theo chân chó
                this.SetSprite(this._SpriteTrampled);
                this._Renderer.flipX = side < 0f;
                this._Angle = 0f;
                this._LeaveVelocity = new Vector2((side == 0f ? 1f : side) * 4.2f, 0f);
                this.PlayDust(1f);
                break;

            case ThrowEndReason.HitDog:
                this.BounceOff(-side * 2f, 4.2f);
                this.PlayBurst();
                break;

            case ThrowEndReason.HitObstacle:
                this.BounceOff(-side * 1.8f, 2.4f);
                this.PlayDust(1f);
                break;

            case ThrowEndReason.Missed:
                this.BounceOff(side * 2.2f, 2.2f);
                this.PlayDust(.6f);
                break;

            case ThrowEndReason.Splash:
                this._LeaveVelocity = new Vector2(0f, -1.2f);
                this.PlayDust(1.2f);
                break;
        }
    }

    // Văng ra rồi rơi xuống đất, vẫn xoay theo đà cũ
    protected virtual void BounceOff(float speedX, float speedUp)
    {
        this._LeaveVelocity = new Vector2(speedX, speedUp);
        this._LeaveGravity = FALL_GRAVITY;
        this._LeaveSpin = this._SpinSpeed * .7f * this._SpinSide;
    }

    protected virtual void Update()
    {
        if (this.ItemThrowableCtrl == null) return;

        this._Timer += Time.deltaTime;

        switch (this._Phase)
        {
            case Phase.Fly:
                this.UpdateFly();
                this.CheckOutOfView();
                break;
            case Phase.Land:
                this.UpdateLand();
                break;
            case Phase.Rest:
                this.UpdateRest();
                break;
            case Phase.Leave:
                this.UpdateLeave();
                break;
        }

        this.UpdateBurst();
    }

    protected virtual void UpdateFly()
    {
        this._Height = this.Movement.GetHeight();

        // Vật rơi xuống nằm lại trên đất thì xoay vừa tròn một vòng, để lúc chạm đất nằm đúng chiều
        this._Angle = this._SpriteGround != null
            ? 360f * this._SpinSide * this.Movement.GetProgress()
            : this._Angle + this._SpinSpeed * this._SpinSide * Time.deltaTime;

        Vector3 scale = Vector3.one;

        // Lật mặt trên / mặt đế: bẹp dần theo góc nhìn rồi đổi hình
        if (this._FlipSpeed > 0f && this._SpriteBack != null)
        {
            float face = Mathf.Cos(this._Timer * this._FlipSpeed * Mathf.PI * 2f);

            this.SetSprite(face >= 0f ? this._SpriteFly : this._SpriteBack);
            scale.y = Mathf.Max(.28f, Mathf.Abs(face));
        }

        this.Apply(scale);
    }

    // Nảy lên một nhịp nhỏ rồi bẹp xuống như vỏ chuối mềm
    protected virtual void UpdateLand()
    {
        float ground = this.Movement.GroundHeight;
        float hop = LAND_TIME * .45f;

        this._Height = ground;
        Vector3 scale = Vector3.one;

        if (this._Timer < hop)
        {
            this._Height += .24f * Mathf.Sin(this._Timer / hop * Mathf.PI);
        }
        else
        {
            float rest = Mathf.Clamp01((this._Timer - hop) / (LAND_TIME - hop));
            float squash = Mathf.Cos(rest * Mathf.PI * 2f) * (1f - rest) * .24f;

            scale = new Vector3(1f + squash, 1f - squash, 1f);
        }

        this.Apply(scale);

        if (this._Timer < LAND_TIME) return;

        this._Phase = Phase.Rest;
    }

    protected virtual void UpdateRest()
    {
        this._Height = this.Movement.GroundHeight;

        float left = this.ItemThrowableCtrl.ItemThrowableDespawn.TimeLeft;
        float shrink = Mathf.Clamp01(left / .25f);

        this.Apply(Vector3.one * shrink);

        // Sắp hết giờ thì nhấp nháy, càng gần cuối càng nhanh
        if (left >= WARNING_TIME) return;

        float speed = Mathf.Lerp(26f, 11f, left / WARNING_TIME);
        this.SetAlpha(Mathf.Sin(this._Timer * speed) > 0f ? 1f : .35f);
    }

    protected virtual void UpdateLeave()
    {
        float ground = this.Movement.GroundHeight;

        this._OffsetX += this._LeaveVelocity.x * Time.deltaTime;
        this._Height += this._LeaveVelocity.y * Time.deltaTime;
        this._LeaveVelocity.y -= this._LeaveGravity * Time.deltaTime;

        // Rơi tới đất thì nảy nhẹ, chậm dần
        if (this._LeaveGravity > 0f && this._Height <= ground && this._LeaveVelocity.y < 0f)
        {
            this._Height = ground;
            this._LeaveVelocity = new Vector2(this._LeaveVelocity.x * .5f, -this._LeaveVelocity.y * .3f);
            this._LeaveSpin *= .4f;
        }

        this._Angle += this._LeaveSpin * Time.deltaTime;

        this.Apply(Vector3.one);

        float progress = this._Timer / this._LeaveTime;
        this.SetAlpha(1f - Mathf.InverseLerp(.45f, 1f, progress));
    }

    // =========================================================
    // ĐỒ NGHỀ
    // =========================================================

    protected virtual void Apply(Vector3 scale)
    {
        this.transform.localPosition = new Vector3(this._OffsetX, this._Height, 0f);
        this.transform.localRotation = Quaternion.Euler(0f, 0f, this._Angle);
        this.transform.localScale = scale * (this._SkinScale * this._ViewScale);

        if (this._Trail != null)
            this._Trail.transform.localPosition = new Vector3(this._OffsetX, this._Height, 0f);

        if (this._Shadow == null) return;

        // Bay càng cao bóng càng nhỏ và nhạt
        float lift = Mathf.Clamp01((this._Height - this.Movement.GroundHeight) / 3.2f);

        Vector3 position = this._Shadow.localPosition;
        position.x = this._OffsetX;
        this._Shadow.localPosition = position;
        this._Shadow.localScale = this._ShadowScale * Mathf.Lerp(1f, .55f, lift) * Mathf.Min(1f, scale.x);

        if (this._ShadowRenderer == null) return;

        Color color = this._ShadowColor;
        color.a *= Mathf.Lerp(1f, .5f, lift) * this._Renderer.color.a;
        this._ShadowRenderer.color = color;
    }

    protected virtual void CheckOutOfView()
    {
        Camera view = Camera.main;

        if (view == null || !this.Movement.IsFlying) return;

        Vector3 point = view.WorldToViewportPoint(this.transform.position);

        if (point.x > -.02f && point.x < 1.02f && point.y > -.03f && point.y < 1.03f) return;

        this.Movement.Stop();
        this.ItemThrowableCtrl.ItemThrowableDespawn.Despawn(ThrowEndReason.OutOfView, Vector2.zero);
    }

    protected virtual void SetSprite(Sprite sprite)
    {
        if (this._Renderer == null || sprite == null) return;

        if (this._Phase == Phase.Fly) this._Renderer.flipX = false;

        // Đang dùng kiểu dép mua ở cửa hàng: thay hình, giữ đúng cỡ của dép thường
        this._SkinScale = 1f;
        Sprite skin = this.ItemThrowableCtrl != null && this.ItemThrowableCtrl.ItemThrowableInteraction != null &&
                      this.ItemThrowableCtrl.ItemThrowableInteraction.ItemType == ThrowableItemType.Slipper ? SlipperSkin.Current : null;

        if (skin != null)
        {
            this._SkinScale = this._SpriteFly.bounds.size.x / Mathf.Max(.01f, skin.bounds.size.x) * 1.12f;
            sprite = skin;
        }

        if (this._Renderer.sprite != sprite) this._Renderer.sprite = sprite;
    }

    protected virtual void SetAlpha(float alpha)
    {
        if (this._Renderer == null) return;

        Color color = this._Renderer.color;
        color.a = alpha;
        this._Renderer.color = color;
    }

    protected virtual void StopTrail()
    {
        if (this._Trail != null) this._Trail.emitting = false;
    }

    protected virtual void PlayDust(float amount)
    {
        if (this._Dust == null) return;

        this._Dust.transform.localPosition = new Vector3(this._OffsetX, this._Height, 0f);
        this._Dust.Emit(Mathf.CeilToInt(7f * amount));
    }

    protected virtual void PlayBurst()
    {
        if (this._HitBurst == null) return;

        this._BurstTimer = 0f;

        this._HitBurst.transform.localPosition = new Vector3(this._OffsetX, this._Height + .1f, 0f);
        this._HitBurst.transform.localRotation = Quaternion.Euler(0f, 0f, Random.Range(-25f, 25f));
        this._HitBurst.transform.localScale = Vector3.zero;
        this._HitBurst.enabled = true;
    }

    // Sao va chạm: bung ra thật nhanh, dừng một nhịp rồi thu lại
    protected virtual void UpdateBurst()
    {
        if (this._HitBurst == null || !this._HitBurst.enabled) return;

        this._BurstTimer += Time.deltaTime;

        float progress = this._BurstTimer / BURST_TIME;

        if (progress >= 1f)
        {
            this._HitBurst.enabled = false;
            return;
        }

        float scale = progress < .3f
            ? Mathf.Lerp(.35f, 1.15f, progress / .3f)
            : Mathf.Lerp(1.15f, 0f, Mathf.Pow((progress - .3f) / .7f, 2.2f));

        this._HitBurst.transform.localScale = Vector3.one * scale;
    }
}
