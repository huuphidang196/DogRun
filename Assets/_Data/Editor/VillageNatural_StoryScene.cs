// Bản hoàn chỉnh, phần 2: dựng cốt truyện vào Scene_AI_9 (bản sao của Scene_AI_8, scene cũ không bị đụng tới).
// Mọi thứ thêm vào nằm dưới object "Story", "Audio_Manager" và UI_Center_Manager/UI_Story nên dễ tìm, dễ bỏ.
// Chạy lại được nhiều lần: phần cũ của "Story" bị xoá và dựng lại, đồ trong làng giữ nguyên.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private const string ST_SCENE_9 = "Assets/_Data/Scenes/Scene_AI_9.unity", LF_SCENE = "Assets/_Data/Scenes/Scene_AI_10.unity", ST_BEGIN = "Assets/_Data/Scenes/Scene_Begin.unity";
    // Các menu 20, 25, 26, 27 dựng vào cảnh đang mở nếu đó là Scene_AI_9 hoặc Scene_AI_10, còn lại thì mở Scene_AI_9
    private static string ST_SCENE => SceneManager.GetActiveScene().path == LF_SCENE ? LF_SCENE : ST_SCENE_9;
    private static readonly Vector2 ST_START = new Vector2(-10f, -41.6f), ST_CLINIC = new Vector2(15f, -2.4f), ST_FISH = new Vector2(75.35f, -31.2f), ST_FINALE = new Vector2(28.4f, 29.6f);
    private static Transform _story;

    [MenuItem("Tools/Village Natural/20. Build story scene (dung cot truyen vao Scene_AI_9)")]
    public static void BuildStoryScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Story] Dang Play, khong dung."); return; }
        if (SceneManager.GetActiveScene().path != ST_SCENE) { if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ST_SCENE); }
        if (!Attach(false)) return; StFonts();

        foreach (var n in new[] { "Story", "Audio_Manager" }) { var old = GameObject.Find(n); if (old != null) UnityEngine.Object.DestroyImmediate(old); }
        _story = new GameObject("Story").transform;
        StYardWalls(); StDogs(); StPlayer(); StSigns(); StPeople(); StFishing(); StTrainSound(); StManagers(); StUi(); StFenceOrder(); StLowCover();
        StBuildList(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); Debug.Log("[Story] Da dung xong Scene_AI_9.");
    }

    public static void StBuildList()
    {
        var l = new List<EditorBuildSettingsScene>(); foreach (var p in new[] { ST_BEGIN, ST_SCENE }) if (AssetDatabase.LoadAssetAtPath<SceneAsset>(p) != null) l.Add(new EditorBuildSettingsScene(p, true));
        foreach (var s in EditorBuildSettings.scenes) if (s.path != ST_BEGIN && s.path != ST_SCENE) l.Add(new EditorBuildSettingsScene(s.path, false));       // các scene cũ vẫn trong danh sách nhưng không đóng gói
        EditorBuildSettings.scenes = l.ToArray();
    }

    private static Transform StGroup(string name) { var t = _story.Find(name); if (t != null) return t; t = new GameObject(name).transform; t.SetParent(_story, false); return t; }
    private static GameObject StCopy(string path, string name, Transform parent, Vector2 pos)
    {
        var src = GameObject.Find(path); if (src == null) { Debug.LogError("[Story] khong thay " + path); return null; }
        var g = UnityEngine.Object.Instantiate(src, parent); g.name = name; g.transform.position = new Vector3(pos.x, pos.y, 0); return g;
    }

    // ================================================================= sân chó: bịt lối đông, thu hẹp lối tây, thêm chỗ nấp
    private static void StYardWalls()
    {
        var g = StGroup("San_Cho"); Transform vert = null, post = null; foreach (Transform t in GameObject.Find(ROOT + "/Fences/Fence_CementWall").transform) { if (t.name == "CementWall_Vertical" && vert == null) vert = t; if (t.name == "CementWall_GatePost_L" && post == null) post = t; }
        void Piece(Transform src, float x, float y) { var c = UnityEngine.Object.Instantiate(src.gameObject, g); c.name = src.name; c.transform.position = new Vector3(x, y, 0); foreach (var k in c.GetComponents<Collider2D>()) UnityEngine.Object.DestroyImmediate(k); }
        void Wall(string n, Vector2 c, Vector2 s) { var w = new GameObject(n) { layer = _obstacle }; w.transform.SetParent(g, false); w.transform.position = c; Box(w, Vector2.zero, s); }
        // Cổng hông phía đông để mở: bít lại thì góc sân bên đó thành ngõ cụt, lấy đồ xong không còn đường chạy
        Piece(vert, 13.76f, 30.5f); Piece(post, 13.78f, 30.1f); Wall("Tuong_Tay", new Vector2(13.85f, 30.45f), new Vector2(.95f, 2.9f));

        // chỗ nấp: cắt tầm nhìn và chặn đường chạy thẳng, các lối giữa chúng vẫn rộng từ 4 unit
        var pr = ROOT + "/Props/"; void Hide(string src, string n, float x, float y, float r) { var o = StCopy(pr + src, n, g, new Vector2(x, y)); if (o == null) return; o.layer = _obstacle; if (o.GetComponent<Collider2D>() == null) Circle(o, new Vector2(0, -.2f), r); }
        Hide("Dong_Rom_Nap", "Dong_Rom_1", 22.6f, 25.3f, 1f); Hide("Dong_Rom_Nap", "Dong_Rom_2", 35.2f, 33f, 1f); Hide("Firewood", "Dong_Cui", 30.4f, 34.4f, 1f); Hide("Hand_Cart", "Xe_Keo", 36f, 26.8f, 1f);

        var y0 = GameObject.Find("GameSpawner/DogSpawner/Holder").transform; var m = new GameObject("Dog_Yard"); m.transform.SetParent(g, false); var d = m.AddComponent<DogYard>(); Ref(d, "_DogHolder", y0); StSet(d, "_Gates", new List<Vector2> { new Vector2(30f, 21.6f), new Vector2(14.4f, 27.6f), new Vector2(45.8f, 30f) });
    }

    // ================================================================= bầy chó: bộ thông số mới, cú cắn, tiếng, dấu trên đầu
    private static void StDogs()
    {
        int player = LayerMask.GetMask("Player"); var pitch = new Dictionary<DogType, float> { { DogType.Leader, .92f }, { DogType.Listener, 1.26f }, { DogType.Tracker, 1.1f }, { DogType.Alarm, 1f }, { DogType.Sleeper, .8f }, { DogType.Patrol, 1.04f }, { DogType.Clever, .96f } };
        foreach (Transform t in GameObject.Find("GameSpawner/DogSpawner/Holder").transform)
        {
            var dog = t.GetComponent<DogObjCtrl>(); if (dog == null) continue; string kind = dog.DogConfig != null ? dog.DogConfig.DogType.ToString() : t.name.Replace("Dog_", ""); var cfg = AssetDatabase.LoadAssetAtPath<DogConfigSO>(ST_DOG_NEW + "Dog_" + kind + "SO_Scene9.asset"); if (cfg == null) { Debug.LogError("[Story] thieu SO cho " + kind); continue; }
            var hit = t.Find("ObjInteraction").gameObject; var bite = Ensure<DogBiteInteraction>(hit); Ref(bite, "_ObjCtrl", dog); var so = new SerializedObject(bite); so.FindProperty("targetMask").intValue = player; so.ApplyModifiedPropertiesWithoutUndo(); Ref(dog, "_DogConfig", cfg, "_DogBiteInteraction", bite);

            var v = StKid(t, "DogVoice"); Ref(Ensure<DogVoice>(v), "_ObjCtrl", dog, "_Pitch", pitch[cfg.DogType]);
            var m = StKid(t, "DogMark"); m.transform.localPosition = new Vector3(.35f, 1.5f, 0); var r = Ensure<SpriteRenderer>(m); r.sprite = StSpr("mark_spot"); r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = 60; r.sharedMaterial = _mat; r.enabled = false; Ref(Ensure<DogMark>(m), "_ObjCtrl", dog, "_Renderer", r, "_SpriteSpot", StSpr("mark_spot"), "_SpriteDoubt", StSpr("mark_doubt"), "_SpriteGrowl", StSpr("mark_growl"), "_Size", .5f);
            StDogLook(dog);
        }
        // bản mẫu trong Prefabs cũng dùng hình mới, để scene này không phải mang theo bộ ảnh cũ
        foreach (var dog in GameObject.Find("GameSpawner/DogSpawner").GetComponentsInChildren<DogObjCtrl>(true)) if (dog.transform.parent.name == "Prefabs") StDogLook(dog);
    }
    // Mặt đất của mỗi con vật nằm ở chân hình, cách tâm bấy nhiêu. Cộng z cho bằng FOOT thì chó, người, cây, nhà cùng một thước đo: chân ai thấp hơn thì đứng trước.
    private const float DOG_FEET = .79f, PLAYER_FEET = .896f;

    private static void StDogLook(DogObjCtrl dog)
    {
        string kind = dog.DogConfig != null ? dog.DogConfig.DogType.ToString() : dog.name.Replace("Dog_", ""); var m = dog.GetComponentInChildren<DogModel>(true).transform; var r = m.GetComponent<SpriteRenderer>(); var an = m.GetComponent<Animator>();
        var ctrl = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DG_ANIM + "Dog_" + kind + "/Model_" + kind + ".controller"); if (ctrl == null) { Debug.LogError("[Story] chua co hoat anh moi cho " + kind + ", chay menu 23 truoc"); return; }
        an.runtimeAnimatorController = ctrl; r.sprite = StDogSprites(kind)["Idle_" + kind + "_00"]; StGround(dog.transform, m, r, DOG_FEET, 1.5f, .5f); EditorUtility.SetDirty(an); EditorUtility.SetDirty(r);
    }

    // Hàng rào ngang, cột cổng và đống gạch trong làng có điểm sắp xếp lệch khỏi chân hình nên lúc đứng sát thì che sai: dùng z kéo về đúng chân.
    // Hàng rào dọc giữ nguyên vì nó chạy dài theo chiều sâu, lấy điểm giữa là hợp nhất.
    private static void StFenceOrder()
    {
        int n = 0; foreach (var u in SortUnits())
        {
            string k = u.root.name; if (!k.Contains("Horizontal") && !k.Contains("GatePost") && !k.StartsWith("Gon_Chong") || u.root.lossyScale.z == 0) continue;
            var p = u.root.position; float z = u.foot + FOOT - (u.sortY - p.z); if (Mathf.Abs(z - p.z) < .03f) continue; u.root.position = new Vector3(p.x, p.y, z); EditorUtility.SetDirty(u.root); n++;
        }
        Debug.Log("[Story] nan lai diem sap xep cua " + n + " khuc hang rao.");
    }

    // Xếp một con vật vào cùng lớp với cây, nhà và cho nó cái bóng dưới chân
    private static void StGround(Transform root, Transform model, SpriteRenderer r, float feet, float w, float h)
    {
        r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = UPRIGHT_ORDER; r.spriteSortPoint = SpriteSortPoint.Pivot; var p = model.localPosition; model.localPosition = new Vector3(p.x, p.y, (FOOT - feet) / Mathf.Max(.01f, Mathf.Abs(root.lossyScale.z)));
        var s = StKid(root, "Bong_Chan").transform; Vector3 k = root.lossyScale; s.localPosition = new Vector3(0, (.06f - feet) / k.y, 0); s.localScale = new Vector3(w / _shadow.bounds.size.x / k.x, h / _shadow.bounds.size.y / k.y, 1); var q = Ensure<SpriteRenderer>(s.gameObject); q.sprite = _shadow; q.sharedMaterial = _mat; q.sortingLayerName = UPRIGHT_LAYER; q.sortingOrder = UPRIGHT_ORDER - 1; q.color = new Color(1, 1, 1, .42f);       // trên cỏ và đường, dưới mọi vật đứng
    }

    private static GameObject StKid(Transform p, string name) { var t = p.Find(name); if (t != null) return t.gameObject; var g = new GameObject(name) { layer = p.gameObject.layer }; g.transform.SetParent(p, false); return g; }

    // ================================================================= player: chỗ bắt đầu, nhận cú cắn, ôm đồ, tiếng động, đồ mang theo
    private static void StPlayer()
    {
        var p = GameObject.Find("Player_NonLa_04"); var c = p.GetComponent<PlayerCtrl>(); p.transform.position = ST_START;
        var rc = StKid(p.transform, "ObjReceiver"); var re = Ensure<PlayerReceiver>(rc); Ref(re, "_ObjCtrl", c); var so = new SerializedObject(re); so.FindProperty("interactionMask").intValue = LayerMask.GetMask("Dog_Passive", "Dog_Solid"); so.ApplyModifiedPropertiesWithoutUndo(); Ref(c, "_PlayerReceiver", re);
        var ca = StKid(p.transform, "PlayerCarry"); StSet(Ensure<PlayerCarry>(ca), "_SpeedFactor", .86f); var it = StKid(ca.transform, "Vat_Dang_Om"); var r = Ensure<SpriteRenderer>(it); r.sprite = StSpr("it_ball"); r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = UPRIGHT_ORDER; r.spriteSortPoint = SpriteSortPoint.Pivot; r.sharedMaterial = _mat; r.enabled = false; var body = p.GetComponentInChildren<PlayerModel>(); StGround(p.transform, body.transform, body.GetComponentInChildren<SpriteRenderer>(true), PLAYER_FEET, .95f, .36f); Ref(Ensure<PlayerCarry>(ca), "_ObjCtrl", c, "_Renderer", r);
        var so2 = Ensure<PlayerSound>(StKid(p.transform, "PlayerSound")); Ref(so2, "_ObjCtrl", c); StSet(so2, "_WoodAreas", new List<Rect> { new Rect(60.3f, -30.9f, 6.5f, 2.8f), new Rect(66.4f, -31.9f, 10.4f, 5.5f) });

        // đồ mang theo lúc bắt đầu: đủ cho nhiệm vụ đầu, sau đó phải trồng trọt, câu cá để mua thêm
        var kit = new Dictionary<ItemType, int> { { ItemType.Slipper, 4 }, { ItemType.Banana, 3 }, { ItemType.RiceSeeds, 5 }, { ItemType.CabbageSeeds, 3 }, { ItemType.PumpkinSeeds, 2 }, { ItemType.WaterBottle, 5 } };
        var inv = new SerializedObject(p.GetComponentInChildren<PlayerInventory>()); var l = inv.FindProperty("items"); for (int i = 0; i < l.arraySize; i++) { var e = l.GetArrayElementAtIndex(i); var d = e.FindPropertyRelative("ItemDefinitionSO").objectReferenceValue as ItemDefinition; e.FindPropertyRelative("Amount").intValue = d != null && kit.TryGetValue(d.ItemType, out int n) ? n : 0; } inv.ApplyModifiedPropertiesWithoutUndo();
        Ref(p.GetComponentInChildren<PlayerWallet>(), "_Money", 100); var cam = GameObject.Find("Camera_Follow"); if (cam != null) cam.transform.position = new Vector3(ST_START.x, ST_START.y, cam.transform.position.z);
    }

    // ================================================================= biển báo trong làng
    private static void StSigns()
    {
        var g = StGroup("Bien_Bao");
        GameObject Sign(string sprite, float x, float y, float k, string label, string key, float ly)
        {
            var o = Upright(g, sprite, x, y); FootShadow(o, 0, 1.5f * k, .55f * k, .38f); var s = Child(o.transform, "Hinh", new Vector3(0, -FOOT, 0)); s.transform.localScale = Vector3.one * k; Render(s, StSpr(sprite), UPRIGHT_LAYER, 0); o.layer = LayerMask.NameToLayer("Environment"); Circle(o, new Vector2(0, .25f - FOOT), .3f);
            if (label != null) StPlate(o.transform, new Vector3(0, ly - FOOT, 0), label, key); return o;
        }
        Sign("sign_market", -57.4f, -31.6f, 1f, "Chợ", "sign.market", 3f); Sign("sign_farm", -81.5f, 43f, 1f, "Ruộng", "sign.farm", 3f); Sign("sign_fish", 58.2f, -33.1f, 1f, "Bến câu", "sign.fish", 3f); Sign("sign_dog", 25.5f, 18.5f, 1.05f, "Ông Bảy", "sign.dog", 3.35f); Sign("sign_house", 10.2f, -5.7f, .95f, "Trạm xá", "card.clinic", 3f);

        // cột chỉ đường bốn hướng ở ngã tư cây đa
        var c = Sign("sign_cross", -6.9f, -10.4f, 1.75f, null, null, 0); const float K = 1.75f; string[] tx = { "Ruộng", "Ông Bảy", "Chợ", "Bến câu" }, ky = { "sign.farm", "sign.dog", "sign.market", "sign.fish" }; float[] px = { -.33f, .36f, -.36f, .33f }, py = { 2.47f, 2.03f, 1.48f, 1.0f };
        for (int i = 0; i < 4; i++) StLabel(c.transform, "Chu_" + i, new Vector3(px[i] * K, py[i] * K - FOOT, 0), new Vector2(1.35f, .5f), tx[i], ky[i], 2.7f, Hex("5A2E12"), false);
        var leaf = GameObject.Find(ROOT + "/Props/Bien_Vuon"); if (leaf != null) leaf.SetActive(false);       // biển lá nhỏ cũ nằm sát biển ruộng mới
    }

    // thẻ tên màu kem phía trên biển, rộng vừa đủ cho cả hai ngôn ngữ
    private static void StPlate(Transform p, Vector3 at, string text, string key)
    {
        var t = StLabel(p, "Chu", at, new Vector2(9f, .7f), text, key, 4.6f, Hex("5A2E12"), false); string en = text; for (int i = 0; i < ST_TEXT.GetLength(0); i++) if (ST_TEXT[i, 0] == key) en = ST_TEXT[i, 2]; t.enableAutoSizing = false; t.fontSize = 4.6f; float w = Mathf.Max(t.GetPreferredValues(text).x, t.GetPreferredValues(en).x) + .75f;
        var s = UI("pill_cream"); float h = s.rect.height / s.pixelsPerUnit, k = .82f / h; var g = Child(p, "Nen_Chu", at + new Vector3(0, -.03f, 0)); g.transform.localScale = Vector3.one * k; var r = Render(g, s, UPRIGHT_LAYER, 1); r.drawMode = SpriteDrawMode.Sliced; r.size = new Vector2(w / k, h);
    }

    private static TextMeshPro StLabel(Transform p, string name, Vector3 at, Vector2 box, string text, string key, float size, Color col, bool outline)
    {
        var g = Child(p, name, at); var t = g.AddComponent<TextMeshPro>(); if (outline) { t.font = _titleFont; t.fontSharedMaterial = _matButton; } else { t.font = _uiFont; t.fontSharedMaterial = _uiFont.material; }
        t.text = text; t.color = outline ? col : col.linear; t.alignment = TextAlignmentOptions.Center; t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = 1f; t.enableWordWrapping = false; t.rectTransform.sizeDelta = box; var r = g.GetComponent<MeshRenderer>(); r.sortingLayerName = UPRIGHT_LAYER; r.sortingOrder = 2; Ref(Ensure<LocalizedText>(g), "_Key", key, "_Text", t); return t;
    }

    // ================================================================= nhân vật thêm vào
    private static void StPeople()
    {
        var g = StGroup("Nhan_Vat"); var boy = StCopy(ROOT + "/Characters_Sub/NPC_Buffalo_Boy (chan trau thoi sao)", "NPC_Bom (mat sao)", g, new Vector2(27.6f, -.88f));
        StNpc(g, "NPC_Nurse", "Co_Y_Ta (Tram xa)", 17.3f, -2.1f, true);
        var bay = StNpc(g, "NPC_Bay", "Ong_Bay (doan ket)", 28.4f, 30.6f, false); var nurse = StNpc(g, "NPC_Nurse", "Co_Y_Ta (doan ket)", 31f, 30.2f, true); var act = g.gameObject.AddComponent<MissionActor>(); StSet(act, "_Actors", new List<GameObject> { bay, nurse });
    }

    private static GameObject StNpc(Transform parent, string sheet, string name, float x, float y, bool flip)
    {
        string anim = ST_ART + "Anim/" + sheet + ".anim"; var sp = SheetSprites(ST_ART + sheet + ".png");
        if (AssetDatabase.LoadAssetAtPath<AnimationClip>(anim) == null)
        {
            // đứng thở, thỉnh thoảng chớp mắt, nhìn quanh, vẫy tay
            int[] f = { 0, 1, 0, 2, 0, 1, 3, 2, 3, 0, 5, 0, 2, 0, 4, 0 }; float[] d = { 1.1f, .7f, .8f, .12f, .9f, .7f, 1.1f, .12f, .7f, .6f, 1.4f, .7f, .12f, .8f, 1.5f, .5f }; var k = new ObjectReferenceKeyframe[f.Length + 1]; float t = 0; for (int i = 0; i < f.Length; i++) { k[i] = new ObjectReferenceKeyframe { time = t, value = sp[f[i]] }; t += d[i]; } k[f.Length] = new ObjectReferenceKeyframe { time = t, value = sp[0] };
            var c = new AnimationClip { frameRate = 30, name = sheet }; AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k); StFolder(ST_ART + "Anim"); Loop(c, anim);
        }
        var o = Upright(parent, name, x, y); FootShadow(o, 0, 1.7f, .55f, .42f); var s = Child(o.transform, "Hinh", new Vector3(0, -FOOT, 0)); s.transform.localScale = new Vector3(flip ? -1 : 1, 1, 1); Render(s, sp[0], UPRIGHT_LAYER, 0); Anim(s, AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(System.IO.Path.ChangeExtension(anim, ".controller"))); return o;
    }

    // ================================================================= bến câu: nới chỗ đứng, vòng vàng chỉ chỗ
    private static void StFishing()
    {
        var lake = UnityEngine.Object.FindObjectOfType<LakeFishingManager>(); var a = lake.GetComponentInChildren<PolygonCollider2D>(); var w = new[] { new Vector2(71.4f, -32.5f), new Vector2(75.2f, -32.5f), new Vector2(75.2f, -29.4f), new Vector2(71.4f, -29.4f) }; var pts = new Vector2[4]; for (int i = 0; i < 4; i++) pts[i] = (Vector2)a.transform.InverseTransformPoint(w[i]) - a.offset; a.SetPath(0, pts); EditorUtility.SetDirty(a);
        var g = new GameObject("Cho_Cau_Ca"); g.transform.SetParent(_story, false); g.transform.position = ST_FISH; var ring = Child(g.transform, "Vong", Vector3.zero); ring.transform.localScale = Vector3.one * .95f; var rr = Render(ring, StSpr("mark_ring"), UPRIGHT_LAYER, 1); var ar = Child(g.transform, "Mui_Ten", new Vector3(0, 2.3f, 0)); ar.transform.localScale = Vector3.one * .5f; var ra = Render(ar, StSpr("mark_arrow"), UPRIGHT_LAYER, 61); Ref(g.AddComponent<FishingSpotMarker>(), "_Ring", rr, "_Arrow", ra); FdFishing();
    }

    // Vật thấp, vật mảnh thì con chó đang đuổi, đang tìm vẫn nhìn qua được. Nhà, chuồng, sạp hàng, đống rơm và khối trong sân chó vẫn che như cũ
    private static readonly string[] ST_TALL = { "Haystack", "Dong_Rom_Nap", "10_Props_01", "Choi_Dung_Cu", "14_Production_Infra_02", "Col_Than_Cay", "Col_Cong_Trai", "Col_Cong_Phai" };
    private static void StLowCover()
    {
        foreach (var c in UnityEngine.Object.FindObjectsOfType<LowCover>()) UnityEngine.Object.DestroyImmediate(c);
        foreach (var n in new[] { "Fences", "Trees", "Buildings/" + FD_GROUP + "/Cay_Ven_Bo" }) { var t = _root.Find(n); if (t != null) t.gameObject.AddComponent<LowCover>(); }
        foreach (var n in new[] { "Props", "Railway", "Buildings/" + BQ_GROUP, "Buildings/Cong_Lang_Va_Cau" })
        {
            var t = _root.Find(n); if (t == null) continue;
            foreach (var c in t.GetComponentsInChildren<Collider2D>(true)) if (c.gameObject.layer == LayerMask.NameToLayer("Obstacle") && !c.isTrigger && System.Array.IndexOf(ST_TALL, c.name) < 0) Ensure<LowCover>(c.gameObject);
        }
    }

    private static void StTrainSound()
    {
        var t = UnityEngine.Object.FindObjectOfType<TrainController>(); var o = StKid(t.transform, "Train_Sound"); var s = Ensure<TrainSound>(o); Ref(s, "_Train", t, "_TrainLength", 49f); StSet(s, "_Crossings", new List<Vector2> { new Vector2(-116f, -17.4f) });
    }

    // ================================================================= các object quản lý
    private static void StManagers()
    {
        var am = new GameObject("Audio_Manager").AddComponent<AudioManager>(); Ref(am, "_Library", AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(ST_LIBRARY));
        var z = new GameObject("Area_Sound").AddComponent<AreaSoundManager>(); z.transform.SetParent(_story, false);
        StSet(z, "_Zones", new List<SoundZone>
        {
            new SoundZone { Name = "Bến câu cá", Area = new Rect(60f, -36f, 17f, 14f), MusicId = SoundId.MUSIC_FISHING, AmbienceId = SoundId.AMB_WATER, AmbienceVolume = 1f, FadeDistance = 20f },
            new SoundZone { Name = "Chợ", Area = new Rect(-86f, -47f, 32f, 28f), MusicId = SoundId.MUSIC_MARKET, AmbienceId = SoundId.AMB_MARKET, AmbienceVolume = 1f, FadeDistance = 22f },
            new SoundZone { Name = "Ruộng", Area = new Rect(-97f, 45.4f, 23f, 22.8f), MusicId = SoundId.MUSIC_FARM, AmbienceId = SoundId.AMB_FARM, AmbienceVolume = 1f, FadeDistance = 24f },
            new SoundZone { Name = "Sân nhà ông Bảy", Area = new Rect(12f, 17.5f, 35f, 22f), MusicId = SoundId.MUSIC_YARD, AmbienceId = "", FadeDistance = 10f },
            new SoundZone { Name = "Bờ sông phía đông", Area = new Rect(78f, -60f, 12f, 130f), MusicId = "", AmbienceId = SoundId.AMB_WATER, AmbienceVolume = .6f, FadeDistance = 15f },
        });

        var it = new GameObject("Mon_Do_Nhiem_Vu"); it.transform.SetParent(_story, false); it.transform.position = new Vector3(31, 29.4f, 0); var sg = it.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER;
        var gl = Child(it.transform, "Quang_Sang", Vector3.zero); gl.transform.localScale = new Vector3(1.9f, .85f, 1); Render(gl, Spr("Puff"), UPRIGHT_LAYER, -1).color = new Color(1, .93f, .45f, .85f); var iv = Child(it.transform, "Hinh", Vector3.zero); var ir = Render(iv, StSpr("it_ball"), UPRIGHT_LAYER, 0); var item = it.AddComponent<MissionItem>(); Ref(item, "_Renderer", ir, "_Glow", gl.GetComponent<SpriteRenderer>()); it.SetActive(false);
        var mk = new GameObject("Dau_Muc_Tieu"); mk.transform.SetParent(_story, false); var ma = Child(mk.transform, "Mui_Ten", new Vector3(0, 2.9f, 0)); ma.transform.localScale = Vector3.one * .55f; Render(ma, StSpr("mark_arrow"), UPRIGHT_LAYER, 62); var mr = Child(mk.transform, "Vong", Vector3.zero); mr.transform.localScale = Vector3.one; var rr = Render(mr, StSpr("mark_ring"), UPRIGHT_LAYER, 1); Ref(mk.AddComponent<MissionMarker>(), "_Arrow", ma.transform, "_Ring", rr);

        new GameObject("Game_Clock").AddComponent<GameClock>().transform.SetParent(_story, false); new GameObject("Game_Saver").AddComponent<GameSaver>().transform.SetParent(_story, false); var mm = new GameObject("Mission_Manager").AddComponent<MissionManager>(); mm.transform.SetParent(_story, false); var gf = new GameObject("Game_Flow").AddComponent<GameFlowManager>(); gf.transform.SetParent(_story, false); var ag = new GameObject("Area_Guide").AddComponent<AreaGuideManager>(); ag.transform.SetParent(_story, false);
        var list = new List<UnityEngine.Object>(); foreach (var guid in AssetDatabase.FindAssets("t:MissionSO", new[] { ST_MISSION.TrimEnd('/') })) list.Add(AssetDatabase.LoadAssetAtPath<MissionSO>(AssetDatabase.GUIDToAssetPath(guid))); list.Sort((a, b) => string.CompareOrdinal(a.name, b.name));
        Ref(mm, "_Missions", list, "_FinalePosition", ST_FINALE, "_FinaleIcon", StSpr("it_collar"), "_Item", item, "_PlayerCarry", GameObject.Find("Player_NonLa_04").GetComponentInChildren<PlayerCarry>()); StSet(mm, "_FinaleLines", StFinale()); Ref(gf, "_ClinicPosition", ST_CLINIC);

        GuidePage P(string id, string pic) => new GuidePage { TitleKey = "guide." + id + ".title", Picture = StSpr(pic), TextKeys = new List<string> { "guide." + id + ".1", "guide." + id + ".2", "guide." + id + ".3" } };
        StSet(ag, "_StartPages", new List<GuidePage> { P("start", "guide_move"), P("goal", "guide_return") });
        StSet(ag, "_Areas", new List<GuideArea>
        {
            new GuideArea { Id = "market", CardKey = "card.market", CardIcon = StSpr("sign_market"), Point = new Vector2(-70.4f, -33.6f), CardRadius = 24f, PanelRadius = 11f, Inside = new Rect(-75f, -38f, 9f, 9f), Pages = new List<GuidePage> { P("market", "guide_market") } },
            new GuideArea { Id = "farm", CardKey = "card.farm", CardIcon = StSpr("sign_farm"), Point = new Vector2(-86f, 50f), CardRadius = 22f, PanelRadius = 6.5f, Inside = new Rect(-94f, 48f, 17f, 16f), Pages = new List<GuidePage> { P("farm", "guide_farm") } },
            new GuideArea { Id = "fish", CardKey = "card.fish", CardIcon = StSpr("sign_fish"), Point = ST_FISH, CardRadius = 24f, PanelRadius = 13f, Inside = new Rect(73.2f, -32.2f, 3.8f, 3.4f), Pages = new List<GuidePage> { P("fish", "guide_fish") } },
            new GuideArea { Id = "dog", CardKey = "card.dog", CardIcon = StSpr("sign_dog"), Point = new Vector2(30f, 21.6f), CardRadius = 17f, PanelRadius = 11f, Inside = new Rect(13f, 21.6f, 33.5f, 18f), Pages = new List<GuidePage> { P("dog", "guide_sneak"), P("throw", "guide_throw") }, IsDanger = true },
        });
    }
}
#endif
