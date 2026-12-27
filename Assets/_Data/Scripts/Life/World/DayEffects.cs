using UnityEngine;

/// <summary>
/// Giờ trong làng làm việc chơi khác đi: sáng chợ rẻ hơn, trưa bầy chó lim dim, chiều các trò chơi thưởng gấp đôi.
/// Chỉ có tác dụng ở cảnh có DayLight, số chỉnh ở đó. Cảnh cũ giữ nguyên như trước.
/// </summary>
public static class DayEffects
{
    private static bool Is(DayPeriod period) => DayLight.Instance != null && DayPeriods.Now == period;

    public static float MarketPrice => Is(DayPeriod.Morning) ? DayLight.Instance.MorningMarketPrice : 1f;
    public static float DogSense => Is(DayPeriod.Noon) ? DayLight.Instance.NoonDogSense : 1f;
    public static int GamePay => Is(DayPeriod.Afternoon) ? DayLight.Instance.AfternoonGamePay : 1;

    /// <summary>Giá mua ở chợ lúc này.</summary>
    public static int GetBuyPrice(ItemExchangeDataSO item) =>
        item.BuyPrice <= 0 ? item.BuyPrice : Mathf.Max(1, Mathf.RoundToInt(item.BuyPrice * MarketPrice));
}
