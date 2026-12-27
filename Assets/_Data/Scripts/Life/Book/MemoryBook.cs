using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Sổ kỷ niệm. Quyển đầu miễn phí dán được 16 món, thêm mỗi quyển 16 món nữa.
/// Sổ đầy thì kỷ niệm mới vẫn được giữ trong hộp bánh quy, có quyển mới là dán vào.
/// </summary>
public static class MemoryBook
{
    public const int SLOTS_PER_BOOK = 16;
    public const int SLOTS_PER_PAGE = 4;
    public const int MAX_BOOKS = 4;

    private const string MEMORY_PATH = "SO/Life/Memory";

    /// <summary>Vừa có kỷ niệm mới: (kỷ niệm, có hiện bảng báo ngay không).</summary>
    public static event Action<MemorySO, bool> OnAdded;
    /// <summary>Vừa dán kín chỗ cuối cùng.</summary>
    public static event Action OnFull;

    private static List<MemorySO> _All;

    public static List<MemorySO> All
    {
        get
        {
            if (_All != null) return _All;

            _All = new List<MemorySO>(Resources.LoadAll<MemorySO>(MEMORY_PATH));
            _All.Sort((a, b) => a.Order.CompareTo(b.Order));
            return _All;
        }
    }

    public static MemorySO Find(string id) => All.Find(x => x.Id == id);
    public static bool Has(string id) => Life.Data.Memories.Contains(id);

    /// <summary>Đang có mấy quyển: quyển đầu cộng các quyển đã mua (bằng xu hoặc tiền thật).</summary>
    public static int Books
    {
        get
        {
            int count = 1;
            for (int i = 2; i <= MAX_BOOKS; i++) if (ShopService.IsOwned("book" + i)) count++;
            return count;
        }
    }

    public static int Slots => Books * SLOTS_PER_BOOK;
    public static int Glued => Mathf.Min(Life.Data.Memories.Count, Slots);
    public static int InTin => Mathf.Max(0, Life.Data.Memories.Count - Slots);
    public static bool IsFull => Life.Data.Memories.Count >= Slots;

    /// <summary>Id của quyển kế tiếp có thể mua, null là đã đủ bốn quyển.</summary>
    public static string NextBookId
    {
        get
        {
            for (int i = 2; i <= MAX_BOOKS; i++) if (!ShopService.IsOwned("book" + i)) return "book" + i;
            return null;
        }
    }

    public static void Add(string id, bool isShown)
    {
        MemorySO memory = Find(id);

        if (memory == null)
        {
            Debug.LogWarning("MemoryBook: không có kỷ niệm " + id);
            return;
        }

        if (Has(id)) return;

        bool wasFull = IsFull;
        Life.Data.Memories.Add(id);
        Life.Changed();

        OnAdded?.Invoke(memory, isShown);
        if (!wasFull && IsFull && Books < MAX_BOOKS) OnFull?.Invoke();
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _All = null;
        OnAdded = null;
        OnFull = null;
    }
}
