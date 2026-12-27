using System;
using UnityEngine;

/// <summary>
/// Sổ mùa: mỗi quý một sổ, điểm có được từ sao của các việc và trò chơi. Sang quý mới thì đếm lại từ đầu.
/// Ai cũng nhận được dãy quà thường, mua sổ mùa thì nhận thêm dãy dưới.
/// </summary>
public static class SeasonPass
{
    private const string PATH = "SO/Life/SeasonPass";
    private const string PRODUCT_ID = "season_pass";

    public static event Action OnChanged;

    private static SeasonPassSO _Config;
    public static SeasonPassSO Config => _Config != null ? _Config : _Config = Resources.Load<SeasonPassSO>(PATH);

    /// <summary>Sổ mùa mua cho quý nào thì chỉ dùng trong quý đó.</summary>
    public static bool IsPaid => PurchaseStore.Has(PRODUCT_ID + "_" + SeasonCalendar.SeasonPassId);

    public static void MarkPaid()
    {
        PurchaseStore.Add(PRODUCT_ID + "_" + SeasonCalendar.SeasonPassId);
        OnChanged?.Invoke();
    }

    public static int Points
    {
        get
        {
            Refresh();
            return Life.Data.SeasonPoints;
        }
    }

    public static int Tier => Config == null ? 0 : Mathf.Min(Config.Tiers.Count, Points / Mathf.Max(1, Config.PointsPerTier));

    private static void Refresh()
    {
        if (Life.Data.SeasonId == SeasonCalendar.SeasonPassId) return;

        Life.Data.SeasonId = SeasonCalendar.SeasonPassId;
        Life.Data.SeasonPoints = 0;
        Life.Data.SeasonFree.Clear();
        Life.Data.SeasonPaid.Clear();
    }

    public static void AddPoints(int points)
    {
        if (points <= 0) return;

        Refresh();
        int before = Tier;
        Life.Data.SeasonPoints += points;
        OnChanged?.Invoke();
        if (Tier > before) UIToast.ShowKey("season.tier");
    }

    public static bool CanClaim(int tier, bool isPaid)
    {
        if (tier >= Tier || isPaid && !IsPaid) return false;
        return !(isPaid ? Life.Data.SeasonPaid : Life.Data.SeasonFree).Contains(tier);
    }

    public static bool IsClaimed(int tier, bool isPaid) => (isPaid ? Life.Data.SeasonPaid : Life.Data.SeasonFree).Contains(tier);

    public static bool Claim(int tier, bool isPaid)
    {
        if (!CanClaim(tier, isPaid)) return false;

        (isPaid ? Life.Data.SeasonPaid : Life.Data.SeasonFree).Add(tier);
        SeasonPassSO.Gift gift = isPaid ? Config.Tiers[tier].Paid : Config.Tiers[tier].Free;
        PlayerCtrl player = PlayerCtrl.Instance;

        if (gift.Money > 0) player.PlayerWallet.AddMoney(gift.Money);
        if (gift.Item != ItemType.None && gift.Amount > 0) player.PlayerInventory.AddItem(gift.Item, gift.Amount);
        if (!string.IsNullOrEmpty(gift.ShopItemId) && !Life.Data.Owned.Contains(gift.ShopItemId)) Life.Data.Owned.Add(gift.ShopItemId);

        Life.Save();
        OnChanged?.Invoke();
        return true;
    }

    public static bool HasGiftWaiting
    {
        get
        {
            for (int i = 0; i < Tier; i++) if (CanClaim(i, false) || CanClaim(i, true)) return true;
            return false;
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Config = null;
        OnChanged = null;
    }

    // Đăng ký sau khi QuestManager đã xoá danh sách nghe của lần chạy trước
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.BeforeSceneLoad)]
    private static void Listen() => QuestManager.OnFinished += HandleFinished;

    private static void HandleFinished(QuestRun run, int stars) => AddPoints(stars);
}
