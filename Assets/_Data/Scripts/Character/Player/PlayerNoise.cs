using UnityEngine;

/// <summary>
/// Player đang gây ra tiếng động to cỡ nào: chạy = 1, đi nhẹ (đẩy nhẹ joystick) = 0.3, đứng yên = 0.
/// Chó thính tai và chó đang ngủ dựa vào số này.
/// </summary>
public static class PlayerNoise
{
    private const float RUN = 1f;
    private const float WALK = 0.3f;

    // Đẩy joystick mạnh hơn mức này thì tính là chạy
    private const float RUN_INPUT = 0.75f;

    /// <summary>Đang đi rón rén: có đi nhưng chỉ đẩy nhẹ joystick.</summary>
    public static bool IsSneaking => Level > 0f && Level < RUN;

    public static float Level
    {
        get
        {
            if (GameDataManager.Instance == null) return RUN;

            float input = GameDataManager.Instance.Player_Direction.magnitude;

            if (input < 0.05f) return 0f;

            return input >= RUN_INPUT ? RUN : WALK;
        }
    }
}
