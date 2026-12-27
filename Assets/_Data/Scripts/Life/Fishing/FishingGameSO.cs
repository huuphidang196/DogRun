using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Luật câu cá bản mới: phao nhấp giả, giật đúng lúc, cá to phải giằng co.
/// Thời gian chờ vẫn lấy từ FishingConfigSO. LakeFishingManager để trống ô này thì câu tự động như bản cũ.
/// </summary>
[CreateAssetMenu(fileName = "FishingGame", menuName = "SO/Life/Fishing Game")]
public class FishingGameSO : ScriptableObject
{
    public List<FishSO> Fishes = new List<FishSO>();

    [Tooltip("Nhân với thời gian chờ trong FishingConfigSO. Bản này phải tự canh phao nên chờ ngắn hơn bản câu tự động")]
    public float WaitScale = .7f;

    [Header("Gặp cá gì")]
    [Range(0f, 1f)] public float BigChance = .3f;
    [Range(0f, 1f)] public float RareChance = .01f;

    [Header("Mồi câu siêu đỉnh")]
    [Tooltip("Mỗi gói dùng được bao nhiêu lượt")]
    public int BaitCasts = 5;
    [Tooltip("Có mồi thì thời gian chờ còn bao nhiêu phần")]
    public float BaitWaitScale = .5f;
    [Range(0f, 1f)] public float BaitRareChance = .05f;

    [Header("Giật cần")]
    [Tooltip("Phao nhấp giả bao nhiêu lần trước khi cá cắn thật")]
    public Vector2Int Nibbles = new Vector2Int(1, 3);
    public float NibbleTime = .5f;
    public Vector2 NibbleGap = new Vector2(.9f, 1.9f);
    [Tooltip("Phao chìm hẳn, phải bấm trong chừng này giây")]
    public float BiteTime = 1.25f;
    [Tooltip("Giật sớm hoặc giật trễ thì chờ thêm chừng này giây, không phải chờ lại từ đầu")]
    public Vector2 RetryWait = new Vector2(4f, 8f);

    [Header("Giằng co với cá to")]
    [Tooltip("Giữ nút lúc cá mệt: mỗi giây kéo được chừng này phần")]
    public float HaulSpeed = .24f;
    [Tooltip("Không giữ nút thì cá kéo lại chừng này phần mỗi giây")]
    public float SlipSpeed = .05f;
    public Vector2 TiredTime = new Vector2(1.1f, 2f);
    public Vector2 StruggleTime = new Vector2(.8f, 1.5f);
    [Tooltip("Giữ nút lúc cá giãy: dây căng thêm mỗi giây (cần tre)")]
    public float StrainSpeed = 1.55f;
    [Tooltip("Giữ nút lúc cá mệt dây cũng căng nhẹ (cần tre)")]
    public float HoldStrain = .16f;
    [Tooltip("Thả nút thì dây chùng lại mỗi giây")]
    public float RelaxSpeed = .55f;
    [Tooltip("Cần siêu cấp: dây căng chậm lại còn chừng này phần và không bao giờ đứt")]
    public float SuperRodScale = .45f;
}
