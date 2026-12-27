// Bến câu mới của Scene_AI_9: cầu ván ra sông, chòi lá, thuyền nan, ông câu cá cầm cần dài. Hình do ChatGPT vẽ, tờ gốc và đề bài ở ArtSource/Fishing_Dock.
// Bỏ tấm hình bến cũ (cả dải bờ là một ảnh), để lộ bờ cỏ viền đá cuội sẵn có của làng. Scene_AI_8 trở về trước vẫn dùng bến cũ.
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

public static partial class VillageNatural
{
    private const string FD = "Assets/_Data/Sprites/6.Fishing_Dock/", FD_GROUP = "Ben_Cau_Moi";
    // Ảnh sàn gốc 1536 x 1024, 86 px một ô. Mọi toạ độ dưới đây tính theo pixel của ảnh đó cho dễ dò
    private static readonly Vector2 FD_O = new Vector2(59.77f, -24.14f);
    private static Vector2 Fd(float px, float py) => new Vector2(FD_O.x + px / 86f, FD_O.y - py / 86f);

    // Chỗ player ngồi câu (bàn chân), chỗ ông câu cá (chân ghế bên trái)
    public static readonly Vector2 FD_SEAT = new Vector2(75.45f, -31.2f), FD_UNCLE = new Vector2(74.15f, -28.6f);

    [MenuItem("Tools/Village Natural/25. Ben cau moi (Scene_AI_9)")]
    public static void BuildFishingDock()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Ben cau] Dang Play, khong dung."); return; }
        if (SceneManager.GetActiveScene().path != ST_SCENE) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ST_SCENE); }
        if (!Attach(false)) return;
        FdImport();

        var buildings = _root.Find("Buildings"); foreach (var n in new[] { "Ben_Thuyen", FD_GROUP }) { var old = buildings.Find(n); if (old != null) Object.DestroyImmediate(old.gameObject); }
        foreach (var t in Object.FindObjectsOfType<Transform>()) if (t != null && t.name == "NPC_Fisherman (cau ca dau ben thuyen)") Object.DestroyImmediate(t.gameObject);
        var g = new GameObject(FD_GROUP).transform; g.SetParent(buildings, false); g.position = Vector3.zero;

        FdDeck(g); FdHut(g); FdUncle(g); FdWalls(g); FdPlants(g); FdFishing(); StLowCover();
        SetupPathfinding(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); Debug.Log("[Ben cau] Da dung xong ben cau moi.");
    }

    // ================================================================= nhập hình
    private static void FdImport()
    {
        ImportArtSprite(FD + "Ben_San.png", 86); foreach (var n in new[] { "Ben_Choi", "Ben_Thuyen_Nan", "Ben_Gio_Ca", "Ben_Nom", "Ben_Met_Ca", "Ben_Chum", "Ben_Gia_Can" }) ImportArtSprite(FD + n + ".png", 110);
        SpriteMetaData[] Grid(string n, int cols, int rows, int w, int h, Vector2 pivot) { var l = new List<SpriteMetaData>(); for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) l.Add(new SpriteMetaData { name = n + "_" + (r * cols + c), rect = new Rect(c * w, (rows - 1 - r) * h, w, h), alignment = (int)SpriteAlignment.Custom, pivot = pivot }); return l.ToArray(); }
        ImportArtSprite(FD + "Ong_Cau_Ca.png", 110, Grid("Ong_Cau_Ca", 2, 3, 452, 220, new Vector2(0.01632f, 0.02744f))); FixSpriteIds(FD + "Ong_Cau_Ca.png");
        ImportArtSprite(FD + "Anh_Cau_Ao_Sen.png", 110, Grid("Anh_Cau_Ao_Sen", 2, 3, 484, 224, new Vector2(0.01495f, 0.03724f))); FixSpriteIds(FD + "Anh_Cau_Ao_Sen.png");
        ImportArtSprite(FD + "Gon_Nuoc.png", 100, Grid("Gon_Nuoc", 4, 2, 204, 92, new Vector2(.5f, .5f))); FixSpriteIds(FD + "Gon_Nuoc.png");
    }
    private static Sprite FdSpr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(FD + n + ".png");
    private static Dictionary<string, Sprite> FdSheet(string n) { var d = new Dictionary<string, Sprite>(); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(FD + n + ".png")) if (o is Sprite s) d[s.name] = s; return d; }

    private static RuntimeAnimatorController FdClip(string name, string sheet, int[] frames, float[] times)
    {
        var s = FdSheet(sheet); var k = new ObjectReferenceKeyframe[frames.Length + 1]; float t = 0; for (int i = 0; i < frames.Length; i++) { k[i] = new ObjectReferenceKeyframe { time = t, value = s[sheet + "_" + frames[i]] }; t += times[i % times.Length]; } k[frames.Length] = new ObjectReferenceKeyframe { time = t, value = k[0].value };
        var c = new AnimationClip { frameRate = 30, name = name }; AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k); return FdController(name, c);
    }
    private static RuntimeAnimatorController FdController(string name, AnimationClip c)
    {
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, st); c = SaveAsset(c, FD + name + ".anim"); string p = FD + name + ".controller"; var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(p);
        if (ctrl == null) return AnimatorController.CreateAnimatorControllerAtPathWithClip(p, c); ctrl.layers[0].stateMachine.states[0].state.motion = c; EditorUtility.SetDirty(ctrl); return ctrl;
    }
    private static Animator FdAnim(GameObject g, RuntimeAnimatorController c) { var a = g.AddComponent<Animator>(); a.runtimeAnimatorController = c; a.cullingMode = AnimatorCullingMode.CullCompletely; return a; }

    // ================================================================= sàn, gợn nước quanh chân cột, thuyền
    private static void FdDeck(Transform g)
    {
        const string GROUND = GROUND_LAYER; var deck = FdSpr("Ben_San"); LmAdd(g, "San", deck, 0, 0, GROUND, 30).transform.position = Fd(33 + deck.rect.width * .5f, 194 + deck.rect.height * .5f);

        // bóng sàn đổ xuống nước
        var soft = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Sprites/4.Village_Asset_04/Water_Deco/Dock_Shadow.png");
        void Shade(string n, float x0, float y0, float x1, float y1) { var r = LmAdd(g, n, soft, 0, 0, GROUND, 27); Vector2 a = Fd(x0, y0), b = Fd(x1, y1); r.transform.position = (a + b) * .5f; r.drawMode = SpriteDrawMode.Sliced; r.size = new Vector2(Mathf.Abs(b.x - a.x), Mathf.Abs(b.y - a.y)); }
        Shade("Bong_San", 590, 690, 1500, 800); Shade("Bong_Loi_Ra", 270, 600, 580, 680); Shade("Bong_Tren_Dat", 20, 585, 300, 645);

        var posts = new[] { new Vector3(376, 720, .85f), new Vector3(605, 821, 1), new Vector3(828, 821, 1), new Vector3(962, 857, 1.25f), new Vector3(1131, 821, 1), new Vector3(1413, 821, 1) }; var ctrl = new RuntimeAnimatorController[4];
        for (int p = 0; p < 4; p++) { var f = new int[8]; for (int i = 0; i < 8; i++) f[i] = (i + p * 2) % 8; ctrl[p] = FdClip("Gon_Nuoc_" + p, "Gon_Nuoc", f, new[] { .17f }); }
        var ring = FdSheet("Gon_Nuoc")["Gon_Nuoc_0"]; for (int i = 0; i < posts.Length; i++) { var r = LmAdd(g, "Gon_Nuoc_" + i, ring, 0, 0, GROUND, 31); r.transform.position = Fd(posts[i].x, posts[i].y); r.transform.localScale = Vector3.one * posts[i].z; FdAnim(r.gameObject, ctrl[i % 4]); }

        // thuyền nan buộc cạnh thang, nhấp nhô theo sóng
        var boat = new GameObject("Thuyen_Nan").transform; boat.SetParent(g, false); boat.position = Fd(735, 985); var sh = LmAdd(boat, "Bong", soft, .1f, -.55f, GROUND, 28); sh.drawMode = SpriteDrawMode.Sliced; sh.size = new Vector2(3.3f, .9f); sh.color = new Color(1, 1, 1, .8f);
        var hull = LmAdd(boat, "Than", FdSpr("Ben_Thuyen_Nan"), 0, 0, GROUND, 29); var wave = new AnimationClip { frameRate = 30, name = "Thuyen_Nan" }; var y = new AnimationCurve(); var z = new AnimationCurve(); for (int i = 0; i <= 8; i++) { float a = i / 8f * Mathf.PI * 2; y.AddKey(i * .45f, Mathf.Sin(a) * .06f); z.AddKey(i * .45f, Mathf.Sin(a + .9f) * 1.2f); }
        wave.SetCurve("", typeof(Transform), "localPosition.y", y); wave.SetCurve("", typeof(Transform), "localEulerAngles.z", z); FdAnim(hull.gameObject, FdController("Thuyen_Nan", wave));
    }

    // ================================================================= chòi lá và đồ nghề trên sàn
    private static GameObject FdStand(Transform g, string name, string sprite, Vector2 foot, float shadowW, float shadowA = .5f)
    {
        var o = Upright(g, name, foot.x, foot.y); var s = FdSpr(sprite); LmShadow(o.transform, 0, -FOOT + .04f, shadowW, shadowW * .24f, shadowA); LmAdd(o.transform, "Hinh", s, 0, -FOOT + s.bounds.size.y * .5f, UPRIGHT_LAYER, 0); return o;
    }
    private static void FdHut(Transform g)
    {
        FdStand(g, "Choi_La", "Ben_Choi", new Vector2(69.35f, -28f), 4.6f, .55f);
        FdStand(g, "Gia_Can_Cau", "Ben_Gia_Can", new Vector2(72.75f, -28.05f), 1.4f, .4f);
        var tray = LmAdd(g, "Met_Ca", FdSpr("Ben_Met_Ca"), 0, 0, UPRIGHT_LAYER, 1); tray.transform.position = new Vector3(67.75f, -31.3f, 0);      // mẹt cá nằm bẹt trên sàn, người đi qua phía trên
        FdStand(g, "Nom_Ca", "Ben_Nom", new Vector2(60.05f, -28.35f), .9f, .5f);
    }

    // ================================================================= ông câu cá
    private static void FdUncle(Transform g)
    {
        int[] frames = { 0, 2, 0, 5, 0, 2, 5, 1, 3, 4, 5 }; float[] times = { 1.1f, .16f, .9f, 1f, .8f, .16f, .7f, .45f, .5f, .9f, .8f }; var c = FdClip("Ong_Cau_Ca", "Ong_Cau_Ca", frames, times); var young = FdClip("Anh_Cau_Ao_Sen", "Anh_Cau_Ao_Sen", frames, times);
        var o = Upright(g, "Ong_Cau_Ca", FD_UNCLE.x, FD_UNCLE.y); LmShadow(o.transform, .72f, -FOOT + .02f, 1.7f, .4f, .5f); var r = LmAdd(o.transform, "Hinh", FdSheet("Ong_Cau_Ca")["Ong_Cau_Ca_0"], 0, -FOOT, UPRIGHT_LAYER, 0); FdAnim(r.gameObject, c);

        // anh câu cá ở ao sen cũng cầm cần ngắn cũn như vậy: vẫn người đó, đổi sang cần dài cho phao nằm trên mặt nước
        foreach (var t in Object.FindObjectsOfType<Transform>())
        {
            if (!t.name.StartsWith("NPC_Fisherman (cau ca ben ao sen)")) continue; var s = t.Find("Sprite"); if (s == null) continue; var sr = s.GetComponent<SpriteRenderer>(); bool left = sr.flipX || s.lossyScale.x < 0;
            var an = s.GetComponent<Animator>(); if (an != null) { an.runtimeAnimatorController = null; an.runtimeAnimatorController = young; }
            s.localPosition = new Vector3(left ? 1.15f : -1.15f, -FOOT, 0); sr.sprite = FdSheet("Anh_Cau_Ao_Sen")["Anh_Cau_Ao_Sen_0"]; EditorUtility.SetDirty(sr);
        }
    }

    // ================================================================= chặn đường đi: chỉ đi được trên bãi đất và mặt sàn
    private static void FdWalls(Transform g)
    {
        // Khối va chạm của player nằm từ trên bàn chân 0,25 tới 1,17 ô: mép trên của sàn phải nới lên, mép dưới gần sát mép sàn
        const float UP = 1.05f, LOW = .22f; Vector2 U(float x, float y) { var p = Fd(x, y); p.y += UP; return p; } Vector2 L(float x, float y) { var p = Fd(x, y); p.y += LOW; return p; }
        void Wall(string n, params Vector2[] p) { var o = new GameObject(n) { layer = _obstacle }; o.transform.SetParent(g, false); o.transform.position = Vector3.zero; var c = o.AddComponent<PolygonCollider2D>(); c.pathCount = 1; c.SetPath(0, p); }
        Wall("Chan_Tren", new Vector2(55.4f, -26.2f), new Vector2(57.4f, -26.5f), new Vector2(59.2f, -26.9f), new Vector2(60.3f, -27.6f), U(75, 445), U(604, 445), U(616, 290), U(1378, 290), L(1440, 676), new Vector2(88f, L(0, 676).y), new Vector2(88f, -22.6f), new Vector2(55.4f, -22.6f));
        Wall("Chan_Duoi", new Vector2(88f, L(0, 677).y), L(1440, 677), L(580, 677), L(580, 597), L(100, 597), new Vector2(61f, -31.9f), new Vector2(60.1f, -32.9f), new Vector2(58.6f, -33.8f), new Vector2(57.4f, -34.9f), new Vector2(57f, -36.6f), new Vector2(88f, -36.6f));
        var hut = new GameObject("Chan_Choi") { layer = LayerMask.NameToLayer("Environment") }; hut.transform.SetParent(g, false); hut.transform.position = new Vector3(69.4f, -26.75f, 0); Box(hut, Vector2.zero, new Vector2(4.5f, .75f)); Box(hut, new Vector2(3.35f, 0), new Vector2(1.2f, .75f));
        var man = new GameObject("Chan_Ong_Cau") { layer = LayerMask.NameToLayer("Environment") }; man.transform.SetParent(g, false); man.transform.position = new Vector3(FD_UNCLE.x + .62f, FD_UNCLE.y + .75f, 0); Box(man, Vector2.zero, new Vector2(1.95f, .8f));
    }

    // ================================================================= cây cỏ ven bờ, lấy lại cây sẵn có trong làng cho cùng nét
    private static void FdPlants(Transform g)
    {
        var k = new GameObject("Cay_Ven_Bo").transform; k.SetParent(g, false);
        void Put(string group, string n, float x, float y, float s = 1) { Transform src = null; foreach (Transform t in _root.Find(group)) if (t.name == n) { src = t; break; } if (src == null) { Debug.LogWarning("[Ben cau] khong co " + n); return; } var c = Object.Instantiate(src.gameObject, k); c.name = n; var p = src.position; c.transform.position = new Vector3(x, y + FdFoot(src), p.z); c.transform.localScale = src.localScale * s; }
        Put("Trees", "Bamboo_Clump", 57.6f, -22.4f); Put("Trees", "Bamboo_Clump", 61.3f, -18.7f); Put("Bushes", "Bush_Azalea", 60.4f, -24.6f); Put("Bushes", "Bush_Round", 57.2f, -25.4f); Put("Bushes", "Hibiscus_Bush", 59.6f, -20.9f); Put("Bushes", "Bush_Jasmine", 62.2f, -22.4f);
        Put("Bushes", "Reed_Clump", 62.9f, -25.9f); Put("Bushes", "Reed_Clump", 64.6f, -20.3f); Put("Bushes", "Reed_Clump", 62.9f, -34.3f); Put("Bushes", "Reed_Clump", 65f, -38.4f);
        Put("Bushes", "Bush_Marigold", 60.75f, -32.25f, .62f); Put("Bushes", "Bush_Azalea", 60.4f, -35.3f); Put("Bushes", "Bush_Jasmine", 59.6f, -38.1f); Put("Trees", "Bamboo_Clump", 61.2f, -41.5f); Put("Bushes", "Hibiscus_Bush", 63.8f, -41f); Put("Bushes", "Bush_Round", 65.6f, -43.2f);
        Put("Water_Deco", "LilyPads_Lotus", 64.9f, -26.7f); Put("Water_Deco", "LilyPads_Lotus", 65.2f, -35.6f, .9f); Put("Water_Deco", "LilyPads_Lotus", 73.6f, -37.4f, .9f); Put("Water_Deco", "LilyPads_Lotus", 80.6f, -25.6f);
    }
    // vị trí của mỗi loại cây so với gốc cây (có cây đặt theo gốc + FOOT, có cây đặt theo tâm hình)
    private static float FdFoot(Transform t) { if (t.GetComponent<UnityEngine.Rendering.SortingGroup>() != null) return FOOT; var r = t.GetComponent<SpriteRenderer>(); return r != null ? t.position.y - r.bounds.min.y : 0; }

    // ================================================================= chỗ ngồi câu, vùng câu, dấu chỉ
    public static void FdFishing()
    {
        var lake = Object.FindObjectOfType<LakeFishingManager>(); if (lake == null) return; StSet(lake, "_Pos_Player_Fishing", new Vector3(FD_SEAT.x, FD_SEAT.y + 1.15f, 0));
        var a = lake.GetComponentInChildren<PolygonCollider2D>(); var w = new[] { new Vector2(73.2f, -31.6f), new Vector2(76.8f, -31.6f), new Vector2(76.6f, -28.9f), new Vector2(73.2f, -28.9f) }; var pts = new Vector2[4]; for (int i = 0; i < 4; i++) pts[i] = (Vector2)a.transform.InverseTransformPoint(w[i]) - a.offset; a.SetPath(0, pts); EditorUtility.SetDirty(a); EditorUtility.SetDirty(lake);
        var guide = Object.FindObjectOfType<AreaGuideManager>(); if (guide != null)
        {
            var areas = (List<GuideArea>)typeof(AreaGuideManager).GetField("_Areas", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance).GetValue(guide);
            foreach (var x in areas) if (x.Id == "fish") { x.Point = FD_SEAT; x.Inside = new Rect(73.2f, -32.2f, 3.8f, 3.4f); } EditorUtility.SetDirty(guide);
        }
        // bước chân trên ván: lối ra và mặt sàn (toạ độ player cao hơn bàn chân 0,95 ô)
        var steps = Object.FindObjectOfType<PlayerSound>(); if (steps != null) StSet(steps, "_WoodAreas", new List<Rect> { new Rect(60.3f, -30.9f, 6.5f, 2.8f), new Rect(66.4f, -31.9f, 10.4f, 5.5f) });
        var mark = GameObject.Find("Story/Cho_Cau_Ca"); if (mark != null) { mark.transform.position = new Vector3(FD_SEAT.x - .1f, FD_SEAT.y, 0); StSet(mark.GetComponent<FishingSpotMarker>(), "_ArrowHeight", 1.25f); mark.transform.Find("Mui_Ten").localPosition = new Vector3(0, 1.25f, 0); }
    }
}
#endif
