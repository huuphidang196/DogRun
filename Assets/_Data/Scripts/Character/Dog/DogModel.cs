using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class DogModel : ObjMovementModel
{
    public DogObjCtrl DogObjCtrl => this._ObjCtrl as DogObjCtrl;

   [SerializeField] private static readonly int AnimStateHash =
          Animator.StringToHash("AnimState");

    [SerializeField]
    private DogAnimationState currentAnim =
        DogAnimationState.Idle;

    [SerializeField] protected SpriteRenderer _SP;
    public SpriteRenderer SpriteRenderer => this._SP;

    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadSpriteRenderer();
    }

    protected virtual void LoadSpriteRenderer()
    {
        if (this._SP != null) return;

        this._SP = GetComponent<SpriteRenderer>();
    }

    public void Play(DogAnimationState state)
    {
        if (currentAnim == state && !this._IsSegment)
            return;

        currentAnim = state;
        this._IsSegment = false;

        // Đi và chạy của bản mới: hình hiện ra do tốc độ thật quyết định
        if (this.IsSync && IsMoving(state))
        {
            this.UpdateLocomotion();
            return;
        }

        this.Show(state);
    }

    // =========================================================
    // ĐI, CHẠY THEO TỐC ĐỘ THẬT (bản mới, bật SyncAnimation trong DogConfigSO)
    // =========================================================

    // Đứng im quá chừng này giây thì hiện dáng đứng, nhúc nhích lại thì hiện dáng đi
    private const float STILL_SPEED = 0.35f;
    private const float STILL_TIME = 0.1f;
    private const float MOVE_SPEED = 0.6f;

    // Đang phi mà chậm hơn RUN_TO_WALK thì chuyển sang đi, nhanh hơn WALK_TO_RUN thì phi.
    // Đang lấy đà để chạy nhanh thì phi luôn, không đi mấy bước rồi mới phi.
    private const float RUN_TO_WALK = 2.6f;
    private const float WALK_TO_RUN = 3.6f;
    private const float QUICK_RUN = 1.4f;

    // Bị đưa về chỗ canh thì khoảng cách nhảy vọt, không tính là chạy
    private const float MAX_REAL_SPEED = 20f;

    private DogAnimationState _Shown = DogAnimationState.Idle;
    private float _StillTimer;
    private float _RealSpeed;
    private Vector2 _LastPosition;
    private bool _HasLastPosition;

    private bool IsSync => this.DogObjCtrl.DogConfig != null && this.DogObjCtrl.DogConfig.SyncAnimation;

    /// <summary>Tốc độ đo bằng quãng đường đi được. AIPath.velocity báo gấp đôi khi máy chạy dưới 50 khung hình/giây.</summary>
    public float RealSpeed => this._RealSpeed;

    private static bool IsMoving(DogAnimationState state) =>
        state == DogAnimationState.Walk || state == DogAnimationState.Run || state == DogAnimationState.Search;

    private void Show(DogAnimationState state)
    {
        this._Shown = state;
        this._Char_Animator.SetInteger(AnimStateHash, (int)state);
    }

    protected virtual void MeasureSpeed()
    {
        Vector2 position = this.DogObjCtrl.transform.position;
        float time = Time.deltaTime;

        if (this._HasLastPosition && time > 0f)
        {
            float speed = (position - this._LastPosition).magnitude / time;
            if (speed <= MAX_REAL_SPEED) this._RealSpeed = Mathf.Lerp(this._RealSpeed, speed, 1f - Mathf.Exp(-14f * time));
        }

        this._LastPosition = position;
        this._HasLastPosition = true;
    }

    protected virtual void UpdateLocomotion()
    {
        if (this._IsSegment || !IsMoving(this.currentAnim)) return;

        this._StillTimer = this._RealSpeed < STILL_SPEED ? this._StillTimer + Time.deltaTime : 0f;

        DogAnimationState show = this.currentAnim;
        bool wasStill = !IsMoving(this._Shown);

        if (this._StillTimer > STILL_TIME || wasStill && this._RealSpeed < MOVE_SPEED)
        {
            show = DogAnimationState.Idle;
        }
        else if (this.currentAnim == DogAnimationState.Run)
        {
            float toRun = this.DogObjCtrl.AIPath.maxSpeed > WALK_TO_RUN + 1f ? QUICK_RUN : WALK_TO_RUN;
            float limit = this._Shown == DogAnimationState.Run ? Mathf.Min(RUN_TO_WALK, toRun) : toRun;
            show = this._RealSpeed > limit ? DogAnimationState.Run : DogAnimationState.Walk;
        }

        if (show != this._Shown) this.Show(show);
    }

    // =========================================================
    // QUAY MẶT: chạy gần như thẳng đứng thì giữ nguyên mặt, không lật qua lật lại
    // =========================================================

    private const float FLIP_MIN_RATIO = 0.28f;
    private const float FLIP_SURE_RATIO = 0.75f;
    private const float FLIP_SURE_SPEED = 2.5f;
    private const float FLIP_COOLDOWN = 0.35f;

    private float _NextFlipTime;

    protected override void ProcessFlipModel()
    {
        if (!this.IsSync)
        {
            base.ProcessFlipModel();
            return;
        }

        // Đang vồ hay đang diễn động tác riêng thì giữ hướng đã chốt
        if (this._IsSegment || this.currentAnim == DogAnimationState.Special) return;

        float speed = this._moveInput.magnitude;
        if (speed < 0.3f) return;

        float ratio = Mathf.Abs(this._moveInput.x) / speed;
        if (ratio < FLIP_MIN_RATIO) return;

        // Vừa quay mặt xong thì chỉ quay lại khi chạy nhanh hẳn sang bên kia, còn đang chậm để đổi hướng thì khoan
        bool isSure = ratio >= FLIP_SURE_RATIO && speed >= FLIP_SURE_SPEED;
        if (!isSure && Time.time < this._NextFlipTime) return;

        int dir = this._moveInput.x > 0f ? 1 : -1;
        if (dir == this._currentDir) return;

        this._NextFlipTime = Time.time + FLIP_COOLDOWN;
        this.ApplyFlip(dir);
    }

    // =========================================================
    // NHỊP HOẠT ẢNH (bản mới, bật SyncAnimation trong DogConfigSO)
    // =========================================================

    private const float MIN_STEP_RATE = 0.55f;
    private const float MAX_STEP_RATE = 1.9f;

    // Clip theo từng trạng thái, nhận ra theo phần đầu của tên (Idle_Leader, Run_Clever, Special_Alarm...)
    private Dictionary<DogAnimationState, AnimationClip> _Clips;

    private bool _IsSegment;
    private float _SegmentTimer;
    private float _SegmentRate;

    public DogAnimationState CurrentAnimation => this.currentAnim;
    public bool HasSpecialClip => this.GetClip(DogAnimationState.Special) != null;

    public AnimationClip GetClip(DogAnimationState state)
    {
        if (this._Clips == null) this.LoadClips();

        return this._Clips.TryGetValue(state, out AnimationClip clip) ? clip : null;
    }

    protected virtual void LoadClips()
    {
        this._Clips = new Dictionary<DogAnimationState, AnimationClip>();
        if (this._Char_Animator == null || this._Char_Animator.runtimeAnimatorController == null) return;

        foreach (AnimationClip clip in this._Char_Animator.runtimeAnimatorController.animationClips)
        {
            if (clip == null) continue;

            string prefix = clip.name.Split('_')[0];
            if (Enum.TryParse(prefix, out DogAnimationState state)) this._Clips[state] = clip;
        }
    }

    /// <summary>
    /// Chạy đúng một đoạn của clip (from, to: 0..1) trong time giây rồi giữ khung cuối, không lặp.
    /// Dùng cho cú vồ: hoạt ảnh nhảy khớp với lúc chó thật sự lao tới.
    /// </summary>
    public virtual void PlaySegment(DogAnimationState state, float from, float to, float time)
    {
        AnimationClip clip = this.GetClip(state);

        if (clip == null)
        {
            this.Play(state);
            return;
        }

        this.currentAnim = state;
        this.Show(state);

        // Tên state trong Animator đặt trùng tên clip
        int hash = Animator.StringToHash(clip.name);
        if (this._Char_Animator.HasState(0, hash)) this._Char_Animator.Play(hash, 0, from);

        this._IsSegment = true;
        this._SegmentTimer = Mathf.Max(0.02f, time);
        this._SegmentRate = (to - from) * clip.length / this._SegmentTimer;
        this._Char_Animator.speed = this._SegmentRate;
    }

    /// <summary>Quay mặt về một điểm (AIPath đang đứng yên nên không tự quay được).</summary>
    public virtual void FaceTo(Vector2 position)
    {
        float deltaX = position.x - this.DogObjCtrl.transform.position.x;
        if (Mathf.Abs(deltaX) < 0.05f) return;

        this.ApplyFlip(deltaX > 0f ? 1 : -1);
    }

    protected virtual void UpdateAnimationSpeed()
    {
        DogConfigSO config = this.DogObjCtrl.DogConfig;

        if (this._IsSegment)
        {
            this._SegmentTimer -= Time.deltaTime;
            this._Char_Animator.speed = this._SegmentTimer > 0f ? this._SegmentRate : 0f;
            return;
        }

        if (config == null || !config.SyncAnimation)
        {
            this._Char_Animator.speed = 1f;
            return;
        }

        this._Char_Animator.speed = this.GetAnimationRate(config);
    }

    protected virtual float GetAnimationRate(DogConfigSO config)
    {
        switch (this._Shown)
        {
            case DogAnimationState.Idle:
                return config.IdleAnimRate;

            case DogAnimationState.Walk:
            case DogAnimationState.Search:
                return this.GetStepRate(config.WalkAnimSpeed);

            case DogAnimationState.Run:
                return this.GetStepRate(config.RunAnimSpeed);

            // Choáng: lặp trọn số vòng trong đúng thời gian choáng, không bị cắt giữa chừng
            case DogAnimationState.Stun:
                AnimationClip stun = this.GetClip(DogAnimationState.Stun);
                if (stun == null || config.StunDuration <= 0f) return 1f;
                int loops = Mathf.Max(1, Mathf.RoundToInt(config.StunDuration / stun.length));
                return loops * stun.length / config.StunDuration;

            case DogAnimationState.Special:
                AnimationClip special = this.GetClip(DogAnimationState.Special);
                return special == null || config.SpecialTime <= 0f ? 1f : special.length / config.SpecialTime;

            default:
                return 1f;
        }
    }

    protected virtual float GetStepRate(float normalSpeed)
    {
        return Mathf.Clamp(this._RealSpeed / Mathf.Max(0.1f, normalSpeed), MIN_STEP_RATE, MAX_STEP_RATE);
    }

    protected override void GetInputSpeedMovement()
    {
        this._moveInput = this.DogObjCtrl.AIPath.desiredVelocity;
    }
    protected override void Update()
    {
        base.Update();
        this.ProcessFlipModel();

        if (this.IsSync)
        {
            this.MeasureSpeed();
            this.UpdateLocomotion();
        }

        this.UpdateAnimationSpeed();
    }

    protected override void MoreProgressFlip()
    {
        //Flip with VisionPoint
        this.DogObjCtrl.DogVision.transform.localScale = transform.localScale;
    }
}
public enum DogAnimationState
{
    Idle = 0,
    Walk = 1,
    Run = 2,
    Attack = 3,
    Stun = 4,
    Jump = 5,
    Sleep = 6,
    Search = 7,
    Special = 8     // động tác riêng của từng con, chỉ có ở bản mới
}