// Nhắc trong Console khi bấm Play mà cửa sổ Game đang bật "Mute Audio": lúc đó game phát tiếng bình thường nhưng không nghe được gì.
#if UNITY_EDITOR
using UnityEditor;
using UnityEngine;

[InitializeOnLoad]
public static class MuteAudioWarning
{
    static MuteAudioWarning() => EditorApplication.playModeStateChanged += Check;

    private static void Check(PlayModeStateChange change)
    {
        if (change != PlayModeStateChange.EnteredPlayMode || !EditorUtility.audioMasterMute) return;

        Debug.LogWarning("[Âm thanh] Cửa sổ Game đang bật Mute Audio nên không nghe tiếng. Bấm nút hình loa ở góc trên bên phải cửa sổ Game để tắt.");
    }
}
#endif
