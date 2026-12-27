using UnityEngine;

/// <summary>
/// Màn hình điện thoại lúc đang chơi: 60 hình mỗi giây (Unity mặc định chỉ 30) và không tự tắt khi ngồi câu lâu không chạm.
/// </summary>
public class PhoneScreen : StandMonoBehaviour
{
    [Tooltip("60 = mượt, 30 = đỡ tốn pin")]
    [SerializeField] protected int _FrameRate = 60;
    [Tooltip("Giữ màn hình luôn sáng trong lúc chơi")]
    [SerializeField] protected bool _IsKeepAwake = true;

    protected override void OnEnable()
    {
        base.OnEnable();
        Application.targetFrameRate = this._FrameRate;
        if (this._IsKeepAwake) Screen.sleepTimeout = SleepTimeout.NeverSleep;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Application.targetFrameRate = -1;
        Screen.sleepTimeout = SleepTimeout.SystemSetting;
    }
}
