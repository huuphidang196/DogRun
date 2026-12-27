// Gốc đa giữa làng của Scene_AI_9: cây đa, giếng làng, quán nước chè, ghế đá, bảng tin, xe kem. Hình do ChatGPT vẽ, tờ gốc và đề bài ở ArtSource/Banyan_Square.
// Thay cho tấm ảnh lớn cũ (lá quá to, viền quá đậm, giếng và ghế to hơn người). Mỗi món giờ là một hình riêng nên ai đứng trước, ai đứng sau đều đúng.
// Scene_AI_8 trở về trước vẫn dùng cây đa cũ.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VillageNatural
{
    private const string BQ = "Assets/_Data/Sprites/7.Banyan_Square/", BQ_GROUP = "Goc_Da_Moi";
    // Tâm gốc đa. Ảnh cây 1254 px ứng với 16,5 ô bề ngang tán
    private static readonly Vector2 BQ_TREE = new Vector2(-10f, 2f);
    private const float BQ_PPU = 1238f / 16.5f;

    [MenuItem("Tools/Village Natural/26. Goc da moi (Scene_AI_9)")]
    public static void BuildBanyanSquare()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Goc da] Dang Play, khong dung."); return; }
        if (SceneManager.GetActiveScene().path != ST_SCENE) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ST_SCENE); }
        if (!Attach(false)) return;
        BqImport();

        var buildings = _root.Find("Buildings"); foreach (var n in new[] { "Cay_Da_Gieng_Lang", BQ_GROUP }) { var old = buildings.Find(n); if (old != null) Object.DestroyImmediate(old.gameObject); }
        var g = new GameObject(BQ_GROUP).transform; g.SetParent(buildings, false); g.position = Vector3.zero;

        BqGround(g); BqTree(g); BqProps(g); BqPlants(g); StLowCover();
        SetupPathfinding(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); Debug.Log("[Goc da] Da dung xong goc da moi.");
    }

    // ================================================================= nhập hình
    private static void BqImport()
    {
        ImportArtSprite(BQ + "Cay_Da.png", BQ_PPU); ImportArtSprite(BQ + "San_Goc_Da.png", 64); foreach (var n in new[] { "Gieng_Lang", "Quan_Nuoc_Che", "Ghe_Da", "Bang_Tin_Lang", "Xe_Kem" }) ImportArtSprite(BQ + n + ".png", 110);
        // đèn lồng xoay quanh đỉnh dây treo
        void Hang(string n, float px) { AssetDatabase.ImportAsset(BQ + n + ".png"); ((TextureImporter)AssetImporter.GetAtPath(BQ + n + ".png")).GetSourceTextureWidthAndHeight(out int w, out int h); ImportArtSprite(BQ + n + ".png", 110, new[] { new SpriteMetaData { name = n, rect = new Rect(0, 0, w, h), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(px, 1) } }); FixSpriteIds(BQ + n + ".png"); }
        Hang("Den_Vang", .554f); Hang("Den_Sao", .504f); Hang("Den_Do", .450f);
        var l = new List<SpriteMetaData>(); for (int i = 0; i < 6; i++) l.Add(new SpriteMetaData { name = "Ba_Ban_Nuoc_" + i, rect = new Rect(i % 3 * 176, (1 - i / 3) * 200, 176, 200), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(.5f, .0231f) });
        ImportArtSprite(BQ + "Ba_Ban_Nuoc.png", 110, l.ToArray()); FixSpriteIds(BQ + "Ba_Ban_Nuoc.png");
    }
    private static Sprite BqSpr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(BQ + n + ".png");

    // ================================================================= sân gạch và bóng tán cây
    private static void BqGround(Transform g)
    {
        LmAdd(g, "San_Gach", BqSpr("San_Goc_Da"), 0, 0, GROUND_LAYER, 26).transform.position = new Vector3(BQ_TREE.x, BQ_TREE.y - 2.6f, 0);
        var s = LmAdd(g, "Bong_Tan", _shadow, 0, 0, GROUND_LAYER, 27); s.transform.position = new Vector3(BQ_TREE.x + .3f, BQ_TREE.y - .55f, 0); var b = _shadow.bounds.size; s.transform.localScale = new Vector3(16.4f / b.x, 5.6f / b.y, 1); s.color = new Color(1, 1, 1, .42f);
    }

    // ================================================================= cây đa
    // Toạ độ trên ảnh gốc 1254 x 1254 đổi ra vị trí tính từ mép dưới giữa ảnh cây
    private static Vector3 Bq(float px, float py) => new Vector3((px - 626f) / BQ_PPU, (1189f - py) / BQ_PPU, 0);

    private static void BqTree(Transform g)
    {
        var tree = Upright(g, "Cay_Da", BQ_TREE.x, BQ_TREE.y); var s = BqSpr("Cay_Da"); float down = -FOOT - 1.42f; var r = LmAdd(tree.transform, "Hinh", s, 0, down + s.bounds.size.y * .5f, UPRIGHT_LAYER, 0); r.sharedMaterial = _windTree;

        // đèn lồng treo dưới cành, mỗi chiếc đung đưa một nhịp
        var look = new List<Object> { r }; int k = 0; void Lamp(string n, float px, float py, float scale) { var o = LmAdd(tree.transform, n, BqSpr(n), 0, 0, UPRIGHT_LAYER, 1); o.transform.localPosition = Bq(px, py) + new Vector3(0, down, 0); o.transform.localScale = Vector3.one * scale; BqSwing(o.gameObject, k++); look.Add(o); }
        Lamp("Den_Vang", 300, 618, .95f); Lamp("Den_Sao", 422, 652, 1); Lamp("Den_Do", 868, 590, .95f); Lamp("Den_Sao", 965, 612, 1); Lamp("Den_Vang", 1085, 612, .9f);

        // player chạy ra sau tán cây thì tán mờ bớt
        var f = tree.AddComponent<FadeWhenPlayerBehind>(); Ref(f, "_Renderers", look); StSet(f, "_Center", new Vector2(0, 7.6f)); StSet(f, "_Radius", new Vector2(8.4f, 7.4f));

        // Bồn đá thấp (chó nhìn qua được) và thân cây (che kín)
        Vector2 At(float y) => new Vector2(BQ_TREE.x, BQ_TREE.y + y); void Oval(string n, Vector2 c, float rx, float ry) { var o = new GameObject(n) { layer = _obstacle }; o.transform.SetParent(g, false); o.transform.position = Vector3.zero; var p = new Vector2[20]; for (int i = 0; i < 20; i++) { float a = i / 20f * Mathf.PI * 2; p[i] = c + new Vector2(Mathf.Cos(a) * rx, Mathf.Sin(a) * ry); } var col = o.AddComponent<PolygonCollider2D>(); col.pathCount = 1; col.SetPath(0, p); }
        Oval("Col_Bon_Cay", At(.73f), 6.4f, 1.02f); Oval("Col_Than_Cay", At(.8f), 2.1f, .8f);
    }

    private static void BqSwing(GameObject g, int i)
    {
        string name = "Den_Long_" + i; var c = new AnimationClip { frameRate = 30, name = name }; float time = 2.6f + i * .37f; var z = new AnimationCurve(); for (int k = 0; k <= 8; k++) z.AddKey(k * time / 8, Mathf.Sin(k / 8f * Mathf.PI * 2 + i * 1.1f) * (4.5f - i * .3f));
        c.SetCurve("", typeof(Transform), "localEulerAngles.z", z); FdAnim(g, BqController(name, c));
    }
    private static RuntimeAnimatorController BqController(string name, AnimationClip c)
    {
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, st); c = SaveAsset(c, BQ + name + ".anim"); string p = BQ + name + ".controller"; var ctrl = AssetDatabase.LoadAssetAtPath<UnityEditor.Animations.AnimatorController>(p);
        if (ctrl == null) return UnityEditor.Animations.AnimatorController.CreateAnimatorControllerAtPathWithClip(p, c); ctrl.layers[0].stateMachine.states[0].state.motion = c; EditorUtility.SetDirty(ctrl); return ctrl;
    }

    // ================================================================= giếng, quán nước, ghế đá, bảng tin, xe kem
    private static GameObject BqStand(Transform g, string name, string sprite, float x, float y, float shadowW, float block, float deep = .5f, float up = .75f)
    {
        var o = Upright(g, name, x, y); var s = BqSpr(sprite); LmShadow(o.transform, 0, -FOOT + .06f, shadowW, shadowW * .26f, .5f); LmAdd(o.transform, "Hinh", s, 0, -FOOT + s.bounds.size.y * .5f, UPRIGHT_LAYER, 0);
        if (block > 0) { o.layer = _obstacle; Box(o, new Vector2(0, up - FOOT), new Vector2(block, deep)); } return o;
    }

    private static void BqProps(Transform g)
    {
        BqStand(g, "Gieng_Lang", "Gieng_Lang", -17f, -3.1f, 3.1f, 2.5f, .8f, 1.05f);
        BqStand(g, "Ghe_Da_1", "Ghe_Da", -17.3f, .1f, 2.8f, 2.4f); BqStand(g, "Ghe_Da_2", "Ghe_Da", -2.7f, .1f, 2.8f, 2.4f);
        BqStand(g, "Bang_Tin_Lang", "Bang_Tin_Lang", -13.2f, -5.2f, 2.7f, 2.3f); BqStand(g, "Xe_Kem", "Xe_Kem", -7.7f, -2.5f, 2.6f, 2.2f, .4f);

        // quán nước chè: bà cụ ngồi sau chõng tre
        BqStand(g, "Quan_Nuoc_Che", "Quan_Nuoc_Che", -4.1f, -4.1f, 3.3f, 2.9f, 1.5f, 1.35f);
        var ba = Upright(g, "Ba_Ban_Nuoc", -4.42f, -2.7f); LmShadow(ba.transform, 0, -FOOT + .04f, 1.2f, .34f, .5f); var d = new Dictionary<string, Sprite>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(BQ + "Ba_Ban_Nuoc.png")) if (a is Sprite q) d[q.name] = q;
        var r = LmAdd(ba.transform, "Hinh", d["Ba_Ban_Nuoc_0"], 0, -FOOT, UPRIGHT_LAYER, 0); int[] f = { 0, 1, 2, 1, 0, 1, 2, 1, 0, 3, 0, 1, 2, 1, 5, 0, 4, 4, 3 }; float[] t = { .34f, .2f, .3f, .2f, .34f, .2f, .3f, .2f, .5f, 1f, .34f, .2f, .3f, .2f, .7f, .5f, .55f, .45f, .8f };
        var c = new AnimationClip { frameRate = 30, name = "Ba_Ban_Nuoc" }; var keys = new ObjectReferenceKeyframe[f.Length + 1]; float now = 0; for (int i = 0; i < f.Length; i++) { keys[i] = new ObjectReferenceKeyframe { time = now, value = d["Ba_Ban_Nuoc_" + f[i]] }; now += t[i]; } keys[f.Length] = new ObjectReferenceKeyframe { time = now, value = keys[0].value };
        AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys); FdAnim(r.gameObject, BqController("Ba_Ban_Nuoc", c));
    }

    // ================================================================= hoa cỏ và cờ, lấy lại món sẵn có trong làng cho cùng nét
    private static void BqPlants(Transform g)
    {
        var k = new GameObject("Hoa_Va_Co").transform; k.SetParent(g, false);
        void Put(string group, string n, float x, float y, float s = 1) { Transform src = null; foreach (Transform t in _root.Find(group)) if (t.name == n) { src = t; break; } if (src == null) { Debug.LogWarning("[Goc da] khong co " + n); return; } var c = Object.Instantiate(src.gameObject, k); c.name = n; c.transform.position = new Vector3(x, y + FdFoot(src), src.position.z); c.transform.localScale = src.localScale * s; }
        Put("Props", "Flag_Vietnam", -19.5f, .5f, 1.25f); Put("Props", "Flag_Vietnam", -.7f, .5f, 1.25f);
        Put("Bushes", "Bush_Azalea", -18.2f, 2.9f, .9f); Put("Bushes", "Bush_Marigold", -16.6f, 3.7f, .8f); Put("Bushes", "Bush_Jasmine", -1.9f, 2.9f, .9f); Put("Bushes", "Hibiscus_Bush", -3.5f, 3.8f, .85f);
        Put("Bushes", "Bush_Marigold", -19.2f, -2f, .7f); Put("Bushes", "Bush_Azalea", -1.7f, -3.1f, .75f);
    }
}
#endif
