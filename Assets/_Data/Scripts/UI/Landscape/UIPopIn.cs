using UnityEngine;

/// <summary>
/// Bảng bật ra có nảy nhẹ mỗi lần được mở. Chạy theo thời gian thật nên dùng được cả khi game đang tạm dừng.
/// </summary>
public class UIPopIn : StandMonoBehaviour
{
    [SerializeField] protected float _Time = .24f;
    [SerializeField] protected float _FromScale = .86f;

    private float _Timer;

    protected override void OnEnable()
    {
        base.OnEnable();

        this._Timer = 0f;
        this.transform.localScale = Vector3.one * this._FromScale;
    }

    protected virtual void Update()
    {
        if (this._Timer >= this._Time) return;

        // Khung hình đầu lúc mở bảng hay bị khựng: giới hạn bước thời gian để không mất đoạn nảy
        this._Timer += Mathf.Min(Time.unscaledDeltaTime, .04f);

        float x = Mathf.Clamp01(this._Timer / this._Time) - 1f;
        float back = 1f + 2.4f * x * x * x + 1.4f * x * x;

        this.transform.localScale = Vector3.one * Mathf.LerpUnclamped(this._FromScale, 1f, back);
    }
}
