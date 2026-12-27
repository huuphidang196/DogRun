using System;
using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Cuốn lịch bloc treo tường: tờ hôm nay có ngày dương, ngày âm (không ghi năm, làng vẫn ở những năm 2000),
/// bên cạnh là các ngày vui sắp tới. Làm xong việc của ngày nào thì ngày đó được đóng dấu.
/// </summary>
public class UICalendarPanel : UIPanelBase
{
    [Serializable]
    public class Row
    {
        public GameObject Root;
        public Image Plate;
        public Image Icon;
        public TMP_Text Name;
        public TMP_Text Date;
        public GameObject Stamp;
    }

    [SerializeField] protected Button _ButtonClose;
    [Header("Tờ hôm nay")]
    [SerializeField] protected TMP_Text _TextMonth;
    [SerializeField] protected TMP_Text _TextDay;
    [SerializeField] protected TMP_Text _TextWeek;
    [SerializeField] protected TMP_Text _TextLunar;
    [SerializeField] protected TMP_Text _TextNote;
    [SerializeField] protected Color _Red = new Color(.85f, .16f, .12f);
    [SerializeField] protected Color _Ink = new Color(.17f, .4f, .25f);
    [Header("Ngày vui sắp tới")]
    [SerializeField] protected List<Row> _Rows = new List<Row>();
    [SerializeField] protected Color _RowColor = Color.white;
    [SerializeField] protected Color _TodayColor = new Color(1f, .88f, .5f);

    protected override void Start()
    {
        base.Start();
        this._ButtonClose.onClick.AddListener(this.Close);
    }

    public virtual void Show()
    {
        if (!this.IsOpen) this.OpenPanel();
        AudioManager.Play(SoundId.PAGE);
        this.ShowToday();
        this.ShowRows();
    }

    protected virtual void Close()
    {
        if (this.IsOpen) this.ClosePanel();
    }

    protected virtual void ShowToday()
    {
        DateTime today = SeasonCalendar.Today;
        HolidaySO holiday = HolidayCalendar.Active.Count > 0 ? HolidayCalendar.Active[0] : null;
        bool isRed = holiday != null || today.DayOfWeek == DayOfWeek.Sunday;

        this._TextMonth.text = LanguageManager.Get("cal.m" + today.Month);
        this._TextDay.text = today.Day.ToString();
        this._TextWeek.text = LanguageManager.Get("cal.w" + (int)today.DayOfWeek);
        this._TextLunar.text = GetLunarText(today);
        this._TextNote.text = holiday != null ? LanguageManager.Get(holiday.NoteKey) : "";

        this._TextDay.color = this._TextWeek.color = this._TextMonth.color = isRed ? this._Red : this._Ink;
    }

    /// <summary>"Mùng 1 tháng Giêng", "23 tháng Chạp".</summary>
    public static string GetLunarText(DateTime date)
    {
        LunarDate lunar = LunarDate.FromSolar(date);
        string day = string.Format(LanguageManager.Get(lunar.Day <= 10 ? "cal.lunar.first" : "cal.lunar.day"), lunar.Day);
        string text = string.Format(LanguageManager.Get("cal.lunar"), day, LanguageManager.Get("cal.lm" + lunar.Month));
        return lunar.IsLeap ? text + " " + LanguageManager.Get("cal.leap") : text;
    }

    protected virtual void ShowRows()
    {
        DateTime today = SeasonCalendar.Today;
        List<HolidaySO> list = HolidayCalendar.All.FindAll(x => x.IsListed);
        list.Sort((a, b) =>
        {
            int order = HolidayCalendar.GetStart(a, today).CompareTo(HolidayCalendar.GetStart(b, today));
            return order != 0 ? order : string.CompareOrdinal(a.name, b.name);
        });

        for (int i = 0; i < this._Rows.Count; i++)
        {
            Row row = this._Rows[i];
            row.Root.SetActive(i < list.Count);
            if (i >= list.Count) continue;

            HolidaySO holiday = list[i];
            DateTime main = HolidayCalendar.GetMainDay(holiday, today);
            bool isOn = HolidayCalendar.IsOn(holiday, today);
            int days = (main - today).Days;

            row.Icon.sprite = holiday.Icon;
            row.Name.text = LanguageManager.Get(holiday.NameKey);
            row.Date.text = string.Format(LanguageManager.Get(days < 0 ? "cal.now" : days == 0 ? "cal.today" : days == 1 ? "cal.tomorrow" : "cal.left"), main.Day, main.Month, days);
            row.Plate.color = isOn ? this._TodayColor : this._RowColor;
            row.Stamp.SetActive(isOn && HolidayCalendar.IsCompleted(holiday));
        }
    }
}
