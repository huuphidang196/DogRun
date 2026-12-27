using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

public class ActiveJoyStick : CanvasCameraBehaviour
{
    //[SerializeField] protected bool active = false;
    [SerializeField] Image _imgBGJoy;
    [SerializeField] Image _imgHandleJoy;

    [SerializeField] protected FixedJoystick _joystick;

    [SerializeField] private int activeFingerId = -1;
    [SerializeField] private bool isHolding = false;

    [Header("Landscape")]
    [Tooltip("Bật cho màn ngang: joystick nằm sẵn ở góc phải (hoặc trái, theo Cài đặt). Tắt: chạm nửa dưới màn hình mới hiện như màn dọc")]
    [SerializeField] protected bool _IsLandscape = false;

    [Tooltip("Tâm joystick cách mép bên và mép dưới màn hình (đơn vị Canvas)")]
    [SerializeField] protected Vector2 _HomeOffset = new Vector2(300f, 250f);

    [Tooltip("Đường kính joystick ở cỡ Vừa (đơn vị Canvas)")]
    [SerializeField] protected float _LandscapeSize = 340f;

    [SerializeField, Range(0f, 1f)] protected float _IdleAlpha = .85f;

    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadImageBackGroundJoyStick();
        this.LoadImageHandleJoyStick();
        this.LoadFixedJoystick();
    }

    protected virtual void LoadFixedJoystick()
    {
        if (this._joystick != null) return;

        this._joystick = GetComponent<FixedJoystick>();
    }

    protected virtual void LoadImageBackGroundJoyStick()
    {
        if (this._imgBGJoy != null) return;
        this._imgBGJoy = GetComponent<Image>();
    }

    protected virtual void LoadImageHandleJoyStick()
    {
        if (this._imgHandleJoy != null) return;
        this._imgHandleJoy = transform.GetChild(0).GetComponent<Image>();
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        GameSettings.OnChanged += this.ApplyLandscapeSize;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        GameSettings.OnChanged -= this.ApplyLandscapeSize;
    }

    protected override void Start()
    {
        base.Start();
        this.ApplyLandscapeSize();
    }

    protected virtual void Update()
    {
        if (this._IsLandscape) this.UpdateIdleLandscape();

        if (Input.touchCount == 0) return;

        if (AreaManager.Instance.LakeFishingManager.IsAutoFishing)
        {
            this.ShowHideUIJoyStick(false);
            return;
        }    

        for (int i = 0; i < Input.touchCount; i++)
        {
            Touch touch = Input.GetTouch(i);

            // 👉 Nếu đang giữ joystick → chỉ xử lý đúng finger đó
            if (isHolding)
            {
                if (touch.fingerId != activeFingerId)
                    continue;

                HandleHoldingTouch(touch);
                break; // chỉ cần xử lý 1 touch
            }

            // 👉 Chưa giữ → chỉ quan tâm Began
            if (touch.phase != TouchPhase.Began)
                continue;

            // ❌ bỏ qua UI (chỉ check lúc bắt đầu)
            if (EventSystem.current.IsPointerOverGameObject(touch.fingerId))
                continue;

            // 👉 Convert khi cần
            Vector2 localPos;
            RectTransformUtility.ScreenPointToLocalPointInRectangle(
                _canvas.transform as RectTransform,
                touch.position,
                _canvas.worldCamera,
                out localPos
            );

            // 👉 chỉ bên trái
            if (!this.IsInJoystickZone(localPos))
                continue;

            // 🟢 BEGIN
            this.ShowHideUIJoyStick(true);

            activeFingerId = touch.fingerId;
            isHolding = true;

            _joystick.Show(localPos);
        }
    }
    protected virtual void HandleHoldingTouch(Touch touch)
    {
        switch (touch.phase)
        {
            case TouchPhase.Moved:
            case TouchPhase.Stationary:
                _joystick.Drag(touch.position);
                break;

            case TouchPhase.Ended:
            case TouchPhase.Canceled:
                {
                    activeFingerId = -1;
                    isHolding = false;
                    _joystick.Hide();
                    this.ShowHideUIJoyStick(false);
                }
                break;
        }
    }

    // ================= LANDSCAPE =================

    /// <summary>
    /// Màn dọc: nửa dưới màn hình. Màn ngang: nửa bên có joystick, trừ dải trên cùng dành cho thanh thông tin.
    /// </summary>
    protected virtual bool IsInJoystickZone(Vector2 localPos)
    {
        if (!this._IsLandscape) return localPos.y <= 0;

        Rect rect = (this._canvas.transform as RectTransform).rect;

        bool isSide = GameSettings.JoystickOnRight ? localPos.x > 0 : localPos.x < 0;

        return isSide && localPos.y < rect.height * .28f;
    }

    /// <summary>
    /// Chưa chạm: joystick nằm mờ ở góc để người chơi biết chỗ đặt tay. Đang câu cá thì ẩn hẳn.
    /// </summary>
    protected virtual void UpdateIdleLandscape()
    {
        bool isFishing = AreaManager.Instance != null && AreaManager.Instance.LakeFishingManager.IsAutoFishing;

        if (isFishing && this.isHolding) this.EndHolding();

        if (this.isHolding)
        {
            this.SetAlpha(1f);
            return;
        }

        this._imgBGJoy.enabled = !isFishing;
        this._imgHandleJoy.enabled = !isFishing;

        // Không chặn chạm: nhấn đúng vào hình joystick vẫn phải bắt đầu điều khiển được
        this._imgBGJoy.raycastTarget = false;
        this._imgHandleJoy.raycastTarget = false;

        this.SetAlpha(this._IdleAlpha);
        this._joystick.Show(this.GetHomePosition());
    }

    protected virtual Vector2 GetHomePosition()
    {
        Rect rect = (this._canvas.transform as RectTransform).rect;
        float scale = Mathf.Max(.01f, this._canvas.scaleFactor);
        Rect safe = Screen.safeArea;

        float side = GameSettings.JoystickOnRight ? 1f : -1f;
        float inset = (GameSettings.JoystickOnRight ? Screen.width - safe.xMax : safe.xMin) / scale;

        return new Vector2(
            side * (rect.width * .5f - inset - this._HomeOffset.x),
            -rect.height * .5f + this._HomeOffset.y
        );
    }

    protected virtual void ApplyLandscapeSize()
    {
        if (!this._IsLandscape || this._joystick == null) return;

        float[] factors = { .8f, 1f, 1.2f };

        this._joystick.SetSize(this._LandscapeSize * factors[GameSettings.JoystickSize]);
    }

    protected virtual void SetAlpha(float alpha)
    {
        Color background = this._imgBGJoy.color;
        Color handle = this._imgHandleJoy.color;

        if (Mathf.Approximately(background.a, alpha) && Mathf.Approximately(handle.a, alpha)) return;

        background.a = alpha;
        handle.a = alpha;

        this._imgBGJoy.color = background;
        this._imgHandleJoy.color = handle;
    }

    protected virtual void EndHolding()
    {
        this.activeFingerId = -1;
        this.isHolding = false;
        this._joystick.Hide();
        this.ShowHideUIJoyStick(false);
    }

    protected virtual void ShowHideUIJoyStick(bool isShowed)
    {
        _imgBGJoy.enabled = isShowed;
        _imgHandleJoy.enabled = isShowed;

        _imgBGJoy.raycastTarget = isShowed;
        _imgHandleJoy.raycastTarget = isShowed;
    }

}
