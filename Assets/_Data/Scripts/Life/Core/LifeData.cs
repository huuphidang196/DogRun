using System;
using System.Collections.Generic;

/// <summary>
/// Phần lưu của đời sống trong làng: việc đã làm, kỷ niệm, đồ đã mua, bạn bè, quán của mẹ.
/// Đồ mua bằng tiền thật KHÔNG nằm ở đây mà ở PurchaseStore, để bấm Chơi mới không bị mất.
/// </summary>
[Serializable]
public class LifeData
{
    // Việc làng
    public List<QuestRecord> Quests = new List<QuestRecord>();
    public List<string> BoardIds = new List<string>();
    public int BoardDay = -1;
    public int BoardSeed;
    public int JobCount;

    // Sổ kỷ niệm: theo thứ tự nhặt được, quá số chỗ dán thì nằm trong hộp bánh quy
    public List<string> Memories = new List<string>();

    // Đồ mua bằng xu, món đang dùng
    public List<string> Owned = new List<string>();
    public List<string> Hidden = new List<string>();
    public string Outfit = "";
    public string Slipper = "";
    public string Companion = "";

    // Bạn bè trong làng
    public List<FriendRecord> Friends = new List<FriendRecord>();
    public List<string> Heard = new List<string>();

    // Câu cá
    public int BaitCasts;
    public List<CountRecord> Fish = new List<CountRecord>();

    // Quán của mẹ
    public int EateryStock;
    public int EateryRounds;

    // Trò chơi: kỷ lục
    public List<CountRecord> Records = new List<CountRecord>();

    // Sổ mùa
    public string SeasonId = "";
    public int SeasonPoints;
    public List<int> SeasonFree = new List<int>();
    public List<int> SeasonPaid = new List<int>();

    // Lời mời và quảng cáo trong ngày (theo ngày thật)
    public string OfferDate = "";
    public List<CountRecord> Offers = new List<CountRecord>();
}

[Serializable]
public class QuestRecord
{
    public string Id;
    public int Stars;
    public int Count;
}

[Serializable]
public class FriendRecord
{
    public string Id;
    public int Helps;
    public bool HasGift;
}

[Serializable]
public class CountRecord
{
    public string Id;
    public int Count;
}
