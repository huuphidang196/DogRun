using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Nơi mở các trò chơi trong làng: tạt lon, ô ăn quan, thả diều, nhảy dây, đá bóng.
/// Gọi: MiniGameHub.Open("tat_lon", số_sao => ...).
/// </summary>
public class MiniGameHub : Singleton<MiniGameHub>
{
    private const int FULL_PAY_PLAYS = 5;

    [SerializeField] protected List<UIMiniGame> _Games = new List<UIMiniGame>();
    [Tooltip("Mỗi sao được bao nhiêu xu, chỉ tính vài ván đầu trong ngày")]
    [SerializeField] protected int _PayPerStar = 25;
    [SerializeField] protected int _LatePay = 5;

    public static event Action<string, int> OnPlayed;

    public List<UIMiniGame> Games => this._Games;

    public static void Open(string id, Action<int> onEnd = null)
    {
        UIMiniGame game = Instance != null ? Instance._Games.Find(x => x != null && x.Id == id) : null;

        if (game == null)
        {
            Debug.LogWarning("MiniGameHub: không có trò " + id);
            onEnd?.Invoke(0);
            return;
        }

        game.Open(onEnd);
    }

    /// <summary>Cộng thưởng cho một ván. Trả về số xu được.</summary>
    public virtual int Reward(string id, int score, int stars)
    {
        int old = Life.GetCount(Life.Data.Records, id);
        if (score > old) Life.SetCount(Life.Data.Records, id, score);

        int played = Life.GetToday("game_" + id);
        Life.AddToday("game_" + id);

        int money = stars * (played < FULL_PAY_PLAYS ? this._PayPerStar : this._LatePay) * DayEffects.GamePay;
        if (money > 0) PlayerCtrl.Instance.PlayerWallet.AddMoney(money);
        if (stars >= 2) MemoryBook.Add("mem_" + id, true);

        SeasonPass.AddPoints(stars > 0 ? 1 : 0);
        VillageNews.Report("game");
        OnPlayed?.Invoke(id, stars);
        Life.Save();
        return money;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => OnPlayed = null;
}
