// Hoạt ảnh chó của bản mới: từng khung do ChatGPT vẽ (tờ gốc ở ArtSource/Dog_ChatGPT/sheets), build.py canh cỡ rồi ghép lại; ở đây chỉ cắt sprite,
// tạo clip và chép controller cũ thành bản riêng rồi thay clip, nên chó ở các scene cũ vẫn giữ hoạt ảnh cũ.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class VillageNatural
{
    private const string DG_SHEET = "Assets/_Data/Sprites/Animation/Character/Dog_Scene_AI_9/", DG_ANIM = "Assets/_Data/Animation/2.Dog_Scene_AI_9/", DG_JSON = "ArtSource/Dog_ChatGPT/out/";

    [Serializable] private class DgFrame { public int x = 0, y = 0, w = 0, h = 0; public float px = 0, py = 0; }
    [Serializable] private class DgClip { public string name = ""; public bool loop = false; public float length = 0; public int[] frames = null; }
    [Serializable] private class DgSheet { public string dog = ""; public int width = 0, height = 0; public DgClip[] clips = null; public DgFrame[] frames = null; }

    [MenuItem("Tools/Village Natural/23. Hoat anh cho (ban moi)")]
    public static void BuildDogAnimations()
    {
        var log = new System.Text.StringBuilder("[Dog] ");
        for (int d = 0; d < ST_DOGS.GetLength(0); d++) log.Append(StDogAnimation(ST_DOGS[d, 2], "Assets/_Data/Animation/2.Dog/" + ST_DOGS[d, 0] + "/" + ST_DOGS[d, 3] + ".controller")).Append("; ");
        // clip đứng thở mới đã đúng nhịp, không cần làm chậm như clip cũ; số bạn đã tự chỉnh thì giữ nguyên
        foreach (var guid in AssetDatabase.FindAssets("t:DogConfigSO", new[] { ST_DOG_NEW.TrimEnd('/') })) { var c = AssetDatabase.LoadAssetAtPath<DogConfigSO>(AssetDatabase.GUIDToAssetPath(guid)); if (Mathf.Approximately(c.IdleAnimRate, .6f)) { c.IdleAnimRate = 1f; EditorUtility.SetDirty(c); } }
        AssetDatabase.SaveAssets(); Debug.Log(log.ToString());
    }

    private static string StDogAnimation(string dog, string oldController)
    {
        var sheet = JsonUtility.FromJson<DgSheet>(File.ReadAllText(DG_JSON + "Dog_" + dog + ".json")); string png = DG_SHEET + "Dog_" + dog + ".png", dir = DG_ANIM + "Dog_" + dog + "/"; StFolder(DG_SHEET.TrimEnd('/')); StFolder(dir.TrimEnd('/'));
        // build.py vừa ghép ảnh mới thì lấy vào, không thì dùng ảnh đang có trong dự án
        string fresh = DG_JSON + "Dog_" + dog + ".png"; if (File.Exists(fresh)) { File.Copy(fresh, png, true); File.Delete(fresh); } AssetDatabase.ImportAsset(png);

        // cắt sprite: tên = tên clip + số khung, pivot đúng tâm con chó ở mọi khung nên hình không giật
        var name = new string[sheet.frames.Length]; foreach (var c in sheet.clips) for (int i = 0; i < c.frames.Length; i++) if (name[c.frames[i]] == null) name[c.frames[i]] = c.name + "_" + i.ToString("00");
        var meta = new SpriteMetaData[sheet.frames.Length]; for (int i = 0; i < meta.Length; i++) { var f = sheet.frames[i]; meta[i] = new SpriteMetaData { name = name[i], rect = new Rect(f.x, f.y, f.w, f.h), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(f.px, f.py) }; }
        ImportArtSprite(png, 100, meta, true, 2048, TextureImporterFormat.ASTC_6x6); FixSpriteIds(png); var sprites = StDogSprites(dog);

        var clips = new Dictionary<string, AnimationClip>();
        foreach (var c in sheet.clips)
        {
            const float STEP = 1f / 60f; int n = c.frames.Length; var clip = new AnimationClip { frameRate = 60, name = c.name }; var keys = new ObjectReferenceKeyframe[n + 1];
            for (int i = 0; i < n; i++) keys[i] = new ObjectReferenceKeyframe { time = i * c.length / n, value = sprites[name[c.frames[i]]] }; keys[n] = new ObjectReferenceKeyframe { time = c.length - STEP, value = keys[n - 1].value };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys); var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = c.loop; AnimationUtility.SetAnimationClipSettings(clip, st);
            clips[c.name] = SaveAsset(clip, dir + c.name + ".anim");
        }

        // controller riêng: giữ nguyên các state và điều kiện chuyển của bạn, chỉ thay clip cùng tên
        string path = dir + "Model_" + dog + ".controller"; if (AssetDatabase.LoadAssetAtPath<AnimatorController>(path) == null) AssetDatabase.CopyAsset(oldController, path);
        var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); int linked = 0; string miss = "";
        foreach (var layer in ctrl.layers) foreach (var s in layer.stateMachine.states)
        {
            string key = s.state.motion != null ? s.state.motion.name : s.state.name; if (!clips.TryGetValue(key, out var clip)) clips.TryGetValue(s.state.name, out clip);
            if (clip == null) { miss += " " + s.state.name; continue; }
            s.state.motion = clip; s.state.name = clip.name; s.state.speed = 1f; EditorUtility.SetDirty(s.state); linked++;
        }
        EditorUtility.SetDirty(ctrl); return dog + ": " + sheet.frames.Length + " khung, " + clips.Count + " clip, noi " + linked + (miss != "" ? ", THIEU" + miss : "");
    }

    private static Dictionary<string, Sprite> StDogSprites(string dog)
    {
        var map = new Dictionary<string, Sprite>(); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(DG_SHEET + "Dog_" + dog + ".png")) if (o is Sprite s) map[s.name] = s; return map;
    }
}
#endif
