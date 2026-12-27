using UnityEngine;

/// <summary>Khung hình rung nhẹ một nhịp. Gắn trên Main Camera (con của Camera_Follow).</summary>
public class CameraShake : MonoBehaviour
{
    private static CameraShake _Instance;

    private Vector3 _Home;
    private float _Power;
    private float _Time;
    private float _Left;

    protected virtual void Awake()
    {
        _Instance = this;
        this._Home = this.transform.localPosition;
    }

    public static void Shake(float power, float time)
    {
        if (_Instance == null) return;
        _Instance._Power = power;
        _Instance._Time = _Instance._Left = time;
    }

    protected virtual void LateUpdate()
    {
        if (this._Left <= 0f) return;

        this._Left -= Time.unscaledDeltaTime;
        float level = Mathf.Clamp01(this._Left / this._Time) * this._Power;
        this.transform.localPosition = this._Home + (this._Left > 0f ? new Vector3(Mathf.Sin(this._Left * 71f), Mathf.Cos(this._Left * 93f), 0f) * level : Vector3.zero);
    }
}
