using System;
using System.Collections;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Một khu mà chó không đuổi vào: Player bước vào (hoặc tới gần) là chó bỏ cuộc, quay về nhà.
/// </summary>
[Serializable]
public class DogFreeArea
{
    public string Name;
    public Rect Area;
}

public class AreaManager : Singleton<AreaManager>
{
    [Header("Khu chó không đuổi vào (ruộng của Player được tính sẵn)")]
    [Tooltip("VD: khu chợ, bến câu cá. Để trống thì lấy theo vùng mua bán và vùng câu cá có sẵn")]
    [SerializeField] protected List<DogFreeArea> _DogFreeAreas = new List<DogFreeArea>();

    [Tooltip("Player còn cách mép khu chừng này unit là chó đã bỏ cuộc")]
    [SerializeField] protected float _DogGiveUpDistance = 4f;

    private int _CheckedFrame = -1;
    private bool _IsPlayerInDogFreeArea;

    /// <summary>Bật lên thì chó hiền, không đuổi player ở bất cứ đâu.</summary>
    public bool IsPeaceful { get; set; }

    [Header("References")]
    [SerializeField] protected LakeFishingManager _LakeFishingManager;

    public LakeFishingManager LakeFishingManager => _LakeFishingManager;

    [SerializeField] protected MarketAreaManager _MarketAreaManager;

    public MarketAreaManager MarketAreaManager => _MarketAreaManager;
    protected override void LoadComponents()
    {
        base.LoadComponents();

        this.LoadLakeFishingManager();
        this.LoadMarketAreaManager();
    }

    // =========================================================
    // KHU CHÓ KHÔNG ĐUỔI VÀO
    // =========================================================

    /// <summary>
    /// Player đang ở trong hoặc sát chợ, bến câu cá, ruộng của Player. Nhiều chó cùng hỏi nên mỗi frame chỉ tính một lần.
    /// </summary>
    public static bool IsPlayerInDogFreeArea()
    {
        if (Instance == null || PlayerCtrl.Instance == null) return false;

        // Hết cốt truyện: bầy chó đã tiêm phòng và thân với cả làng, không đuổi ai nữa
        // (trừ lúc chúng ngửi thấy món thơm Tí đang đem giao)
        if (Instance.IsPeaceful && !DogHunger.IsActive) return true;

        if (Instance._CheckedFrame != Time.frameCount)
        {
            Instance._CheckedFrame = Time.frameCount;
            Instance._IsPlayerInDogFreeArea = Instance.CheckDogFreeArea(PlayerCtrl.Instance.transform.position);
        }

        return Instance._IsPlayerInDogFreeArea;
    }

    /// <summary>Ngỗng, gà chọi, trâu, ong cũng không vào chợ, ruộng và bến câu. Không phụ thuộc chó đã hiền hay chưa.</summary>
    public static bool IsSafeForAnimals()
    {
        return Instance != null && PlayerCtrl.Instance != null && Instance.CheckDogFreeArea(PlayerCtrl.Instance.transform.position);
    }

    protected virtual bool CheckDogFreeArea(Vector2 position)
    {
        FarmingPlantManager farm = FarmingPlantManager.Instance;

        if (farm != null && farm.CheckNearFarmArea(position, this._DogGiveUpDistance)) return true;

        if (this._DogFreeAreas.Count == 0)
        {
            return this.IsNear(this._MarketAreaManager, position) ||
                   this.IsNear(this._LakeFishingManager, position);
        }

        foreach (DogFreeArea item in this._DogFreeAreas)
        {
            if (this.IsNear(item.Area, position)) return true;
        }

        return false;
    }

    protected virtual bool IsNear(Rect area, Vector2 position)
    {
        Vector2 closest = new Vector2(
            Mathf.Clamp(position.x, area.xMin, area.xMax),
            Mathf.Clamp(position.y, area.yMin, area.yMax)
        );

        return (closest - position).sqrMagnitude <= this._DogGiveUpDistance * this._DogGiveUpDistance;
    }

    protected virtual bool IsNear(Component manager, Vector2 position)
    {
        Collider2D area = manager != null ? manager.GetComponentInChildren<Collider2D>() : null;

        return area != null &&
               (area.ClosestPoint(position) - position).sqrMagnitude <= this._DogGiveUpDistance * this._DogGiveUpDistance;
    }

    // Chọn Area_Manager trong Scene: khung xanh là khu, khung mờ là chỗ chó bắt đầu bỏ cuộc
    protected virtual void OnDrawGizmosSelected()
    {
        foreach (DogFreeArea item in this._DogFreeAreas)
        {
            Gizmos.color = new Color(.2f, .85f, .35f, 1f);
            Gizmos.DrawWireCube(item.Area.center, item.Area.size);

            Gizmos.color = new Color(.2f, .85f, .35f, .35f);
            Gizmos.DrawWireCube(item.Area.center, item.Area.size + Vector2.one * this._DogGiveUpDistance * 2f);
        }
    }

    protected virtual void LoadMarketAreaManager()
    {
        if (this._MarketAreaManager != null) return;

        this._MarketAreaManager = GetComponentInChildren<MarketAreaManager>();
    }

    protected virtual void LoadLakeFishingManager()
    {
        if (this._LakeFishingManager != null) return;

        this._LakeFishingManager = GetComponentInChildren<LakeFishingManager>();
    }
}
