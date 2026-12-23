// Hiệu ứng bảng "Câu được": vẽ ảnh sao / hào quang / quầng sáng / vệt sáng, gắn vào UI_Center_Fishing_Achivements
// và nối UIFishingAchievementFx. Bảng gốc (Panel_Fishing_Main) giữ nguyên.
#if UNITY_EDITOR
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private const string FX_UI = "Assets/_Data/Sprites/UI/Canvas/Fx/";

    [MenuItem("Tools/Village Natural/13. Fishing achievement FX (hieu ung bang cau ca)")]
    public static void FishingFxMenu() => Debug.Log("[Village Natural] " + BuildFishingFx());

    public static string BuildFishingFx()
    {
        Directory.CreateDirectory(FX_UI);
        var star = FxSprite("Fx_Star", 128, 128, (u, v) =>
        {
            float ax = Mathf.Abs(u), ay = Mathf.Abs(v), r = Mathf.Sqrt(u * u + v * v);
            float cross = Mathf.Exp(-ax * 16) * Mathf.Exp(-ay * 2.2f) + Mathf.Exp(-ay * 16) * Mathf.Exp(-ax * 2.2f);
            float du = (u + v) * .7071f, dv = (u - v) * .7071f; float diag = .35f * (Mathf.Exp(-Mathf.Abs(du) * 20) * Mathf.Exp(-Mathf.Abs(dv) * 5) + Mathf.Exp(-Mathf.Abs(dv) * 20) * Mathf.Exp(-Mathf.Abs(du) * 5));
            float a = Mathf.Clamp01(cross + diag + Mathf.Exp(-r * r * 30) * .9f) * (1 - Smooth(.85f, 1, r));
            return new Color(1, Mathf.Lerp(.86f, 1, Mathf.Exp(-r * 6)), Mathf.Lerp(.55f, 1, Mathf.Exp(-r * 8)), a);
        });
        var rays = FxSprite("Fx_Rays", 512, 512, (u, v) =>
        {
            float r = Mathf.Sqrt(u * u + v * v), th = Mathf.Atan2(v, u), k = .5f + .5f * Mathf.Cos(th * 14);
            float a = Smooth(.45f, .95f, k) * (1 - Smooth(.25f, 1, r)) * Smooth(.04f, .22f, r) * .95f;
            return new Color(1, .86f, .42f, a);
        });
        var glow = FxSprite("Fx_Glow", 256, 256, (u, v) => { float r2 = u * u + v * v; return new Color(1, .93f, .62f, Mathf.Exp(-r2 * 4.5f) * (1 - Smooth(.8f, 1, Mathf.Sqrt(r2)))); });
        var shine = FxSprite("Fx_Shine", 64, 256, (u, v) => new Color(1, 1, 1, Mathf.Exp(-u * u * 9) * (1 - Smooth(.7f, 1, Mathf.Abs(v))) * .9f));

        var root = GameObject.Find("Canvas/UI_Overall/UI_Center_Manager/UI_Center_Fishing_Achivements"); if (root == null) return "Không thấy UI_Center_Fishing_Achivements";
        var rt = root.transform; Undo.RegisterFullObjectHierarchyUndo(root, "Fishing FX");
        var panel = rt.Find("Image_Panel_Fishing") as RectTransform; var text = rt.Find("Text_Show_Count_Fish_Achivement").GetComponent<TextMeshProUGUI>(); var bg = rt.Find("Image_Fishing_BG");

        foreach (var n in new[] { "Fx_Rays", "Fx_Glow", "Fx_Sparkles" }) { var o = rt.Find(n); if (o != null) Undo.DestroyObjectImmediate(o.gameObject); }
        var oldShine = panel.Find("Fx_Shine"); if (oldShine != null) Undo.DestroyObjectImmediate(oldShine.gameObject);

        RectTransform Ui(string name, Transform parent, Sprite s, Vector2 pos, Vector2 size, int sibling, Color col)
        {
            var go = new GameObject(name, typeof(RectTransform)); Undo.RegisterCreatedObjectUndo(go, name); go.layer = root.layer;
            var r = (RectTransform)go.transform; r.SetParent(parent, false); r.anchoredPosition = pos; r.sizeDelta = size; if (sibling >= 0) r.SetSiblingIndex(sibling);
            if (s != null) { var im = go.AddComponent<Image>(); im.sprite = s; im.color = col; im.raycastTarget = false; }
            go.SetActive(false); return r;
        }
        Vector2 fish = new Vector2(41, 70);                                       // giữa con cá vẽ trên bảng
        var raysRt = Ui("Fx_Rays", rt, rays, panel.anchoredPosition, new Vector2(1300, 1300), bg.GetSiblingIndex() + 1, new Color(1, 1, 1, 0));
        var glowRt = Ui("Fx_Glow", rt, glow, fish, new Vector2(380, 300), panel.GetSiblingIndex() + 1, new Color(1, 1, 1, 0));
        var sparkRt = Ui("Fx_Sparkles", rt, null, Vector2.zero, Vector2.zero, -1, Color.white); sparkRt.SetAsLastSibling();

        // vệt sáng lướt trong hình bảng: bảng làm mặt nạ (vẫn hiện như cũ)
        // GetComponent trong Editor trả về "null giả" của Unity nên không dùng toán tử ??
        var mask = panel.GetComponent<Mask>(); if (mask == null) mask = Undo.AddComponent<Mask>(panel.gameObject); mask.showMaskGraphic = true;
        var shineRt = Ui("Fx_Shine", panel, shine, new Vector2(-2000, 0), new Vector2(150, panel.rect.height * 2.2f), -1, new Color(1, 1, 1, .55f));
        shineRt.localEulerAngles = new Vector3(0, 0, -22); shineRt.gameObject.SetActive(true);

        // chữ số cá: Baloo2 đậm, viền nâu, bóng đổ nhẹ
        var font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold SDF.asset");
        if (font != null)
        {
            string mp = FX_UI + "Baloo2-ExtraBold SDF - Fish Count.mat"; var mat = AssetDatabase.LoadAssetAtPath<Material>(mp);
            if (mat == null) { mat = new Material(font.material); AssetDatabase.CreateAsset(mat, mp); }
            mat.EnableKeyword("OUTLINE_ON"); mat.SetColor("_OutlineColor", new Color(.36f, .13f, .03f)); mat.SetFloat("_OutlineWidth", .28f); mat.SetFloat("_FaceDilate", .12f);
            mat.EnableKeyword("UNDERLAY_ON"); mat.SetColor("_UnderlayColor", new Color(.2f, .07f, .01f, .6f)); mat.SetFloat("_UnderlayOffsetX", .4f); mat.SetFloat("_UnderlayOffsetY", -.6f); mat.SetFloat("_UnderlaySoftness", .2f);
            EditorUtility.SetDirty(mat);
            Undo.RecordObject(text, "Fishing FX"); text.font = font; text.fontSharedMaterial = mat;
        }
        Undo.RecordObject(text, "Fishing FX"); Undo.RecordObject(text.rectTransform, "Fishing FX");
        text.fontSize = 64; text.enableAutoSizing = false; text.color = Color.white; text.alignment = TextAlignmentOptions.Center; text.enableWordWrapping = false;
        text.rectTransform.sizeDelta = new Vector2(240, 90); text.rectTransform.anchoredPosition = new Vector2(196, 66);

        var group = root.GetComponent<CanvasGroup>(); if (group == null) group = Undo.AddComponent<CanvasGroup>(root);
        var fx = root.GetComponent<UIFishingAchievementFx>(); if (fx == null) fx = Undo.AddComponent<UIFishingAchievementFx>(root);
        var so = new SerializedObject(fx);
        so.FindProperty("_Group").objectReferenceValue = group; so.FindProperty("_Background").objectReferenceValue = bg.GetComponent<Image>();
        so.FindProperty("_Panel").objectReferenceValue = panel; so.FindProperty("_Text").objectReferenceValue = text;
        so.FindProperty("_Rays").objectReferenceValue = raysRt; so.FindProperty("_Glow").objectReferenceValue = glowRt; so.FindProperty("_Shine").objectReferenceValue = shineRt;
        so.FindProperty("_SparkleRoot").objectReferenceValue = sparkRt; so.FindProperty("_StarSprite").objectReferenceValue = star; so.FindProperty("_FishPoint").vector2Value = fish;
        so.ApplyModifiedProperties();
        var ach = root.GetComponent<UICenterFishingAchivement>(); var so2 = new SerializedObject(ach); so2.FindProperty("_Fx").objectReferenceValue = fx; so2.ApplyModifiedProperties();
        EditorSceneManager.MarkSceneDirty(root.scene);
        return "Đã gắn hiệu ứng: Fx_Rays, Fx_Glow, Fx_Shine (mặt nạ trên bảng), Fx_Sparkles, font Baloo2 cho số cá";
    }

    // f(u, v): u, v trong [-1, 1], tâm ảnh là (0, 0)
    private static Sprite FxSprite(string name, int w, int h, System.Func<float, float, Color> f)
    {
        var o = new Img(w, h);
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var c = f((x + .5f) / w * 2 - 1, (y + .5f) / h * 2 - 1); c.a = Mathf.Clamp01(c.a); if (c.a > .002f) o.p[y * w + x] = c; }
        string p = FX_UI + name + ".png"; o.Save(p); ImportArtSprite(p, 100, null, true, 512, TextureImporterFormat.ASTC_4x4);
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }
}
#endif
