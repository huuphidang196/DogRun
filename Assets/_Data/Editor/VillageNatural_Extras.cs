// Phần bổ sung chạy SAU khi dựng làng (Build tự gọi), hoặc chạy riêng trên cảnh đang có mà không phải dựng lại:
//   cờ bay, gian hàng ông lão, tàu chạy theo chu kỳ + gác chắn, vùng lệch camera, giới hạn đi lại (bờ phía tây, cổng làng).
// Xử lý ảnh cho phần này nằm ở VillageNatural_ExtrasArt.cs.
#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class VillageNatural
{
    private const string LANG = "Assets/_Data/Resources/SO/System/Language/";
    private static readonly Vector2 STALL = new Vector2(-60.4f, -37f);      // chân gian hàng (toạ độ thiết kế)
    private const float STALL_W = 7.92f;                                     // 6.6 cũ x 1.2

    private static bool Attach(bool fields = true)
    {
        var r = GameObject.Find(ROOT); if (r == null) { Debug.LogWarning("[Village Natural] Chưa dựng làng."); return false; }
        if (fields && _gDirt == null) BuildFields(); IndexSprites(); _root = r.transform; _groups = new Dictionary<string, Transform>(); foreach (Transform t in _root) _groups[t.name] = t;
        _obstacle = LayerMask.NameToLayer("Obstacle"); _mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat"); _shadow = Load<Sprite>("Objects/Shadow.png");
        _windTree = Load<Material>("Materials/M_Wind_Tree.mat"); _windBush = Load<Material>("Materials/M_Wind_Bush.mat"); _flag = Load<Material>("Materials/M_Flag.mat");
        _foot = _foot ?? new List<Rect>(); _look = _look ?? new List<Vector2>(); _solid = _solid ?? new List<Vector3>(); _walkId = _walkId ?? new Dictionary<string, int>(); return true;
    }

    [MenuItem("Tools/Village Natural/7. Extras (co, gian hang, tau, gioi han)")]
    public static void Extras()
    {
        if (!Attach()) return;
        WaveFlags(); SetupStall(); SetupTrain(); SetupCamera(); SolidProps(); WalkLimits();
        AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(_root.gameObject.scene);
    }

    // gán trường private [SerializeField]: tên, giá trị, tên, giá trị...
    private static void SetFields(Component c, params object[] kv)
    {
        var so = new SerializedObject(c);
        for (int i = 0; i < kv.Length; i += 2)
        {
            var p = so.FindProperty((string)kv[i]); object v = kv[i + 1]; if (p == null) { Debug.LogError("Không có trường " + kv[i] + " trong " + c.GetType().Name); continue; }
            if (v is float f) p.floatValue = f; else if (v is Vector2 v2) p.vector2Value = v2; else if (v is Object o) p.objectReferenceValue = o; else if (v is string s) p.stringValue = s;
            else if (v is string[] a) { p.arraySize = a.Length; for (int k = 0; k < a.Length; k++) p.GetArrayElementAtIndex(k).stringValue = a[k]; }
        }
        so.ApplyModifiedPropertiesWithoutUndo();
    }

    private static GameObject Child(Transform parent, string name, Vector3 local)
    {
        var old = parent.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject);
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = local; return g;
    }

    // ================================================================ CỜ
    private static int _flagSeed;

    // attach: điểm buộc cờ, ở giữa mép trong (toạ độ của parent); h: chiều cao lá cờ; dir: 1 bay sang phải, -1 sang trái
    private static void FlagCloth(Transform parent, string cloth, Vector2 attach, float h, int dir, int order)
    {
        var s = Spr(cloth); var m = Load<Material>("Materials/M_" + cloth + ".mat"); var c = m.GetVector("_Cloth"); Vector2 b = s.bounds.size; float k = h / (b.y * (c.w - c.y));
        var g = Child(parent, "La_Co", attach - new Vector2((c.x - .5f) * b.x * k * dir, ((c.y + c.w) * .5f - .5f) * b.y * k)); g.transform.localScale = new Vector3(k * dir, k, 1);
        var r = Render(g, s, UPRIGHT_LAYER, order); r.sharedMaterial = m; r.color = new Color(1, 1, Mathf.Repeat(_flagSeed++ * .37f, 1), 1);      // kênh xanh = lệch pha
    }

    private static void WaveFlags()
    {
        _flagSeed = 0;
        foreach (Transform t in Group("Props"))
        {
            if (t.name != "Flag_Vietnam" && t.name != "Flag_Festival") continue;
            bool vn = t.name == "Flag_Vietnam"; var sr = t.Find("Sprite").GetComponent<SpriteRenderer>(); int dir = sr.flipX ? -1 : 1; float k = sr.transform.localScale.x; Vector2 c = sr.transform.localPosition;
            sr.sprite = Spr(vn ? "Flag_Pole_VN" : "Flag_Pole_Fest"); sr.sharedMaterial = _mat;
            Vector2 P(float x, float y, float w, float h) => c + new Vector2((x - w * .5f) * dir, h * .5f - y) * .01f * k;                            // pixel ảnh gốc -> toạ độ trong object
            if (vn) FlagCloth(t, "Flag_Cloth_VN", P(46.5f, 76, 185, 307), .92f * k, dir, 1); else FlagCloth(t, "Flag_Cloth_Fest", P(30.5f, 97, 163, 299), 1.32f * k, dir, 1);
        }
        // cờ trước đây vẽ dính trong ảnh sân đa
        var dz = Group("Buildings").Find("Cay_Da_Gieng_Lang"); var bs = dz.Find("Base").GetComponent<SpriteRenderer>(); bs.sprite = Spr("Banyan_Square_NoFlag"); float u = bs.bounds.size.x / 787f; var tl = new Vector2(-787 * .5f * u, 825 * .5f * u);
        for (int i = 0; i < 2; i++)
        {
            float px = i == 0 ? 95 : 691.4f, foot = tl.y - 549 * u + FOOT; var g = Child(dz, i == 0 ? "Co_Trai" : "Co_Phai", new Vector3(tl.x + px * u, foot, 0));
            var sg = g.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER; FlagCloth(g.transform, "Flag_Cloth_VN", new Vector2(0, tl.y - 378.5f * u - foot), 58 * u, i == 0 ? -1 : 1, 0);
        }
        // ... và trên nóc trụ sở xã
        var ub = Group("Buildings").Find("Uy_Ban_Xa"); var us = ub.Find("Sprite").GetComponent<SpriteRenderer>(); us.sprite = Spr("Uy_Ban_Xa_NoFlag"); u = us.bounds.size.x / 492f;
        FlagCloth(ub, "Flag_Cloth_VN", (Vector2)us.transform.localPosition + new Vector2((250.6f - 246) * u, (209 - 41.8f) * u), 46 * u, 1, 1);
    }

    // ================================================================ GIAN HÀNG ÔNG LÃO
    private static GameObject Upright(Transform parent, string name, float x, float y)
    {
        var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.localPosition = new Vector3(x, y + FOOT, 0);
        var sg = g.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER; return g;
    }

    private static void FootShadow(GameObject g, float x, float w, float h, float a)
    {
        var s = new GameObject("Shadow"); s.transform.SetParent(g.transform, false); s.transform.localPosition = new Vector3(x, .2f - FOOT, 0); s.transform.localScale = new Vector3(w / 2f, h / 2f, 1);
        Render(s, _shadow, UPRIGHT_LAYER, -1).color = new Color(1, 1, 1, a);
    }

    // đường cong êm: thời gian, giá trị, thời gian, giá trị...
    private static AnimationCurve Ease(params float[] f) { var q = new Keyframe[f.Length / 2]; for (int i = 0; i < q.Length; i++) q[i] = new Keyframe(f[i * 2], f[i * 2 + 1], 0, 0); return new AnimationCurve(q); }

    private static void SetupStall()
    {
        var mk = Group("Market");
        foreach (var n in new[] { "18_Stall_With_OldMan", "Gian_Hang_Ong_Lao", "Chieu_Truoc_Gian_Hang", "Cong_Den_Long", "Loi_Chao_Ong_Lao", "Bieu_Tuong_Mua_Ban" }) { var old = mk.Find(n); if (old != null) Object.DestroyImmediate(old.gameObject); }
        var sp = SheetSprites(A4 + "Objects/Stall_OldMan.png"); float h = sp[0].bounds.size.y, w = STALL_W;

        // chiếu tròn viền đỏ vàng trải trước quầy: chỗ đứng để mua bán, có vòng sáng thở nhẹ
        var mat = new GameObject("Chieu_Truoc_Gian_Hang"); mat.transform.SetParent(mk, false); mat.transform.localPosition = new Vector3(STALL.x, STALL.y - 2.5f, 0); Render(mat, Spr("Shop_Mat"), GROUND_LAYER, 8);
        var glow = Child(mat.transform, "Vong_Sang", Vector3.zero); glow.transform.localScale = new Vector3(6.9f, 4.1f, 1); Render(glow, Spr("Puff"), GROUND_LAYER, 9).color = new Color(1, .9f, .45f, .3f);
        var gc = new AnimationClip { frameRate = 30, name = "Shop_Glow" }; Cv(gc, "", typeof(SpriteRenderer), "m_Color.a", Ease(0, .12f, 1.1f, .42f, 2.2f, .12f)); Loop(gc, A4 + "Anim/Shop_Glow.anim"); Anim(glow, Controller("Shop_Glow"));

        // cổng tre treo đèn lồng phía sau quầy
        var arch = Upright(mk, "Cong_Den_Long", STALL.x, STALL.y + 1.6f); var asp = Spr("Shop_Arch"); FootShadow(arch, -6, 2.6f, .9f, .3f); FootShadow(arch, 6, 2.6f, .9f, .3f);
        Render(Child(arch.transform, "Sprite", new Vector3(0, asp.bounds.size.y * .5f - FOOT, 0)), asp, UPRIGHT_LAYER, 0).sharedMaterial = Mat("M_Hang", "Village/Sprite Wind", m => { m.SetFloat("_Sway", 0); m.SetFloat("_Hang", .011f); });
        arch.layer = _obstacle; foreach (float x in new[] { -6f, 6f }) Circle(arch, new Vector2(x, .45f - FOOT), .62f);

        // quầy + ông lão vẫy tay
        var st = Upright(mk, "Gian_Hang_Ong_Lao", STALL.x, STALL.y); st.layer = _obstacle; FootShadow(st, 0, w * .96f, 2.5f, .34f); Box(st, new Vector2(0, h * .16f - FOOT), new Vector2(w * .82f, 2.1f));
        var v = Child(st.transform, "Sprite", new Vector3(0, -FOOT, 0)); Render(v, sp[0], UPRIGHT_LAYER, 0); var an = Anim(v, Controller("Stall_Shop"));
        var sign = Text(Child(st.transform, "Bang_Hieu", new Vector3(w * .2f, h * .658f - FOOT, 0)), new Vector2(w * .235f, h * .10f), new Color(.45f, .13f, .05f), 2); sign.enableAutoSizing = true; sign.fontSizeMin = 2; sign.fontSizeMax = 6f; sign.enableWordWrapping = false; sign.text = "MUA BÁN";
        SetFields(sign.gameObject.AddComponent<LocalizedText>(), "_Key", "market.sign", "_Text", sign);

        // biểu tượng giỏ hàng - đồng xu nhấp nhô trên mái
        float y0 = h + 1.35f - FOOT; var ic = Upright(mk, "Bieu_Tuong_Mua_Ban", STALL.x, STALL.y); ic.GetComponent<SortingGroup>().sortingOrder = 40; var iv = Child(ic.transform, "Icon", new Vector3(0, y0, 0)); Render(iv, Spr("Shop_Icon"), UPRIGHT_LAYER, 1);
        var halo = Child(iv.transform, "Hao_Quang", Vector3.zero); halo.transform.localScale = new Vector3(2f, 2f, 1); Render(halo, Spr("Puff"), UPRIGHT_LAYER, 0).color = new Color(1, .93f, .5f, .6f);
        var c = new AnimationClip { frameRate = 30, name = "Shop_Icon_Bob" }; var pos = new[] { AnimationCurve.Constant(0, 2.4f, 0), Ease(0, y0, 1.2f, y0 + .34f, 2.4f, y0), AnimationCurve.Constant(0, 2.4f, 0) }; var scl = new[] { Ease(0, 1, .12f, 1.06f, .3f, 1, 2.4f, 1), Ease(0, 1, .12f, .94f, .3f, 1, 2.4f, 1), AnimationCurve.Constant(0, 2.4f, 1) };
        for (int i = 0; i < 3; i++) { Cv(c, "", typeof(Transform), "m_LocalPosition." + "xyz"[i], pos[i]); Cv(c, "", typeof(Transform), "m_LocalScale." + "xyz"[i], scl[i]); }
        Loop(c, A4 + "Anim/Shop_Icon_Bob.anim"); Anim(iv, Controller("Shop_Icon_Bob"));
        Particles("Dom_Sang", ic.transform, new Vector3(0, 1.2f - FOOT, 0), "Puff", UPRIGHT_LAYER, 2, 5, 2.4f, new Color(1, .88f, .35f, .9f), .10f, .24f, .9f, new Vector3(8.4f, .6f, 0));

        // bong bóng lời chào: chữ thật (TextMeshPro) lấy theo Key nên đổi Việt / Anh được
        var hi = new GameObject("Loi_Chao_Ong_Lao"); hi.transform.SetParent(mk, false); hi.transform.localPosition = new Vector3(STALL.x, STALL.y + h * .5f, 0); var hg = hi.AddComponent<SortingGroup>(); hg.sortingLayerName = UPRIGHT_LAYER; hg.sortingOrder = 110;
        var bb = Child(hi.transform, "Bong_Bong", new Vector3(-w * .045f, h * .155f, 0)); var body = Child(bb.transform, "Khung", new Vector3(-1.5f, 1.2f, 0)); var br = Render(body, Spr("Bubble"), UPRIGHT_LAYER, 0); br.drawMode = SpriteDrawMode.Sliced; br.size = new Vector2(6, 1.5f);
        var tail = Child(bb.transform, "Duoi", Vector3.zero); tail.transform.localScale = new Vector3(1.15f, 1.15f, 1); Render(tail, Spr("Bubble_Tail"), UPRIGHT_LAYER, 1);
        var tx = Text(Child(body.transform, "Chu", Vector3.zero), new Vector2(5.4f, 1f), new Color(.33f, .16f, .07f), 2); tx.fontSize = 5.6f; tx.text = "Mua bán gì ở đây cháu ơi!";
        Vector2 ts = tx.GetPreferredValues(tx.text, 5.4f, 0); ts.x = Mathf.Min(ts.x, 5.4f); tx.rectTransform.sizeDelta = ts; br.size = ts + new Vector2(1.1f, .64f); body.transform.localPosition = new Vector3(-1.5f, .42f + br.size.y * .5f, 0);      // giống cách NpcGreeting tự co giãn khi chạy
        SetFields(hi.AddComponent<NpcGreeting>(), "_TextKeys", new[] { "market.greeting.1", "market.greeting.2", "market.greeting.3" }, "_Bubble", bb.transform, "_Background", br, "_Text", tx, "_Animator", an);

        // vùng mở bảng mua bán (Scene_AI_5 chưa có nên đứng ở chợ không mở được bảng)
        foreach (var m in Object.FindObjectsOfType<MarketAreaManager>(true))
        {
            var a = Child(m.transform, "Market_Area", Vector3.zero); a.layer = LayerMask.NameToLayer("Environment"); a.transform.position = _root.TransformPoint(new Vector3(STALL.x, STALL.y - 2.1f, 0));
            var bx = a.AddComponent<BoxCollider2D>(); bx.isTrigger = true; bx.size = new Vector2(7.2f, 3.2f); SetFields(m, "_MarketCollider", bx);
        }
        Language("VietnameseSO", GameLanguage.Vietnamese, "market.sign", "MUA BÁN", "market.greeting.1", "Mua bán gì ở đây cháu ơi!", "market.greeting.2", "Rau quả tươi ngon đây, ghé ông nhé!", "market.greeting.3", "Có gì bán cho ông không cháu?");
        Language("EnglishSO", GameLanguage.English, "market.sign", "SHOP", "market.greeting.1", "Buying or selling today, dear?", "market.greeting.2", "Fresh fruit and veggies, come on over!", "market.greeting.3", "Got anything to sell me, kid?");
    }

    private static TextMeshPro Text(GameObject g, Vector2 box, Color col, int order)
    {
        var t = g.AddComponent<TextMeshPro>(); t.font = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold SDF.asset"); t.color = col.linear; t.alignment = TextAlignmentOptions.Center; t.rectTransform.sizeDelta = box;
        var r = g.GetComponent<MeshRenderer>(); r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = order; return t;
    }

    private static void Language(string asset, GameLanguage lang, params string[] kv)
    {
        string p = LANG + asset + ".asset"; var a = AssetDatabase.LoadAssetAtPath<LanguageConfigSO>(p); if (a == null) { a = ScriptableObject.CreateInstance<LanguageConfigSO>(); AssetDatabase.CreateAsset(a, p); }
        var so = new SerializedObject(a); so.FindProperty("_Language").enumValueIndex = (int)lang; var l = so.FindProperty("_LanguageDatas");
        for (int i = 0; i < kv.Length; i += 2)
        {   // chỉ thêm khoá còn thiếu, không ghi đè chữ đã sửa tay
            bool has = false; for (int k = 0; k < l.arraySize; k++) if (l.GetArrayElementAtIndex(k).FindPropertyRelative("Key").stringValue == kv[i]) has = true; if (has) continue;
            l.arraySize++; var e = l.GetArrayElementAtIndex(l.arraySize - 1); e.FindPropertyRelative("Key").stringValue = kv[i]; e.FindPropertyRelative("Value").stringValue = kv[i + 1];
        }
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(a);
    }

    // ================================================================ TÀU, GÁC CHẮN, ĐÈN
    private static void SetupTrain()
    {
        var t = Group("Railway").Find("Tau_Hoa"); foreach (var c in t.GetComponentsInChildren<Collider2D>(true)) Object.DestroyImmediate(c);      // player không ra được đường ray nên tàu không cần va chạm
        foreach (Transform k in t) k.gameObject.layer = 0; var tc = t.GetComponent<TrainController>(); if (tc == null) tc = t.gameObject.AddComponent<TrainController>(); SetFields(tc, "_Animator", t.GetComponent<Animator>());
        foreach (var ps in t.GetComponentsInChildren<ParticleSystem>(true)) { var mn = ps.main; mn.cullingMode = ParticleSystemCullingMode.AlwaysSimulate; mn.maxParticles = 120; }      // tàu xuất phát ngoài màn hình: để mặc định thì khói bị tạm dừng luôn
        foreach (Transform p in Group("Props"))
        {
            if (p.name == "Rail_Barrier")
            {
                Vector2 at = p.localPosition; var trees = Group("Trees"); for (int i = trees.childCount - 1; i >= 0; i--) { Vector2 q = trees.GetChild(i).localPosition; if (Mathf.Abs(q.x - at.x) < 4.2f && q.y < at.y && q.y > at.y - 6.5f) Object.DestroyImmediate(trees.GetChild(i).gameObject); }      // cây che gác chắn
                var sr = p.Find("Sprite").GetComponent<SpriteRenderer>(); sr.sprite = Spr("Rail_Barrier_Base"); int dir = sr.flipX ? -1 : 1; float k = sr.transform.localScale.x, u = k / PPU_CHAR; Vector2 o = sr.transform.localPosition;
                var arm = Child(p, "Can_Chan", o + new Vector2((73.5f - 108) * dir, 134.5f - 174.4f) * u); arm.transform.localScale = new Vector3(k, k, 1); Render(arm, Spr("Rail_Barrier_Arm"), UPRIGHT_LAYER, 1).flipX = sr.flipX;
                var lamp = Child(p, "Den_Chop", o + new Vector2((43.7f - 108) * dir, 134.5f - 59) * u); lamp.transform.localScale = new Vector3(1.1f, 1.1f, 1); var lr = Render(lamp, Spr("Puff"), UPRIGHT_LAYER, 2); lr.color = new Color(1, .35f, .2f, 0);
                SetFields(Crossing(p), "_Train", tc, "_Arm", arm.transform, "_LoweredAngle", -51f * dir, "_WarningLamp", lr);
            }
            else if (p.name == "Rail_Signal")
            {
                SpriteRenderer sr = null; foreach (var q in p.GetComponentsInChildren<SpriteRenderer>()) if (q.sprite != null && q.sprite.name.StartsWith("Rail_Signal")) sr = q;
                SetFields(Crossing(p), "_Train", tc, "_Signal", sr, "_GoSprite", Spr("Rail_Signal"), "_StopSprite", Spr("Rail_Signal_Red"));
            }
        }
    }
    private static RailCrossing Crossing(Transform p) { var c = p.GetComponent<RailCrossing>(); return c != null ? c : p.gameObject.AddComponent<RailCrossing>(); }

    // Player sang bờ phía tây thì khung hình ngắm sang trái để thấy trọn đường tàu
    private static void SetupCamera()
    {
        const string NAME = "Bo_Tay_Duong_Tau";
        foreach (var f in Object.FindObjectsOfType<CameraFollower>(true))
        {
            var so = new SerializedObject(f); var z = so.FindProperty("_Zones"); int at = -1; for (int i = 0; i < z.arraySize; i++) if (z.GetArrayElementAtIndex(i).FindPropertyRelative("Name").stringValue == NAME) at = i;
            if (at < 0) { at = z.arraySize; z.arraySize++; }
            var e = z.GetArrayElementAtIndex(at); e.FindPropertyRelative("Name").stringValue = NAME; e.FindPropertyRelative("Area").rectValue = Rect.MinMaxRect(-125, -48, -97.5f, 30); e.FindPropertyRelative("FocusX").floatValue = -109.2f; e.FindPropertyRelative("PlayerMargin").floatValue = 1.6f; so.ApplyModifiedPropertiesWithoutUndo();
        }
    }

    // ================================================================ GIỚI HẠN ĐI LẠI: CHỈ ĐI TRÊN ĐẤT, SÂN GẠCH, CẦU
    // Collider chạy đúng theo ranh cỏ (cùng dữ liệu với hình nền).
    private const float GATE_Y = -50.6f;                  // cửa cổng làng: giới hạn dưới
    private const float GATE_TOP = -46.4f;                // chặn từ trên đỉnh hai cánh cửa gỗ
    private const float GATE_ROOF = -43.2f;

    private static float RectDist(float x, float y, float x0, float y0, float x1, float y1) => Mathf.Max(Mathf.Max(x0 - x, x - x1), Mathf.Max(y0 - y, y - y1));

    // Âm: đi được, dương: cỏ. Đơn vị xấp xỉ khoảng cách tới ranh.
    private static Grid2 WalkField()
    {
        var g = new Grid2();
        g.Fill((x, y) =>
        {
            float d = Mathf.Min(_gDirt.At(x, y), _gBrick.At(x, y));                                                                  // luống rau cảnh cũng là vật cản như cỏ (4 lô trồng nằm trên nền đất nên vẫn đi được)
            foreach (var b in Bridges) d = Mathf.Min(d, RectDist(x, y, b.x - 7.6f, b.y - 2.1f, b.x + 7.6f, b.y + 2.1f));      // lối qua hai cây cầu gỗ
            d = Mathf.Min(d, RectDist(x, y, 23.6f, 20.4f, 56.8f, 39.6f));                                                        // trong rào sân chó: đàn chó cần đi lại trên cỏ
            d = Mathf.Min(d, (Mathf.Sqrt(x * x / (11.4f * 11.4f) + (y + 1.1f) * (y + 1.1f) / (6.3f * 6.3f)) - 1) * 6);            // sân lát quanh cây đa
            d = Mathf.Min(d, RectDist(x, y, 64, -34.5f, 87, -27.4f));                                                            // sàn bến thuyền (hai mép đã có lan can chặn)
            if (Mathf.Abs(x) < 12 && y < GATE_Y + 2) d = Mathf.Max(d, GATE_Y - y);                                               // không ra khỏi cổng làng
            if (y < GATE_TOP + 2) d = Mathf.Max(d, -RectDist(x, y, -8.9f, GATE_Y - 12, 8.9f, GATE_TOP));                            // cả khối cổng đặc như một ngôi nhà: không lọt vào vòm, không đi đè lên hai cánh cửa
            if (y < GATE_ROOF + 2) d = Mathf.Max(d, -RectDist(x, y, -4.8f, GATE_Y - 12, 4.8f, GATE_ROOF));                          // ngay sau mái chính: dừng cao hơn để Player không bị mái che khuất
            return Mathf.Max(d, -101.4f - x);                                                                                    // không ra đường tàu
        });
        // chỉ giữ vùng nối liền với chỗ Player đứng, mảnh đất lẻ ngoài tầm với coi như cỏ
        var keep = new bool[g.v.Length]; var st = new Stack<int>(); int s0 = Mathf.RoundToInt((27.5f - Y0) * RES) * g.w + Mathf.RoundToInt((19.6f - X0) * RES); st.Push(s0); keep[s0] = true;
        while (st.Count > 0) { int i = st.Pop(); foreach (int n in new[] { i - 1, i + 1, i - g.w, i + g.w }) if (n >= 0 && n < keep.Length && !keep[n] && g.v[n] < 0) { keep[n] = true; st.Push(n); } }
        for (int i = 0; i < g.v.Length; i++) if (!keep[i] && g.v[i] < .4f) g.v[i] = .4f;
        return g;
    }

    private static void WalkLimits()
    {
        var col = Group("Colliders"); for (int i = col.childCount - 1; i >= 0; i--) if (col.GetChild(i).name.StartsWith("Gioi_Han")) Object.DestroyImmediate(col.GetChild(i).gameObject);
        AddTag("Grass"); string mp = A4 + "Materials/Ranh_Co_Tron.physicsMaterial2D"; var slip = AssetDatabase.LoadAssetAtPath<PhysicsMaterial2D>(mp); if (slip == null) { slip = new PhysicsMaterial2D { friction = 0, bounciness = 0 }; AssetDatabase.CreateAsset(slip, mp); }

        // Một khối đặc phủ hết phần không đi được, khoét lỗ đúng theo ranh cỏ: A* quét vào giữa bãi cỏ cũng thấy vật cản.
        // Layer Obstacle để A* né; tag Grass để DogVision nhìn xuyên qua và vật ném bay qua được.
        var g = WalkField(); for (int i = 0; i < g.v.Length; i++) g.v[i] -= .15f;                                                   // lùi vào cỏ một chút: chân chạm ngọn cỏ mới bị chặn
        var go = new GameObject("Gioi_Han_Ranh_Co"); go.transform.SetParent(col, false); go.layer = _obstacle; go.tag = "Grass"; var c = new Contour(g); int pts = 4, n = 1;
        var poly = go.AddComponent<PolygonCollider2D>(); poly.sharedMaterial = slip; var paths = new List<Vector2[]> { new[] { new Vector2(X0, Y0), new Vector2(X1, Y0), new Vector2(X1, Y1), new Vector2(X0, Y1) } };
        foreach (var loop in c.loops) { var p = SmoothLoop(loop, .8f); if (p.Count < 6) continue; paths.Add(p.ToArray()); pts += p.Count; n++; }
        poly.pathCount = n; for (int i = 0; i < n; i++) poly.SetPath(i, paths[i]);
        Debug.Log("[Village Natural] Ranh cỏ: " + n + " đường, " + pts + " điểm, " + poly.shapeCount + " mảnh");
    }

    // Sau khi đổi đường đất mà không dựng lại làng: bỏ bụi, cây rải tự động nằm giữa lối đi và rải lại hoa cỏ dại cho khớp
    [MenuItem("Tools/Village Natural/8. Refresh Ground (doi duong, giu canh)")]
    public static void RefreshGround()
    {
        if (!Attach()) return; int n = 0; var auto = new HashSet<string>(YardTrees); auto.UnionWith(EdgeTrees); auto.UnionWith(RoadTrees);
        var bu = Group("Bushes"); for (int i = bu.childCount - 1; i >= 0; i--) { var b = bu.GetChild(i).GetComponentsInChildren<SpriteRenderer>(); var s = b[b.Length - 1].name == "Shadow" ? b[0] : b[b.Length - 1]; Vector2 f = _root.InverseTransformPoint(new Vector3(s.bounds.center.x, s.bounds.min.y, 0)); if (_gDirt.At(f.x, f.y) < .1f) { Object.DestroyImmediate(bu.GetChild(i).gameObject); n++; } }
        var tr = Group("Trees"); for (int i = tr.childCount - 1; i >= 0; i--) { var t = tr.GetChild(i); Vector2 f = (Vector2)t.localPosition - new Vector2(0, FOOT); if (auto.Contains(t.name) && _gDirt.At(f.x, f.y) < .45f) { Object.DestroyImmediate(t.gameObject); n++; } }
        // miệng cầu phải nhìn thấy rõ: bỏ cây che, dời cột điện ra xa
        for (int i = tr.childCount - 1; i >= 0; i--) { Vector2 f = (Vector2)tr.GetChild(i).localPosition - new Vector2(0, FOOT); foreach (var b in Bridges) if (Mathf.Abs(Mathf.Abs(f.x - b.x) - 7.6f) < 3.6f && f.y < b.y && f.y > b.y - 7.2f) { Object.DestroyImmediate(tr.GetChild(i).gameObject); n++; break; } }
        _foot = new List<Rect>(); foreach (var g in new[] { "Buildings", "Market" }) foreach (var s in Group(g).GetComponentsInChildren<SpriteRenderer>()) { var b = s.bounds; _foot.Add(new Rect(b.min.x - ORIGIN.x, b.min.y - ORIGIN.y, b.size.x, b.size.y)); }
        var old = Group("Ground").Find("Co_Hoa_Dai"); if (old != null) Object.DestroyImmediate(old.gameObject); Tufts();
        WalkLimits(); AssetDatabase.SaveAssets(); EditorSceneManager.MarkSceneDirty(_root.gameObject.scene); Debug.Log("[Village Natural] Làm mới nền: bỏ " + n + " cây, bụi nằm trên lối đi");
    }

    private static void AddTag(string tag)
    {
        var tm = new SerializedObject(AssetDatabase.LoadAllAssetsAtPath("ProjectSettings/TagManager.asset")[0]); var t = tm.FindProperty("tags"); for (int i = 0; i < t.arraySize; i++) if (t.GetArrayElementAtIndex(i).stringValue == tag) return;
        t.arraySize++; t.GetArrayElementAtIndex(t.arraySize - 1).stringValue = tag; tm.ApplyModifiedPropertiesWithoutUndo();
    }

    // Vật bày biện đứng trên lối đi mà trước đây chưa có va chạm.
    // Gian ông lão thì ngược lại: để layer Environment như khu chợ ở SampleScene, không nằm trong nhóm Obstacle.
    private static void SolidProps()
    {
        var need = new HashSet<string> { "Lantern_String", "Laundry_Line", "Swing", "Scarecrow", "10_Props_07", "10_Props_11", "12_Market_Pieces_11" };
        foreach (var gn in new[] { "Props", "Market" })
            foreach (Transform t in Group(gn))
            {
                if (!need.Contains(t.name) || t.GetComponent<Collider2D>() != null) continue;
                var s = t.GetComponentsInChildren<SpriteRenderer>(); var b = s[s.Length - 1].bounds; var bx = t.gameObject.AddComponent<BoxCollider2D>(); var k = t.lossyScale;
                bx.size = new Vector2(b.size.x * .86f / k.x, .8f / k.y); bx.offset = t.InverseTransformPoint(new Vector3(b.center.x, b.min.y + .45f, 0)); t.gameObject.layer = _obstacle;
            }
        var stall = Group("Market").Find("Gian_Hang_Ong_Lao"); if (stall != null) stall.gameObject.layer = LayerMask.NameToLayer("Environment");
    }

    private static List<Vector2> SmoothLoop(Vector2[] a, float step)
    {
        int n = a.Length; var o = new List<Vector2>();
        for (int i = 0; i < n; i++) { Vector2 v = Vector2.zero; for (int k = -4; k <= 4; k++) v += a[((i + k) % n + n) % n] / 9; if (o.Count == 0 || (v - o[o.Count - 1]).sqrMagnitude >= step * step) o.Add(v); }
        return o;
    }
}
#endif
