using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Quán của mẹ: gom nguyên liệu, nhận đơn giao hàng, phụ bưng bê, và hiện các món nâng cấp đã mua.
/// Mẹ nấu, Tí chỉ bưng và giao.
/// </summary>
public class Eatery : Singleton<Eatery>
{
    [Serializable]
    public class Upgrade
    {
        [Tooltip("Id trong cửa hàng")]
        public string Id;
        public GameObject View;
    }

    private const string DISH_PATH = "SO/Life/Dish";
    private const int MAX_STOCK = 30;

    [SerializeField] protected Interactable _Mother;
    [SerializeField] protected UIEateryPanel _Panel;
    [SerializeField] protected List<Upgrade> _Upgrades = new List<Upgrade>();
    [Tooltip("Chỗ Tí đứng nhận món")]
    [SerializeField] protected Vector2 _PickPoint = new Vector2(18f, 69.6f);
    [Tooltip("Việc bưng bê (QuestSO)")]
    [SerializeField] protected string _ServeQuestId = "eat_serve";

    [Header("Giao hàng")]
    [SerializeField] protected float _SecondsPerUnit = .235f;
    [SerializeField] protected float _ExtraSeconds = 16f;
    [SerializeField] protected int _BasePay = 90;
    [SerializeField] protected float _PayPerUnit = .9f;
    [Tooltip("Có nguyên liệu Tí đem về thì được trả thêm chừng này phần")]
    [SerializeField] protected float _StockBonus = .5f;

    private List<DishSO> _Dishes;

    public Vector2 PickPoint => this._PickPoint;
    public int Stock => Life.Data.EateryStock;

    public List<DishSO> Dishes
    {
        get
        {
            if (this._Dishes == null)
            {
                this._Dishes = new List<DishSO>(Resources.LoadAll<DishSO>(DISH_PATH));
                this._Dishes.Sort((a, b) => a.Order.CompareTo(b.Order));
            }

            return this._Dishes.FindAll(x => string.IsNullOrEmpty(x.RequireId) || ShopService.IsOwned(x.RequireId));
        }
    }

    /// <summary>Có tủ kính và tivi thì khách trả hậu hơn.</summary>
    public static float PayFactor => 1f + (ShopService.IsOwned("eat_cabinet") ? .1f : 0f) + (ShopService.IsOwned("eat_tv") ? .15f : 0f);

    public bool IsOpen => MissionManager.Instance == null || !MissionManager.Instance.IsRunning || MissionManager.Instance.Index >= 1 || MissionManager.Instance.Phase >= MissionPhase.Finale;

    protected override void OnEnable()
    {
        base.OnEnable();
        this._Mother.OnUsed += this.OpenPanel;
        this._Mother.Condition = () => !QuestManager.IsRunning || QuestManager.Instance.Run.StepIndex == 0;
        ShopService.OnBought += this.HandleBought;
    }

    protected override void OnDisable()
    {
        base.OnDisable();
        this._Mother.OnUsed -= this.OpenPanel;
        ShopService.OnBought -= this.HandleBought;
    }

    protected override void Start()
    {
        base.Start();
        this.RefreshUpgrades();
    }

    protected virtual void HandleBought(ShopItemSO item)
    {
        if (item.Tab == ShopTab.Eatery) this.RefreshUpgrades();
    }

    protected virtual void RefreshUpgrades()
    {
        foreach (Upgrade upgrade in this._Upgrades)
            if (upgrade.View != null) upgrade.View.SetActive(string.IsNullOrEmpty(upgrade.Id) || ShopService.IsOwned(upgrade.Id));
    }

    protected virtual void OpenPanel() => this._Panel.Show();

    // =========================================================
    // NGUYÊN LIỆU
    // =========================================================

    /// <summary>Trong túi có đủ nấu bao nhiêu phần nữa.</summary>
    public virtual int CountIngredients()
    {
        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        int portions = 0;
        List<ItemType> counted = new List<ItemType>();

        foreach (DishSO dish in this.Dishes)
        {
            if (counted.Contains(dish.Ingredient)) continue;
            counted.Add(dish.Ingredient);
            portions += inventory.GetAmount(dish.Ingredient) / Mathf.Max(1, dish.IngredientCount);
        }

        return Mathf.Min(portions, MAX_STOCK - this.Stock);
    }

    /// <summary>Đưa hết nguyên liệu hợp cho mẹ, mỗi phần được trả ít xu ngay.</summary>
    public virtual int GiveIngredients()
    {
        PlayerInventory inventory = PlayerCtrl.Instance.PlayerInventory;
        int given = 0;

        foreach (DishSO dish in this.Dishes)
        {
            while (this.Stock + given < MAX_STOCK && inventory.GetAmount(dish.Ingredient) >= dish.IngredientCount)
            {
                inventory.RemoveItem(dish.Ingredient, dish.IngredientCount);
                given++;
            }
        }

        Life.Data.EateryStock += given;
        if (given > 0) Life.Save();
        return given;
    }

    /// <summary>Lấy một phần nguyên liệu đã đem về. Hết thì mẹ dùng đồ của quán.</summary>
    public virtual bool UseStock()
    {
        if (Life.Data.EateryStock <= 0) return false;
        Life.Data.EateryStock--;
        return true;
    }

    // =========================================================
    // GIAO HÀNG, BƯNG BÊ
    // =========================================================

    public virtual bool StartDelivery()
    {
        ChapterManager.Suspend();
        QuestSO quest = this.CreateDelivery();
        return quest != null && QuestManager.Instance.Begin(quest);
    }

    public virtual QuestSO CreateDelivery()
    {
        QuestPlacesSO places = Resources.Load<QuestPlacesSO>("SO/Life/QuestPlaces");
        List<DishSO> dishes = this.Dishes;
        if (places == null || dishes.Count == 0) return null;

        List<QuestPlacesSO.Person> people = places.People.FindAll(x => Vector2.Distance(x.Position, this._PickPoint) > 25f);
        QuestPlacesSO.Person person = people[UnityEngine.Random.Range(0, people.Count)];
        DishSO dish = dishes[UnityEngine.Random.Range(0, dishes.Count)];

        float distance = Vector2.Distance(person.Position, this._PickPoint);
        float pay = (this._BasePay + distance * this._PayPerUnit) * PayFactor * (this.UseStock() ? 1f + this._StockBonus : 1f);

        QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();
        quest.name = quest.Id = "eat_deliver";
        quest.Group = QuestGroup.Order;
        quest.IsRepeatable = true;
        quest.TitleKey = "eat.deliver.title";
        quest.Icon = dish.Icon;
        quest.GiverKey = "npc.me";
        quest.RewardMoney = Mathf.RoundToInt(pay / 5f) * 5;
        quest.StarTime = distance * this._SecondsPerUnit * .85f + 8f;
        quest.MemoryId = "mem_deliver";

        string text = string.Format(LanguageManager.Get("eat.deliver.do"), LanguageManager.Get(dish.NameKey), LanguageManager.Get(person.NameKey));
        quest.Steps.Add(new QuestStep
        {
            Type = QuestStepType.Reach, TextKey = "eat.deliver.pick", Position = this._PickPoint, Radius = 2.2f, Sprite = dish.Icon
        });
        quest.Steps.Add(new QuestStep
        {
            Type = QuestStepType.Deliver, TextKey = text, Position = person.Position, Radius = person.TalkRadius, Sprite = dish.Icon, Height = .85f,
            IsHot = true, IsSmell = true, Time = distance * this._SecondsPerUnit * 1.45f + this._ExtraSeconds, RetryFrom = 0,
            Lines = new List<MissionLine> { new MissionLine { SpeakerKey = person.NameKey, Portrait = person.Portrait, TextKey = "eat.thanks." + UnityEngine.Random.Range(1, 5) } }
        });

        return quest;
    }

    public virtual bool StartServe()
    {
        ChapterManager.Suspend();
        return QuestManager.Instance.Begin(QuestManager.Instance.Find(this._ServeQuestId));
    }
}
