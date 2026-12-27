using System;
using System.Collections.Generic;
using UnityEngine;

public enum QuestGroup
{
    Chapter = 0,    // Chương 2: Chờ bố về, làm theo thứ tự
    Dog = 1,        // chuyện của từng con chó
    Mischief = 2,   // việc nghịch
    Help = 3,       // việc giúp
    Contest = 4,    // thi thố
    Festival = 5,   // lễ hội
    Order = 6,      // khách của quán đặt món
    Random = 7      // việc sinh tự động
}

public enum QuestStepType
{
    Talk = 0,       // tới gặp ai đó rồi nói chuyện
    Reach = 1,      // tới một chỗ (Time > 0: phải tới kịp giờ)
    Pick = 2,       // nhặt món đồ rồi ôm theo, có thể có con vật canh
    Deliver = 3,    // ôm món đồ tới một chỗ: có thể nguội, sánh nước, bị chó ngửi thấy
    Collect = 4,    // gom đủ Count món nằm rải rác
    Catch = 5,      // bắt đủ Count con đang chạy
    Herd = 6,       // lùa đàn về một chỗ
    Escort = 7,     // dẫn người đi cùng
    Hit = 8,        // ném dép trúng đủ Count mục tiêu
    Guard = 9,      // giữ một chỗ trong Time giây
    Race = 10,      // chạy đua qua các mốc
    Fish = 11,      // câu đủ Count con
    Give = 12,      // đem đủ nông sản, cá trong túi tới cho
    Serve = 13,     // bưng bê ở quán của mẹ
    Sneak = 14,     // đi rón rén, ồn quá là hỏng
    Avoid = 15,     // né ánh mắt một người đang đi lại
    Trail = 16,     // lần theo dấu chân
    Follow = 17,    // đi theo ai đó, đừng để lạc
    Place = 18,     // đặt món đồ vào đủ các chỗ
    MiniGame = 19,  // chơi một trò, đủ Count điểm
    Wait = 20,      // nấp chờ Time giây
    Shuttle = 21,   // bưng từng món từ Points[0] tới các điểm còn lại, mỗi chuyến một món
    Listen = 22,    // tìm con vật đang kêu, mũi tên chỉ hiện theo tiếng kêu
    Dig = 23,       // đào ở các điểm Points
    Duel = 24,      // chọi dế: bấm nút nhanh để đẩy lui đối thủ
    Crowd = 25,     // chạy tới một chỗ, cả bọn (Actor) chạy theo sau
    Parade = 26     // đi qua lần lượt các điểm Points, cả bọn (Actor) theo sau, mỗi đứa cầm một món Sprite
}

/// <summary>Con vật canh món đồ của một bước.</summary>
[Serializable]
public class QuestGuard
{
    [Tooltip("Id trong ChaserSO: ngong, ga_choi, trau, ong, cho")]
    public string Chaser;
    public int Count = 1;
    public Vector2 Position;
    [Tooltip("Đi quanh chỗ này bao xa")]
    public float Radius = 3f;
}

/// <summary>Người, con vật hay đồ vật bày thêm trong một bước cho đúng chuyện: con chó nằm giữ lá thư, bố đứng ở sân ga...</summary>
[Serializable]
public class QuestProp
{
    [Tooltip("Id nhân vật trong LifeArt. Để trống thì dùng Sprite")]
    public string Actor;
    public Sprite Sprite;
    public float Height = 1f;
    [Tooltip("Chân của người hay đồ vật (thấp hơn tâm Tí .9)")]
    public Vector2 Foot;
    public bool IsFlip;
    [Tooltip("Ở lại tới khi xong cả việc")]
    public bool IsStay;
    [Tooltip("Giữ một dáng riêng (khung thứ mấy trong Special của ActorSO): ngồi, reo mừng. -1 là đứng bình thường")]
    public int Pose = -1;
}

[Serializable]
public class QuestStep
{
    public QuestStepType Type;
    [Tooltip("Key dòng chữ trên thanh mục tiêu")]
    public string TextKey;
    public Vector2 Position;
    public float Radius = 2.6f;
    public List<Vector2> Points = new List<Vector2>();

    [Header("Món đồ hoặc con vật")]
    public Sprite Sprite;
    public List<Sprite> Sprites = new List<Sprite>();
    public float Height = 1f;
    [Tooltip("Id nhân vật, con vật hoặc tên trò chơi")]
    public string Actor;
    public ItemType Item;
    public int Count = 1;

    [Header("Thử thách")]
    [Tooltip("Số giây được phép. 0 = không giới hạn")]
    public float Time;
    [Tooltip("Món nóng: hết Time thì nguội")]
    public bool IsHot;
    [Tooltip("Xô nước: chạy là sánh mất")]
    public bool IsSpill;
    [Tooltip("Chó ngửi thấy mùi thơm là chạy theo")]
    public bool IsSmell;
    [Tooltip("Món nặng: chạy chậm")]
    public bool IsHeavy;
    [Tooltip("Chân món đồ nằm ở đây thay vì ngay dưới chân Tí: sen dưới nước, thuyền thả xuống suối. Cùng thứ tự với Points, để trống thì nằm dưới chân")]
    public List<Vector2> ItemFeet = new List<Vector2>();
    [Tooltip("Món vừa đặt trôi theo hướng này, unit mỗi giây. (0,0) là nằm yên")]
    public Vector2 Drift;
    [Tooltip("Vật cầm trên tay có toả sáng ban đêm (đèn ông sao)")]
    public bool IsLamp;
    [Tooltip("Bắn pháo hoa phía xa suốt bước này")]
    public bool IsFireworks;
    [Tooltip("Trời mưa từ bước này tới hết việc")]
    public bool IsRain;
    [Tooltip("Cho sẵn chừng này chiếc dép khi bắt đầu bước")]
    public int GiveSlippers;
    [Tooltip("Vào bước này thì trời chuyển nhanh tới giờ này (19 = tối). 0 = giữ nguyên giờ")]
    public float Hour;
    [Tooltip("Tên tiếng (SoundId) dùng riêng cho bước: tiếng chó con, tiếng mõ trâu")]
    public string Sound;
    public List<QuestGuard> Guards = new List<QuestGuard>();
    public List<QuestProp> Props = new List<QuestProp>();

    [Header("Lời thoại khi xong bước")]
    public List<MissionLine> Lines = new List<MissionLine>();

    [Tooltip("Hỏng thì làm lại từ bước nào. -1 = chính bước này")]
    public int RetryFrom = -1;
}

/// <summary>
/// Một việc trong làng. Nhiệm vụ chương 2, chuyện của chó, việc trên bảng tin đều dùng chung kiểu này.
/// Muốn thêm việc thì tạo thêm SO trong Resources/SO/Quest, bảng tin tự nhận.
/// </summary>
[CreateAssetMenu(fileName = "Quest", menuName = "SO/Life/Quest")]
public class QuestSO : ScriptableObject
{
    public string Id;
    public QuestGroup Group;
    [Tooltip("Thứ tự trong nhóm (chương 2 chơi theo thứ tự này)")]
    public int Order;
    public string TitleKey;
    [Tooltip("Một câu mô tả trên bảng tin")]
    public string NoteKey;
    public Sprite Icon;

    [Header("Người nhờ")]
    public string GiverKey;
    public Sprite GiverPortrait;

    [Header("Khi nào làm được")]
    [Tooltip("Phải xong việc này trước")]
    public string RequireId;
    [Tooltip("Chỉ có trong khoảng giờ này của làng, 0..24. Hai số bằng nhau là lúc nào cũng được")]
    public Vector2 Hours;
    [Tooltip("Chỉ có vào mùa này: tet, trungthu, he, gat, mua (xem SeasonCalendar) hoặc Id ngày lễ trong SO/Life/Holiday. Để trống là quanh năm")]
    public string Season;
    public bool IsRepeatable;

    public List<QuestStep> Steps = new List<QuestStep>();

    [Header("Ba sao: làm xong, không bị bắt, xong trong StarTime giây")]
    public float StarTime = 120f;

    [Header("Phần thưởng")]
    public int RewardMoney = 150;
    public int RewardSlipper;
    public int RewardBanana;
    public int RewardBait;
    [Tooltip("Kỷ niệm dán vào sổ khi làm xong lần đầu")]
    public string MemoryId;
    [Tooltip("Chữ của lá thư bố gửi, hiện khi làm xong. Để trống là không có thư")]
    public string LetterKey;
    [Tooltip("Món trong cửa hàng được tặng khi làm xong lần đầu (Id trong ShopItemSO)")]
    public string RewardItemId;
    [Tooltip("Bức tranh lớn hiện khi làm xong, kèm tên và lời kể. Để trống là không có")]
    public Sprite Picture;
    public string PictureTitleKey;
    public string PictureTextKey;

    public bool IsOpenNow
    {
        get
        {
            if (!string.IsNullOrEmpty(this.RequireId) && !Life.IsQuestDone(this.RequireId)) return false;
            if (!string.IsNullOrEmpty(this.Season) && !SeasonCalendar.IsNow(this.Season)) return false;
            if (Mathf.Approximately(this.Hours.x, this.Hours.y) || GameClock.Instance == null) return true;

            float hour = GameClock.Instance.Hour + GameClock.Instance.Minute / 60f;
            return this.Hours.x < this.Hours.y
                ? hour >= this.Hours.x && hour < this.Hours.y
                : hour >= this.Hours.x || hour < this.Hours.y;
        }
    }
}
