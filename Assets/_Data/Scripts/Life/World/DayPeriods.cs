using System;

public enum DayPeriod
{
    Morning = 0,    // 5 giờ tới 10 giờ
    Noon = 1,       // 10 giờ tới 14 giờ 30
    Afternoon = 2,  // 14 giờ 30 tới 18 giờ
    Evening = 3     // 18 giờ tới 5 giờ sáng
}

/// <summary>Đang là buổi nào trong làng.</summary>
public static class DayPeriods
{
    public static float Hour => GameClock.Instance != null ? GameClock.Instance.Hour + GameClock.Instance.Minute / 60f : 9f;

    public static DayPeriod Now => Get(Hour);

    public static DayPeriod Get(float hour)
    {
        if (hour >= 5f && hour < 10f) return DayPeriod.Morning;
        if (hour >= 10f && hour < 14.5f) return DayPeriod.Noon;
        if (hour >= 14.5f && hour < 18f) return DayPeriod.Afternoon;
        return DayPeriod.Evening;
    }

    public static string Name(DayPeriod period)
    {
        switch (period)
        {
            case DayPeriod.Morning: return "sang";
            case DayPeriod.Noon: return "trua";
            case DayPeriod.Afternoon: return "chieu";
            default: return "toi";
        }
    }
}
