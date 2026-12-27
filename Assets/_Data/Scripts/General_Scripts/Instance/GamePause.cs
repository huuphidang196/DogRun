using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Tạm dừng game khi có bảng đang mở. Nhiều bảng cùng xin dừng thì bảng cuối cùng đóng mới chạy tiếp.
/// </summary>
public static class GamePause
{
    private static readonly HashSet<object> _Owners = new HashSet<object>();

    public static bool IsPaused => _Owners.Count > 0 || Time.timeScale == 0f;

    public static void Push(object owner)
    {
        _Owners.Add(owner);
        Time.timeScale = 0f;
    }

    public static void Pop(object owner)
    {
        if (!_Owners.Remove(owner)) return;
        if (_Owners.Count == 0) Time.timeScale = 1f;
    }

    public static void Clear()
    {
        _Owners.Clear();
        Time.timeScale = 1f;
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        _Owners.Clear();

        SceneManager.sceneLoaded -= HandleSceneLoaded;
        SceneManager.sceneLoaded += HandleSceneLoaded;
    }

    // Chuyển cảnh lúc bảng còn mở (về Trang chủ, Chơi lại): không để cảnh mới bị đứng
    private static void HandleSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode == LoadSceneMode.Single) Clear();
    }
}
