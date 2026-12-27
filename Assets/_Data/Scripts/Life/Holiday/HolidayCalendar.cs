using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Hôm nay là ngày lễ nào, còn mấy hôm nữa tới lễ. Ngày lấy từ SeasonCalendar.Today (ngày thật trên máy).
/// </summary>
public static class HolidayCalendar
{
    private const string PATH = "SO/Life/Holiday";

    private static List<HolidaySO> _All;
    private static readonly List<HolidaySO> _Active = new List<HolidaySO>();
    private static DateTime _ActiveDay;

    public static List<HolidaySO> All => _All ?? (_All = new List<HolidaySO>(Resources.LoadAll<HolidaySO>(PATH)));

    /// <summary>Các ngày lễ đang diễn ra hôm nay.</summary>
    public static List<HolidaySO> Active
    {
        get
        {
            DateTime today = SeasonCalendar.Today;
            if (_ActiveDay == today) return _Active;

            _ActiveDay = today;
            _Active.Clear();
            foreach (HolidaySO holiday in All) if (IsOn(holiday, today)) _Active.Add(holiday);
            return _Active;
        }
    }

    public static HolidaySO Find(string id) => All.Find(x => x.Id == id);
    public static bool IsOn(string id) => !string.IsNullOrEmpty(id) && Active.Exists(x => x.Id == id);

    public static bool IsOn(HolidaySO holiday, DateTime day)
    {
        DateTime start = GetStart(holiday, day);
        return day >= start && day <= GetEnd(holiday, start);
    }

    /// <summary>Lần diễn ra gần nhất chưa qua, tính từ ngày day: trả về hôm bắt đầu.</summary>
    public static DateTime GetStart(HolidaySO holiday, DateTime day)
    {
        for (int year = day.Year - 1; year <= day.Year + 1; year++)
        {
            DateTime start = GetAnchor(holiday, year).AddDays(-holiday.Before);
            if (GetEnd(holiday, start) >= day) return start;
        }

        return GetAnchor(holiday, day.Year + 2).AddDays(-holiday.Before);
    }

    /// <summary>Đúng ngày lễ của lần gần nhất (Giỗ Tổ là mùng 10 dù bảng tin có việc từ mùng 9). Lễ kéo dài sau ngày mốc thì là hôm bắt đầu.</summary>
    public static DateTime GetMainDay(HolidaySO holiday, DateTime day)
    {
        DateTime start = GetStart(holiday, day);
        DateTime main = start.AddDays(holiday.Before);
        return main >= start && main <= GetEnd(holiday, start) ? main : start;
    }

    public static DateTime GetEnd(HolidaySO holiday, DateTime start) => start.AddDays(holiday.Before + holiday.After);

    private static DateTime GetAnchor(HolidaySO holiday, int year)
    {
        if (holiday.IsLunar) return LunarDate.ToSolar(holiday.Day, holiday.Month, year);
        return new DateTime(year, holiday.Month, Mathf.Min(holiday.Day, DateTime.DaysInMonth(year, holiday.Month)));
    }

    // =========================================================
    // VIỆC CỦA NGÀY LỄ, MỖI NĂM LÀM MỘT LẦN
    // =========================================================

    // 31/12 đã tính là Tết của năm mới
    private static int YearKey => SeasonCalendar.Today.AddDays(1).Year;

    public static bool IsDoneThisYear(string id) => Life.GetCount(Life.Data.Records, "le_" + id) == YearKey;
    public static void MarkDone(string id) => Life.SetCount(Life.Data.Records, "le_" + id, YearKey);

    /// <summary>Đã làm hết các việc của ngày lễ này trong năm nay.</summary>
    public static bool IsCompleted(HolidaySO holiday)
    {
        if (QuestManager.Instance == null) return false;
        List<QuestSO> quests = QuestManager.Instance.Quests.FindAll(x => x.Season == holiday.Id);
        return quests.Count > 0 && quests.TrueForAll(x => IsDoneThisYear(x.Id));
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _All = null;
        _Active.Clear();
        _ActiveDay = default;
    }
}
