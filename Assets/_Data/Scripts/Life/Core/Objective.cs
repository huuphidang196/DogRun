using System;
using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Nơi đang dẫn đường cho người chơi: cốt truyện chính, việc làng, chuyện bất chợt.
/// </summary>
public interface IObjectiveSource
{
    bool IsObjectiveShown { get; }
    string GetObjectiveText();
    Sprite GetObjectiveIcon();
    bool TryGetTarget(out Vector2 position);

    /// <summary>Mũi tên vàng trong cảnh cao hơn mặt đất bao nhiêu.</summary>
    float MarkerHeight { get; }
}

/// <summary>
/// Thanh mục tiêu, mũi tên chỉ đường và dấu trên mặt đất đều đọc ở đây.
/// Nguồn vào sau được ưu tiên, không có nguồn nào thì trả về cốt truyện chính như bản cũ.
/// </summary>
public static class Objective
{
    public static event Action OnChanged;

    private static readonly List<IObjectiveSource> _Sources = new List<IObjectiveSource>();

    public static IObjectiveSource Current
    {
        get
        {
            for (int i = _Sources.Count - 1; i >= 0; i--)
                if (_Sources[i] != null && _Sources[i].IsObjectiveShown) return _Sources[i];

            return MissionManager.Instance;
        }
    }

    public static void Push(IObjectiveSource source)
    {
        _Sources.Remove(source);
        _Sources.Add(source);
        Notify();
    }

    public static void Remove(IObjectiveSource source)
    {
        if (_Sources.Remove(source)) Notify();
    }

    public static void Notify() => OnChanged?.Invoke();

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Sources.Clear();
        OnChanged = null;
    }
}
