using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Đồ bày trong làng theo thứ đã mua: sân nhà Tí, đồ lễ. Mua là hiện ở đúng chỗ của nó, có thể cất đi trong cửa hàng.
/// </summary>
public class YardManager : StandMonoBehaviour
{
    [Serializable]
    public class Decor
    {
        [Tooltip("Id món trong cửa hàng. Để trống là có sẵn từ đầu")]
        public string Id;
        [Tooltip("Chỉ hiện trong mùa lễ: tet, trungthu, hoặc Id ngày lễ. Nhiều mùa thì cách nhau dấu phẩy. Để trống là quanh năm")]
        public string Season;
        [Tooltip("Hiện sớm hơn nếu đã làm việc này trong năm nay (dựng xong cây nêu thì thấy cây nêu)")]
        public string QuestId;
        public GameObject View;
    }

    [SerializeField] protected List<Decor> _Decors = new List<Decor>();

    protected override void OnEnable()
    {
        base.OnEnable();
        Life.OnChanged += this.Refresh;
        ShopService.OnBought += this.HandleBought;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        Life.OnChanged -= this.Refresh;
        ShopService.OnBought -= this.HandleBought;
    }

    protected override void Start()
    {
        base.Start();
        this.Refresh();
    }

    protected virtual void HandleBought(ShopItemSO item) => this.Refresh();

    private DateTime _Day;
    private float _Timer;

    // Đang chơi mà sang ngày mới thì bày biện lại
    protected virtual void Update()
    {
        this._Timer -= Time.unscaledDeltaTime;
        if (this._Timer > 0f) return;

        this._Timer = 5f;
        if (this._Day != SeasonCalendar.Today) this.Refresh();
    }

    protected virtual void Refresh()
    {
        this._Day = SeasonCalendar.Today;

        foreach (Decor decor in this._Decors)
        {
            if (decor.View == null) continue;

            bool isOwned = string.IsNullOrEmpty(decor.Id) || ShopService.IsOwned(decor.Id) && !Life.Data.Hidden.Contains(decor.Id);
            bool isShow = isOwned && (string.IsNullOrEmpty(decor.Season) || System.Array.Exists(decor.Season.Split(','), SeasonCalendar.IsNow) ||
                          this.IsEarly(decor.QuestId));
            if (decor.View.activeSelf != isShow) decor.View.SetActive(isShow);
        }
    }

    /// <summary>Việc đã làm xong trong năm nay và vẫn còn trong dịp của việc đó.</summary>
    protected virtual bool IsEarly(string questId)
    {
        if (string.IsNullOrEmpty(questId) || QuestManager.Instance == null || !HolidayCalendar.IsDoneThisYear(questId)) return false;
        QuestSO quest = QuestManager.Instance.Quests.Find(x => x.Id == questId);
        return quest != null && SeasonCalendar.IsNow(quest.Season);
    }
}
