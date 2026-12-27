using System;
using System.Collections.Generic;

/// <summary>
/// Toàn bộ những gì được lưu lại giữa hai lần chơi.
/// </summary>
[Serializable]
public class SaveData
{
    public int Version = 1;

    public int MissionIndex;
    public int MissionPhase;

    public int Money;
    public List<ItemSave> Items = new List<ItemSave>();
    public List<PlotSave> Plots = new List<PlotSave>();

    public bool HasPosition;
    public float X;
    public float Y;

    // Giờ trong làng (số phút từ 0:00 ngày đầu tiên). -1 = file lưu cũ chưa có, bắt đầu lại từ 8:00
    public float ClockMinutes = -1f;

    public int BittenCount;
    public float PlayTime;

    // Đời sống trong làng: việc vặt, sổ kỷ niệm, quán của mẹ... File lưu cũ chưa có thì bắt đầu trống
    public LifeData Life = new LifeData();
}

[Serializable]
public class ItemSave
{
    public string Type;     // tên trong ItemType, để sau này thêm món mới vào giữa enum cũng không lệch
    public int Amount;
}

[Serializable]
public class PlotSave
{
    public int X;
    public int Y;
    public int State;
    public string Crop;
    public int Stage;
    public float Timer;
}
