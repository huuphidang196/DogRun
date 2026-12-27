// Đời sống trong làng, phần giao diện: nút hành động, thanh việc đang làm, câu cá, bảng tin, xong việc, thư, quán, sổ kỷ niệm, cửa hàng, sổ mùa, mua thử.
// Các bảng nằm dưới UI_Center_Manager/UI_Life, nút trên màn hình nằm dưới Vung_An_Toan/UI_Life_Hud. Chạy menu 29 thì hai nhóm này được dựng lại.
#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private static readonly Color LF_TITLE = Hex("9A4A12"), LF_GREEN = Hex("2C6414"), LF_NOTE = Hex("8A5226");

    // ================================================================= đồ nghề
    private static Image LfPic(RectTransform t, Sprite s, bool keep = true, bool ray = false) { var i = Ensure<Image>(t.gameObject); i.enabled = true; i.sprite = s; i.type = Image.Type.Simple; i.preserveAspect = keep; i.color = Color.white; i.raycastTarget = ray; return i; }
    private static Image LfIcon(Transform p, string name, string sprite, float x, float y, float w, float h) { var t = UChild(p, name); Place(t, .5f, .5f, .5f, .5f, x, y, w, h); return LfPic(t, LfAnySpr(sprite)); }
    private static RectTransform LfBox(Transform p, string name, float x, float y, float w, float h) { var t = UChild(p, name); Place(t, .5f, .5f, .5f, .5f, x, y, w, h); return t; }
    private static TextMeshProUGUI LfTxt(Transform p, string name, string text, float size, float min, Color c, float x, float y, float w, float h, TextAlignmentOptions al = TextAlignmentOptions.Center, string key = null, Material mat = null) { var t = Txt(p, name, text, size, c, x, y, w, h, al, mat, key); t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = min; t.lineSpacing = -14; return t; }
    private static Image LfPaper(Transform p, string name, float x, float y, float w, float h, Color c, float round = 1.9f) { var t = LfBox(p, name, x, y, w, h); var i = Ensure<Image>(t.gameObject); i.sprite = _round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = round; i.color = c; i.raycastTarget = false; var o = Ensure<Outline>(t.gameObject); o.effectColor = SAND_DARK; o.effectDistance = new Vector2(3, -3); return i; }
    private static Button LfClose(RectTransform p, float x, float y) { var t = LfBox(p, "Nut_Dong", x, y, 112, 112); Btn(t, "close"); return t.GetComponent<Button>(); }
    private static Button LfRound(RectTransform t, string back, string icon, float size) { RoundButton(t, "Nut", back); LfIcon(t, "Hinh", icon, 0, 2, size, size); return t.Find("Nut").GetComponent<Button>(); }
    private static Button LfAdButton(RectTransform p, string name, float x, float y, float w, string text, string key) { var b = StButton(p, name, x, y, w, "btn_orange", text, key); LfIcon(b.transform, "Hinh", "ui_quang_cao", -w * .5f + 52, 2, 76, 76); var t = b.transform.Find("Chu").GetComponent<TMP_Text>(); t.rectTransform.anchoredPosition = new Vector2(38, 3); t.rectTransform.sizeDelta = new Vector2(w - 130, 84); t.fontSizeMax = 38; t.fontSizeMin = 18; return b; }
    private static Gradient LfGrad(string a, string b, string c) { var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Hex(a), 0), new GradientColorKey(Hex(b), .5f), new GradientColorKey(Hex(c), 1) }, new[] { new GradientAlphaKey(1, 0), new GradientAlphaKey(1, 1) }); return g; }
    private static RectTransform LfBar(Transform p, string name, float x, float y, float w, float h, out Image fill) { var b = LfBox(p, name, x, y, w + 20, h + 14); Pill(b, "slider_groove"); var a = UChild(b, "Day"); Place(a, 0, .5f, 0, .5f, 10, 0, w, h); fill = Ensure<Image>(a.gameObject); fill.sprite = _round; fill.type = Image.Type.Sliced; fill.pixelsPerUnitMultiplier = 3.6f; fill.raycastTarget = false; return a; }
    private static List<Object> LfStars(Transform p, float x, float y, float size, float gap, int count = 3) { var l = new List<Object>(); for (int i = 0; i < count; i++) l.Add(LfIcon(p, "Sao_" + i, "ui_sao_trong", x + (i - (count - 1) * .5f) * gap, y, size, size)); return l; }
    // khung gỗ có biển hiệu, dùng lại StPanel; trả về "Khung"
    private static RectTransform LfPanel(RectTransform root, string name, float w, float h, string title, string key, float titleSize) { var p = StPanel(root, name, w, h, title, key, titleSize); root.Find(name + "/Bang").gameObject.SetActive(false); return p; }
    private static GameObject LfBang(RectTransform root, string name) => root.Find(name + "/Bang").gameObject;
    private static Image LfPicture(RectTransform p, string name, Sprite sprite, float x, float y, float w, float h) { var i = StPicture(p, name, "Panel_Win", x, y, w, h); i.sprite = sprite; return i; }

    // ================================================================= dựng tất cả
    private static void LfUi()
    {
        var ui = GameObject.Find("Canvas").transform.Find("UI_Overall"); var safe = (RectTransform)ui.Find("Vung_An_Toan"); var center = (RectTransform)ui.Find("UI_Center_Manager");
        foreach (var t in new[] { safe.Find("UI_Life_Hud"), center.Find("UI_Life") }) if (t != null) Object.DestroyImmediate(t.gameObject);
        var hud = UChild(safe, "UI_Life_Hud"); Full(hud); hud.SetSiblingIndex(safe.Find("Dong_Nhac").GetSiblingIndex()); var root = UChild(center, "UI_Life"); Full(root); root.SetSiblingIndex(center.Find("UI_Story").GetSiblingIndex()); LfWeapons(safe);

        LfBoardUi(root); LfDoneUi(root); LfEateryUi(root); var season = LfSeasonUi(root); var shop = LfShopUi(root, season); var book = LfBookUi(root); LfPictureUi(root); LfLetterUi(root); LfGames(root); LfAdNoticeUi(root); LfTestUi(root); Ref(Object.FindObjectOfType<UIEateryPanel>(true), "_Shop", shop);
        LfHud(hud, book, season); LfCalendarLeaf(hud, LfCalendarUi(root)); LfFishingHud(hud); LfPatchOld(center);

        // đang mở bảng nào thì ẩn các nút và joystick cho gọn
        var vis = ui.GetComponent<UIHudVisibility>(); var so = new SerializedObject(vis); var l = so.FindProperty("_Panels"); var keep = new List<Object>(); for (int i = 0; i < l.arraySize; i++) { var o = l.GetArrayElementAtIndex(i).objectReferenceValue; if (o != null) keep.Add(o); } foreach (Transform t in root) keep.Add(t.Find("Bang").gameObject); Ref(vis, "_Panels", keep);
    }

    // ================================================================= nút và thanh nhỏ trên màn hình
    private static void LfHud(RectTransform hud, UIBookPanel book, UISeasonPanel season)
    {
        // nút hành động: hình đổi theo chỗ đang đứng
        var a = UChild(hud, "Nut_Hanh_Dong"); Corner(a, 512, 356, 178, 178); var g = Ensure<CanvasGroup>(a.gameObject); g.alpha = 0; g.interactable = g.blocksRaycasts = false; RoundButton(a, "Nut", "round_green"); var ai = LfIcon(a, "Hinh", "ui_noi", 0, 6, 112, 112); var lb = UChild(a, "Nhan"); Place(lb, .5f, 0, .5f, .5f, 0, -8, 244, 58); Pill(lb, "pill_cream"); var at = LfTxt(lb, "Chu", "Nói chuyện", 31, 15, BROWN, 0, 1, 224, 52);
        Ref(a.gameObject.AddComponent<UIActionButton>(), "_Root", a, "_Group", g, "_Button", a.Find("Nut").GetComponent<Button>(), "_Icon", ai, "_Text", at, "_Plate", lb, "_DefaultIcon", LfSpr("ui_noi"));

        // việc đang làm: thời gian, số món, thanh nóng / nước / ồn; nút bỏ việc
        var q = UChild(hud, "Viec_Dang_Lam"); Place(q, 0, 1, 0, 1, 34, -240, 640, 66); var qg = Ensure<CanvasGroup>(q.gameObject); qg.alpha = 0; var plate = UChild(q, "Nen"); Place(plate, 0, .5f, 0, .5f, 0, 0, 520, 62); Pill(plate, "pill_cream"); var qt = LfTxt(plate, "Chu", "0/3", 32, 18, LF_TITLE, 0, 0, 200, 50, TextAlignmentOptions.CaplineLeft); Place(qt.rectTransform, 0, .5f, 0, .5f, 30, 1, 214, 50);
        var bar = LfBar(plate, "Thanh", 0, 0, 220, 22, out var fill); var br = (RectTransform)bar.parent; Place(br, 1, .5f, 1, .5f, -22, 0, 240, 36); var x = UChild(q, "Nut_Bo"); Place(x, 0, .5f, .5f, .5f, 594, 88, 62, 62); Btn(x, "close");
        var qs = q.gameObject.AddComponent<UIQuestStatus>(); Ref(qs, "_Group", qg, "_Plate", plate, "_Text", qt, "_BarRoot", br.gameObject, "_BarFill", bar, "_BarImage", fill, "_BarWidth", 220f, "_ButtonCancel", x.GetComponent<Button>()); StSet(qs, "_BarColor", LfGrad("E5482E", "F5B62E", "5DBB3A"));

        // kỷ niệm mới trượt vào từ bên phải
        var m = UChild(hud, "Ky_Niem_Moi"); Place(m, 1, 1, 1, 1, -26, -176, 470, 148); Sliced(m, "sq_cream", 1.3f, false); var mg = Ensure<CanvasGroup>(m.gameObject); mg.alpha = 0; mg.blocksRaycasts = mg.interactable = false; var mi = LfIcon(m, "Hinh", "ic_thu", -164, 2, 112, 112); var mt = LfTxt(m, "Ten", "", 34, 20, BROWN, 62, 24, 296, 60, TextAlignmentOptions.Left); var mn = LfTxt(m, "Dong_Nho", "", 25, 16, LF_NOTE, 62, -32, 296, 50, TextAlignmentOptions.Left);
        Ref(m.gameObject.AddComponent<UIMemoryPopup>(), "_Root", m, "_Group", mg, "_Image", mi, "_TextTitle", mt, "_TextNote", mn);

        // góc phải trên: sổ kỷ niệm, sổ mùa, giây chạy nhanh; ruộng: chín ngay
        RectTransform Small(string name, string icon, float px) { var t = UChild(hud, name); Place(t, 1, 1, .5f, .5f, px, -82, 104, 104); Btn(t, "sq_cream"); LfIcon(t, "Hinh", icon, 0, 1, 82, 82); var k = UChild(t, "Co_Moi"); Place(k, 1, 1, .5f, .5f, -10, -10, 38, 38); LfPic(k, LfSpr("ui_sao")); k.gameObject.SetActive(false); return t; }
        var bk = Small("Nut_So", "ui_so", -216); var ss = Small("Nut_So_Mua", "ui_huy_hieu", -334); var bo = UChild(hud, "Chay_Nhanh"); Place(bo, 1, 1, .5f, .5f, -100, -190, 150, 62); Pill(bo, "pill_green"); LfIcon(bo, "Hinh", "ic_kem", -44, 1, 48, 48); var bt = LfTxt(bo, "Chu", "60", 34, 22, LF_GREEN, 24, 1, 78, 50); bo.gameObject.SetActive(false);
        var gr = LfAdButton(hud, "Nut_Chin_Ngay", 0, 0, 330, "Xem quảng cáo:\nchín ngay", "farm.ad"); Corner((RectTransform)gr.transform, 566, 330, 330, 104); gr.gameObject.SetActive(false);
        Ref(hud.gameObject.AddComponent<UILifeHud>(), "_ButtonBook", bk.GetComponent<Button>(), "_BookMark", bk.Find("Co_Moi").gameObject, "_ButtonSeason", ss.GetComponent<Button>(), "_SeasonMark", ss.Find("Co_Moi").gameObject, "_Book", book, "_Season", season, "_ButtonGrow", gr, "_BoostRoot", bo.gameObject, "_TextBoost", bt);
    }

    // ================================================================= câu cá: giật, giữ, thu cần, mồi, giằng co
    private static void LfFishingHud(RectTransform hud)
    {
        var f = UChild(hud, "Cau_Ca"); Full(f);
        // có Cần câu siêu cấp: viền vàng nằm sau nút Câu cá (cùng nhóm với nút đó), ngôi sao nằm trước
        var fish0 = (RectTransform)Object.FindObjectOfType<ButtonSelectFishingManager>(true).transform; var oldRing = fish0.parent.Find("Vien_Vang_Can_Sieu_Cap"); if (oldRing != null) Object.DestroyImmediate(oldRing.gameObject);
        var ring = UChild(fish0.parent, "Vien_Vang_Can_Sieu_Cap"); Corner(ring, MAIN_X, MAIN_Y + 14, MAIN + 40, MAIN + 40); var ri = Pic(ring, "round_orange", false); ri.color = Hex("FFD531"); ri.raycastTarget = false; ring.SetSiblingIndex(fish0.GetSiblingIndex()); ring.gameObject.SetActive(false);
        var rod = UChild(f, "Sao_Can_Sieu_Cap"); Corner(rod, MAIN_X, MAIN_Y + 14, MAIN + 40, MAIN + 40); rod.gameObject.SetActive(false); rod.SetAsFirstSibling(); var star = LfIcon(rod, "Sao", "ui_sao", 112, 112, 70, 70); star.raycastTarget = false;
        var pu = UChild(f, "Nut_Giat"); Corner(pu, MAIN_X, MAIN_Y + 14, 300, 300); var li = LfBox(pu, "Sang", 0, 0, 344, 344); var lim = Pic(li, "round_orange", false); lim.color = Hex("FFE04A"); lim.enabled = false; RoundButton(pu, "Nut", "round_orange"); Icon(pu, "Hinh", "ic_rod", 4, 22, 158, 158); var pt = LfTxt(pu, "Chu", "Giật", 52, 30, Color.white, 0, -84, 230, 70, TextAlignmentOptions.Capline, null, _matButton); var nut = pu.Find("Nut").gameObject; var hold = nut.AddComponent<UIHoldArea>(); pu.gameObject.SetActive(false);
        var st = UChild(f, "Nut_Thu_Can"); Corner(st, 486, 138, 150, 150); var sb = LfRound(st, "round_blue", "ic_dep_uot", 0); Object.DestroyImmediate(st.Find("Hinh").gameObject); Icon(st, "Hinh_Can", "ic_rod", 0, 12, 84, 84); LfTxt(st, "Chu", "Thu cần", 28, 16, Color.white, 0, -44, 134, 40, TextAlignmentOptions.Capline, "fish.stop", _matButton); st.gameObject.SetActive(false);
        var ba = UChild(f, "O_Moi"); Corner(ba, MAIN_X, 486, 166, 166); var bl = LfBox(ba, "Sang", 0, 0, 192, 192); var bli = Pic(bl, "round_green", false); bli.color = Hex("FFE04A"); bli.enabled = false; RoundButton(ba, "Nut", "round_green"); Icon(ba, "Hinh", "ic_bait", 0, 10, 108, 100); var pl = LfBox(ba, "Nhan", 0, -70, 132, 48); Pill(pl, "pill_cream"); var bt = LfTxt(pl, "Chu", "x0", 28, 16, BROWN, 0, 1, 118, 42);
        var free = LfAdButton(f, "Nut_Moi_Quang_Cao", 0, 0, 300, "Xem quảng cáo:\n1 gói mồi", "fish.bait.ad"); Corner((RectTransform)free.transform, 512, 486, 300, 104); free.transform.SetParent(ba, true); free.gameObject.SetActive(false); ba.gameObject.SetActive(false);

        // giằng co với cá to: cá vào tới đâu, dây căng tới đâu
        var tug = UChild(f, "Giang_Co"); Place(tug, .5f, 0, .5f, 0, 60, 40, 720, 210); Sliced(tug, "board", 2.2f, false); var tg = Ensure<CanvasGroup>(tug.gameObject); tg.alpha = 0; tg.blocksRaycasts = tg.interactable = false; var tt = LfTxt(tug, "Loi", "", 36, 22, BROWN, 0, 58, 640, 56);
        LfTxt(tug, "Chu_Keo", "Kéo vào bờ", 26, 16, LF_NOTE, -262, 6, 150, 40, TextAlignmentOptions.Right, "fish.haul"); var hb = LfBar(tug, "Thanh_Keo", 76, 6, 460, 24, out var hi); hi.color = Hex("4FA8E8"); var fish = UChild(hb.parent, "Ca"); Place(fish, 0, .5f, .5f, .5f, 10, 6, 84, 60); LfPic(fish, LfSpr("ca_chep"));
        LfTxt(tug, "Chu_Cang", "Dây căng", 26, 16, LF_NOTE, -262, -50, 150, 40, TextAlignmentOptions.Right, "fish.strain"); var sf = LfBar(tug, "Thanh_Cang", 76, -50, 460, 24, out var si);
        var c = f.gameObject.AddComponent<UIFishingGame>(); Ref(c, "_PullRoot", pu.gameObject, "_ButtonPull", nut.GetComponent<Button>(), "_HoldPull", hold, "_TextPull", pt, "_PullLight", lim, "_StopRoot", st.gameObject, "_ButtonStop", sb, "_RodMark", rod.gameObject, "_RodRing", ring.gameObject, "_BaitRoot", ba.gameObject, "_ButtonBait", ba.Find("Nut").GetComponent<Button>(), "_TextBait", bt, "_BaitLight", bli, "_ButtonFreeBait", free, "_TugGroup", tg, "_HaulFill", hb, "_HaulFish", fish, "_StrainFill", sf, "_StrainImage", si, "_TextTug", tt, "_BarWidth", 460f); StSet(c, "_StrainColor", LfGrad("5DBB3A", "F5B62E", "E5482E"));
    }

    // ================================================================= khúc xương, trống bỏi: vật ném mới
    private static void LfWeapons(RectTransform safe)
    {
        var sp = Object.FindObjectOfType<PlayerWeaponSpawner>(true); var box = sp.transform.Find("Prefabs"); var list = new List<Object> { box.Find("Slipper"), box.Find("Banana") };
        void Make(string name, string from, ThrowableItemType type, string sprite, float scale, bool lies, float spin)
        {
            var old = box.Find(name); if (old != null) Object.DestroyImmediate(old.gameObject); var g = Object.Instantiate(box.Find(from).gameObject, box); g.name = name; g.SetActive(false); var s = LfSpr(sprite); var im = g.GetComponentInChildren<ItemThrowableModel>(true); im.GetComponent<SpriteRenderer>().sprite = s;
            Ref(im, "_SpriteFly", s, "_SpriteBack", null, "_SpriteGround", lies ? s : null, "_SpriteTrampled", null, "_ViewScale", scale, "_SpinSpeed", spin); Ref(g.GetComponentInChildren<ItemThrowableInteraction>(true), "_ItemType", (int)type); list.Add(g.transform);
        }
        Make("Bone", "Banana", ThrowableItemType.Bone, "ic_xuong", .44f, true, 460f); Make("RattleDrum", "Slipper", ThrowableItemType.RattleDrum, "ic_trong_boi", .5f, false, 380f); Ref(sp, "_Prefabs", list);

        var pick = Object.FindObjectOfType<UITypeItemButtonThrowParent>(true); Ref(pick, "_Sprites_Throw_Item", new List<Object> { UI("ic_slipper"), UI("ic_banana"), LfSpr("ic_xuong"), LfSpr("ic_trong_boi") });
        var th = safe.Find("UI_Bottom_Manager/UI_Bottom_Throw/Throw_ButtonParent"); var bad = UChild(th, "So_Luong_Nem"); Place(bad, .5f, .5f, .5f, .5f, 92, 92, 96, 56); Pill(bad, "badge"); var tx = LfTxt(bad, "Chu", "x4", 34, 20, Color.white, 0, 1, 84, 50); foreach (var o in th.GetComponents<UIThrowCount>()) Object.DestroyImmediate(o); Ref(th.gameObject.AddComponent<UIThrowCount>(), "_Badge", bad.gameObject, "_Text", tx);
    }

    // ================================================================= bảng tin: ba tờ giấy
    private static void LfBoardUi(RectTransform root)
    {
        var p = LfPanel(root, "Bang_Tin", 1640, 860, "BẢNG TIN", "board.title", 720); var cards = new List<UIBoardPanel.Card>(); string[] tape = { "ui_bang_dinh_vang", "ui_bang_dinh_xanh", "ui_bang_dinh_vang" };
        for (int i = 0; i < 3; i++)
        {
            var c = LfBox(p, "To_Giay_" + i, (i - 1) * 494, -4, 456, 590); c.localRotation = Quaternion.Euler(0, 0, new[] { 1.4f, -.8f, 1.1f }[i]); var im = Ensure<Image>(c.gameObject); im.sprite = _round; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 2.6f; im.color = new[] { Hex("FFF6DC"), Hex("FFF1CF"), Hex("FDF5E2") }[i]; im.raycastTarget = true; var ol = Ensure<Outline>(c.gameObject); ol.effectColor = Hex("C99A55"); ol.effectDistance = new Vector2(3, -3); var b = Ensure<Button>(c.gameObject); b.targetGraphic = im; b.transition = Selectable.Transition.None; Press(c.gameObject, c);
            LfIcon(c, "Bang_Dinh", tape[i], 0, 288, 170, 62); var ic = LfIcon(c, "Hinh", "ic_thu", 0, 186, 156, 156); var tt = LfTxt(c, "Ten", "Lấy đồ giúp", 42, 26, LF_TITLE, 0, 82, 410, 58); var nt = LfTxt(c, "Mo_Ta", "", 30, 20, BROWN, 0, 4, 400, 92); LfTxt(c, "Chu_Nguoi_Nho", "Người nhờ", 24, 16, LF_NOTE, -92, -66, 200, 40, TextAlignmentOptions.Right, "board.from"); var gv = LfTxt(c, "Nguoi_Nho", "Tèo", 28, 18, BROWN, 112, -66, 190, 44, TextAlignmentOptions.Left);
            var stars = LfStars(c, -110, -130, 52, 54); LfIcon(c, "Hinh_Tien", "ic_dong_xu", 56, -130, 54, 54); var mo = LfTxt(c, "Tien", "200", 40, 24, LF_GREEN, 154, -130, 120, 54, TextAlignmentOptions.Left); var go = LfBox(c, "Nhan_Viec", 0, -224, 330, 92); Pill(go, "btn_green"); LfTxt(go, "Chu", "Nhận việc", 40, 24, Color.white, 0, 3, 290, 70, TextAlignmentOptions.Capline, "board.take", _matButton);
            var l = new List<Image>(); foreach (var s in stars) l.Add((Image)s); cards.Add(new UIBoardPanel.Card { Root = c.gameObject, Button = b, Icon = ic, Title = tt, Note = nt, Giver = gv, Money = mo, Stars = l });
        }
        var cn = LfTxt(p, "Da_Giup", "", 32, 20, LF_NOTE, -346, -366, 480, 50, TextAlignmentOptions.Left); var re = LfAdButton(p, "Nut_Doi_Viec", 360, -366, 430, "Xem quảng cáo: đổi việc", "ad.jobs"); var u = root.Find("Bang_Tin").gameObject.AddComponent<UIBoardPanel>(); Ref(u, "_Panel", LfBang(root, "Bang_Tin"), "_StarOn", LfSpr("ui_sao"), "_StarOff", LfSpr("ui_sao_trong"), "_ButtonClose", LfClose(p, 786, 362), "_ButtonRefresh", re, "_TextCount", cn); StSet(u, "_Cards", cards);
    }

    // ================================================================= xong việc: ba sao, tiền, kỷ niệm mới
    private static void LfDoneUi(RectTransform root)
    {
        var p = LfPanel(root, "Xong_Viec", 1260, 880, "XONG VIỆC!", "done.title", 720); var ic = LfIcon(p, "Hinh", "ic_thu", -450, 212, 150, 150); var tt = LfTxt(p, "Ten", "", 50, 30, LF_TITLE, 60, 232, 760, 74); var stars = LfStars(p, 0, 96, 168, 236); var texts = new List<Object>(); string[] vi = { "Làm xong", "Không bị bắt", "Đúng giờ" }; for (int i = 0; i < 3; i++) texts.Add(LfTxt(p, "Chu_Sao_" + i, vi[i], 30, 18, BROWN, (i - 1) * 236, -16, 224, 44, TextAlignmentOptions.Center, "done.star" + (i + 1)));
        var mo = LfBox(p, "Tien", 0, -92, 330, 86); Pill(mo, "pill_green"); LfIcon(mo, "Hinh", "ic_dong_xu", -104, 2, 74, 74); var mt = LfTxt(mo, "Chu", "+200", 46, 28, LF_GREEN, 38, 1, 200, 66); var ex = LfTxt(p, "Qua_Them", "", 30, 18, LF_NOTE, 0, -158, 900, 44);
        var me = LfBox(p, "Ky_Niem", 0, -232, 760, 100); Pill(me, "pill_cream"); var mi = LfIcon(me, "Hinh", "ic_thu", -306, 2, 88, 88); LfTxt(me, "Nhan", "Kỷ niệm mới", 24, 16, LF_NOTE, 48, 24, 560, 36, TextAlignmentOptions.Left, "done.memory"); var mx = LfTxt(me, "Chu", "", 34, 20, BROWN, 48, -14, 560, 48, TextAlignmentOptions.Left);
        var db = LfAdButton(p, "Nut_Nhan_Doi", -250, -352, 440, "Xem quảng cáo: x2 tiền", "ad.double"); var go = StButton(p, "Nut_Tiep", 250, -352, 380, "btn_green", "Tiếp tục", "done.next");
        // thẻ nhỏ treo dưới bảng, chỉ hiện ngay sau một quảng cáo tự hiện
        var na = StButton(p, "Nut_Tat_Quang_Cao", 0, -490, 760, "btn_grey", "Không muốn quảng cáo tự hiện nữa?", null); ((RectTransform)na.transform).sizeDelta = new Vector2(760, 74); na.GetComponent<Image>().pixelsPerUnitMultiplier = UI("btn_grey").rect.height / 74f; LfIcon(na.transform, "Hinh", "ic_tat_qc", -326, 2, 60, 60); var nt = na.transform.Find("Chu").GetComponent<TMP_Text>(); nt.rectTransform.anchoredPosition = new Vector2(30, 3); nt.rectTransform.sizeDelta = new Vector2(620, 60); nt.fontSizeMax = 31; nt.fontSizeMin = 18; na.gameObject.SetActive(false);
        Ref(root.Find("Xong_Viec").gameObject.AddComponent<UIQuestDonePanel>(), "_Panel", LfBang(root, "Xong_Viec"), "_TextTitle", tt, "_ImageIcon", ic, "_Stars", stars, "_StarOn", LfSpr("ui_sao"), "_StarOff", LfSpr("ui_sao_trong"), "_StarTexts", texts, "_TextMoney", mt, "_TextExtra", ex, "_MemoryRow", me.gameObject, "_ImageMemory", mi, "_TextMemory", mx, "_ButtonContinue", go, "_ButtonDouble", db, "_ButtonNoAds", na, "_TextNoAds", nt);
    }

    // ================================================================= quán của mẹ
    private static void LfEateryUi(RectTransform root)
    {
        var p = LfPanel(root, "Quan_Cua_Me", 1520, 880, "QUÁN CỦA MẸ", "eat.title", 780); LfPaper(p, "Nen_Me", -500, -36, 400, 640, SAND); LfIcon(p, "Me", "por_me", -500, -124, 370, 400); LfTxt(p, "Loi_Me", "", 27, 18, BROWN, -500, 190, 360, 160, TextAlignmentOptions.Center, "eat.note");
        var gi = LfPaper(p, "O_Nguyen_Lieu", 198, 204, 944, 150, SAND).rectTransform; LfIcon(gi, "Hinh", "ic_gio_rau", -398, 0, 112, 112); var st = LfTxt(gi, "Con_Lai", "", 32, 20, BROWN, -84, 2, 480, 90, TextAlignmentOptions.Left); var gb = StButton(gi, "Nut_Dua", 308, 0, 296, "btn_green", "Đưa mẹ", null); var gt = gb.transform.Find("Chu").GetComponent<TMP_Text>(); gt.fontSizeMax = 32; gt.fontSizeMin = 16;
        Button Row(string name, string icon, float y, string vi, string key, string noteVi, string noteKey) { var r = LfPaper(p, name, 198, y, 944, 146, Hex("FFF3D6")).rectTransform; r.GetComponent<Image>().raycastTarget = true; var b = Ensure<Button>(r.gameObject); b.targetGraphic = r.GetComponent<Image>(); Press(r.gameObject, r); LfIcon(r, "Hinh", icon, -394, 0, 118, 118); LfTxt(r, "Ten", vi, 42, 26, LF_TITLE, 20, 32, 700, 56, TextAlignmentOptions.Left, key); if (noteKey != null) LfTxt(r, "Mo_Ta", noteVi, 28, 18, BROWN, 20, -26, 700, 60, TextAlignmentOptions.Left, noteKey); var ar = LfBox(r, "Mui_Ten", 416, 0, 64, 64); StPic(ar, "mark_arrow"); ar.localRotation = Quaternion.Euler(0, 0, 90); return b; }
        var d = Row("Di_Giao_Hang", "ic_cap_long", 40, "Đi giao hàng", "eat.deliver", "Đem món nóng tới tận nhà", "eat.deliver.note"); var s = Row("Phu_Bung_Be", "mon_com_rang", -120, "Phụ bưng bê", "eat.serve", "90 giây", "eat.serve.note"); var u = Row("Sam_Do", "quan_tivi", -280, "Sắm đồ cho quán", "eat.upgrade", null, null); ((RectTransform)u.transform.Find("Ten")).anchoredPosition = new Vector2(20, 0);
        Ref(root.Find("Quan_Cua_Me").gameObject.AddComponent<UIEateryPanel>(), "_Panel", LfBang(root, "Quan_Cua_Me"), "_TextStock", st, "_TextGive", gt, "_ButtonGive", gb, "_ButtonDeliver", d, "_ButtonServe", s, "_ButtonUpgrade", u, "_ButtonClose", LfClose(p, 726, 372));
    }

    // ================================================================= lá thư của bố
    private static void LfLetterUi(RectTransform root)
    {
        var r = UChild(root, "La_Thu_Cua_Bo"); Full(r); var p = UChild(r, "Bang"); Full(p); var dim = LfBox(p, "Nen_Toi", 0, 0, 6000, 4000); UFlat(dim, DIM, true); var k = LfBox(p, "Khung", 0, 26, 0, 0); Ensure<UIPopIn>(k.gameObject); var s = LfSpr("La_Thu"); float h = 960; var pa = LfBox(k, "To_Thu", 0, 0, h * s.rect.width / s.rect.height, h); LfPic(pa, s, true, true); pa.localRotation = Quaternion.Euler(0, 0, -1.2f);
        var t = LfTxt(pa, "Chu", "", 37, 20, Hex("3E4F8A"), 6, -4, 540, 700, TextAlignmentOptions.Left); t.lineSpacing = 6; var b = StButton(p, "Nut_Gap", 0, -486, 360, "btn_green", "Gấp thư lại", "letter.close"); Ref(r.gameObject.AddComponent<UILetterPanel>(), "_Panel", p.gameObject, "_Text", t, "_ButtonClose", b); p.gameObject.SetActive(false);
    }

    // ================================================================= tranh lớn cuối chương, lưu được về máy
    private static void LfPictureUi(RectTransform root)
    {
        var p = LfPanel(root, "Tranh_Truyen", 1460, 930, "BỐ VỀ RỒI!", "chapter.end.title", 760); p.anchoredPosition += new Vector2(0, -26); var frame = LfBox(p, "Khung_Chup", 0, 62, 846, 584); var pic = LfPicture(frame, "Khung_Tranh", LfSpr("Panel_Bo_Ve"), 0, 0, 804, 536); var t = LfTxt(p, "Loi", "", 30, 20, BROWN, 0, -284, 1240, 100); var save = StButton(p, "Nut_Luu_Anh", -250, -382, 360, "btn_orange", "Lưu ảnh", "photo.save"); var go = StButton(p, "Nut_Tiep", 250, -382, 380, "btn_green", "Tiếp tục", "done.next");
        Ref(root.Find("Tranh_Truyen").gameObject.AddComponent<UIStoryPicture>(), "_Panel", LfBang(root, "Tranh_Truyen"), "_Image", pic, "_TextTitle", p.Find("Bien_Hieu/Chu").GetComponent<TMP_Text>(), "_Text", t, "_ButtonContinue", go); Object.DestroyImmediate(p.Find("Bien_Hieu/Chu").GetComponent<LocalizedText>()); Ref(save.gameObject.AddComponent<UIPhotoButton>(), "_Button", save, "_Area", frame, "_FileName", "Bo_Ve");
    }

    // ================================================================= sổ kỷ niệm: hai trang, mỗi trang bốn chỗ dán
    private static UIBookPanel LfBookUi(RectTransform root)
    {
        var r = UChild(root, "So_Ky_Niem"); Full(r); var p = UChild(r, "Bang"); Full(p); var dim = LfBox(p, "Nen_Toi", 0, 0, 6000, 4000); UFlat(dim, DIM, true); var k = LfBox(p, "Khung", 0, 0, 0, 0); Ensure<UIPopIn>(k.gameObject); var bk = LfBox(k, "Quyen_So", -150, -26, 1230, 1230 * 984f / 1500f); LfPic(bk, LfSpr("So_Ky_Niem"), true, true); Sign(k, "Bien_Hieu", -150, 452, 620, "SỔ KỶ NIỆM", "book.title", 58); k.Find("Bien_Hieu/Chu").GetComponent<TMP_Text>().enableAutoSizing = true; k.Find("Bien_Hieu/Chu").GetComponent<TMP_Text>().fontSizeMax = 58;
        var slots = new List<UIBookPanel.Slot>(); float[] sx = { -420, -178, 178, 420 }, sy = { 164, -138 };
        for (int page = 0; page < 2; page++) for (int row = 0; row < 2; row++) for (int col = 0; col < 2; col++)
                {
                    var s = LfBox(bk, "Cho_Dan_" + slots.Count, sx[page * 2 + col], sy[row], 212, 262); s.localRotation = Quaternion.Euler(0, 0, new[] { -2f, 1.6f, 1.2f, -1.4f }[(row * 2 + col + page) % 4]); var hit = Ensure<Image>(s.gameObject); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true; var b = Ensure<Button>(s.gameObject); b.transition = Selectable.Transition.None; b.targetGraphic = hit; var fr = LfIcon(s, "Khung", "ui_khung_anh", 0, 6, 212, 246); fr.preserveAspect = false; var ic = LfIcon(s, "Hinh", "ic_thu", 0, 30, 142, 142); var tx = LfTxt(s, "Ten", "", 25, 14, BROWN, 0, -84, 186, 44); slots.Add(new UIBookPanel.Slot { Button = b, Frame = fr, Icon = ic, Title = tx });
                }
        var covers = new List<Object>(); var locks = new List<Object>(); string[] bia = { "bia_he", "bia_trung_thu", "bia_tet", "bia_cho" }; for (int i = 0; i < 4; i++) { var c = LfBox(k, "Bia_" + i, -858, 270 - i * 182, 128, 166); LfPic(c, LfSpr(bia[i]), true, true); var b = Ensure<Button>(c.gameObject); b.targetGraphic = c.GetComponent<Image>(); Press(c.gameObject, c); covers.Add(b); locks.Add(LfIcon(c, "Khoa", "ui_khoa", 34, -48, 62, 62).gameObject); }
        var d = LfPaper(k, "Chi_Tiet", 706, -30, 420, 700, Hex("FFF6DF")).rectTransform; var di = LfIcon(d, "Hinh", "ic_thu", 0, 196, 230, 230); var dt = LfTxt(d, "Ten", "", 40, 24, LF_TITLE, 0, 40, 380, 70); var dx = LfTxt(d, "Loi", "", 31, 20, BROWN, 0, -88, 376, 180); LfIcon(d, "Hop_Banh", "ic_hop_banh", -148, -276, 92, 92); var ti = LfTxt(d, "Trong_Hop", "", 25, 15, LF_NOTE, 54, -276, 282, 92, TextAlignmentOptions.Left);
        var pg = LfTxt(k, "So_Trang", "", 34, 20, Color.white, -150, -466, 420, 52); Button Arrow(string name, float x, float rot) { var a = LfBox(k, name, x, -462, 108, 84); Pill(a, "btn_green").raycastTarget = true; var ab = Ensure<Button>(a.gameObject); ab.targetGraphic = a.GetComponent<Image>(); Press(a.gameObject, a); var ai = LfBox(a, "Hinh", 0, 2, 56, 56); StPic(ai, "mark_arrow"); ai.localRotation = Quaternion.Euler(0, 0, rot); return ab; } var prev = Arrow("Trang_Truoc", -420, -90); var next = Arrow("Trang_Sau", 120, 90);

        // hết chỗ dán: thêm quyển mới bằng tiền thật hoặc bằng xu
        var o = LfBox(p, "Moi_Mua", 0, 0, 0, 0); var od = LfBox(o, "Nen_Toi", 0, 0, 6000, 4000); UFlat(od, DIM, true); var ob = LfBox(o, "Khung_Go", 0, -10, 1040, 640); Sliced(ob, "board_lotus", 1.4f, true); LfTxt(o, "Ten", "HẾT CHỖ DÁN RỒI!", 54, 32, LF_TITLE, 0, 196, 860, 76, TextAlignmentOptions.Center, "book.offer.title"); LfIcon(o, "Hop", "ic_hop_banh", -350, 72, 170, 170); var ot = LfTxt(o, "Loi", "", 34, 22, BROWN, 86, 78, 660, 150, TextAlignmentOptions.Left);
        Button Price(string name, float x, string sprite, out TMP_Text t) { var b = StButton(o.GetComponent<RectTransform>(), name, x, -84, 340, sprite, "", null); t = b.transform.Find("Chu").GetComponent<TMP_Text>(); return b; } var bm = Price("Nut_Tien_That", -210, "btn_orange", out var tm); var bc = Price("Nut_Xu", 210, "btn_green", out var tc); LfIcon(bc.transform, "Xu", "ic_dong_xu", -116, 2, 66, 66); tc.rectTransform.anchoredPosition = new Vector2(34, 3); LfTxt(o, "Hoac", "hoặc", 28, 18, LF_NOTE, 0, -84, 70, 44, TextAlignmentOptions.Center, "book.offer.or");
        var cf = LfBar(o, "Thanh_Xu", 210, -166, 300, 20, out var ci); ci.color = Hex("F5B62E"); var la = StButton(o, "Nut_De_Sau", 0, -250, 280, "btn_grey", "Để sau", "book.later"); ((RectTransform)la.transform).sizeDelta = new Vector2(280, 88); o.gameObject.SetActive(false);
        var u = r.gameObject.AddComponent<UIBookPanel>(); Ref(u, "_Panel", p.gameObject, "_Covers", covers, "_CoverLocks", locks, "_ButtonBack", prev, "_ButtonNext", next, "_ButtonClose", LfClose(k, 878, 440), "_TextPage", pg, "_TextTin", ti, "_ImageDetail", di, "_TextDetailTitle", dt, "_TextDetail", dx, "_Offer", o.gameObject, "_TextOffer", ot, "_ButtonCoins", bc, "_TextCoins", tc, "_ButtonMoney", bm, "_TextMoney", tm, "_CoinFill", cf, "_CoinWidth", 300f, "_ButtonLater", la); StSet(u, "_Slots", slots); p.gameObject.SetActive(false); return u;
    }

    // ================================================================= cửa hàng của bác bán đồ chơi
    private static UIShopPanel LfShopUi(RectTransform root, UISeasonPanel season)
    {
        var p = LfPanel(root, "Cua_Hang_Do_Choi", 1800, 960, "BÁC BÁN ĐỒ CHƠI", "toy.title", 860); p.anchoredPosition += new Vector2(0, -16); LfIcon(p, "Bac", "por_do_choi", -696, -302, 200, 214); var tabs = new List<UIShopPanel.Tab>(); ShopTab[] kinds = { ShopTab.Book, ShopTab.Eatery, ShopTab.Yard, ShopTab.Outfit, ShopTab.Slipper, ShopTab.Fishing, ShopTab.Festival, ShopTab.Special }; string[] icons = { "ui_so", "mon_com_rang", "san_xich_du", "ti", "dep_to_ong", "ic_xo_ca", "tt_trang", "the_sao" }, names = { "Sổ kỷ niệm", "Quán của mẹ", "Sân nhà Tí", "Quần áo", "Kiểu dép", "Câu cá", "Đồ lễ hội", "Đặc biệt" };
        for (int i = 0; i < 8; i++) { var t = LfBox(p, "Ngan_" + kinds[i], -692, 304 - i * 64, 300, 60); var hit = Ensure<Image>(t.gameObject); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true; var b = Ensure<Button>(t.gameObject); b.transition = Selectable.Transition.None; b.targetGraphic = hit; var l = LfBox(t, "Sang", 0, 0, 300, 60); var li = Pill(l, "pill_cream"); LfIcon(t, "Hinh", icons[i], -114, 0, 50, 50); LfTxt(t, "Chu", names[i], 29, 18, BROWN, 26, 1, 214, 50, TextAlignmentOptions.Left, "shop.tab." + kinds[i]); tabs.Add(new UIShopPanel.Tab { Kind = kinds[i], Button = b, Light = li }); }
        LfPaper(p, "Nen_Hang", 150, -46, 1360, 640, SAND); var title = LfTxt(p, "Ten_Ngan", "", 42, 26, LF_TITLE, -210, 316, 620, 60, TextAlignmentOptions.Left);
        var sc = LfBox(p, "Khung_Cuon", 150, -46, 1336, 620); var si = Ensure<Image>(sc.gameObject); si.color = new Color(1, 1, 1, 0); si.raycastTarget = true; var sr = Ensure<ScrollRect>(sc.gameObject); var vp = UChild(sc, "Khung_Nhin"); Full(vp); Ensure<RectMask2D>(vp.gameObject); var ct = UChild(vp, "Noi_Dung"); ct.anchorMin = new Vector2(0, 0); ct.anchorMax = new Vector2(0, 1); ct.pivot = new Vector2(0, .5f); ct.anchoredPosition = Vector2.zero; ct.sizeDelta = Vector2.zero; Row(ct, 18, 22); var fit = Ensure<ContentSizeFitter>(ct.gameObject); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; sr.viewport = vp; sr.content = ct; sr.horizontal = true; sr.vertical = false; sr.movementType = ScrollRect.MovementType.Clamped; sr.scrollSensitivity = 40;

        var c = UChild(ct, "The_Hang_Mau"); var le = Ensure<LayoutElement>(c.gameObject); le.preferredWidth = 298; le.preferredHeight = 580; c.sizeDelta = new Vector2(298, 580); var ci = Ensure<Image>(c.gameObject); ci.sprite = _round; ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = 1.9f; ci.color = Hex("FFF8E6"); ci.raycastTarget = false; var col = Ensure<Outline>(c.gameObject); col.effectColor = SAND_DARK; col.effectDistance = new Vector2(3, -3); LfPaper(c, "Nen_Hinh", 0, 142, 262, 262, Hex("F3E2BB")); var ic = LfIcon(c, "Hinh", "ic_thu", 0, 142, 232, 236); var ti = LfTxt(c, "Ten", "", 34, 20, LF_TITLE, 0, -20, 276, 50); var no = LfTxt(c, "Mo_Ta", "", 25, 16, BROWN, 0, -84, 270, 78);
        Button Pay(string name, string sprite, float y, out TMP_Text t) { var b = StButton(c, name, 0, y, 264, sprite, "", null); ((RectTransform)b.transform).sizeDelta = new Vector2(264, 74); b.GetComponent<Image>().pixelsPerUnitMultiplier = UI(sprite).rect.height / 74f; t = b.transform.Find("Chu").GetComponent<TMP_Text>(); t.fontSizeMax = 34; return b; } var bm = Pay("Nut_Tien_That", "btn_orange", -164, out var tm); var bc = Pay("Nut_Xu", "btn_green", -244, out var tc); LfIcon(bc.transform, "Xu", "ic_dong_xu", -92, 1, 50, 50); tc.rectTransform.anchoredPosition = new Vector2(24, 3); var bu = Pay("Nut_Dung", "btn_green", -244, out var tu); var ow = LfBox(c, "Da_Co", 0, -164, 200, 60); Pill(ow, "pill_green"); Icon(ow, "Tick", "tick", -66, 0, 46, 46); LfTxt(ow, "Chu", "Của Tí", 28, 18, LF_GREEN, 22, 1, 130, 44, TextAlignmentOptions.Center, "shop.owned.mark");
        var card = c.gameObject.AddComponent<UIShopCard>(); Ref(card, "_Icon", ic, "_TextTitle", ti, "_TextNote", no, "_ButtonCoins", bc, "_TextCoins", tc, "_ButtonMoney", bm, "_TextMoney", tm, "_ButtonUse", bu, "_TextUse", tu, "_OwnedMark", ow.gameObject);
        var em = LfTxt(p, "Trong", "", 36, 22, LF_NOTE, 150, -46, 1100, 160); var re = StButton(p, "Nut_Khoi_Phuc", 616, 318, 420, "btn_grey", "Khôi phục đồ đã mua", "shop.restore"); ((RectTransform)re.transform).sizeDelta = new Vector2(420, 70); var rt = re.transform.Find("Chu").GetComponent<TMP_Text>(); rt.fontSizeMax = 28; re.GetComponent<Image>().pixelsPerUnitMultiplier = UI("btn_grey").rect.height / 70f; var mo = LfBox(p, "Tien", 246, 318, 270, 74); Pill(mo, "pill_green"); LfIcon(mo, "Hinh", "ic_dong_xu", -92, 1, 58, 58); var mt = LfTxt(mo, "Chu", "0", 38, 22, LF_GREEN, 28, 1, 176, 60); Ref(Ensure<UITextMoney>(mt.gameObject), "_Text", mt);
        var u = root.Find("Cua_Hang_Do_Choi").gameObject.AddComponent<UIShopPanel>(); Ref(u, "_Panel", LfBang(root, "Cua_Hang_Do_Choi"), "_Content", ct, "_CardTemplate", card, "_Scroll", sr, "_TextTitle", title, "_ButtonClose", LfClose(p, 872, 412), "_ButtonRestore", re, "_Season", season, "_TextEmpty", em); StSet(u, "_Tabs", tabs); return u;
    }

    // ================================================================= sổ mùa: mười mốc, hai hàng quà
    private static UISeasonPanel LfSeasonUi(RectTransform root)
    {
        var p = LfPanel(root, "So_Mua", 1800, 940, "SỔ MÙA", "season.title", 640); var free = new List<UISeasonPanel.Cell>(); var paid = new List<UISeasonPanel.Cell>(); var po = LfTxt(p, "Diem", "", 40, 24, LF_TITLE, -590, 286, 360, 60, TextAlignmentOptions.Left); LfIcon(p, "Sao", "ui_sao", -806, 286, 62, 62); LfTxt(p, "Cach_Co_Diem", "", 28, 18, LF_NOTE, -40, 286, 820, 50, TextAlignmentOptions.Center, "season.how"); var da = LfTxt(p, "Con_Ngay", "", 32, 20, LF_NOTE, 662, 286, 300, 50, TextAlignmentOptions.Right); var fill = LfBar(p, "Thanh_Diem", -20, 214, 1550, 26, out var fi); fi.color = Hex("F5B62E");
        LfTxt(p, "Chu_Thuong", "Quà thường", 28, 16, LF_GREEN, -770, 78, 116, 90, TextAlignmentOptions.Center, "season.free"); LfTxt(p, "Chu_Mua", "Quà Sổ mùa", 28, 16, Hex("C2571A"), -770, -166, 116, 90, TextAlignmentOptions.Center, "season.paid");
        for (int i = 0; i < 10; i++)
        {
            float x = -640 + i * 155; LfTxt(p, "Moc_" + i, (i + 1).ToString(), 26, 18, LF_NOTE, x, 176, 60, 34); UISeasonPanel.Cell Cell(string name, float y, string card) { var c = LfBox(p, name + "_" + i, x, y, 148, 196); var im = LfPic(c, LfSpr(card), false, true); var b = Ensure<Button>(c.gameObject); b.targetGraphic = im; b.transition = Selectable.Transition.None; var bg = LfPaper(c, "Nen", 0, 16, 116, 116, Hex("FFF8E6"), 2.6f); bg.color = new Color(1, .97f, .9f, .92f); var ic = LfIcon(c, "Hinh", "ic_dong_xu", 0, 16, 100, 100); var pl = LfBox(c, "Nhan", 0, -70, 136, 38); Pill(pl, "pill_cream"); var t = LfTxt(pl, "Chu", "", 23, 13, BROWN, 0, 1, 124, 32); var d = Icon(c, "Da_Nhan", "tick", 0, 16, 92, 92).gameObject; var l = LfIcon(c, "Khoa", "ui_khoa", 48, 74, 48, 48).gameObject; return new UISeasonPanel.Cell { Button = b, Card = im, Icon = ic, Text = t, Done = d, Lock = l }; }
            free.Add(Cell("Thuong", 68, "the_lua")); paid.Add(Cell("Mua", -170, i % 3 == 0 ? "the_mai" : i % 3 == 1 ? "the_trang" : "the_sao"));
        }
        var bu = StButton(p, "Nut_Mua", 60, -376, 560, "btn_orange", "", null); var bt = LfTxt(bu.transform, "Gia", "", 40, 24, Color.white, 166, 3, 200, 70, TextAlignmentOptions.Capline, null, _matButton); var bn = bu.transform.Find("Chu").GetComponent<TMP_Text>(); Key(bn, "season.buy", "Mua Sổ mùa"); bn.rectTransform.anchoredPosition = new Vector2(-92, 3); bn.rectTransform.sizeDelta = new Vector2(330, 80); bn.fontSizeMax = 38;
        var u = root.Find("So_Mua").gameObject.AddComponent<UISeasonPanel>(); Ref(u, "_Panel", LfBang(root, "So_Mua"), "_Fill", fill, "_FillWidth", 1550f, "_TextPoints", po, "_TextDays", da, "_ButtonBuy", bu, "_TextBuy", bt, "_ButtonClose", LfClose(p, 872, 402)); StSet(u, "_Free", free); StSet(u, "_Paid", paid); return u;
    }

    // ================================================================= mua thử (chỉ hiện khi IapConfig còn bật chế độ thử)
    // biển báo trước quảng cáo tự hiện
    private static void LfAdNoticeUi(RectTransform root)
    {
        var p = LfPanel(root, "Bao_Quang_Cao", 900, 330, null, null, 0); LfIcon(p, "Hinh", "quan_tivi", -290, -28, 170, 190); var t = LfTxt(p, "Loi", "", 46, 26, BROWN, 90, -30, 560, 200);
        Ref(root.Find("Bao_Quang_Cao").gameObject.AddComponent<UIAdNotice>(), "_Panel", LfBang(root, "Bao_Quang_Cao"), "_Text", t);
    }

    private static void LfTestUi(RectTransform root)
    {
        var p = LfPanel(root, "Mua_Thu", 960, 640, null, null, 0); var ic = LfIcon(p, "Hinh", "ic_thu", -290, 34, 210, 230); var t = LfTxt(p, "Loi", "", 36, 20, BROWN, 110, 44, 540, 320); var y = StButton(p, "Nut_Mua_Thu", 180, -226, 330, "btn_green", "Mua thử", "iap.test.yes"); var n = StButton(p, "Nut_Thoi", -180, -226, 300, "btn_grey", "Thôi", "iap.test.no");
        Ref(root.Find("Mua_Thu").gameObject.AddComponent<UITestBuyPanel>(), "_Panel", LfBang(root, "Mua_Thu"), "_Icon", ic, "_Text", t, "_ButtonYes", y, "_ButtonNo", n);
    }

    // ================================================================= sửa các bảng có sẵn: hồi sinh, ba sao, tác dụng món hàng, đúng loài cá
    // Dòng quyền riêng tư ở cuối cột Chung của bảng Cài đặt (Google bắt buộc phải có đường dẫn ngay trong game)
    private static void LfPrivacy(RectTransform center)
    {
        var c = (RectTransform)center.Find("UI_Setting/Bang_Cai_Dat/Chung"); ((RectTransform)c.Find("Tu_Dong_Luu")).anchoredPosition = new Vector2(0, -32); ((RectTransform)c.Find("Huong_Dan")).anchoredPosition = new Vector2(0, -116);
        var old = c.Find("Rieng_Tu"); if (old != null) Object.DestroyImmediate(old.gameObject); var r = LfBox(c, "Rieng_Tu", 0, -206, 404, 66);
        Button B(string name, string text, string key) { var b = StButton(r, name, 0, 0, 404, "btn_green", text, key); var t = (RectTransform)b.transform; t.sizeDelta = new Vector2(404, 66); var im = b.GetComponent<Image>(); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = UI("btn_green").rect.height / 66f; var tx = b.transform.Find("Chu").GetComponent<TMP_Text>(); var tr = tx.rectTransform; tr.anchorMin = Vector2.zero; tr.anchorMax = Vector2.one; tr.offsetMin = new Vector2(14, 6); tr.offsetMax = new Vector2(-14, 0); tx.enableAutoSizing = true; tx.fontSizeMax = 32; tx.fontSizeMin = 18; return b; }
        var p = B("Nut_Chinh_Sach", "Quyền riêng tư", "set.privacy"); var a = B("Nut_Chon_Quang_Cao", "Chọn quảng cáo", "set.adchoices"); a.gameObject.SetActive(false); Ref(r.gameObject.AddComponent<UIPrivacyButtons>(), "_ButtonPolicy", p, "_ButtonAdChoices", a);
    }

    private static void LfPatchOld(RectTransform center)
    {
        LfPrivacy(center);
        var over = (RectTransform)center.Find("UI_Story/End_Game/Bang/Khung"); var oh = (RectTransform)over.Find("Nut_Trang_Chu"); var oc = (RectTransform)over.Find("Nut_Lam_Lai"); Place(oh, .5f, .5f, .5f, .5f, -560, -318, 320, 112); Place(oc, .5f, .5f, .5f, .5f, 560, -318, 340, 112); oh.Find("Chu").GetComponent<RectTransform>().sizeDelta = new Vector2(270, 80); oc.Find("Chu").GetComponent<RectTransform>().sizeDelta = new Vector2(290, 80); Ref(Object.FindObjectOfType<UIGameOverPanel>(true), "_ButtonRevive", LfAdButton(over, "Nut_Dung_Day", 0, -318, 600, "Xem quảng cáo: đứng dậy", "ad.revive"));
        var win = (RectTransform)center.Find("UI_Story/Xong_Nhiem_Vu/Bang/Khung"); var stars = LfStars(win, 396, 286, 92, 104); var it = (RectTransform)win.Find("Mon_Do"); Place(it, .5f, .5f, .5f, .5f, 396, 164, 124, 124); var wt = (RectTransform)win.Find("Nut_Tiep_Tuc"); Place(wt, .5f, .5f, .5f, .5f, 560, -306, 340, 112); Ref(Object.FindObjectOfType<UIMissionCompletePanel>(true), "_Stars", stars, "_StarOn", LfSpr("ui_sao"), "_StarOff", LfSpr("ui_sao_trong"), "_ButtonDouble", LfAdButton(win, "Nut_Nhan_Doi", 150, -306, 420, "Xem quảng cáo: x2 tiền", "ad.double"));
        var end = (RectTransform)center.Find("UI_Story/Doan_Ket/Bang/Khung"); var eh = (RectTransform)end.Find("Nut_Trang_Chu"); var ec = (RectTransform)end.Find("Nut_Choi_Tiep"); Place(eh, .5f, .5f, .5f, .5f, -440, -392, 340, 112); Place(ec, .5f, .5f, .5f, .5f, 440, -392, 420, 112); var sv = StButton(end, "Nut_Luu_Anh", -20, -392, 340, "btn_orange", "Lưu ảnh", "photo.save"); Ref(Ensure<UIPhotoButton>(sv.gameObject), "_Button", sv, "_Area", end.Find("Khung_Tranh"), "_FileName", "Hoi_Lang");

        // bảng giao dịch ở chợ: dòng nói món này để làm gì
        var ex = Object.FindObjectOfType<ExchangePanelManager>(true); var info = ex.transform.Find("Exchange_Panel/Item_Information"); var note = LfTxt(info, "Tac_Dung", "", 27, 17, LF_NOTE, 170, -292, 620, 52); Ref(ex, "_TextNote", note); var cf = (RectTransform)ex.transform.Find("Exchange_Panel/Button_Confirm"); cf.anchoredPosition = new Vector2(170, -212);

        // bảng Câu được: đúng con cá vừa câu và tên của nó
        var fish = Object.FindObjectOfType<UICenterFishingAchivement>(true); var pan = fish.transform.Find("Image_Panel_Fishing"); var oldFish = fish.transform.Find("Con_Ca"); if (oldFish != null) Object.DestroyImmediate(oldFish.gameObject);
        var cur = (RectTransform)pan; var fr = LfBox(cur, "Con_Ca", 0, 0, 250, 190); var fi = LfPic(fr, LfSpr("ca_ro")); var nm = LfTxt(cur, "Ten_Ca", "", 44, 26, Color.white, 0, -112, 420, 60, TextAlignmentOptions.Capline, null, _matButton); Ref(fish, "_ImageFish", fi, "_TextFishName", nm);
    }
}
#endif
