using System;
using UnityEngine;

/// <summary>
/// Hôm nay đang là mùa lễ nào, theo ngày thật trên máy.
/// Từng ngày cụ thể (giao thừa, mùng 1, Giỗ Tổ...) nằm ở HolidayCalendar. Tết tính từ 15 ngày trước mùng 1 tới 10 ngày sau, Trung thu từ 14 ngày trước rằm tháng Tám tới 3 ngày sau.
/// Còn có ba mùa của trời đất (hè, gặt, mưa) theo thời tiết miền Trung, dùng để chọn việc trên bảng tin.
/// </summary>
public static class SeasonCalendar
{
    public const string TET = "tet";
    public const string MID_AUTUMN = "trungthu";
    public const string SUMMER = "he";
    public const string HARVEST = "gat";
    public const string RAINY = "mua";

    private static string _Forced;
    private static DateTime? _ForcedDay;

    /// <summary>
    /// Xem thử trong Editor. Gõ mùa (tet, trungthu, he, gat, mua), Id ngày lễ (giao_thua, mung...) hoặc hẳn một ngày (6/2/2027).
    /// Rỗng là theo ngày thật.
    /// </summary>
    public static string Forced
    {
        get => _Forced;
        set
        {
            _Forced = string.IsNullOrWhiteSpace(value) ? null : value.Trim();
            _ForcedDay = null;
            if (_Forced == null) return;

            HolidaySO holiday = HolidayCalendar.Find(_Forced);
            if (holiday != null) _ForcedDay = HolidayCalendar.GetStart(holiday, DateTime.Now.Date);
            else if (DateTime.TryParseExact(_Forced, new[] { "d/M/yyyy", "d-M-yyyy" }, System.Globalization.CultureInfo.InvariantCulture, System.Globalization.DateTimeStyles.None, out DateTime day)) _ForcedDay = day;
        }
    }

    /// <summary>Hôm nay ngoài đời. Mọi chuyện mùa màng, lễ Tết đều hỏi ở đây.</summary>
    public static DateTime Today => _ForcedDay ?? DateTime.Now.Date;

    /// <summary>Đang dịp lễ dài nào: Tết, Trung thu. Ngày thường thì rỗng.</summary>
    public static string Current => Forced == TET || Forced == MID_AUTUMN ? Forced : Get(Today);

    /// <summary>Đang mùa hè, mùa gặt hay mùa mưa. Đầu xuân thì rỗng.</summary>
    public static string Nature => Forced == SUMMER || Forced == HARVEST || Forced == RAINY ? Forced : GetNature(Today);

    /// <summary>season là mùa, dịp lễ dài hoặc Id của một ngày lễ (HolidaySO).</summary>
    public static bool IsNow(string season) => season == Current || season == Nature || HolidayCalendar.IsOn(season);

    /// <summary>Mùa mưa từ tháng 10 tới hết tháng 1, mùa hè từ 21/5 tới hết tháng 8, hai vụ gặt trước và sau mùa hè.</summary>
    public static string GetNature(DateTime day)
    {
        int date = day.Month * 100 + day.Day;
        if (date >= 1001 || date <= 131) return RAINY;
        if (date >= 521 && date <= 831) return SUMMER;
        return date >= 410 && date <= 930 ? HARVEST : "";
    }

    public static string Get(DateTime day)
    {
        DateTime tet = LunarDate.ToSolar(1, 1, day.Year);
        if (day >= tet.AddDays(-15) && day <= tet.AddDays(10)) return TET;

        DateTime moon = LunarDate.ToSolar(15, 8, day.Year);
        if (day >= moon.AddDays(-14) && day <= moon.AddDays(3)) return MID_AUTUMN;

        return "";
    }

    /// <summary>Tên mùa của sổ mùa: mỗi quý một sổ.</summary>
    public static string SeasonPassId
    {
        get
        {
            DateTime day = DateTime.Now;
            return day.Year + "_" + ((day.Month - 1) / 3 + 1);
        }
    }

    public static int DaysLeftInPass
    {
        get
        {
            DateTime day = DateTime.Now.Date;
            DateTime next = new DateTime(day.Year, (day.Month - 1) / 3 * 3 + 1, 1).AddMonths(3);
            return (next - day).Days;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => Forced = null;
}
