using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Tờ lịch nhỏ cạnh đồng hồ: ngày hôm nay ngoài đời, bấm vào thì mở cuốn lịch.
/// Tới một ngày lễ thì cuốn lịch tự mở ra một lần để báo.
/// </summary>
public class UICalendarLeaf : StandMonoBehaviour
{
    [SerializeField] protected Button _Button;
    [SerializeField] protected TMP_Text _TextMonth;
    [SerializeField] protected TMP_Text _TextDay;
    [Tooltip("Hiện khi hôm nay là ngày lễ còn việc chưa làm")]
    [SerializeField] protected GameObject _Mark;
    [SerializeField] protected UICalendarPanel _Panel;
    [Tooltip("Thảnh thơi chừng này giây rồi mới tự mở lịch báo ngày lễ")]
    [SerializeField] protected float _PopupDelay = 4f;

    private DateTime _Day;
    private float _Timer;
    private float _CalmTime;

    protected override void Start()
    {
        base.Start();
        this._Button.onClick.AddListener(() => this._Panel.Show());
    }

    protected override void OnEnable()
    {
        base.OnEnable();
        LanguageManager.OnLanguageChanged += this.Refresh;
        this.Refresh();
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        LanguageManager.OnLanguageChanged -= this.Refresh;
    }

    protected virtual void Refresh()
    {
        this._Day = SeasonCalendar.Today;
        this._TextDay.text = this._Day.Day.ToString();
        this._TextMonth.text = string.Format(LanguageManager.Get("cal.short"), this._Day.Month);
    }

    protected virtual void Update()
    {
        this._CalmTime = this.IsCalm ? this._CalmTime + Time.deltaTime : 0f;
        this._Timer -= Time.unscaledDeltaTime;
        if (this._Timer > 0f) return;

        this._Timer = .5f;
        if (this._Day != SeasonCalendar.Today) this.Refresh();
        this._Mark.SetActive(HolidayCalendar.Active.Exists(x => x.IsListed && !HolidayCalendar.IsCompleted(x)));
        if (this._CalmTime >= this._PopupDelay) this.TryPopup();
    }

    // Đang bận tay (câu cá, mua bán, bị rượt, ở trong sân chó, đang có chuyện bất chợt) thì để lúc khác
    protected virtual bool IsCalm
    {
        get
        {
            if (GamePause.IsPaused || UILoadingScreen.IsLoading || PlayerCtrl.Instance == null || AreaManager.Instance == null) return false;
            if (JobBoard.Instance == null || !JobBoard.Instance.IsOpen) return false;
            if (QuestManager.IsWorking || QuestManager.Instance != null && QuestManager.Instance.PlayerCarry.IsCarrying) return false;
            if (MissionManager.Instance != null && MissionManager.Instance.Phase == MissionPhase.Return) return false;
            if (SurpriseManager.Instance != null && SurpriseManager.Instance.Current != null) return false;
            if (AreaManager.Instance.LakeFishingManager.IsAutoFishing || AreaManager.Instance.MarketAreaManager.IsPurchasing) return false;
            if (DogYard.Instance != null && DogYard.Instance.IsPlayerInside && !AreaManager.Instance.IsPeaceful) return false;
            return DogPack.ChaserCount == 0 && !Chaser.IsAnyHunting(WorldProp.PlayerFoot, 20f);
        }
    }

    // Mỗi ngày lễ chỉ báo một lần trong năm
    protected virtual void TryPopup()
    {
        HolidaySO holiday = HolidayCalendar.Active.Find(x => x.IsListed && !HolidayCalendar.IsDoneThisYear("lich_" + x.Id));
        if (holiday == null) return;

        foreach (HolidaySO active in HolidayCalendar.Active) HolidayCalendar.MarkDone("lich_" + active.Id);
        this._CalmTime = 0f;
        this._Panel.Show();
        AudioManager.Play(SoundId.JINGLE_MEMORY);
    }
}
