using UnityEngine;

/// <summary>
/// Nhanh lên hay chậm lại một lúc: ăn kem thì chạy nhanh, bị ong đốt thì chạy chậm.
/// PlayerInputMovement nhân số này vào tốc độ.
/// </summary>
public static class PlayerBuff
{
    private static float _BoostFactor = 1f;
    private static float _BoostUntil;
    private static float _SlowFactor = 1f;
    private static float _SlowUntil;
    private static float _LockUntil;

    public static float Factor
    {
        get
        {
            if (Time.time < _LockUntil) return 0f;

            float factor = 1f;
            if (Time.time < _BoostUntil) factor *= _BoostFactor;
            if (Time.time < _SlowUntil) factor *= _SlowFactor;
            return factor;
        }
    }

    public static float BoostLeft => Mathf.Max(0f, _BoostUntil - Time.time);
    public static bool IsLocked => Time.time < _LockUntil;

    public static void Boost(float factor, float time)
    {
        _BoostFactor = factor;
        _BoostUntil = Time.time + time;
    }

    public static void Slow(float factor, float time)
    {
        _SlowFactor = factor;
        _SlowUntil = Mathf.Max(_SlowUntil, Time.time + time);
    }

    /// <summary>Đứng khựng (bị húc, chui lỗ rào, đang nấp).</summary>
    public static void Lock(float time) => _LockUntil = Mathf.Max(_LockUntil, Time.time + time);
    public static void Unlock() => _LockUntil = 0f;

    public static void Clear()
    {
        _BoostUntil = 0f;
        _SlowUntil = 0f;
        _LockUntil = 0f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Clear();
}
