using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;

/// <summary>
/// Nhớ những món đã mua bằng tiền thật, nằm riêng khỏi file game nên bấm Chơi mới không bị mất.
/// Đây chỉ là bản nhớ trên máy để chơi lúc không có mạng, có mạng thì IapManager hỏi lại CH Play.
/// </summary>
public static class PurchaseStore
{
    [Serializable]
    private class Data
    {
        public List<string> Items = new List<string>();
    }

    private const string FILE_NAME = "purchases.json";
    private static Data _Data;

    private static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

    private static Data Current
    {
        get
        {
            if (_Data != null) return _Data;

            try
            {
                if (File.Exists(FilePath)) _Data = JsonUtility.FromJson<Data>(File.ReadAllText(FilePath));
            }
            catch (Exception error)
            {
                Debug.LogWarning("PurchaseStore: không đọc được, sẽ hỏi lại CH Play. " + error.Message);
            }

            return _Data ?? (_Data = new Data());
        }
    }

    public static bool Has(string id) => Current.Items.Contains(id);

    public static void Add(string id)
    {
        if (Has(id)) return;
        Current.Items.Add(id);
        Write();
    }

    /// <summary>Hoàn tiền trên CH Play: món đó không còn là của người chơi nữa.</summary>
    public static void Remove(string id)
    {
        if (Current.Items.Remove(id)) Write();
    }

    private static void Write()
    {
        try
        {
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(Current));
            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(temp, FilePath);
        }
        catch (Exception error)
        {
            Debug.LogWarning("PurchaseStore: không ghi được. " + error.Message);
        }
    }

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _Data = null;
}
