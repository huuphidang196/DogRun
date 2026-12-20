using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Khi Player đứng trong Area, khung hình ngắm về FocusX (ví dụ đường tàu),
/// nhưng luôn giữ Player cách mép màn hình ít nhất PlayerMargin.
/// </summary>
[System.Serializable]
public class CameraZone
{
    public string Name;
    public Rect Area;
    public float FocusX;
    public float PlayerMargin = 1.6f;
}

public class CameraFollower : StandMonoBehaviour
{
    [Header("Follow Setting")]
    [SerializeField] private Vector3 offset = new Vector3(0, 0, -10);

    [Tooltip("Thời gian camera đạt tới mục tiêu")]
    [SerializeField] private float smoothTime = 0.2f;

    [Header("Camera Bounds")]
    [SerializeField] private float minX = -31f;
    [SerializeField] private float maxX = 31f;
    [SerializeField] private float minY = -24f;
    [SerializeField] private float maxY = 18f;

    [Header("Camera Zones")]
    [SerializeField] private List<CameraZone> _Zones = new List<CameraZone>();

    [Tooltip("Thời gian khung hình trượt sang điểm ngắm của vùng")]
    [SerializeField] private float _ZoneBlendTime = 0.8f;

    private CameraZone _CurrentZone;
    private float _ZoneWeight;
    private float _ZoneWeightVelocity;

    private Vector3 velocity = Vector3.zero;

    private void LateUpdate()
    {
        if (PlayerCtrl.Instance == null) return;

        Vector3 targetPosition = PlayerCtrl.Instance.transform.position + offset;
        targetPosition.x = this.ApplyZone(PlayerCtrl.Instance.transform.position, targetPosition.x);

        Vector3 smoothPosition = Vector3.SmoothDamp(
            transform.position,
            targetPosition,
            ref velocity,
            smoothTime
        );

        smoothPosition.x = Mathf.Clamp(smoothPosition.x, minX, maxX);
        smoothPosition.y = Mathf.Clamp(smoothPosition.y, minY, maxY);

        transform.position = smoothPosition;
    }

    /// <summary>
    /// Trả về X mà khung hình nên ngắm tới, chuyển êm khi vào hoặc ra khỏi vùng.
    /// </summary>
    private float ApplyZone(Vector2 playerPosition, float normalX)
    {
        CameraZone zone = this._Zones.Find(z => z.Area.Contains(playerPosition));

        if (zone != null) this._CurrentZone = zone;

        this._ZoneWeight = Mathf.SmoothDamp(
            this._ZoneWeight,
            zone != null ? 1f : 0f,
            ref this._ZoneWeightVelocity,
            this._ZoneBlendTime
        );

        if (this._CurrentZone == null || Camera.main == null) return normalX;

        float halfWidth = Camera.main.orthographicSize * Camera.main.aspect;
        float reach = Mathf.Max(0f, halfWidth - this._CurrentZone.PlayerMargin);

        float focusX = Mathf.Clamp(
            this._CurrentZone.FocusX,
            playerPosition.x - reach,
            playerPosition.x + reach
        );

        return Mathf.Lerp(normalX, focusX, this._ZoneWeight);
    }
}
