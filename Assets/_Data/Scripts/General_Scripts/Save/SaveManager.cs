using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Đọc, ghi file lưu (JSON trong thư mục riêng của game trên máy). Không cần mạng.
/// </summary>
public static class SaveManager
{
    private const string FILE_NAME = "save.json";

    private static string FilePath => Path.Combine(Application.persistentDataPath, FILE_NAME);

    public static bool HasSave => File.Exists(FilePath);

    public static SaveData Load()
    {
        if (!HasSave) return null;

        try
        {
            return JsonUtility.FromJson<SaveData>(File.ReadAllText(FilePath));
        }
        catch (Exception error)
        {
            // File hỏng thì coi như chưa có, không để game kẹt ở màn mở đầu
            Debug.LogWarning("SaveManager: không đọc được file lưu, chơi lại từ đầu. " + error.Message);
            return null;
        }
    }

    public static void Save(SaveData data)
    {
        if (data == null) return;

        try
        {
            // Ghi ra file tạm rồi mới thay, tắt máy giữa chừng cũng không mất bản cũ
            string temp = FilePath + ".tmp";
            File.WriteAllText(temp, JsonUtility.ToJson(data));

            if (File.Exists(FilePath)) File.Delete(FilePath);
            File.Move(temp, FilePath);
        }
        catch (Exception error)
        {
            Debug.LogWarning("SaveManager: không ghi được file lưu. " + error.Message);
        }
    }

    public static void Delete()
    {
        if (HasSave) File.Delete(FilePath);
    }
}
