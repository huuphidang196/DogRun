using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public class PlayerModel : ObjMovementModel
{
    [SerializeField] protected bool isRun = false;
    [SerializeField] protected bool isThrow = false;

   
    [SerializeField] protected bool _isThrowing = false;
    public bool IsThrowing => this._isThrowing;

    [Tooltip("Vật rời tay ở đoạn nào của animation ném (0..1), lúc tay vung tới trước")]
    [SerializeField, Range(0f, 1f)] protected float _ThrowReleaseTime = .5f;
    private bool _isThrowReleased = false;

    public event Action OnThrowStart;
    public event Action OnThrowRelease;
    public event Action OnThrowAnimationEnd;
    protected override void LoadCharaterAnimator()
    {
        if (this._Char_Animator != null) return;

        this._Char_Animator = transform.Find("Char_Model").GetComponent<Animator>();
    }
    protected override void Update()
    {
        base.Update();

        this.ProcessThrowState();
        this.ProcessAnimation();
        this.ProcessFlipModel();
    }

    // ================= THROW =================
    protected virtual void ProcessThrowState()
    {
        // 👉 Nhận input 1 lần
        if (!_isThrowing && GameDataManager.Instance.IsPlayerThrow())
        {
            _isThrowing = true;
            _isThrowReleased = false;
            this.OnThrowStart?.Invoke(); // 👉 nơi này sẽ trigger việc quay mặt về chó gần n
        }

        if (_isThrowing)
        {
            AnimatorStateInfo state = this._Char_Animator.GetCurrentAnimatorStateInfo(0);

            // 👉 CHỈ check khi đang ở animation Throw
            bool isThrowState = !this._Char_Animator.IsInTransition(0) && state.IsTag("Throw");

            // 👉 Tay vung tới trước thì vật mới rời tay
            if (isThrowState && !_isThrowReleased && state.normalizedTime >= this._ThrowReleaseTime)
            {
                _isThrowReleased = true;
                this.OnThrowRelease?.Invoke();
            }

            if (isThrowState && state.normalizedTime >= 1f)
            {
                _isThrowing = false;
                GameDataManager.Instance.SetPlayerThrowInput(false);
                this.OnThrowAnimationEnd?.Invoke();
            }
        }

        isThrow = _isThrowing;
    }

    // ================= ANIMATION =================
    protected virtual void ProcessAnimation()
    {
        LakeFishingManager lake = AreaManager.Instance != null ? AreaManager.Instance.LakeFishingManager : null;
        bool isFishing = lake != null && lake.IsAutoFishing;

        isRun = !_isThrowing && !isFishing && _moveInput != Vector2.zero;

        this._Char_Animator.SetBool("Run", isRun);
        this._Char_Animator.SetBool("Throw", isThrow);
        this._Char_Animator.SetBool("Fishing", isFishing);

        // ngồi câu luôn quay ra mặt nước, không theo hướng lúc chạy tới (cần, phao, cá vọt lên phải nằm trên nước)
        if (isFishing && !_isThrowing) this.ApplyFlip(lake.FishingFaceDir);

        this.ProcessCatchAnimation(lake);
    }

    // ================= CATCH (câu được cá) =================
    [SerializeField] protected bool isCatch = false;
    private bool _wasCatching;
    private RuntimeAnimatorController _catchParamOwner;
    private readonly HashSet<int> _animParams = new HashSet<int>();
    private static readonly int CATCH = Animator.StringToHash("Catch");
    private static readonly int CATCH_BIG = Animator.StringToHash("CatchBig");
    private static readonly int CATCH_START = Animator.StringToHash("CatchStart");

    // Cá cắn câu: bật CatchStart một lần để vào chuỗi giật cần, giữ Catch tới khi bảng Câu được tắt.
    // Animator cũ (Sprite_Model_03) không có các tham số này thì bỏ qua, không báo lỗi.
    protected virtual void ProcessCatchAnimation(LakeFishingManager lake)
    {
        isCatch = lake != null && lake.IsCatching;

        if (this.HasAnimParam(CATCH))
        {
            this._Char_Animator.SetBool(CATCH, isCatch);
            if (this.HasAnimParam(CATCH_BIG)) this._Char_Animator.SetBool(CATCH_BIG, isCatch && lake.IsBigCatch);
            if (this.HasAnimParam(CATCH_START))
            {
                if (isCatch && !_wasCatching) this._Char_Animator.SetTrigger(CATCH_START);
                if (!isCatch) this._Char_Animator.ResetTrigger(CATCH_START);
            }
        }

        _wasCatching = isCatch;
    }

    protected bool HasAnimParam(int hash)
    {
        RuntimeAnimatorController ctrl = this._Char_Animator.runtimeAnimatorController;
        if (ctrl != _catchParamOwner)
        {
            _animParams.Clear();
            if (ctrl != null) foreach (AnimatorControllerParameter p in this._Char_Animator.parameters) _animParams.Add(p.nameHash);
            if (_animParams.Count > 0) _catchParamOwner = ctrl;            // animator chưa sẵn sàng (chưa có tham số) thì frame sau đọc lại
        }
        return _animParams.Contains(hash);
    }
    // 👉 Override: khi đang ném thì KHÔNG cho movement tự flip nữa (giữ hướng đã quay về chó)
    protected override void ProcessFlipModel()
    {
        if (_isThrowing) return;
        base.ProcessFlipModel();
    }
    // 👉 Hàm mới: quay mặt theo 1 vị trí target bất kỳ (dùng cho throw action)
    // Dùng lại đúng cơ chế ApplyFlip() của class cha, đảm bảo _currentDir và MoreProgressFlip() luôn đồng bộ
    public virtual void FaceTarget(Vector2 targetPos)
    {
        float deltaX = targetPos.x - transform.position.x;
        if (Mathf.Approximately(deltaX, 0f)) return;

        int dir = deltaX > 0 ? 1 : -1;
        this.ApplyFlip(dir); // gọi lại đúng hàm chung ở class cha, không viết code set localScale trùng lặp
    }
}
