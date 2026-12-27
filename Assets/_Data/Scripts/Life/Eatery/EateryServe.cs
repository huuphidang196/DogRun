using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Bưng bê giờ cơm: khách ngồi vào bàn, hiện món muốn ăn. Tí tới quầy lấy đúng món rồi bưng tới bàn.
/// Khách chờ lâu quá thì bỏ về. Hết giờ mà phục vụ đủ số khách là xong.
/// </summary>
public class EateryServe : Singleton<EateryServe>
{
    [Serializable]
    public class Table
    {
        [Tooltip("Phải mua bàn này mới có. Để trống là có từ đầu")]
        public string RequireId;
        [Tooltip("Chân bàn")]
        public Vector2 Foot;
    }

    protected class Customer
    {
        public Transform Root;
        public SpriteRenderer View;
        public SpriteRenderer Order;
        public SpriteRenderer Face;
        public Transform Bar;
        public DishSO Dish;
        public Vector2 Seat;
        public int Kind;
        public float Patience;
        public float EatTimer;
        public bool IsServed;
    }

    private const int CUSTOMER_KINDS = 6;
    private const float SEAT_GAP = 1.35f;
    private const float EAT_TIME = 3.4f;
    private const float SERVE_DISTANCE = 1.75f;
    private const float PICK_DISTANCE = .85f;

    [SerializeField] protected List<Table> _Tables = new List<Table>();
    [Tooltip("Chỗ lấy từng món trên quầy (tâm Tí khi đứng lấy)")]
    [SerializeField] protected List<Vector2> _DishPoints = new List<Vector2>();
    [SerializeField] protected Sprite _BubbleSprite;
    [SerializeField] protected float _RoundTime = 90f;
    [SerializeField] protected Vector2 _ComeTime = new Vector2(3.2f, 6.5f);
    [SerializeField] protected float _PatienceTime = 24f;

    private readonly List<Customer> _Customers = new List<Customer>();
    private readonly List<GameObject> _Props = new List<GameObject>();
    private List<DishSO> _Dishes;
    private DishSO _Holding;
    private Action<bool> _OnEnd;
    private float _Left;
    private float _ComeTimer;
    private int _Goal;
    private int _Earned;

    /// <summary>Hết một lượt: bao nhiêu khách tới mà không còn chỗ ngồi.</summary>
    public static event Action<int> OnRoundEnded;

    private int _NoSeat;

    public bool IsPlaying { get; private set; }
    public int Served { get; private set; }
    public float TimeLeft => this._Left;
    public int Goal => this._Goal;

    public virtual void Begin(int goal, Action<bool> onEnd)
    {
        this.Clear();
        this._Dishes = Eatery.Instance.Dishes;
        this._OnEnd = onEnd;
        this._Goal = goal;
        this._Left = this._RoundTime;
        this._ComeTimer = .6f;
        this._Earned = 0;
        this.Served = 0;
        this._NoSeat = 0;
        this._Holding = null;
        this.IsPlaying = true;

        for (int i = 0; i < Mathf.Min(this._Dishes.Count, this._DishPoints.Count); i++)
        {
            Vector2 foot = this._DishPoints[i] + Vector2.down * WorldProp.PLAYER_FEET;
            this._Props.Add(WorldProp.Flat("Cho_Lay_Mon", LifeArt.Asset.Ring, foot, 1.5f).transform.parent.gameObject);

            WorldItem item = WorldItem.Create(this._Dishes[i].Icon, foot + Vector2.up * .55f, .95f, true, "Mon_" + this._Dishes[i].Id);
            this._Props.Add(item.gameObject);
        }

        UIToast.ShowKey("serve.start");
        AudioManager.Play(SoundId.BELL_ORDER);
    }

    public virtual void Cancel()
    {
        this.IsPlaying = false;
        this._OnEnd = null;
        this.Clear();
    }

    protected virtual void Clear()
    {
        foreach (Customer customer in this._Customers) if (customer.Root != null) Destroy(customer.Root.gameObject);
        foreach (GameObject prop in this._Props) if (prop != null) Destroy(prop);
        this._Customers.Clear();
        this._Props.Clear();
    }

    protected virtual void Update()
    {
        if (!this.IsPlaying || GamePause.IsPaused) return;

        this._Left -= Time.deltaTime;
        this._ComeTimer -= Time.deltaTime;
        if (this._ComeTimer <= 0f && this._Left > 8f) this.SeatCustomer();

        this.PickDish();
        for (int i = this._Customers.Count - 1; i >= 0; i--) this.TickCustomer(this._Customers[i]);

        if (this._Left > 0f) return;

        bool isGood = this.Served >= this._Goal;
        Action<bool> end = this._OnEnd;
        this.IsPlaying = false;
        this._OnEnd = null;
        QuestManager.Instance.PlayerCarry.Drop();

        if (this._Earned > 0) PlayerCtrl.Instance.PlayerWallet.AddMoney(this._Earned);
        Life.Data.EateryRounds++;
        this.Clear();
        end?.Invoke(isGood);
        OnRoundEnded?.Invoke(this._NoSeat);
    }

    // =========================================================
    // KHÁCH
    // =========================================================

    protected virtual void SeatCustomer()
    {
        this._ComeTimer = UnityEngine.Random.Range(this._ComeTime.x, this._ComeTime.y);

        List<Vector2> seats = new List<Vector2>();
        foreach (Table table in this._Tables)
        {
            if (!string.IsNullOrEmpty(table.RequireId) && !ShopService.IsOwned(table.RequireId)) continue;

            for (int side = -1; side <= 1; side += 2)
            {
                Vector2 seat = table.Foot + new Vector2(SEAT_GAP * side, -.02f);
                if (!this._Customers.Exists(x => x.Seat == seat)) seats.Add(seat);
            }
        }

        if (seats.Count == 0)
        {
            this._NoSeat++;
            return;
        }

        Vector2 place = seats[UnityEngine.Random.Range(0, seats.Count)];
        int kind = UnityEngine.Random.Range(0, CUSTOMER_KINDS);
        for (int i = 0; i < CUSTOMER_KINDS && this._Customers.Exists(x => x.Kind == kind); i++) kind = (kind + 1) % CUSTOMER_KINDS;

        bool isLeft = this._Tables.Exists(x => x.Foot.x > place.x && Mathf.Abs(x.Foot.x - SEAT_GAP - place.x) < .05f && Mathf.Abs(x.Foot.y - place.y) < .1f);
        SpriteRenderer view = WorldProp.Upright("Khach", LifeArt.Sprite("khach_" + kind + "_0"), place, 1.85f);
        Transform root = view.transform.parent;
        Vector3 scale = view.transform.localScale;
        view.transform.localScale = new Vector3(isLeft ? scale.x : -scale.x, scale.y, 1f);

        DishSO dish = this._Dishes[UnityEngine.Random.Range(0, this._Dishes.Count)];
        Customer customer = new Customer { Root = root, View = view, Seat = place, Kind = kind, Dish = dish, Patience = 1f };

        // Bong bóng món muốn ăn trên đầu, kèm thanh kiên nhẫn
        customer.Face = WorldProp.AddSprite(root, "Bong_Bong", this._BubbleSprite, WorldProp.UPRIGHT_LAYER, 60);
        float bubble = 1.5f / Mathf.Max(.01f, this._BubbleSprite.bounds.size.x);
        customer.Face.transform.localScale = Vector3.one * bubble;
        customer.Face.transform.localPosition = new Vector3(isLeft ? -.15f : .15f, 2.75f, 0f);

        customer.Order = WorldProp.AddSprite(root, "Mon", dish.Icon, WorldProp.UPRIGHT_LAYER, 61);
        customer.Order.transform.localScale = Vector3.one * (.72f / Mathf.Max(.01f, dish.Icon.bounds.size.x));
        customer.Order.transform.localPosition = customer.Face.transform.localPosition + new Vector3(0f, .12f, 0f);

        SpriteRenderer bar = WorldProp.AddSprite(root, "Kien_Nhan", LifeArt.Asset.Glow, WorldProp.UPRIGHT_LAYER, 61);
        bar.sprite = LifeArt.Sprite("ui_tim");
        customer.Bar = bar.transform;
        customer.Bar.localPosition = customer.Face.transform.localPosition + new Vector3(.62f, .5f, 0f);

        this._Customers.Add(customer);
        PuffFx.Play(place + Vector2.up * 1f, "ui_sao", .26f);
        AudioManager.Play(SoundId.BELL_ORDER, .7f);
    }

    protected virtual void TickCustomer(Customer customer)
    {
        if (customer.IsServed)
        {
            customer.EatTimer -= Time.deltaTime;
            if (customer.EatTimer <= 0f) this.Leave(customer);
            return;
        }

        float patience = this._PatienceTime * (ShopService.IsOwned("eat_fan") ? 1.25f : 1f);
        customer.Patience -= Time.deltaTime / patience;

        // Trái tim nhỏ dần, sắp hết kiên nhẫn thì đập nhanh
        float beat = customer.Patience < .3f ? 1f + .22f * Mathf.Sin(Time.time * 16f) : 1f;
        customer.Bar.localScale = Vector3.one * Mathf.Lerp(.12f, .3f, customer.Patience) * beat;

        if (customer.Patience <= 0f)
        {
            SpeechBubble.Say(PlayerCtrl.Instance.transform, 1.8f, LanguageManager.Get("serve.left"), 1.6f);
            AudioManager.Play(SoundId.UI_ERROR, .7f);
            this.Leave(customer);
            return;
        }

        if (this._Holding == null || Vector2.Distance(WorldProp.PlayerFoot, customer.Seat) > SERVE_DISTANCE) return;
        if (this._Holding != customer.Dish) return;

        this.ServeTo(customer);
    }

    protected virtual void ServeTo(Customer customer)
    {
        bool isHome = Eatery.Instance.UseStock();
        float tip = .7f + .6f * customer.Patience;
        this._Earned += Mathf.RoundToInt(customer.Dish.Price * tip * Eatery.PayFactor * (isHome ? 1.3f : 1f));

        customer.IsServed = true;
        customer.EatTimer = EAT_TIME;
        customer.View.sprite = LifeArt.Sprite("khach_" + customer.Kind + "_1");
        customer.Face.enabled = false;
        customer.Order.enabled = false;
        customer.Bar.gameObject.SetActive(false);

        this._Holding = null;
        this.Served++;
        QuestManager.Instance.PlayerCarry.Drop();
        PuffFx.Play(customer.Seat + Vector2.up * 1.8f, "ui_tim", .36f);
        AudioManager.Play(SoundId.COIN);
        Objective.Notify();
    }

    protected virtual void Leave(Customer customer)
    {
        this._Customers.Remove(customer);
        PuffFx.Play(customer.Seat + Vector2.up * .8f, "lon_bui", .5f);
        Destroy(customer.Root.gameObject);
    }

    // =========================================================
    // QUẦY MÓN
    // =========================================================

    protected virtual void PickDish()
    {
        for (int i = 0; i < Mathf.Min(this._Dishes.Count, this._DishPoints.Count); i++)
        {
            if (this._Holding == this._Dishes[i] || Vector2.Distance(WorldProp.PlayerPosition, this._DishPoints[i]) > PICK_DISTANCE) continue;

            this._Holding = this._Dishes[i];
            QuestManager.Instance.PlayerCarry.Carry(this._Holding.Icon, .85f, .95f);
            AudioManager.Play(SoundId.PLACE);
            return;
        }
    }

    /// <summary>Mũi tên: tay không thì chỉ quầy có món khách đang chờ lâu nhất, đang bưng thì chỉ tới khách gọi món đó.</summary>
    public virtual bool TryGetTarget(out Vector2 position)
    {
        position = Vector2.zero;
        Customer best = null;

        foreach (Customer customer in this._Customers)
        {
            if (customer.IsServed || this._Holding != null && customer.Dish != this._Holding) continue;
            if (best == null || customer.Patience < best.Patience) best = customer;
        }

        if (best == null) return false;
        if (this._Holding != null) position = best.Seat + Vector2.up * WorldProp.PLAYER_FEET;
        else position = this._DishPoints[Mathf.Clamp(this._Dishes.IndexOf(best.Dish), 0, this._DishPoints.Count - 1)];
        return true;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnRoundEnded = null;

    protected virtual void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        foreach (Table table in this._Tables) Gizmos.DrawWireCube(table.Foot + Vector2.up * .5f, new Vector3(2.7f, 1f));
        Gizmos.color = Color.yellow;
        foreach (Vector2 point in this._DishPoints) Gizmos.DrawWireSphere(point, .5f);
    }
}
