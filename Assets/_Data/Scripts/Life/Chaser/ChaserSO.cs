using UnityEngine;

public enum ChaserKind
{
    Goose = 0,      // cả đàn chạy thành hàng, không sợ dép
    Cock = 1,       // chạy nhanh từng đoạn ngắn rồi thở, nhảy đá
    Buffalo = 2,    // húc thẳng rất nhanh, rẽ gấp thì né được
    Bee = 3         // bám hoài không bỏ, ra chỗ có nước mới thoát
}

/// <summary>
/// Thông số của một loại con vật rượt đuổi. Tí chạy 8 unit/giây, ôm đồ thì còn khoảng 6,9.
/// </summary>
[CreateAssetMenu(fileName = "Chaser", menuName = "SO/Life/Chaser")]
public class ChaserSO : ScriptableObject
{
    public string Id;
    public ChaserKind Kind;
    public ActorSO Actor;

    [Header("Đi lại")]
    public float WalkSpeed = 1.3f;
    public float RunSpeed = 6.7f;

    [Header("Đuổi")]
    [Tooltip("Thấy Tí trong khoảng này thì đuổi (chưa bị chọc)")]
    public float SightRange = 6f;
    [Tooltip("Tới gần chừng này là mổ, đá, húc trúng")]
    public float CatchRange = 1.05f;
    [Tooltip("Tí chạy xa nhà của nó quá chừng này thì thôi đuổi")]
    public float GiveUpRange = 26f;

    [Header("Chạy từng đoạn (gà chọi)")]
    public float BurstTime = 2.4f;
    public float RestTime = 1.7f;

    [Header("Húc thẳng (trâu)")]
    public float ChargeWindup = .85f;
    public float ChargeSpeed = 12.5f;
    public float ChargeDistance = 15f;
    public float DizzyTime = 3f;

    [Header("Ném dép")]
    public bool IsSlipperWorks;
    public float StunTime = 2.5f;

    [Header("Bị bắt")]
    [Tooltip("Key câu báo khi Tí bị nó bắt trúng")]
    public string CatchKey;
    [Tooltip("Rơi bao nhiêu xu khi không làm việc gì")]
    public int LoseMoney = 10;
    public float SlowFactor = .6f;
    public float SlowTime = 1.2f;

    [Header("Tiếng")]
    public string Voice;
}
