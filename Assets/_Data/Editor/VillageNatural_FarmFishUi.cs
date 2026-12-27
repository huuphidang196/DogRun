// Khung sáng quanh ô ruộng đang chọn và bảng "Đang chờ cá cắn câu" của Scene_AI_9. Hình do ChatGPT vẽ, tờ gốc và đề bài ở ArtSource/Farm_Fish_UI.
// Scene_AI_8 trở về trước vẫn dùng khung đỏ cũ và không có bảng câu cá.
#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private const string FF = "Assets/_Data/Sprites/8.Farm_Fish_UI/";

    [MenuItem("Tools/Village Natural/27. Khung o ruong va bang cau ca (Scene_AI_9)")]
    public static void BuildFarmFishUi()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Khung o ruong] Dang Play, khong dung."); return; }
        if (SceneManager.GetActiveScene().path != ST_SCENE) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ST_SCENE); }
        if (!Attach(false)) return; StFonts();
        FfImport(); StLanguages(); FfPlotFrame(); FfFishingStatus(); FfArrow();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); Debug.Log("[Khung o ruong] Da dung xong khung sang va bang cau ca.");
    }

    // ================================================================= nhập hình
    private static void FfImport()
    {
        // bốn góc cắt từ một tờ, cùng lấy tâm ô ruộng làm gốc nên chỉ việc đẩy ra đẩy vào
        const int SIZE = 528; const float MID = 263.2f; const int HALF = 264; var l = new List<SpriteMetaData>(); string[] n = { "TL", "TR", "BL", "BR" };
        for (int i = 0; i < 4; i++) { float x = i % 2 * HALF, y = i < 2 ? HALF : 0; l.Add(new SpriteMetaData { name = "Khung_" + n[i], rect = new Rect(x, y, HALF, HALF), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2((MID - x) / HALF, (SIZE - MID - y) / HALF) }); }
        ImportArtSprite(FF + "Khung_O_Ruong.png", 110, l.ToArray()); FixSpriteIds(FF + "Khung_O_Ruong.png"); ImportArtSprite(FF + "Khung_Sang.png", 64);
        foreach (var s in new[] { "Bang_Cho", "Bang_Can", "Phao_Cho", "Phao_Can", "Cham_Than" }) ImportArtSprite(FF + s + ".png", 100);
    }
    private static Sprite FfSpr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(FF + n + ".png");

    // ================================================================= khung sáng quanh ô ruộng
    private static void FfPlotFrame()
    {
        foreach (var h in Object.FindObjectsOfType<PlotHightLightPlant>(true))
        {
            var frame = h.transform.Find("Frame_UI"); var bg = h.transform.Find("BG_HightLight"); if (frame == null) continue;

            // bốn thanh đỏ và nền đỏ cũ: tắt hình, giữ object để muốn quay lại thì bật lên
            foreach (Transform t in frame) if (t.name.StartsWith("Stick_01")) t.gameObject.SetActive(false); if (bg != null && bg.TryGetComponent(out SpriteRenderer old)) old.enabled = false;

            var prev = frame.Find("Khung_Vang"); if (prev != null) Object.DestroyImmediate(prev.gameObject);
            var k = new GameObject("Khung_Vang").transform; k.SetParent(frame, false); k.localPosition = new Vector3(.5f, .5f, 0); k.localScale = new Vector3(1f / 3f, 1f / 3f, 1); k.gameObject.layer = h.gameObject.layer;
            var glow = LmAdd(k, "Quang_Sang", FfSpr("Khung_Sang"), 0, 0, UPRIGHT_LAYER, 0); var c = new List<Object>(); var d = new Dictionary<string, Sprite>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(FF + "Khung_O_Ruong.png")) if (a is Sprite s) d[s.name] = s;
            foreach (var n in new[] { "TL", "TR", "BL", "BR" }) c.Add(LmAdd(k, "Goc_" + n, d["Khung_" + n], 0, 0, UPRIGHT_LAYER, 1));
            Ref(k.gameObject.AddComponent<PlotFrameFx>(), "_FarmingPlantManager", h.GetComponentInParent<FarmingPlantManager>(true), "_Glow", glow, "_Corners", c); EditorUtility.SetDirty(h);
        }
    }

    // ================================================================= bảng báo đang câu cá
    private static void FfFishingStatus()
    {
        var ui = GameObject.Find("Canvas").transform.Find("UI_Overall"); var safe = (RectTransform)ui.Find("Vung_An_Toan"); var old = safe.Find("Bang_Cau_Ca"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var r = UChild(safe, "Bang_Cau_Ca"); Place(r, .5f, 0, .5f, 0, 0, 0, 0, 0); var p = UChild(r, "Bang"); Place(p, .5f, 0, .5f, .5f, 20, 98, 700, 110); var g = Ensure<CanvasGroup>(p.gameObject); g.blocksRaycasts = false; g.interactable = false; g.alpha = 0;
        Image Img(RectTransform t, string s) { var i = Ensure<Image>(t.gameObject); i.sprite = FfSpr(s); i.raycastTarget = false; i.preserveAspect = true; return i; }
        var plate = UChild(p, "Nen"); Full(plate); var pi = Img(plate, "Bang_Cho"); pi.preserveAspect = false; var ic = UChild(p, "Phao"); Place(ic, 0, .5f, .5f, .5f, 44, 14, 150, 129); var ii = Img(ic, "Phao_Cho"); var mk = UChild(p, "Cham_Than"); Place(mk, 1, .5f, .5f, .5f, -34, 22, 56, 118); Img(mk, "Cham_Than"); mk.localRotation = Quaternion.Euler(0, 0, -10); mk.gameObject.SetActive(false);
        var t0 = Txt(p, "Chu", "", 36, BROWN, 0, 0, 500, 60, TextAlignmentOptions.Center); Place(t0.rectTransform, .5f, .5f, .5f, .5f, 36, 6, 500, 60); t0.enableWordWrapping = false; t0.enableAutoSizing = true; t0.fontSizeMax = 36; t0.fontSizeMin = 22;
        var fish = Object.FindObjectOfType<UICenterFishingAchivement>(true); GameObject shown = fish != null && fish.transform.childCount > 0 ? fish.transform.GetChild(0).gameObject : null;
        Ref(r.gameObject.AddComponent<UIFishingStatus>(), "_Root", p, "_Group", g, "_Plate", pi, "_Icon", ii, "_Mark", mk, "_Text", t0, "_CatchPanel", shown, "_PlateWait", FfSpr("Bang_Cho"), "_PlateBite", FfSpr("Bang_Can"), "_IconWait", FfSpr("Phao_Cho"), "_IconBite", FfSpr("Phao_Can"));
    }

    // Mũi tên chỉ đường từng đè lên thẻ mục tiêu, che mất số mét
    private static void FfArrow()
    {
        var arrow = Object.FindObjectOfType<UITargetArrow>(true); if (arrow == null) return; var so = new SerializedObject(arrow); var l = so.FindProperty("_Avoids"); var card = arrow.transform.parent.Find("Muc_Tieu"); bool has = false; for (int i = 0; i < l.arraySize; i++) if (l.GetArrayElementAtIndex(i).objectReferenceValue == card) has = true;
        if (!has && card != null) { l.arraySize++; l.GetArrayElementAtIndex(l.arraySize - 1).objectReferenceValue = card; } so.FindProperty("_AvoidGap").floatValue = ST_ARROW_GAP; so.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
