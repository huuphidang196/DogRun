using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Cửa chung để đọc và sửa dữ liệu đời sống trong làng.
/// Sửa xong thì gọi Life.Changed() để giao diện cập nhật, việc quan trọng thì gọi Life.Save().
/// </summary>
public static class Life
{
    private static LifeData _Empty;

    public static event Action OnChanged;

    public static LifeData Data
    {
        get
        {
            if (GameSaver.Instance != null && GameSaver.Instance.Data != null)
            {
                if (GameSaver.Instance.Data.Life == null) GameSaver.Instance.Data.Life = new LifeData();
                return GameSaver.Instance.Data.Life;
            }

            return _Empty ?? (_Empty = new LifeData());
        }
    }

    public static void Changed() => OnChanged?.Invoke();

    public static void Save()
    {
        Changed();
        if (GameSaver.Instance != null) GameSaver.Instance.SaveNow();
    }

    // =========================================================
    // VIỆC ĐÃ LÀM
    // =========================================================

    public static QuestRecord GetQuest(string id) => Data.Quests.Find(x => x.Id == id);
    public static bool IsQuestDone(string id) => !string.IsNullOrEmpty(id) && GetQuest(id) != null;

    public static void RecordQuest(string id, int stars)
    {
        QuestRecord record = GetQuest(id);

        if (record == null)
        {
            record = new QuestRecord { Id = id };
            Data.Quests.Add(record);
        }

        record.Count++;
        record.Stars = Mathf.Max(record.Stars, stars);
    }

    // =========================================================
    // SỐ ĐẾM
    // =========================================================

    public static int GetCount(List<CountRecord> list, string id)
    {
        CountRecord record = list.Find(x => x.Id == id);
        return record != null ? record.Count : 0;
    }

    public static void SetCount(List<CountRecord> list, string id, int count)
    {
        CountRecord record = list.Find(x => x.Id == id);

        if (record == null)
        {
            record = new CountRecord { Id = id };
            list.Add(record);
        }

        record.Count = count;
    }

    public static int AddCount(List<CountRecord> list, string id, int amount)
    {
        int count = GetCount(list, id) + amount;
        SetCount(list, id, count);
        return count;
    }

    // =========================================================
    // CÒN BAO NHIÊU LƯỢT HÔM NAY (theo ngày thật trên máy)
    // =========================================================

    public static int GetToday(string id)
    {
        RefreshDay();
        return GetCount(Data.Offers, id);
    }

    public static void AddToday(string id)
    {
        RefreshDay();
        AddCount(Data.Offers, id, 1);
    }

    private static void RefreshDay()
    {
        string today = DateTime.Now.ToString("yyyyMMdd");
        if (Data.OfferDate == today) return;

        Data.OfferDate = today;
        Data.Offers.Clear();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Empty = null;
        OnChanged = null;
    }
}
