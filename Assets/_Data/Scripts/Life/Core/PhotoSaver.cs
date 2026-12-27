using System;
using System.IO;
using UnityEngine;

/// <summary>
/// Lưu một tấm hình vào máy để người chơi khoe bạn bè.
/// Android 10 trở lên: vào thẳng thư viện ảnh, không cần xin quyền. Máy cũ hơn: nằm trong thư mục riêng của game.
/// </summary>
public static class PhotoSaver
{
    private const string ALBUM = "Pictures/Cau Vang";

    /// <summary>Trả về true nếu hình nằm trong thư viện ảnh của máy.</summary>
    public static bool Save(Texture2D picture, string name)
    {
        byte[] data = picture.EncodeToPNG();

#if UNITY_ANDROID && !UNITY_EDITOR
        try
        {
            if (SaveToGallery(data, name)) return true;
        }
        catch (Exception error)
        {
            Debug.LogWarning("PhotoSaver: không ghi được vào thư viện ảnh. " + error.Message);
        }
#endif

        string folder = Path.Combine(Application.persistentDataPath, "Photos");
        Directory.CreateDirectory(folder);
        string path = Path.Combine(folder, name + ".png");
        File.WriteAllBytes(path, data);
        Debug.Log("PhotoSaver: " + path);
        return false;
    }

#if UNITY_ANDROID && !UNITY_EDITOR
    private static bool SaveToGallery(byte[] data, string name)
    {
        using (AndroidJavaClass version = new AndroidJavaClass("android.os.Build$VERSION"))
            if (version.GetStatic<int>("SDK_INT") < 29) return false;

        using (AndroidJavaClass player = new AndroidJavaClass("com.unity3d.player.UnityPlayer"))
        using (AndroidJavaObject activity = player.GetStatic<AndroidJavaObject>("currentActivity"))
        using (AndroidJavaObject resolver = activity.Call<AndroidJavaObject>("getContentResolver"))
        using (AndroidJavaObject values = new AndroidJavaObject("android.content.ContentValues"))
        using (AndroidJavaClass media = new AndroidJavaClass("android.provider.MediaStore$Images$Media"))
        using (AndroidJavaObject folder = media.GetStatic<AndroidJavaObject>("EXTERNAL_CONTENT_URI"))
        {
            values.Call("put", "_display_name", name + ".png");
            values.Call("put", "mime_type", "image/png");
            values.Call("put", "relative_path", ALBUM);

            using (AndroidJavaObject uri = resolver.Call<AndroidJavaObject>("insert", folder, values))
            {
                if (uri == null) return false;

                using (AndroidJavaObject stream = resolver.Call<AndroidJavaObject>("openOutputStream", uri))
                {
                    sbyte[] bytes = new sbyte[data.Length];
                    Buffer.BlockCopy(data, 0, bytes, 0, data.Length);
                    stream.Call("write", bytes);
                    stream.Call("close");
                }
            }
        }

        return true;
    }
#endif
}
