using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Làm mượt hình con chó. Vật lý nhích 50 nhịp/giây còn màn hình vẽ 60 khung/giây: có khung con chó đứng im,
/// có khung nó nhích gấp đôi, nhìn ra là giật. Ở đây chỉ dời phần hình (thân, bóng, dấu trên đầu) cho đều nhau,
/// vị trí thật giữ nguyên. Không dùng nội suy của Rigidbody2D vì AIPath đọc nhầm vị trí đã nội suy,
/// chó sẽ chạy chậm hơn số ghi trong SO.
/// DogMovementNavigation tự gắn cho con chó dùng SO bản mới.
/// </summary>
public class DogSmoothView : MonoBehaviour
{
    // Bị đưa về chỗ canh thì khoảng cách nhảy vọt: hiện ngay ở chỗ mới, không trượt từ chỗ cũ sang
    private const float MAX_STEP = 1f;

    private readonly List<Transform> _Parts = new List<Transform>();
    private readonly List<Vector3> _Homes = new List<Vector3>();
    private Vector2 _Before;

    protected virtual void Awake()
    {
        foreach (SpriteRenderer part in this.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (part.transform.parent != this.transform) continue;

            this._Parts.Add(part.transform);
            this._Homes.Add(part.transform.localPosition);
        }
    }

    protected virtual void OnEnable() => this._Before = this.transform.position;

    protected virtual void OnDisable() => this.MoveParts(Vector2.zero);

    // Gọi ngay trước khi vật lý nhích nhịp mới, nên đây là chỗ đứng của nhịp trước
    protected virtual void FixedUpdate() => this._Before = this.transform.position;

    protected virtual void LateUpdate()
    {
        Vector2 back = this._Before - (Vector2)this.transform.position;
        float passed = Mathf.Clamp01((Time.time - Time.fixedTime) / Time.fixedDeltaTime);

        this.MoveParts(back.sqrMagnitude > MAX_STEP * MAX_STEP ? Vector2.zero : back * (1f - passed));
    }

    protected virtual void MoveParts(Vector2 offset)
    {
        for (int i = 0; i < this._Parts.Count; i++)
            if (this._Parts[i] != null) this._Parts[i].localPosition = this._Homes[i] + (Vector3)offset;
    }
}
