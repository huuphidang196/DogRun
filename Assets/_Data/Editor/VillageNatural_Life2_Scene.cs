// Đời sống trong làng, phần dựng cảnh: Scene_AI_10 là bản sao của Scene_AI_9 rồi thêm người, đồ vật, chỗ chơi và các bộ quản lý.
// Mọi thứ thêm vào nằm dưới object "Life" và Canvas/.../UI_Life. Chạy lại được nhiều lần: phần "Life" cũ bị xoá và dựng lại, phần khác của cảnh giữ nguyên.
// Scene_AI_9 không bị đụng tới. Muốn quay về bản trước: mở Build Settings đổi lại cảnh và đổi tên cảnh trong object Begin của Scene_Begin (hoặc chạy menu 38).
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private static Transform _life;

    [MenuItem("Tools/Village Natural/29. Doi song lang: dung canh Scene_AI_10")]
    public static void BuildLifeScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Life] Dang Play, khong dung."); return; }
        if (!LfOpenScene() || !Attach(false)) return; StFonts();

        var old = GameObject.Find("Life"); if (old != null) UnityEngine.Object.DestroyImmediate(old); _life = new GameObject("Life").transform; _story = GameObject.Find("Story").transform;
        LfCleanArt(); LfPeople(); LfTalkers(); LfDogFriends(); LfStations(); LfHideSpots(); LfHoles(); LfHomeYard(); LfSeasonDecor(); LfScanPaths(); LfDayLight(); LfManagers(); LfEvents(); LfUi(); LfConnect(); LfHolidayScene();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); Debug.Log("[Life] Da dung xong Scene_AI_10.");
    }

    private static bool LfOpenScene()
    {
        if (AssetDatabase.LoadAssetAtPath<SceneAsset>(LF_SCENE) == null && !AssetDatabase.CopyAsset(ST_SCENE_9, LF_SCENE)) { Debug.LogError("[Life] khong sao chep duoc Scene_AI_9."); return false; }
        if (SceneManager.GetActiveScene().path == LF_SCENE) return true; if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return false; EditorSceneManager.OpenScene(LF_SCENE); return true;
    }

    /// Bản phát hành gồm màn mở đầu và Scene_AI_10. Màn mở đầu trỏ sang cảnh mới.
    [MenuItem("Tools/Village Natural/37. Dung ban moi (Scene_AI_10) cho nut Choi")]
    public static void UseNewVersion() => LfUseScene(LF_SCENE);
    [MenuItem("Tools/Village Natural/38. Quay ve ban truoc (Scene_AI_9) cho nut Choi")]
    public static void UseOldVersion() => LfUseScene(ST_SCENE_9);

    private static void LfUseScene(string path)
    {
        var l = new List<EditorBuildSettingsScene> { new EditorBuildSettingsScene(ST_BEGIN, true), new EditorBuildSettingsScene(path, true) }; foreach (var s in EditorBuildSettings.scenes) if (s.path != ST_BEGIN && s.path != path) l.Add(new EditorBuildSettingsScene(s.path, false)); EditorBuildSettings.scenes = l.ToArray();
        string back = SceneManager.GetActiveScene().path; if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return; EditorSceneManager.OpenScene(ST_BEGIN); var m = UnityEngine.Object.FindObjectOfType<BeginSceneManager>(true); string name = System.IO.Path.GetFileNameWithoutExtension(path); Ref(m, "_GameScene", name); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); EditorSceneManager.SaveScene(SceneManager.GetActiveScene()); if (back != "" && back != ST_BEGIN) EditorSceneManager.OpenScene(back); Debug.Log("[Life] Nut Choi gio vao " + name);
    }

    // Vài hình cũ còn sót chấm tím của nền. Bản đã làm sạch nằm ở 9.Life/Sach, chỉ thay trong cảnh này, hình gốc và các cảnh cũ giữ nguyên
    private static void LfCleanArt()
    {
        string dir = LF_ART + "Sach/"; if (!Directory.Exists(dir)) return; var clean = new Dictionary<string, Sprite>(); foreach (var f in Directory.GetFiles(dir, "*.png")) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(dir + Path.GetFileName(f))) if (o is Sprite s) clean[s.name] = s;
        int n = 0; foreach (var r in UnityEngine.Object.FindObjectsOfType<SpriteRenderer>(true)) if (r.sprite != null && clean.TryGetValue(r.sprite.name, out var c) && c != r.sprite && AssetDatabase.GetAssetPath(r.sprite.texture).Contains("3.Village_Asset_03/")) { r.sprite = c; n++; } if (n > 0) Debug.Log("[Life] thay " + n + " hinh da lam sach");
    }

    // ================================================================= đồ nghề
    private static Transform LfGroup(string name, Transform parent = null) { parent = parent != null ? parent : _life; var t = parent.Find(name); if (t != null) return t; t = new GameObject(name).transform; t.SetParent(parent, false); return t; }

    // Vật đứng trong làng: (x, y) là chân. box: cỡ chỗ chắn đường (0 = đi xuyên được)
    private static GameObject LfStand(Transform g, string name, Sprite s, float x, float y, float shadow = 0, float boxW = 0, float boxH = .7f, bool flip = false)
    {
        var o = Upright(g, name, x, y); if (shadow > 0) FootShadow(o, 0, shadow, shadow * .3f, .4f); var v = Child(o.transform, "Hinh", new Vector3(0, -FOOT, 0)); v.transform.localScale = new Vector3(flip ? -1 : 1, 1, 1); Render(v, s, UPRIGHT_LAYER, 0);
        if (boxW > 0) { o.layer = _obstacle; Box(o, new Vector2(0, boxH * .5f - FOOT), new Vector2(boxW, boxH)); } return o;
    }

    // Người đứng diễn theo khung hình: "khung giây khung giây..."
    private static GameObject LfNpc(Transform g, string sheet, string name, float x, float y, bool flip, float shadow, params float[] beat)
    {
        string anim = LF_ART + "Anim/" + sheet + ".anim"; var k = new ObjectReferenceKeyframe[beat.Length / 2 + 1]; float t = 0; for (int i = 0; i < beat.Length / 2; i++) { k[i] = new ObjectReferenceKeyframe { time = t, value = LfSpr(sheet + "_" + (int)beat[i * 2]) }; t += beat[i * 2 + 1]; } k[k.Length - 1] = new ObjectReferenceKeyframe { time = t, value = k[0].value };
        var c = new AnimationClip { frameRate = 30, name = sheet }; AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k); StFolder(LF_ART + "Anim"); Loop(c, anim);
        var o = LfStand(g, name, LfSpr(sheet + "_0"), x, y, shadow, 0, 0, flip); Anim(o.transform.Find("Hinh").gameObject, AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(System.IO.Path.ChangeExtension(anim, ".controller"))); return o;
    }

    private static Interactable LfTouch(GameObject g, string label, string icon, float radius, Vector2 offset, int priority = 0) { var i = g.AddComponent<Interactable>(); Ref(i, "_LabelKey", label, "_Icon", LfAnySpr(icon), "_Radius", radius, "_Offset", offset, "_Priority", priority); return i; }
    private static GameObject LfPoint(Transform g, string name, float x, float y) { var o = new GameObject(name); o.transform.SetParent(g, false); o.transform.position = new Vector3(x, y, 0); return o; }

    private static void LfTalk(GameObject g, string who, string lines, string secret = "")
    {
        if (g == null) { Debug.LogError("[Life] thieu nguoi cho " + who); return; } foreach (var o in g.GetComponents<VillagerTalk>()) UnityEngine.Object.DestroyImmediate(o); foreach (var o in g.GetComponents<Interactable>()) UnityEngine.Object.DestroyImmediate(o);
        // người đứng sau rào, trên sân ga: dời điểm chạm ra chỗ Tí tới được, gọi với qua chừng năm unit là cùng
        var at = (Vector2)g.transform.position; var near = LfPt(at.x, at.y, 1f); float far = Vector2.Distance(at, near); var shift = far > 1.9f && far < 5.6f ? (near - at) * (1f - 1.4f / far) : Vector2.zero;
        var t = LfTouch(g, "act.talk", "ui_noi", 2.5f, shift, shift == Vector2.zero ? 0 : 1); Ref(g.AddComponent<VillagerTalk>(), "_NameKey", "npc." + who, "_Interactable", t, "_Lines", new List<string> { lines + ".1", lines + ".2" }, "_SecretKey", secret, "_IsKid", who == "teo" || who == "na" || who == "bom" || who == "v_bong" || who == "v_nhay" || who == "v_hoc");
    }

    // ================================================================= người mới: mẹ, bố, cô giáo, bác bán đồ chơi
    private static GameObject _lfMom, _lfDad, _lfTeacher, _lfSeller;
    private static void LfPeople()
    {
        var g = LfGroup("Nguoi_Moi");
        _lfMom = LfNpc(g, "me", "Me (quan pho)", 17.5f, 70.75f, false, 1.3f, 0, 1.1f, 1, .7f, 0, .8f, 2, .12f, 0, .6f, 1, .7f, 3, 1.3f, 0, .8f, 2, .12f, 1, .7f, 5, 1.4f, 0, .7f, 4, 1.2f, 0, .5f); _lfDad = LfNpc(g, "bo", "Bo (sau khi ve)", 24.6f, 70.6f, true, 1.5f, 0, 1.2f, 1, .12f, 0, 1f, 3, 1.3f, 0, .9f, 1, .12f, 0, .8f, 2, 1.5f, 0, .6f);
        _lfTeacher = LfNpc(g, "co_giao", "Co_Giao (truoc truong)", -51.4f, 68.7f, false, 1.2f, 0, 1.2f, 1, .8f, 0, .7f, 2, .12f, 0, .9f, 1, .8f, 3, 1.1f, 0, .8f, 2, .12f, 0, .5f); _lfSeller = LfNpc(g, "do_choi", "Bac_Ban_Do_Choi", 1.7f, -5.4f, true, 2.7f, 0, 1.1f, 1, .12f, 0, .9f, 2, 1.6f, 0, .7f, 1, .12f, 0, .6f, 3, 1.3f, 0, .5f);
        _lfSeller.layer = _obstacle; Box(_lfSeller, new Vector2(-.35f, .3f - FOOT), new Vector2(1.7f, .5f)); _lfDad.SetActive(false);
    }

    // ================================================================= ai cũng trò chuyện được
    private static void LfTalkers()
    {
        var c = _root.Find("Characters_Sub"); var used = new HashSet<Transform>(); GameObject N(string part) { foreach (Transform t in c) if (t.name.Contains(part) && used.Add(t)) return t.gameObject; return null; }
        LfTalk(N("quet san dinh"), "tam", "talk.tam", "secret.1"); LfTalk(N("quet quan nuoc"), "v_quet", "talk.quet"); LfTalk(N("choi duoi goc cay gao"), "v_nhay", "talk.nhay"); LfTalk(N("danh co duoi goc da"), "nam", "talk.nam", "secret.2"); LfTalk(N("di cho mua rau"), "v_rau1", "talk.cho"); LfTalk(N("di choi xom bac"), "v_rau2", "talk.cho");
        LfTalk(N("NPC_Boy_Football"), "teo", "talk.teo"); LfTalk(N("NPC_Boy_Football"), "v_bong", "talk.bong"); LfTalk(N("cao thoc tren san phoi"), "v_thoc1", "talk.thoc"); LfTalk(N("phoi thoc canh lo gach"), "v_thoc2", "talk.thoc"); LfTalk(N("cau ca ben ao sen"), "v_cau", "talk.cau"); LfTalk(N("vun luong rau sau san cho"), "v_cuoc1", "talk.cuoc"); LfTalk(N("cuoc vuon rau"), "v_cuoc2", "talk.cuoc");
        LfTalk(N("NPC_School_Kids"), "v_hoc", "talk.hoc"); LfTalk(N("NPC_Kite_Girl"), "na", "talk.na"); LfTalk(N("NPC_Station_Master"), "ga", "talk.ga", "secret.4"); LfTalk(N("NPC_Passenger"), "v_khach", "talk.khach"); LfTalk(N("ganh hang ra cho"), "v_ganh1", "talk.cho"); LfTalk(N("ganh hang truoc san cho"), "v_ganh2", "talk.cho"); LfTalk(N("NPC_OldMan_BaGac"), "v_xe", "talk.xe"); LfTalk(N("NPC_Brick_Worker"), "v_gach", "talk.gach");
        var s = _story.Find("Nhan_Vat"); LfTalk(s.Find("NPC_Bom (mat sao)").gameObject, "bom", "talk.bom"); LfTalk(s.Find("Co_Y_Ta (Tram xa)").gameObject, "yta", "talk.yta", "secret.5"); LfTalk(s.Find("Ong_Bay (doan ket)").gameObject, "bay", "talk.bay");
        LfTalk(_root.Find("Buildings/" + BQ_GROUP + "/Ba_Ban_Nuoc").gameObject, "ba_nuoc", "talk.ba_nuoc"); LfTalk(_root.Find("Buildings/" + FD_GROUP + "/Ong_Cau_Ca").gameObject, "tu", "talk.tu", "secret.3"); LfTalk(_lfTeacher, "co_giao", "talk.co_giao", "secret.6"); LfTalk(_lfDad, "bo", "talk.bo");
        // bà cụ đứng khuất sau bàn nước nên tâm chạm phải dời ra trước bàn
        Ref(_root.Find("Buildings/" + BQ_GROUP + "/Ba_Ban_Nuoc").GetComponent<Interactable>(), "_Offset", new Vector2(-.6f, -2.9f), "_Radius", 2.1f);
    }

    // ================================================================= bảy con chó: nghe chuyện, rủ đi cùng
    private static void LfDogFriends()
    {
        foreach (Transform t in GameObject.Find("GameSpawner/DogSpawner/Holder").transform)
        {
            var dog = t.GetComponent<DogObjCtrl>(); if (dog == null || dog.DogConfig == null) continue; var old = t.Find("Ban_Be"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); string kind = dog.DogConfig.DogType.ToString();
            var g = Child(t, "Ban_Be", Vector3.zero); var i = LfTouch(g, "act.dogstory", "ui_tim", 2.3f, Vector2.zero, 2); var m = Child(g.transform, "Dau_Chuyen", new Vector3(0, 1.75f, 0)); m.transform.localScale = Vector3.one * .42f; var r = Render(m, LfSpr("ui_noi"), UPRIGHT_LAYER, 60); r.enabled = false;
            Ref(g.AddComponent<DogFriend>(), "_Dog", dog, "_Interactable", i, "_Mark", r, "_QuestId", "dog_" + kind.ToLowerInvariant());
        }
    }

    // ================================================================= quán của mẹ, bảng tin, bác bán đồ chơi, tivi, chỗ chơi
    private static Interactable _lfMomTouch, _lfBoardTouch; private static GameObject _lfBoardMark; private static readonly List<GameObject> _lfUpgrades = new List<GameObject>(); private static readonly List<string> _lfUpgradeIds = new List<string>();
    private static readonly Vector2[] LF_TABLES = { new Vector2(13.4f, 66.9f), new Vector2(18.6f, 67.3f), new Vector2(23.8f, 67.3f), new Vector2(29f, 67.2f) };
    private static void LfStations()
    {
        var q = LfGroup("Quan_Cua_Me"); _lfUpgrades.Clear(); _lfUpgradeIds.Clear(); void U(string id, GameObject o) { _lfUpgradeIds.Add(id); _lfUpgrades.Add(o); }
        for (int i = 0; i < 4; i++) { var o = LfStand(q, "Ban_" + (i + 1), LfSpr("quan_ban"), LF_TABLES[i].x, LF_TABLES[i].y, 1.9f, 1.3f, .5f); if (i > 1) U("eat_table" + (i + 1), o); }
        U("eat_pot", LfStand(q, "Noi_To", LfSpr("quan_noi"), 13.4f, 70.9f, 1.4f)); U("eat_fan", LfStand(q, "Quat_May", LfSpr("quan_quat"), 25.9f, 69.2f, .9f)); U("eat_cabinet", LfStand(q, "Tu_Kinh", LfSpr("quan_tu"), 11.3f, 70.2f, 1.5f)); U("eat_tv", LfStand(q, "Tivi_Quan", LfSpr("quan_tivi"), 28.2f, 70.1f, 1.4f));
        _lfMomTouch = LfTouch(_lfMom, "act.eat", "mon_com_rang", 2.7f, new Vector2(.4f, -.2f), 3); _lfMom.layer = _obstacle; Box(_lfMom, new Vector2(0, .2f - FOOT), new Vector2(.7f, .4f));

        var b = LfPoint(_life, "Bang_Tin (viec lang)", -13.2f, -5.4f); _lfBoardTouch = LfTouch(b, "act.board", "ui_giay", 2.6f, new Vector2(0, -.4f), 2); _lfBoardMark = Child(b.transform, "Co_Viec_Moi", new Vector3(0, 2.9f, 0)); _lfBoardMark.transform.localScale = Vector3.one * .55f; Render(_lfBoardMark, StSpr("mark_spot"), UPRIGHT_LAYER, 60);

        var tv = LfStand(_life, "Tivi_Quan_Nuoc", LfSpr("quan_tivi"), -1.7f, -4.6f, 1.4f, 1.1f, .5f); Ref(tv.AddComponent<TeaTv>(), "_Interactable", LfTouch(tv, "act.tv", "ui_quang_cao", 2.3f, Vector2.zero, 1));

        var p = LfGroup("Cho_Choi"); void Game(GameObject o, string id, string icon, float radius, Vector2 off) => Ref(o.AddComponent<MiniGameSpot>(), "_Interactable", LfTouch(o, "act." + id, icon, radius, off, 1), "_GameId", id);
        Game(LfStand(p, "Choi_Tat_Lon", LfSpr("ghe_lon"), -9.2f, 36.6f, 1.6f, 1.4f, .5f), "tat_lon", "lon_dep", 2.4f, Vector2.zero); Game(LfStand(p, "Choi_Tha_Dieu", LfSpr("gia_dieu"), 15.6f, -15.5f, 2.4f, 2.1f, .4f), "tha_dieu", "kn_cuon_day", 2.5f, Vector2.zero);
        var flat = LfPoint(p, "Choi_O_An_Quan", 4.7f, -8.2f); var fr = Render(Child(flat.transform, "Hinh", Vector3.zero), LfSpr("ban_o_quan"), GROUND_LAYER, 40); fr.transform.localScale = Vector3.one * (3.3f / fr.sprite.bounds.size.x); Game(flat, "o_an_quan", "kn_o_an_quan", 2.5f, Vector2.zero);
        var girls = _root.Find("Characters_Sub/NPC_Girl_JumpRope (nhay day canh cay da)"); foreach (var o in girls.GetComponents<MiniGameSpot>()) UnityEngine.Object.DestroyImmediate(o); foreach (var o in girls.GetComponents<Interactable>()) UnityEngine.Object.DestroyImmediate(o); Game(girls.gameObject, "nhay_day", "kn_nhay_day", 2.7f, Vector2.zero); Game(LfPoint(p, "Choi_Da_Bong", 2.6f, -19.6f), "da_bong", "ic_bong_da", 2.6f, Vector2.zero);
        var ball = LfPoint(p, "Bong_Cho_Da", 2.6f, -20.5f); var br = Render(ball, LfSpr("ic_bong_da"), UPRIGHT_LAYER, 1); ball.transform.localScale = Vector3.one * (.55f / br.sprite.bounds.size.y); ball.transform.position = new Vector3(2.6f, -20.3f, FOOT); br.sortingOrder = UPRIGHT_ORDER;

        // tổ ong và chuồng vịt để người chơi thấy trước chỗ có con dữ
        var n = LfGroup("Con_Vat"); void Nest(string name, float x, float foot, float lift) { var o = LfStand(n, name, LfSpr("to_ong"), x, foot); o.transform.Find("Hinh").localPosition = new Vector3(0, lift - FOOT, 0); } Nest("To_Ong_1", -2.2f, 24.9f, 2.6f); Nest("To_Ong_2", 17.9f, 60.4f, 2.7f); LfStand(n, "Chuong_Vit", LfSpr("chuong_vit"), -31.6f, 11.4f, 1.6f, 1.5f, .6f);
    }

    // ================================================================= đống rơm để trốn, lỗ rào để chui
    private static void LfHideSpots()
    {
        var list = new List<Transform>(); foreach (Transform t in _root.Find("Props")) if ((t.name.StartsWith("Haystack") || t.name == "Dong_Rom_Nap") && t.position.y > -40 && t.position.x > -100 || t.name.StartsWith("Haystack") && t.position.x > 15 && t.position.y < -40) list.Add(t); foreach (Transform t in _story.Find("San_Cho")) if (t.name.StartsWith("Dong_Rom")) list.Add(t);
        foreach (var t in list)
        {
            var old = t.Find("Cho_Nap"); if (old != null) UnityEngine.Object.DestroyImmediate(old.gameObject); Transform shape = null; foreach (var r in t.GetComponentsInChildren<SpriteRenderer>()) if (!r.name.StartsWith("Shadow") && !r.name.StartsWith("Bong")) { shape = r.transform; break; }
            var g = Child(t, "Cho_Nap", Vector3.zero); Ref(g.AddComponent<HideSpot>(), "_Interactable", LfTouch(g, "act.hide", "ui_rom", 2.5f, new Vector2(0, -.3f), 5), "_Shape", shape);
        }
        Debug.Log("[Life] " + list.Count + " dong rom tron duoc.");
    }

    private static void LfHoles()
    {
        var g = LfGroup("Loi_Tat"); void Hole(string name, float x, float y, float down, float up)
        {
            var o = LfStand(g, name, LfSpr("lo_rao"), x, y, 0); var a = Child(o.transform, "Ben_Duoi", new Vector3(0, down - y - FOOT, 0)); var b = Child(o.transform, "Ben_Tren", new Vector3(0, up - y - FOOT, 0));
            Ref(o.AddComponent<FenceHole>(), "_SideA", LfTouch(a, "act.crawl", "lo_rao", 1.9f, Vector2.zero, 4), "_SideB", LfTouch(b, "act.crawl", "lo_rao", 1.9f, Vector2.zero, 4), "_PointA", new Vector2(0, down - y - FOOT), "_PointB", new Vector2(0, up - y - FOOT));
        }
        Hole("Lo_Rao_San_Cho", 48.5f, 21.4f, 18.4f, 26.6f); Hole("Lo_Rao_Gieng", -35.5f, -14.2f, -17.4f, -10.4f); Hole("Lo_Rao_Dinh", -18.5f, 13.6f, 11.4f, 17.6f); Hole("Lo_Rao_Xom_Nam", 15.4f, -48.2f, -49.6f, -45.4f);
    }

    // ================================================================= sân nhà Tí
    private static readonly List<YardManager.Decor> _lfDecors = new List<YardManager.Decor>();
    private static void LfHomeYard()
    {
        _lfDecors.Clear(); var g = LfGroup("San_Nha_Ti"); void D(string id, string sprite, float x, float y, float shadow, float box = 0, bool flip = false, string season = "") => _lfDecors.Add(new YardManager.Decor { Id = id, Season = season, View = LfStand(g, sprite, LfSpr(sprite), x, y, shadow, box, .55f, flip) });
        // ba món bày sẵn
        D("", "san_chau_hoa", -33.6f, 45.3f, 1.1f, .8f); D("", "san_vong", -24.3f, 38.2f, 2.6f, 2.2f); D("", "san_chong_chong", -22.7f, 42.2f, .9f);
        // mua ở bác bán đồ chơi
        D("san_xich_du", "san_xich_du", -24.9f, 41.2f, 2.6f, 2.3f); D("san_be_ca", "san_be_ca", -39.2f, 38.4f, 2.6f, 2.3f); D("san_chuong_ga", "san_chuong_ga", -35.4f, 43.7f, 2f, 1.7f); D("san_gian_bau", "san_gian_bau", -23.4f, 45.2f, 2.6f, 2.2f); D("san_nha_cho", "san_nha_cho", -27.1f, 43.4f, 1.8f, 1.5f); D("san_ghe_tre", "san_ghe_tre", -28.3f, 40.6f, 2.2f, 1.9f); D("san_bap_benh", "san_bap_benh", -32.6f, 37.2f, 2.6f, 2.2f); D("san_den_sao", "san_den_sao", -37f, 40.8f, .8f); D("san_chuong_gio", "san_chuong_gio", -29.9f, 37.4f, .9f); D("san_cot_den", "quan_den", -40.4f, 43.2f, .8f);
        // bộ đồ lễ của người đã mua: tới mùa thì bày ra
        D("tet_set", "tet_dao", -39.7f, 45f, 1.6f, 0, false, "tet"); D("tet_set", "tet_quat", -36f, 45.2f, 1.4f, 0, false, "tet"); D("tet_set", "tet_ban", -31.6f, 40.9f, 1.8f, 1.5f, false, "tet"); D("tet_set", "tet_noi", -34.7f, 38.9f, 1.6f, 1.3f, false, "tet"); D("tet_set", "tet_lan", -26.4f, 37f, 1.6f, 0, false, "tet"); D("trungthu_set", "tt_cong", -31.7f, 41.4f, 2.8f, 0, false, "trungthu"); D("trungthu_set", "tt_ban", -34.7f, 39f, 1.8f, 1.5f, false, "trungthu"); D("trungthu_set", "tt_trong", -27.6f, 37f, 1.6f, 1.2f, false, "trungthu");
        // xô cá cạnh bến của gói câu cá
        _lfDecors.Add(new YardManager.Decor { Id = "fish_set", Season = "", View = LfStand(g, "Xo_Ca_Ben_Cau", LfSpr("ic_xo_ca"), 72.9f, -31.6f, .8f) }); var bucket = _lfDecors[_lfDecors.Count - 1].View.transform.Find("Hinh"); bucket.localPosition = new Vector3(0, .42f - FOOT, 0); bucket.localScale = Vector3.one * .42f;
    }

    // Đồ mua thêm và đồ lễ chưa bày ra thì không tính là vật cản, rồi quét lại lưới đường đi vì làng vừa có thêm bàn ghế
    private static void LfScanPaths()
    {
        foreach (var d in _lfDecors) if (d.Id != "" || d.Season != "") d.View.SetActive(false); foreach (var o in _lfUpgrades) o.SetActive(false); _lfDad.SetActive(false); Physics2D.SyncTransforms(); SetupPathfinding(); _lfWalk = null;
    }

    // Đồ lễ của làng: tới mùa là có, ai cũng thấy
    private static void LfSeasonDecor()
    {
        var g = LfGroup("Do_Le_Cua_Lang"); void D(string season, string sprite, float x, float y, float shadow, float box = 0) => _lfDecors.Add(new YardManager.Decor { Id = "", Season = season, View = LfStand(g, sprite, LfSpr(sprite), x, y, shadow, box, .55f) });
        // cây nêu: làm xong việc Dựng cây nêu là thấy, không làm thì tới giao thừa cả xóm cũng dựng
        LfHolidayDecor((season, quest, sprite, x, y, shadow) => _lfDecors.Add(new YardManager.Decor { Id = "", Season = season, QuestId = quest, View = LfStand(g, "Co_Truoc_Nha", LfSpr("co_dung"), x, y, shadow) }));
        _lfDecors.Add(new YardManager.Decor { Id = "", Season = "giao_thua,mung,hoi_lang", QuestId = "tet_pole", View = LfStand(g, "tet_neu", LfSpr("tet_neu"), -15.9f, -6.6f, .8f) });
        D("tet", "tet_dao", -20.4f, -4.4f, 1.6f, .7f); D("tet", "tet_quat", 3.6f, -1.2f, 1.4f, .7f); D("tet", "tet_lan", -9.6f, 35.2f, 1.6f, 1.2f); D("trungthu", "tt_trang", -15.9f, -6.6f, .9f); D("trungthu", "tt_ca", 3.6f, -1.2f, 1.2f, .7f); D("trungthu", "tt_trong", -2.6f, 35.2f, 1.6f, 1.2f); D("trungthu", "tt_ong_dia", -20.4f, -4.4f, 1.2f, .7f);
    }

    // ================================================================= màu trời, đèn, đom đóm, mưa
    private static DayLight _lfDay; private static RainView _lfRain;
    private static void LfDayLight()
    {
        var g = LfGroup("Troi"); var cam = Camera.main; string mats = LF_ART + "Materials/"; StFolder(mats.TrimEnd('/')); Material M(string name, string shader) { var m = AssetDatabase.LoadAssetAtPath<Material>(mats + name + ".mat"); if (m == null) { m = new Material(Shader.Find(shader)) { name = name }; AssetDatabase.CreateAsset(m, mats + name + ".mat"); } m.shader = Shader.Find(shader); EditorUtility.SetDirty(m); return m; }
        var multiply = M("M_Mau_Troi", "DogRun/Multiply"); var add = M("M_Anh_Den", "DogRun/Additive"); var light = M("M_Den_Am", "DogRun/LampLight"); var white = LfWhite();

        // tấm nhuộm màu dính theo máy quay, nằm trên mọi thứ của làng và dưới giao diện
        var o = cam.transform.Find("Mau_Troi"); if (o != null) UnityEngine.Object.DestroyImmediate(o.gameObject); var ov = new GameObject("Mau_Troi"); ov.transform.SetParent(cam.transform, false); ov.transform.localPosition = new Vector3(0, 0, 20f); ov.transform.localScale = new Vector3(60f / white.bounds.size.x, 34f / white.bounds.size.y, 1); var or = Render(ov, white, UPRIGHT_LAYER, 400); or.sharedMaterial = multiply; or.enabled = false;
        var lamps = new List<UnityEngine.Object>(); var halos = new List<UnityEngine.Object>(); var lg = LfGroup("Den", g); void Lamp(float x, float y, float size, string color = "FFC35A") { var l = LfPoint(lg, "Quang_Den", x, y); var r = Render(l, Spr("Puff"), UPRIGHT_LAYER, 401); r.sharedMaterial = light; var c = Hex(color); c.a = 0; r.color = c; r.enabled = false; l.transform.localScale = Vector3.one * (size / r.sprite.bounds.size.x); lamps.Add(r); var h = Render(LfPoint(l.transform, "Quang_Mo", x, y), Spr("Puff"), UPRIGHT_LAYER, 402); h.sharedMaterial = add; h.color = c; h.enabled = false; h.transform.localScale = Vector3.one * .8f; halos.Add(h); }
        foreach (Transform t in _root.Find("Props")) if (t.name.StartsWith("Lantern_String")) for (int i = -1; i <= 1; i++) Lamp(t.position.x + i * .92f, t.position.y + .35f, 3f, "FF9A4A"); else if (t.name.StartsWith("Rail_Lamp")) Lamp(t.position.x, t.position.y + 2.2f, 4f);
        foreach (Transform t in _root.Find("Buildings/" + BQ_GROUP + "/Cay_Da")) if (t.name.StartsWith("Den_") || t.name.Contains("Den")) Lamp(t.position.x, t.position.y - .5f, 3.2f, t.name.Contains("Sao") ? "FF7A4A" : "FFC35A"); foreach (var t in _root.Find("Buildings/" + BQ_GROUP).GetComponentsInChildren<Transform>()) if (t.name.StartsWith("Den_Long") && t.parent.name != "Cay_Da") Lamp(t.position.x, t.position.y - .5f, 3.2f);
        Lamp(-4.1f, -2.9f, 5f); Lamp(-1.7f, -3.4f, 3.4f, "9CC8FF"); Lamp(14.2f, 74.1f, 3f, "FF9A4A"); Lamp(26.9f, 74.1f, 3f, "FF9A4A"); Lamp(20.6f, 73.5f, 7f); Lamp(-70.4f, -34f, 7f); Lamp(-53.9f, 5.4f, 5.5f); Lamp(-37.6f, 48.4f, 4f); Lamp(-23.4f, 48.7f, 3.6f); Lamp(14.6f, 3f, 4.6f, "D8F0FF"); Lamp(-104.8f, 21.6f, 6f); Lamp(21.2f, 33.8f, 4.6f); Lamp(69.4f, -25.4f, 4.6f); Lamp(-11f, 76f, 5f); Lamp(-5.5f, 47.4f, 6.5f, "FF9A4A"); Lamp(-34f, 24.6f, 4.4f, "D8F0FF"); Lamp(5.4f, 74.2f, 4f); Lamp(-29.4f, 73.6f, 4f); Lamp(-65f, 74.2f, 4f); Lamp(-55f, 47.2f, 4f); Lamp(-70.5f, 26.4f, 4f); Lamp(8f, -39.4f, 4f); Lamp(25.5f, -40f, 4f); Lamp(-26.5f, -40f, 4f); Lamp(-24.6f, -20.4f, 4f); Lamp(35.6f, -21.4f, 4f); Lamp(48.5f, 3f, 4f);
        var fire = LfGroup("Dom_Dom", g);

        _lfDay = g.gameObject.AddComponent<DayLight>(); Ref(_lfDay, "_Overlay", or, "_Lamps", lamps, "_Halos", halos, "_FireflyRoot", fire); DayLight.Key K(float h, string c, float l) => new DayLight.Key { Hour = h, Tint = Hex(c), Lamp = l };
        // sắc rất nhạt để màn hình vẫn sáng rõ
        StSet(_lfDay, "_Keys", new List<DayLight.Key> { K(4.5f, "B4C0EC", .9f), K(5.6f, "FFDCC4", .35f), K(7f, "FFFDF4", 0f), K(10f, "FFFFFF", 0f), K(14.5f, "FFFFFF", 0f), K(16.4f, "FFEFC8", 0f), K(17.6f, "FFD2A0", .3f), K(18.6f, "D3BCE2", .8f), K(20f, "B2BEEE", 1f), K(23f, "A9B6EA", 1f) });

        // mưa: hạt mưa kéo dài và gợn nước, chỉ có trong khung hình
        var rain = LfGroup("Mua", g); var drops = Particles("Hat_Mua", rain, Vector3.zero, "Puff", UPRIGHT_LAYER, 402, 260, .5f, new Color(.82f, .92f, 1f, .75f), .05f, .09f, 0, new Vector3(46, 26, 0)); var dm = drops.main; dm.playOnAwake = false; dm.prewarm = false; dm.startSpeed = 0; dm.maxParticles = 260; dm.startRotation = 0; var dv = drops.velocityOverLifetime; dv.enabled = true; dv.space = ParticleSystemSimulationSpace.World; dv.x = new ParticleSystem.MinMaxCurve(-3.4f, -2.8f); dv.y = new ParticleSystem.MinMaxCurve(-24f, -20f); dv.z = new ParticleSystem.MinMaxCurve(0, 0); var dr = drops.GetComponent<ParticleSystemRenderer>(); dr.renderMode = ParticleSystemRenderMode.Stretch; dr.velocityScale = .05f; dr.lengthScale = 1.6f;
        var rip = Particles("Gon_Nuoc", rain, Vector3.zero, "Puff", GROUND_LAYER, 45, 70, .55f, new Color(.9f, .97f, 1f, .6f), .5f, .8f, 0, new Vector3(44, 24, 0)); var rm = rip.main; rm.playOnAwake = false; rm.prewarm = false; rm.startSpeed = 0; rm.maxParticles = 70; rm.startRotation = 0; rm.startSize3D = true; rm.startSizeX = new ParticleSystem.MinMaxCurve(.5f, .8f); rm.startSizeY = new ParticleSystem.MinMaxCurve(.2f, .32f); rm.startSizeZ = 1; var rs = rip.sizeOverLifetime; rs.enabled = true; rs.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .3f, 1, 1));
        foreach (var ps in new[] { drops, rip }) { ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); }
        var tint = Child(rain, "Sac_Mua", Vector3.zero); tint.transform.localScale = new Vector3(60f / white.bounds.size.x, 34f / white.bounds.size.y, 1); var tr = Render(tint, white, UPRIGHT_LAYER, 399); tr.color = new Color(.45f, .62f, .85f, 0); tr.enabled = false; _lfRain = rain.gameObject.AddComponent<RainView>(); Ref(_lfRain, "_Drops", drops, "_Ripples", rip, "_Tint", tr);
    }

    // Ô trắng 4x4 để phủ màu
    private static Sprite LfWhite() { string p = LF_ART + "O_Trang.png"; var s = AssetDatabase.LoadAssetAtPath<Sprite>(p); if (s != null) return s; var t = new Texture2D(4, 4, TextureFormat.RGBA32, false); var px = new Color32[16]; for (int i = 0; i < 16; i++) px[i] = new Color32(255, 255, 255, 255); t.SetPixels32(px); System.IO.File.WriteAllBytes(p, t.EncodeToPNG()); ImportArtSprite(p, 4, null, true, 32, TextureImporterFormat.RGBA32); return AssetDatabase.LoadAssetAtPath<Sprite>(p); }

    // ================================================================= các bộ quản lý
    private static T LfAdd<T>(Transform g, string name) where T : Component => new GameObject(name).AddComponent<T>().With(c => c.transform.SetParent(g, false));
    private static T With<T>(this T c, Action<T> f) { f(c); return c; }

    private static void LfManagers()
    {
        var g = LfGroup("Quan_Ly"); var player = GameObject.Find("Player_NonLa_04"); var model = player.GetComponentInChildren<PlayerModel>().GetComponentInChildren<SpriteRenderer>(true);
        LfAdd<QuestManager>(g, "Quest_Manager"); LfAdd<InteractManager>(g, "Interact_Manager"); LfAdd<JobBoard>(g, "Job_Board"); LfAdd<ChapterManager>(g, "Chapter_Manager"); LfAdd<CompanionManager>(g, "Companion_Manager"); LfAdd<DogHunger>(g, "Dog_Hunger"); LfAdd<PlayerHurt>(g, "Player_Hurt"); LfAdd<ChaseFeel>(g, "Chase_Feel"); LfAdd<AdsManager>(g, "Ads_Manager"); LfAdd<IapManager>(g, "Iap_Manager"); LfAdd<OfferManager>(g, "Offer_Manager"); LfAdd<MiniGameHub>(g, "Mini_Game_Hub");
        // cầu gỗ mà ngỗng không dám bước lên, chỗ có nước để thoát ong
        LfAdd<PhoneScreen>(g, "Phone_Screen");
        StSet(LfAdd<ChaserSpawner>(g, "Chaser_Spawner"), "_Bridges", new List<Rect> { new Rect(-97f, -1.2f, 6f, 6f), new Rect(-97f, 12f, 6f, 5f), new Rect(60f, -31.4f, 17f, 6f), new Rect(-14f, -58f, 9f, 9f) }); StSet(UnityEngine.Object.FindObjectOfType<ChaserSpawner>(), "_Waters", new List<Rect> { new Rect(-41f, -1.6f, 23f, 9f), new Rect(59f, -40f, 20f, 16f), new Rect(77f, -54f, 12f, 130f), new Rect(-110f, 78f, 190f, 14f) });
        StSet(LfAdd<YardManager>(g, "Yard_Manager"), "_Decors", _lfDecors);

        var of = LfAdd<OutfitManager>(g, "Outfit_Manager"); OutfitManager.Outfit O(string id, string shirt, string shorts, string hat = null, float dots = 0, string dot = "FFFFFF") { Color C(string h) { if (h == null) return new Color(0, 0, 0, 0); return Hex(h); } return new OutfitManager.Outfit { Id = id, Shirt = C(shirt), Shorts = C(shorts), Hat = C(hat), Dots = dots, DotColor = Hex(dot) }; }
        Ref(of, "_Shader", Shader.Find("DogRun/Outfit"), "_Player", model); StSet(of, "_Outfits", new List<OutfitManager.Outfit> { O("ao_xanh", "2F86DE", "E9D9B4"), O("ao_tim", "8E54C8", "4A3B78"), O("ao_ba_ba", "8C5B34", "4C3524"), O("ao_cham", "F7C63C", "3B70AC", null, 1, "FFFFFF"), O("ao_doi", "F6F4EC", "D8382C"), O("ao_tet", "D3202A", "2B2A33", null, 1, "F6C544"), O("ao_mua", "E9A820", "7A4B1E", "F4C95A", 1, "8A3B12"), O("fish_set", null, null, "7E9A4A"), O("tet_set", "C9141E", "E3A92B", "F6C445", 1, "FFD75A"), O("trungthu_set", "28448F", "20305F", "F3D16A", 1, "FFE27A") });

        var e = LfAdd<Eatery>(g, "Eatery"); Ref(e, "_Mother", _lfMomTouch, "_PickPoint", LfPt(18.4f, 69.6f, 1f)); var ups = new List<Eatery.Upgrade>(); for (int i = 0; i < _lfUpgrades.Count; i++) ups.Add(new Eatery.Upgrade { Id = _lfUpgradeIds[i], View = _lfUpgrades[i] }); StSet(e, "_Upgrades", ups);
        var sv = LfAdd<EateryServe>(g, "Eatery_Serve"); var tables = new List<EateryServe.Table>(); for (int i = 0; i < 4; i++) tables.Add(new EateryServe.Table { RequireId = i < 2 ? "" : "eat_table" + (i + 1), Foot = LF_TABLES[i] }); StSet(sv, "_Tables", tables); StSet(sv, "_DishPoints", new List<Vector2> { new Vector2(19.2f, 70.3f), new Vector2(20.8f, 70.3f), new Vector2(22.4f, 70.3f), new Vector2(24f, 70.3f) }); Ref(sv, "_BubbleSprite", LfSpr("ui_the_gia"));

        // bong bóng thoại mẫu: khung kéo giãn và cái đuôi có sẵn của ông chủ sạp
        var sp = new GameObject("Bong_Thoai_Mau").AddComponent<SpeechBubble>(); sp.transform.SetParent(g, false); var root = Child(sp.transform, "Goc", Vector3.zero); var sg = root.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = 112; var body = Child(root.transform, "Khung", new Vector3(0, 1f, 0)); var bg = Render(body, Spr("Bubble"), UPRIGHT_LAYER, 0); bg.drawMode = SpriteDrawMode.Sliced; bg.size = new Vector2(4, 1.4f); Render(Child(root.transform, "Duoi", Vector3.zero), Spr("Bubble_Tail"), UPRIGHT_LAYER, 1);
        var tx = Text(Child(root.transform, "Chu", new Vector3(0, 1f, 0)), new Vector2(6f, 1f), new Color(.33f, .16f, .07f), 2); tx.fontSize = 4.7f; tx.enableWordWrapping = true; tx.lineSpacing = -22; Ref(sp, "_IsTemplate", true, "_Root", root.transform, "_Background", bg, "_Text", tx); root.SetActive(false);

        var shake = Camera.main.GetComponent<CameraShake>(); if (shake == null) Camera.main.gameObject.AddComponent<CameraShake>();
        var glow = LfPoint(LfGroup("Con_Vat"), "Phao_Sang", 79.95f, -31.35f); var gr = Render(glow, Spr("Puff"), UPRIGHT_LAYER, 58); gr.color = new Color(1f, .82f, .3f, .8f); gr.sharedMaterial = AssetDatabase.LoadAssetAtPath<Material>(LF_ART + "Materials/M_Anh_Den.mat"); if (gr.sharedMaterial == null) Debug.LogError("[Life] thieu vat lieu anh den"); glow.transform.localScale = Vector3.one * (1.7f / gr.sprite.bounds.size.x); Ref(glow.AddComponent<BaitGlow>(), "_Renderer", gr);
        Ref(LfAdd<ToySeller>(g, "Toy_Seller"), "_Interactable", LfTouch(_lfSeller, "act.shop", "ui_gio_hang", 2.7f, new Vector2(-.6f, -.4f), 3));
    }

    // ================================================================= chuyện bất chợt
    private static void LfEvents()
    {
        var g = LfGroup("Chuyen_Bat_Chot"); var m = g.gameObject.AddComponent<SurpriseManager>(); var list = new List<UnityEngine.Object>(); T E<T>(string id, string icon, float time, int money) where T : SurpriseEvent { var e = LfAdd<T>(g, typeof(T).Name); Ref(e, "_Id", id, "_Icon", LfSpr(icon), "_Time", time, "_RewardMoney", money, "_MemoryId", "mem_" + id); list.Add(e); return e; }
        var ice = E<IceCreamEvent>("kem", "ic_kem", 60, 0); StSet(ice, "_Roads", new List<Vector2> { LfPt(-10.5f, -8.5f), LfPt(-54.5f, -1.5f), LfPt(14f, 13.5f), LfPt(-10.5f, 19.5f), LfPt(-2.5f, 65.5f), LfPt(-44.5f, 65.5f), LfPt(-14.5f, -28.5f), LfPt(27f, -9f), LfPt(-56.5f, -24.5f), LfPt(30.5f, 65.5f), LfPt(20f, -44.5f), LfPt(-36.5f, 19f) });
        E<HenEvent>("ga", "ga_mai_1", 45, 60); var r = E<RainEvent>("mua", "bao_thoc", 40, 80); StSet(r, "_Yards", new List<Vector2> { LfPt(25.5f, -46.5f), LfPt(-6.5f, 32.5f), LfPt(-37.5f, -47.5f), LfPt(33.5f, 48.5f), LfPt(-2.5f, 65.5f), LfPt(-27.5f, 42.5f) }); Ref(r, "_RiceSprite", LfSpr("bao_thoc"), "_Rain", _lfRain);
        Ref(E<LostKiteEvent>("dieu", "dieu_to", 45, 50), "_KiteSprite", LfSpr("dieu_to")); Ref(E<TrainEvent>("tau", "kn_anh_tau", 60, 30), "_Train", UnityEngine.Object.FindObjectOfType<TrainController>(), "_Point", new Vector2(-104.5f, 6.5f)); Ref(m, "_Events", list); Ref(UnityEngine.Object.FindObjectOfType<QuestManager>(true), "_Rain", _lfRain);
    }

    // ================================================================= nối với các phần có sẵn trong cảnh
    private static void LfConnect()
    {
        var player = GameObject.Find("Player_NonLa_04"); var carry = player.GetComponentInChildren<PlayerCarry>(true); var ui = GameObject.Find("Canvas").transform.Find("UI_Overall/UI_Center_Manager"); T Get<T>() where T : Component => UnityEngine.Object.FindObjectOfType<T>(true);
        Ref(Get<QuestManager>(), "_DialogPanel", Get<UIDialogPanel>(), "_DonePanel", Get<UIQuestDonePanel>(), "_LetterPanel", Get<UILetterPanel>(), "_PlayerCarry", carry); Ref(Get<JobBoard>(), "_Interactable", _lfBoardTouch, "_Panel", Get<UIBoardPanel>(), "_NewMark", _lfBoardMark);
        Ref(Get<ChapterManager>(), "_Picture", Get<UIStoryPicture>(), "_EndingPicture", LfSpr("Panel_Bo_Ve"), "_AfterEnding", new List<UnityEngine.Object> { _lfDad }); Ref(Get<Eatery>(), "_Panel", Get<UIEateryPanel>()); Ref(Get<OfferManager>(), "_Book", Get<UIBookPanel>()); Ref(Get<ToySeller>(), "_Panel", Get<UIShopPanel>()); Ref(Get<IapManager>(), "_TestPanel", Get<UITestBuyPanel>());
        Ref(Get<MissionManager>(), "_JobsBetween", 1, "_BoardPosition", new Vector2(-13.2f, -6.4f), "_BoardIcon", LfSpr("ui_giay"));

        // câu cá bản mới, giá chợ mới, cây lớn chậm lại: chỉ cảnh này dùng
        Ref(Get<LakeFishingManager>(), "_Game", AssetDatabase.LoadAssetAtPath<FishingGameSO>(LF_SO + "Life/FishingGame.asset")); foreach (var k in UnityEngine.Object.FindObjectsOfType<ItemExchangeManager>(true)) { bool isBuy = k.ExchangeMode == ExchangeMode.Buy; var l = new List<UnityEngine.Object>(); for (int i = isBuy ? 6 : 1; i <= (isBuy ? 15 : 5); i++) foreach (var f in System.IO.Directory.GetFiles(LF_SO + LF_MARKET, i + ".*.asset")) l.Add(AssetDatabase.LoadAssetAtPath<ItemExchangeDataSO>(f.Replace('\\', '/'))); Ref(k, "_ItemDatas_SO", l); }
        foreach (var f in UnityEngine.Object.FindObjectsOfType<FarmingPlantManager>(true)) Ref(f, "_List_CropSO", new List<UnityEngine.Object> { AssetDatabase.LoadAssetAtPath<CropDefinitionSO>(LF_SO + LF_CROP + "Rice_PlantSo.asset"), AssetDatabase.LoadAssetAtPath<CropDefinitionSO>(LF_SO + LF_CROP + "Pumpkin_PlantSo.asset"), AssetDatabase.LoadAssetAtPath<CropDefinitionSO>(LF_SO + LF_CROP + "Cabbage_PlantSo.asset") });

        // túi đồ biết thêm năm món mới
        var inv = new SerializedObject(player.GetComponentInChildren<PlayerInventory>(true)); var items = inv.FindProperty("items"); foreach (var t in LF_ICONS.Keys) { var d = LfItem(t); bool has = false; for (int i = 0; i < items.arraySize; i++) if (items.GetArrayElementAtIndex(i).FindPropertyRelative("ItemDefinitionSO").objectReferenceValue == d) has = true; if (has) continue; items.arraySize++; var e = items.GetArrayElementAtIndex(items.arraySize - 1); e.FindPropertyRelative("ItemDefinitionSO").objectReferenceValue = d; e.FindPropertyRelative("Amount").intValue = 0; } inv.ApplyModifiedPropertiesWithoutUndo();
    }
}
#endif
