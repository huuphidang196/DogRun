using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;

public class FixedJoystick : CanvasCameraBehaviour
{
    private Vector2 input = Vector2.zero;
    public Vector2 Direction => this.input;

    [Range(0f, 1f)]
    [SerializeField] private float handleRange = 0.35f;

    [Tooltip("Vùng chết, tính theo bán kính joystick. Ngón tay lệch ít hơn khoảng này thì player đứng yên")]
    [Range(0f, 1f)]
    [SerializeField] private float deadZone = 0.2f;
    [SerializeField] private float maxRadius;

    [Tooltip("Cho phép đi chậm khi đẩy cần nhẹ, nếu người chơi bật trong Cài đặt")]
    [SerializeField] private bool allowWalkSlow = false;
    [Range(0.1f, 1f)]
    [SerializeField] private float walkSlowSpeed = 0.45f;

    [SerializeField] private RectTransform background = null;
    [SerializeField] private RectTransform handle = null;


    protected override void LoadComponents()
    {
        base.LoadComponents();
        this.LoadRectTransformBackGroundJoyStick();
        this.LoadHandleJoyStick();
    }

    protected virtual void LoadHandleJoyStick()
    {
        if (this.handle != null) return;
        this.handle = this.transform.GetChild(0).GetComponent<RectTransform>();

        Vector2 center = new Vector2(0.5f, 0.5f);
        handle.anchorMin = center;
        handle.anchorMax = center;
        handle.pivot = center;
        handle.anchoredPosition = Vector2.zero;
    }

    protected virtual void LoadRectTransformBackGroundJoyStick()
    {
        if (this.background != null) return;
        this.background = GetComponent<RectTransform>();

        Vector2 center = new Vector2(0.5f, 0.5f);
        this.background.pivot = center;
    }

    protected override void Start()
    {
        base.Start();

        this.maxRadius = this.background.sizeDelta.x / 2f;
        this.Hide();
    }

    protected virtual void Update()
    {
        GameDataManager.Instance.SetDirection(this.input);
    }
    public void Show(Vector2 anchoredPos)
    {
        this.background.anchoredPosition = anchoredPos;
    }

    public void Hide()
    {
        this.input = Vector2.zero;
        this.handle.anchoredPosition = Vector3.zero;
    }

    public void Drag(Vector2 screenPos)
    {
        if (this.m_cam == null) return;

        Vector2 center = RectTransformUtility.WorldToScreenPoint(this.m_cam, background.position);
        Vector2 delta = screenPos - center;

        float radius = maxRadius * handleRange;

        // 👉 1. Clamp để lấy vị trí trong vòng tròn
        Vector2 clamped = delta.magnitude <= radius ? delta : delta.normalized * radius;

        // 👉 2. INPUT (logic) → normalize về [-1,1]
        //this.input = clamped / radius;
        // delta tính bằng pixel màn hình nên vùng chết phải nhân scaleFactor của Canvas
        float deadRadius = this.maxRadius * this.deadZone * this._canvas.scaleFactor;
        this.input = delta.magnitude <= deadRadius ? Vector2.zero : delta.normalized * this.GetPushStrength(delta.magnitude, deadRadius);

        // 👉 3. HANDLE (UI) → smooth tới vị trí
        this.handle.anchoredPosition = Vector2.Lerp(
            this.handle.anchoredPosition,
            clamped,
            Time.deltaTime * 20f
        );

    }

    // Mặc định luôn là 1 (chạy hết tốc độ). Bật "Đi chậm khi đẩy nhẹ" thì đẩy càng xa tâm đi càng nhanh
    private float GetPushStrength(float distance, float deadRadius)
    {
        if (!this.allowWalkSlow || !GameSettings.WalkSlowOnLightPush) return 1f;

        float fullRadius = this.maxRadius * 0.6f * this._canvas.scaleFactor;

        return Mathf.Lerp(this.walkSlowSpeed, 1f, Mathf.InverseLerp(deadRadius, fullRadius, distance));
    }

    /// <summary>Đổi đường kính joystick (đơn vị Canvas), núm ở giữa đổi theo.</summary>
    public void SetSize(float diameter)
    {
        this.background.sizeDelta = Vector2.one * diameter;
        this.handle.sizeDelta = Vector2.one * diameter * 0.42f;
        this.maxRadius = diameter / 2f;
    }

}
public enum AxisOptions { Both, Horizontal, Vertical }