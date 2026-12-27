// Dép và chuối để ném chó: cắt hình ChatGPT vẽ (ArtSource/Weapons), vẽ vệt bay, rồi cấu hình lại hai object mẫu
// Player_Weapon_Spawner/Prefabs/Slipper và Banana trong scene đang mở. Chạy lại được nhiều lần.
#if UNITY_EDITOR
#pragma warning disable 618
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class VillageNatural
{
    private const string WP = A4 + "Weapons/", WP_RAW = "ArtSource/Weapons/";

    [MenuItem("Tools/Village Natural/18. Weapons (dep, chuoi)")]
    public static void WeaponsMenu() { ImportWeapons(); BuildWeapons(); }

    // ================================================================= hình
    public static void ImportWeapons()
    {
        Directory.CreateDirectory(WP); var s = Img.Load(WP_RAW + "weapons.png"); for (int i = 0; i < s.p.Length; i++) { s.p[i].a = (byte)(255 * Smooth(.08f, .92f, s.p[i].a / 255f)); if (s.p[i].a < 4) s.p[i] = new Color32(0, 0, 0, 0); }
        // bề ngang (unit). Đế dép cùng tỉ lệ với mặt dép, chuối bị giẫm cùng tỉ lệ với chuối nằm đất
        string[] n = { "Slipper", "Slipper_Sole", "Hit_Burst", "Banana_Fly", "Banana_Ground", "Banana_Skid" }; var c = new Img[6]; for (int i = 0; i < 6; i++) c[i] = Cell(s, 3, 2, i); float slip = .98f * PPU_CHAR / c[0].w, peel = 1.02f * PPU_CHAR / c[4].w; float[] k = { slip, slip, 1.12f * PPU_CHAR / c[2].w, .92f * PPU_CHAR / c[3].w, peel, peel };
        const int W = 256, H = 128, CW = 85, CH = 64; var o = new Img(W, H * 2); var meta = new SpriteMetaData[6];
        for (int i = 0; i < 6; i++) { var g = c[i].Scale(k[i]); int x = i % 3 * CW + (CW - g.w) / 2, y = H * 2 - (i / 3 + 1) * 128 + (128 - g.h) / 2; o.Blit(g, x, y); meta[i] = new SpriteMetaData { name = "Throw_" + n[i], rect = new Rect(x, y, g.w, g.h), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f, .5f) }; }
        Bleed(o, 3); string p = WP + "Throw_Items.png"; o.Save(p); ImportArtSprite(p, PPU_CHAR, meta, true, 256, TextureImporterFormat.ASTC_4x4); FixSpriteIds(p);

        // vệt bay: một dải trắng thon dần và hai nét mảnh hai bên, như nét tốc độ trong truyện tranh. x = 0 là đầu dải (sát chiếc dép)
        const int TW = 128, TH = 32; var t = new Img(TW, TH); for (int y = 0; y < TH; y++) for (int x = 0; x < TW; x++)
            {
                float u = (x + .5f) / TW, v = Mathf.Abs((y + .5f) / TH - .5f) * 2; float body = .56f * Mathf.Pow(1 - u, .75f) * Mathf.Clamp01(u * 14 + .35f), a = 1 - Smooth(body - .10f, body + .03f, v);
                float line = Smooth(.10f, .20f, u) * (1 - Smooth(.42f, .66f, u)), w = .10f * line; a = Mathf.Max(a, line * (1 - Smooth(w * .5f, w + .06f, Mathf.Abs(v - .82f)))); t.p[y * TW + x] = new Color(1, 1, 1, Mathf.Clamp01(a));
            }
        p = WP + "Throw_Trail.png"; t.Save(p); ImportArtSprite(p, 100, null, true, 128, TextureImporterFormat.ASTC_4x4); AssetDatabase.SaveAssets();
    }
    private static Sprite WpSpr(string n) { foreach (var o in AssetDatabase.LoadAllAssetsAtPath(WP + "Throw_Items.png")) if (o is Sprite s && s.name == "Throw_" + n) return s; Debug.LogError("[Weapons] thieu sprite " + n); return null; }

    // ================================================================= cấu hình object trong scene
    public static void BuildWeapons()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Weapons] Dang Play, khong dung."); return; }
        var sp = UnityEngine.Object.FindObjectOfType<PlayerWeaponSpawner>(true); if (sp == null) { Debug.LogError("[Weapons] Khong thay Player_Weapon_Spawner"); return; }
        _mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat"); _shadow = Load<Sprite>("Objects/Shadow.png"); var slip = sp.transform.Find("Prefabs/Slipper"); var ban = sp.transform.Find("Prefabs/Banana");

        // dép: bay nhanh, vừa xoay vừa lật mặt, kéo vệt; trúng chó thì bung sao
        Weapon(slip, new Vector2(.5f, .5f), Vector2.zero, -.68f, new Vector2(.62f, .22f)); Move(slip, 14f, .30f, .16f, new Vector2(.6f, 1.8f), .28f, .1f, -.6f); Trail(slip, .15f, .40f);
        Model(slip, "Slipper", "Slipper_Sole", null, null, 620f, 1.6f, true); Life(slip, 3f, .5f);

        // chuối: ném vồng ngắn, rơi xuống nằm chờ; vùng giẫm nằm ngang bàn chân chó
        Weapon(ban, new Vector2(.8f, .6f), new Vector2(0, -.3f), -.86f, new Vector2(.80f, .26f)); Move(ban, 14f, .42f, .30f, new Vector2(.9f, 1.3f), 0f, .1f, -.66f);
        Model(ban, "Banana_Fly", null, "Banana_Ground", "Banana_Skid", 420f, 0f, false); Life(ban, 10f, .45f);

        // tay ném của nhân vật đang dùng: đúng chỗ bàn tay ở khung hình vung tay tới trước
        foreach (var a in UnityEngine.Object.FindObjectsOfType<PlayerThrowItemAction>()) { var pt = a.transform.Find("Point_Throw"); if (pt != null) { pt.localPosition = new Vector3(1.2f, .15f, 0); EditorUtility.SetDirty(pt); } }
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); Debug.Log("[Weapons] Da cau hinh dep, chuoi trong " + SceneManager.GetActiveScene().name);
    }

    private static void Weapon(Transform t, Vector2 hit, Vector2 hitAt, float shadowY, Vector2 shadow)
    {
        var sg = Ensure<SortingGroup>(t.gameObject); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER; var rb = t.GetComponent<Rigidbody2D>(); rb.interpolation = RigidbodyInterpolation2D.Interpolate; rb.collisionDetectionMode = CollisionDetectionMode2D.Continuous; rb.constraints = RigidbodyConstraints2D.FreezeRotation; rb.gravityScale = 0;
        t.GetComponent<BoxCollider2D>().enabled = false;                       // chỉ dùng vùng va chạm ở ObjInteraction
        var it = t.Find("ObjInteraction"); var c = it.GetComponent<BoxCollider2D>(); c.size = hit; c.offset = hitAt; c.isTrigger = true;
        Ref(it.GetComponent<ItemThrowableInteraction>(), "targetMask", LayerMask.GetMask("Obstacle", "Environment", "Dog_Passive", "Dog_Solid"), "_WaterMask", 1 << 7, "_HitDogHeight", .9f);
        var sh = WChild(t, "Shadow"); sh.localPosition = new Vector3(0, shadowY, 0); sh.localScale = new Vector3(shadow.x / 2, shadow.y / 2, 1); var r = Ensure<SpriteRenderer>(sh.gameObject); r.sprite = _shadow; r.sharedMaterial = _mat; r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = -2; r.color = new Color(1, 1, 1, .55f);
    }
    private static void Move(Transform t, float max, float minTime, float arc, Vector2 limit, float side, float hitH, float groundH) => Ref(t.GetComponentInChildren<ItemThrowableInputMovement>(true), "_MaxDistance", max, "_MinFlightTime", minTime, "_ArcPerDistance", arc, "_ArcLimit", limit, "_SideCurve", side, "_HitHeight", hitH, "_GroundHeight", groundH);
    private static void Life(Transform t, float life, float leave) => Ref(t.GetComponentInChildren<ItemThrowableDespawn>(true), "_Time_LifeTime", life, "_Time_DespawnDelay", leave);

    private static void Trail(Transform t, float time, float width)
    {
        var g = WChild(t, "Trail"); var tr = Ensure<TrailRenderer>(g.gameObject); tr.time = time; tr.startWidth = tr.endWidth = width; tr.minVertexDistance = .06f; tr.numCornerVertices = 2; tr.numCapVertices = 0; tr.textureMode = LineTextureMode.Stretch; tr.alignment = LineAlignment.View; tr.autodestruct = false; tr.emitting = true; tr.shadowCastingMode = ShadowCastingMode.Off; tr.receiveShadows = false; tr.generateLightingData = false;
        var c = new Gradient(); c.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(new Color(.90f, .97f, 1), 1) }, new[] { new GradientAlphaKey(.95f, 0), new GradientAlphaKey(.85f, .5f), new GradientAlphaKey(.35f, 1) }); tr.colorGradient = c;
        tr.sharedMaterial = Mat("M_Throw_Trail", "Universal Render Pipeline/2D/Sprite-Unlit-Default", m => m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(WP + "Throw_Trail.png"))); tr.sortingLayerName = UPRIGHT_LAYER; tr.sortingOrder = -1;
    }

    private static void Model(Transform t, string fly, string back, string ground, string skid, float spin, float flip, bool burst)
    {
        var m = t.Find("Model"); var r = m.GetComponent<SpriteRenderer>(); r.sprite = WpSpr(fly); r.color = Color.white; r.sharedMaterial = _mat; r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = 0; m.localScale = Vector3.one;
        SpriteRenderer hb = null; if (burst) { var b = WChild(t, "Hit_Burst"); hb = Ensure<SpriteRenderer>(b.gameObject); hb.sprite = WpSpr("Hit_Burst"); hb.sharedMaterial = _mat; hb.sortingLayerName = UPRIGHT_LAYER; hb.sortingOrder = 3; hb.enabled = false; }
        var od = t.Find("Dust"); if (od != null) UnityEngine.Object.DestroyImmediate(od.gameObject); var ps = Particles("Dust", t, Vector3.zero, "Puff", UPRIGHT_LAYER, ground != null ? -1 : 2, 0, .34f, new Color(1, .97f, .90f, .9f), .16f, .34f, 1.5f, new Vector3(.2f, .1f, 0)); ps.gameObject.layer = t.gameObject.layer;
        var mn = ps.main; mn.prewarm = false; mn.loop = false; mn.playOnAwake = false; mn.maxParticles = 24; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Circle; sh.radius = .14f; sh.rotation = Vector3.zero; sh.scale = new Vector3(1, .6f, 1); var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, 1, 1, .3f)); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var im = Ensure<ItemThrowableModel>(m.gameObject); var tr = t.Find("Trail"); Ref(im, "_ObjCtrl", t.GetComponent<ItemThrowableCtrl>(), "_Renderer", r, "_SpriteFly", WpSpr(fly), "_SpriteBack", back != null ? WpSpr(back) : null, "_SpriteGround", ground != null ? WpSpr(ground) : null, "_SpriteTrampled", skid != null ? WpSpr(skid) : null, "_SpinSpeed", spin, "_FlipSpeed", flip, "_Shadow", t.Find("Shadow"), "_Trail", tr != null ? tr.GetComponent<TrailRenderer>() : null, "_HitBurst", hb, "_Dust", ps);
        Ref(t.GetComponent<ItemThrowableCtrl>(), "_ObjModel", im);
    }
    private static Transform WChild(Transform p, string n) { var c = p.Find(n); if (c != null) return c; var g = new GameObject(n) { layer = p.gameObject.layer }; g.transform.SetParent(p, false); return g.transform; }
}
#endif
