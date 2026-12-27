using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Một nhiệm vụ: ai mất món gì, món đó nằm đâu trong sân nhà ông Bảy, những con chó nào canh.
/// Muốn thêm nhiệm vụ thì tạo thêm một SO trong Resources/SO/Mission, thứ tự chơi theo tên file.
/// </summary>
[CreateAssetMenu(fileName = "Mission", menuName = "SO/Mission/Mission")]
public class MissionSO : ScriptableObject
{
    [Header("Món đồ")]
    public string Id;
    [Tooltip("Key trong LanguageConfigSO")]
    public string ItemNameKey;
    public Sprite ItemSprite;
    [Tooltip("Món đồ cao bao nhiêu unit khi nằm trong sân")]
    public float ItemHeight = 1f;
    public Vector2 ItemPosition;

    [Header("Chủ món đồ")]
    public string OwnerNameKey;
    public Sprite OwnerPortrait;
    public Vector2 OwnerPosition;
    [Tooltip("Lại gần chừng này thì bắt chuyện")]
    public float TalkRadius = 3.2f;
    [Tooltip("Vào game là nói chuyện ngay, không cần chạy tới gặp (nhiệm vụ đầu tiên)")]
    public bool IsAutoIntro;

    [Header("Lời thoại")]
    public List<MissionLine> Intro = new List<MissionLine>();
    public List<MissionLine> Outro = new List<MissionLine>();

    [Header("Chó canh")]
    public List<MissionGuard> Guards = new List<MissionGuard>();

    [Header("Độ khó (nhân vào số trong SO của từng con chó, 1 = giữ nguyên)")]
    [Tooltip("Tốc độ đuổi của cả bầy")]
    [Range(0.6f, 1.3f)] public float DogSpeedScale = 1f;
    [Tooltip("Chó chịu đuổi ra xa sân bao nhiêu")]
    [Range(0.2f, 2f)] public float LeashScale = 1f;
    [Tooltip("Lúc cầm món đồ lên, chó đứng trong khoảng này biết ngay và lao tới. 0 = cả bầy đều biết")]
    public float TheftAlertRange = 0f;
    [Tooltip("Nhiều nhất bao nhiêu con được vồ cùng lúc, các con khác chạy kèm chờ lượt. 0 = không giới hạn")]
    public int MaxAttackers = 0;
    [Tooltip("Một con vồ xong thì ít nhất chừng này giây sau con khác mới được vồ. Càng dài càng dễ thoát")]
    public float AttackInterval = 0.8f;

    [Header("Phần thưởng")]
    public int RewardMoney;
    public int RewardSlipper;
    public int RewardBanana;
}

[Serializable]
public class MissionLine
{
    public string SpeakerKey;
    public Sprite Portrait;
    [Tooltip("Người chơi nói: hình nằm bên phải")]
    public bool IsPlayer;
    public string TextKey;
}

[Serializable]
public class MissionGuard
{
    public DogType Type;
    [Tooltip("Đi tuần quanh điểm này")]
    public Vector2 Center;
    [Tooltip("Bán kính đi tuần. 0 = đi khắp sân")]
    public float Radius;
}
