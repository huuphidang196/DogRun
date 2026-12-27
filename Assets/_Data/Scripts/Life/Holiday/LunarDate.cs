using System;

/// <summary>
/// Đổi ngày dương lịch sang âm lịch Việt Nam (múi giờ 7) và ngược lại.
/// Theo cách tính của Hồ Ngọc Đức: tháng âm bắt đầu từ ngày trăng non, tháng Một (11) luôn chứa Đông chí.
/// </summary>
public struct LunarDate
{
    private const double TIME_ZONE = 7.0;
    private const double RAD = Math.PI / 180.0;

    public int Day;
    public int Month;
    public int Year;
    public bool IsLeap;

    // =========================================================
    // ĐỔI NGÀY
    // =========================================================

    public static LunarDate FromSolar(DateTime date)
    {
        int dayNumber = ToJulian(date);
        int k = Floor((dayNumber - 2415021.076998695) / 29.530588853);
        int monthStart = NewMoon(k + 1);
        if (monthStart > dayNumber) monthStart = NewMoon(k);

        int a11 = Month11(date.Year);
        int b11 = a11;
        int year;

        if (a11 >= monthStart)
        {
            year = date.Year;
            a11 = Month11(date.Year - 1);
        }
        else
        {
            year = date.Year + 1;
            b11 = Month11(date.Year + 1);
        }

        int diff = Floor((monthStart - a11) / 29.0);
        int month = diff + 11;
        bool isLeap = false;

        if (b11 - a11 > 365)
        {
            int leap = LeapOffset(a11);
            if (diff >= leap)
            {
                month = diff + 10;
                isLeap = diff == leap;
            }
        }

        if (month > 12) month -= 12;
        if (month >= 11 && diff < 4) year--;
        return new LunarDate { Day = dayNumber - monthStart + 1, Month = month, Year = year, IsLeap = isLeap };
    }

    /// <summary>Ngày dương của một ngày âm (tháng thường, không tính tháng nhuận).</summary>
    public static DateTime ToSolar(int day, int month, int year)
    {
        int a11 = Month11(month < 11 ? year - 1 : year);
        int b11 = Month11(month < 11 ? year : year + 1);
        int k = Floor(.5 + (a11 - 2415021.076998695) / 29.530588853);
        int offset = month - 11;
        if (offset < 0) offset += 12;
        if (b11 - a11 > 365 && offset >= LeapOffset(a11)) offset++;

        return FromJulian(NewMoon(k + offset) + day - 1);
    }

    // =========================================================
    // THIÊN VĂN
    // =========================================================

    private static int Floor(double value) => (int)Math.Floor(value);

    private static int ToJulian(DateTime date) => (int)(date.Date - new DateTime(2000, 1, 1)).TotalDays + 2451545;
    private static DateTime FromJulian(int number) => new DateTime(2000, 1, 1).AddDays(number - 2451545);

    // Ngày trăng non thứ k tính từ 1/1/1900
    private static int NewMoon(int k)
    {
        double t = k / 1236.85, t2 = t * t, t3 = t2 * t;
        double jd = 2415020.75933 + 29.53058868 * k + .0001178 * t2 - .000000155 * t3 + .00033 * Math.Sin((166.56 + 132.87 * t - .009173 * t2) * RAD);
        double m = 359.2242 + 29.10535608 * k - .0000333 * t2 - .00000347 * t3;
        double mp = 306.0253 + 385.81691806 * k + .0107306 * t2 + .00001236 * t3;
        double f = 21.2964 + 390.67050646 * k - .0016528 * t2 - .00000239 * t3;

        double c = (.1734 - .000393 * t) * Math.Sin(m * RAD) + .0021 * Math.Sin(2 * RAD * m)
                   - .4068 * Math.Sin(mp * RAD) + .0161 * Math.Sin(RAD * 2 * mp) - .0004 * Math.Sin(RAD * 3 * mp)
                   + .0104 * Math.Sin(RAD * 2 * f) - .0051 * Math.Sin(RAD * (m + mp)) - .0074 * Math.Sin(RAD * (m - mp))
                   + .0004 * Math.Sin(RAD * (2 * f + m)) - .0004 * Math.Sin(RAD * (2 * f - m)) - .0006 * Math.Sin(RAD * (2 * f + mp))
                   + .0010 * Math.Sin(RAD * (2 * f - mp)) + .0005 * Math.Sin(RAD * (2 * mp + m));

        double delta = -.000278 + .000265 * t + .000262 * t2;
        return Floor(jd + c - delta + .5 + TIME_ZONE / 24.0);
    }

    // Mặt trời đang ở cung nào trong 12 cung, lúc nửa đêm bắt đầu ngày đó
    private static int SunLongitude(int dayNumber)
    {
        double t = (dayNumber - 2451545.5 - TIME_ZONE / 24.0) / 36525.0, t2 = t * t;
        double m = 357.52910 + 35999.05030 * t - .0001559 * t2 - .00000048 * t * t2;
        double l0 = 280.46645 + 36000.76983 * t + .0003032 * t2;
        double dl = (1.914600 - .004817 * t - .000014 * t2) * Math.Sin(RAD * m) + (.019993 - .000101 * t) * Math.Sin(RAD * 2 * m) + .000290 * Math.Sin(RAD * 3 * m);
        double l = (l0 + dl) * RAD;
        l -= Math.PI * 2 * Floor(l / (Math.PI * 2));
        return Floor(l / Math.PI * 6);
    }

    private static int Month11(int year)
    {
        int offset = ToJulian(new DateTime(year, 12, 31)) - 2415021;
        int k = Floor(offset / 29.530588853);
        int moon = NewMoon(k);
        return SunLongitude(moon) >= 9 ? NewMoon(k - 1) : moon;
    }

    private static int LeapOffset(int a11)
    {
        int k = Floor((a11 - 2415021.076998695) / 29.530588853 + .5);
        int last;
        int i = 1;
        int arc = SunLongitude(NewMoon(k + i));

        do
        {
            last = arc;
            i++;
            arc = SunLongitude(NewMoon(k + i));
        }
        while (arc != last && i < 14);

        return i - 1;
    }
}
