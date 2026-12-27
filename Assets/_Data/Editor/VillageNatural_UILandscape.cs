// Dựng giao diện MÀN NGANG vào scene đang mở: thanh trên, nút góc trái, joystick bên phải, cửa hàng, cài đặt.
// Dùng lại đúng các object và script UI đang có (chỉ đổi chỗ, đổi hình), phần mới thì tạo thêm. Chạy lại được nhiều lần.
// Đơn vị: khung chuẩn 1920 x 1080, màn rộng hơn thì hai bên tự nới ra.
#if UNITY_EDITOR
using System;
using System.Collections;
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private static readonly Color BROWN = Hex("5A2E12"), SAND = Hex("F6DFB2"), SAND_DARK = Hex("E6C88F"), DIM = new Color(.13f, .07f, .02f, .5f);
    private static TMP_FontAsset _uiFont, _titleFont; private static Material _matTitle, _matButton; private static Sprite _round;

    [MenuItem("Tools/Village Natural/16. Build UI landscape (dung UI man ngang)")]
    public static void BuildUILandscape()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[UI] Dang Play, khong dung."); return; }
        var cv = GameObject.Find("Canvas"); var ui = cv != null ? cv.transform.Find("UI_Overall") as RectTransform : null; if (ui == null) { Debug.LogError("[UI] Khong thay Canvas/UI_Overall"); return; }
        _uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold SDF.asset"); _round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Sprites/UI/Canvas/Seeds/UI_RoundRect.png");
        Languages(); _titleFont = TitleFont(); _matTitle = TextMat("Text_Title", Hex("6B2408"), .44f, .50f, true); _matButton = TextMat("Text_Button", Hex("5A2A0A"), .28f, .28f, false);
        var set = IconSet(); var water = WaterItem();

        cv.GetComponent<Canvas>().sortingOrder = 500;      // luôn nằm trên bong bóng chào, biển hiệu và khói bếp trong làng
        var sc = cv.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        Full(ui);
        var safe = UChild(ui, "Vung_An_Toan"); Full(safe); Ensure<UISafeArea>(safe.gameObject); safe.SetSiblingIndex(1);
        var bottom = Deep(ui, "UI_Bottom_Manager"); var top = Deep(ui, "UI_Top_Manager"); bottom.SetParent(safe, false); top.SetParent(safe, false); Full(bottom); Full(top);
        var center = (RectTransform)ui.Find("UI_Center_Manager"); Full(center); center.SetAsLastSibling();

        Joystick((RectTransform)ui.Find("Fixed Joystick")); BottomButtons(bottom); TopBar(top, center); Toast(safe); FishPanel(center);
        Shop((RectTransform)center.Find("UI_Center_Market_Puschasing"), set); Settings(center, top); PlayerAndCamera(water);
        Ref(Ensure<UIHudVisibility>(ui.gameObject), "_Panels", new UnityEngine.Object[] { center.Find("UI_Center_Market_Puschasing/Content_Purchasing").gameObject, center.Find("UI_Setting/Bang_Cai_Dat").gameObject }, "_Groups", new UnityEngine.Object[] { Ensure<CanvasGroup>(safe.gameObject), Ensure<CanvasGroup>(ui.Find("Fixed Joystick").gameObject) });

        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); AssetDatabase.SaveAssets(); Debug.Log("[UI] Da dung giao dien man ngang vao " + SceneManager.GetActiveScene().name);
    }

    // ================================================================= joystick
    private static void Joystick(RectTransform j)
    {
        Place(j, .5f, .5f, .5f, .5f, 700, -290, 340, 340); var h = (RectTransform)j.GetChild(0); Place(h, .5f, .5f, .5f, .5f, 0, 0, 143, 143); foreach (var i in j.GetComponentsInChildren<Image>(true)) { var c = i.color; c.a = .85f; i.color = c; i.raycastTarget = false; i.enabled = true; }
        Ref(j.GetComponent<ActiveJoyStick>(), "_IsLandscape", true, "_HomeOffset", new Vector2(296, 250), "_LandscapeSize", 340f); Ref(j.GetComponent<FixedJoystick>(), "allowWalkSlow", true, "deadZone", .12f, "handleRange", .5f);
    }

    // ================================================================= nút góc trái
    private const float MAIN_X = 250, MAIN_Y = 196, MAIN = 272;
    private static void BottomButtons(RectTransform bottom)
    {
        var th = (RectTransform)bottom.Find("UI_Bottom_Throw"); Full(th); Ref(th.GetComponent<UIBottomThrowManager>(), "_HideInFishingArea", true);
        var t = (RectTransform)th.Find("Throw_ButtonParent"); Corner(t, MAIN_X, MAIN_Y, MAIN, MAIN); RoundButton(t, "Throw_Button", "round_orange"); Icon(t, "Sprite_Rep_Throw", "ic_slipper", 0, 4, 158, 158);
        var cd = (RectTransform)t.Find("Actiive_Button"); Full(cd); cd.SetAsLastSibling(); var ci = Pic(cd, "round_orange", false); ci.type = Image.Type.Filled; ci.fillMethod = Image.FillMethod.Radial360; ci.fillOrigin = 2; ci.fillClockwise = false; ci.color = new Color(.25f, .12f, .03f, .62f); ci.enabled = false;      // chỉ bật trong lúc hồi nút, do ThrowButtonUIActive điều khiển

        var items = (RectTransform)th.Find("UI_Item_ButtonThrow_Parent"); Full(items); Ref(items.GetComponent<UITypeItemButtonThrowParent>(), "_Sprites_Throw_Item", new UnityEngine.Object[] { UI("ic_slipper"), UI("ic_banana") });
        var s = (RectTransform)items.Find("Button_Swap_Manager"); Corner(s, 486, 138, 160, 160); RoundButton(s, "Item_Button_Type", "sq_green"); Icon(s, "Image_Rep_Item_Swicth", "ic_banana", 0, 0, 106, 106);
        var ar = UChild(s, "Mui_Ten_Doi"); Place(ar, 1, 1, .5f, .5f, -10, -10, 66, 66); Pic(ar, "knob", false).color = Hex("8A5226"); Icon(ar, "Hinh", "ic_swap", 0, 0, 42, 42);

        var f = (RectTransform)items.Find("Button_Fish_Manager"); Corner(f, MAIN_X, MAIN_Y + 14, MAIN, MAIN); var li = (RectTransform)f.Find("Image_Light"); Place(li, .5f, .5f, .5f, .5f, 0, 0, 314, 314); var lim = li.GetComponent<Image>(); lim.color = Hex("FFE04A"); lim.raycastTarget = false;
        RoundButton(f, "Item_Button_Type", "round_blue"); Icon(f, "Image_Rep_Item", "ic_rod", 4, 4, 164, 164); var lb = UChild(f, "Nhan"); Place(lb, .5f, 0, .5f, .5f, 0, 4, 196, 62); Pill(lb, "pill_cream");
        var lt = Txt(lb, "Chu", "Câu cá", 33, BROWN, 0, 1, 180, 56); Ref(f.GetComponent<ButtonSelectFishingManager>(), "_Text_Label", lt); bool on = f.Find("Item_Button_Type").gameObject.activeSelf; lb.gameObject.SetActive(on);

        // ---- khu ruộng
        var pl = (RectTransform)bottom.Find("UI_Bottom_Plant"); Full(pl); var a = (RectTransform)pl.Find("Plant_Action_ButtonParent"); Corner(a, MAIN_X, MAIN_Y, MAIN, MAIN); RoundButton(a, "Plant_Action_Button", "round_green"); Icon(a, "Sprite_Rep_Action", "ic_hoe", 0, 2, 166, 166);
        var w = UChild(pl, "Nut_Nuoc"); Corner(w, MAIN_X, 462, 178, 178); var wb = UChild(w, "Nut"); RoundButton(w, "Nut", "round_orange"); Icon(w, "Hinh", "ic_wateringcan", 0, 5, 124, 108); var g = Ensure<CanvasGroup>(w.gameObject);
        var wc = Badge(w, "So_Luong", 66, 62, 92, 54, "x3", 32); Txt(w, "Chu", "Bình tưới", 32, Color.white, 0, -84, 180, 44, TextAlignmentOptions.Capline, _matButton, "hud.water");
        Ref(Ensure<UIWaterButton>(wb.gameObject), "_btnExect", wb.GetComponent<Button>(), "_TextCount", wc, "_Group", g, "_EmptyAlpha", .8f); Ref(pl.GetComponent<UIBottomPlantManager>(), "_Water_Button", w, "_Sprite_Hoe", UI("ic_hoe"), "_Sprite_WateringCan", UI("ic_can"), "_Sprite_Sickle", UI("ic_sickle"));
        Seeds((RectTransform)pl.Find("Scroll_UI_Plant"));
    }

    private static void Seeds(RectTransform tray)
    {
        Place(tray, 0, 0, 0, 0, 410, 62, 560, 200); Ensure<UISideMirror>(tray.gameObject); var im = Pic(tray, "sq_cream", true); im.color = Color.white; im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = 1.25f; tray.GetComponent<ScrollRect>().enabled = false;
        var view = (RectTransform)tray.Find("Viewport"); foreach (var m in view.GetComponents<Mask>()) m.enabled = false; view.GetComponent<Image>().enabled = false; var con = (RectTransform)view.Find("Content");
        foreach (var x in con.GetComponents<ContentSizeFitter>()) UnityEngine.Object.DestroyImmediate(x); foreach (var x in con.GetComponents<VerticalLayoutGroup>()) UnityEngine.Object.DestroyImmediate(x);
        Row(tray, 22, 0); var fit = Ensure<ContentSizeFitter>(tray.gameObject); fit.horizontalFit = ContentSizeFitter.FitMode.PreferredSize; fit.verticalFit = ContentSizeFitter.FitMode.Unconstrained; Row(view, 0, 0); Row(con, 0, 20);
        string[] n = { "Button_RiceSeeds_Manager", "Button_PumkinSeeds_Manager", "Button_CabbageSeeds_Manager" }, ic = { "ic_seed_rice", "ic_seed_pumpkin", "ic_seed_cabbage" };
        for (int i = 0; i < 3; i++)
        {
            var b = (RectTransform)con.Find(n[i]); if (b == null) { Debug.LogError("[UI] thieu " + n[i]); continue; } var le = Ensure<LayoutElement>(b.gameObject); le.preferredWidth = le.preferredHeight = 152; b.sizeDelta = new Vector2(152, 152);
            var l = (RectTransform)b.Find("Image_Light"); Place(l, .5f, .5f, .5f, .5f, 0, 0, 170, 170); var li = l.GetComponent<Image>(); li.sprite = _round; li.type = Image.Type.Sliced; li.pixelsPerUnitMultiplier = 1.5f; li.color = Hex("FF9A1F"); li.raycastTarget = false;
            var bt = (RectTransform)b.Find("Item_Button_Type"); Place(bt, .5f, .5f, .5f, .5f, 0, 0, 148, 148); var bi = bt.GetComponent<Image>(); bi.sprite = _round; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 1.7f; bi.color = Hex("FFF7E3"); Icon(bt, "Hinh", ic[i], 0, -4, 122, 122); Press(bt.gameObject, b);
            var c = (RectTransform)b.Find("Item_Text_Count"); Place(c, 1, 1, .5f, .5f, -20, -12, 92, 52); c.SetAsLastSibling(); var bg = (RectTransform)c.Find("Image_BG"); Full(bg); Pill(bg, "badge"); var tx = Restyle(c.Find("txtShowCount"), 30, Color.white, 0, 1, 92, 50); Ref(tx.GetComponent<TextShowCountItem>(), "_Prefix", "x"); tx.text = "x15";
        }
    }

    // ================================================================= thanh trên
    private static void TopBar(RectTransform top, RectTransform center)
    {
        var m = UChild(top, "Tien"); Place(m, 0, 1, 0, 1, 34, -26, 300, 108); Pill(m, "pill_green"); Money(m, 50, 178);
        var c = UChild(top, "Gio"); Place(c, 0, 1, 0, 1, 348, -32, 236, 96); Pill(c, "pill_cream"); Icon(c, "Hinh", "ic_clock", 0, 0, 70, 70, 0, 56); var ct = Txt(c, "Chu", "09:30", 40, BROWN, 0, 1, 130, 60); Place(ct.rectTransform, 0, .5f, 0, .5f, 94, 1, 128, 60); Ref(Ensure<UITextClock>(ct.gameObject), "_Text", ct);
        var g = (RectTransform)top.Find("UI_TextShowCount"); Place(g, .5f, 1, .5f, 1, 0, -32, 706, 96); string[] n = { "Item_Text_Count_Slipper", "Item_Text_Count_Banana", "Item_Text_Count_Fish" }, ic = { "ic_slipper", "ic_banana", "ic_fish" };
        for (int i = 0; i < 3; i++)
        {
            var p = (RectTransform)g.Find(n[i]); Place(p, .5f, .5f, .5f, .5f, (i - 1) * 238, 0, 226, 96); var bg = (RectTransform)p.Find("Image_BG"); Full(bg); Pill(bg, "pill_cream"); Icon(p, "Image_Rep_Item", ic[i], 0, 0, 86, 76, 0, 56);
            var tx = Restyle(p.Find("txtShowCount"), 38, BROWN, 0, 1, 120, 60); Place(tx.rectTransform, 0, .5f, 0, .5f, 98, 1, 112, 60); tx.enableAutoSizing = true; tx.fontSizeMax = 38; tx.fontSizeMin = 24; Ref(tx.GetComponent<TextShowCountItem>(), "_Prefix", "x"); tx.text = "x100";
        }
        var s = UChild(top, "Nut_Cai_Dat"); Place(s, 1, 1, .5f, .5f, -92, -82, 112, 112); Btn(s, "sq_cream"); Icon(s, "Hinh", "ic_gear", 0, 1, 80, 80);
    }

    private static void Money(RectTransform m, float size, float w)
    {
        Icon(m, "Hinh", "ic_money", 0, 2, 112, 100, 0, 66); var t = Txt(m, "Chu", "450", size, Hex("2C6414"), 0, 0, w, 70); Place(t.rectTransform, 0, .5f, 0, .5f, 116, 1, w - 8, 70); t.enableAutoSizing = true; t.fontSizeMax = size; t.fontSizeMin = 26; Ref(Ensure<UITextMoney>(t.gameObject), "_Text", t);
    }

    private static void Toast(RectTransform safe)
    {
        var t = UChild(safe, "Dong_Nhac"); Place(t, .5f, 1, .5f, 1, 0, -150, 860, 84); Pill(t, "pill_cream"); var g = Ensure<CanvasGroup>(t.gameObject); g.alpha = 0; g.blocksRaycasts = false; g.interactable = false; var x = Txt(t, "Chu", "", 34, BROWN, 0, 1, 800, 70); x.enableAutoSizing = true; x.fontSizeMax = 34; x.fontSizeMin = 22; Ref(Ensure<UIToast>(t.gameObject), "_Group", g, "_Text", x);
    }

    // Bảng "Câu được" có sẵn: thu gọn, đặt trên đầu nhân vật, nền tối nhẹ hơn và không chặn nút Thu cần
    private static void FishPanel(RectTransform center)
    {
        var r = (RectTransform)center.Find("UI_Center_Fishing_Achivements"); Place(r, .5f, .5f, .5f, .5f, 0, 112, 0, 0); r.localScale = Vector3.one * .82f; var bg = (RectTransform)r.Find("Image_Fishing_BG"); bg.sizeDelta = new Vector2(6000, 4000); var i = bg.GetComponent<Image>(); i.color = new Color(.16f, .09f, .02f, .26f); i.raycastTarget = false;
    }

    // ================================================================= cửa hàng
    private const float CARD_W = 190, CARD_H = 244, CARD_ROW = 26;
    private static void Shop(RectTransform root, ItemIconSetSO set)
    {
        Place(root, .5f, .5f, .5f, .5f, 0, 0, 100, 100); var c = (RectTransform)root.Find("Content_Purchasing"); Place(c, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Ensure<UIPopIn>(c.gameObject);
        var old = c.Find("Static_Image"); var exit = Deep(c, "ButtonExitPurchasing");

        var fr = UChild(c, "Khung_Ngang"); Place(fr, .5f, .5f, .5f, .5f, 0, 0, 0, 0); fr.SetAsFirstSibling(); var dim = UChild(fr, "Nen_Toi"); Place(dim, .5f, .5f, .5f, .5f, 0, 0, 6000, 4000); UFlat(dim, DIM, true);
        var bo = UChild(fr, "Khung_Go"); Place(bo, .5f, .5f, .5f, .5f, 0, -30, 1880, 920); Sliced(bo, "board", 1.12f, true); Section(fr, "Nen_Ban", -251, -92, 458, 648); Section(fr, "Nen_Mua", 435, -92, 866, 648);
        var kp = UChild(fr, "Ong_Chu"); Place(kp, .5f, 0, .5f, 0, 0, 0, 0, 0); float kw = 376, kh = kw * UI("keeper").rect.height / UI("keeper").rect.width; Place(kp, .5f, .5f, .5f, 0, -702, -482, kw, kh); Pic(kp, "keeper", false);

        // lời chào: giữ script lắc nhẹ và ẩn hiện có sẵn
        var np = (RectTransform)c.Find("NPC_Greeting"); Place(np, .5f, .5f, .5f, .5f, -694, 140, 0, 0); var bb = (RectTransform)np.Find("Image_Speech_Bubble"); float bh = 292 * UI("bubble").rect.height / UI("bubble").rect.width; Place(bb, .5f, .5f, .5f, .5f, 0, 0, 292, bh); Pic(bb, "bubble", false); var dl = Restyle(np.Find("Text_Dialog"), 28, BROWN, 0, 18, 244, 140); Key(dl, "shop.greeting", "Có gì cần bán hay mua không cháu?"); dl.enableAutoSizing = true; dl.fontSizeMax = 28; dl.fontSizeMin = 18;

        Grid(c, "Sell_Panel_Manager", "Text_Sell_Item", "Scroll_View_Sell_Panel", -251, 2, 458); Grid(c, "Buy_Panel_Manager", "Text_Purchasing_Item", "Scroll_View_Buy_Panel", 435, 4, 866); Card((RectTransform)c.Find("Item_Button_Exchange_Spawner/Prefabs/Item_Button_Exchange_Manager"), set);

        var ov = UChild(c, "Mai_Che"); Place(ov, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Ribbon(ov, "Dai_Ban", "ribbon_orange", -251, 208, 300, "BÁN", "shop.sell"); Ribbon(ov, "Dai_Mua", "ribbon_green", 435, 208, 300, "MUA", "shop.buy");
        var aw = UChild(ov, "Mai_Hien"); float ah = 1926 * UI("awning").rect.height / UI("awning").rect.width; Place(aw, .5f, .5f, .5f, 1, 0, 474, 1926, ah); Pic(aw, "awning", true);
        Sign(ov, "Bien_Hieu", 0, 398, 800, "CỬA HÀNG", "shop.title", 92); var mo = UChild(ov, "Tien"); Place(mo, .5f, .5f, .5f, .5f, -742, 410, 296, 104); Pill(mo, "pill_green"); Money(mo, 48, 172);
        exit.SetParent(ov, false); exit.gameObject.SetActive(true); Place(exit, .5f, .5f, .5f, .5f, 884, 412, 118, 118); Btn(exit, "close"); exit.SetAsLastSibling(); if (old != null) old.gameObject.SetActive(false);
        // thứ tự vẽ: khung -> hàng -> mái che -> lời chào -> bảng giao dịch
        ov.SetAsLastSibling(); np.SetAsLastSibling(); var ex = (RectTransform)c.Find("Exchange_Panel_Manager"); ex.SetAsLastSibling(); Exchange(ex, set);
    }

    private static void Section(RectTransform p, string name, float x, float y, float w, float h) { var s = UChild(p, name); Place(s, .5f, .5f, .5f, .5f, x, y, w, h); var i = Ensure<Image>(s.gameObject); i.sprite = _round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.9f; i.color = SAND; i.raycastTarget = false; var o = Ensure<Outline>(s.gameObject); o.effectColor = SAND_DARK; o.effectDistance = new Vector2(3, -3); }
    private static void Ribbon(RectTransform p, string name, string sprite, float x, float y, float w, string text, string key) { var r = UChild(p, name); Place(r, .5f, .5f, .5f, .5f, x, y, w, w * UI(sprite).rect.height / UI(sprite).rect.width); Pic(r, sprite, false); Txt(r, "Chu", text, 40, Color.white, 0, 8, w * .7f, 60, TextAlignmentOptions.Capline, _matButton, key); }
    private static void Sign(RectTransform p, string name, float x, float y, float w, string text, string key, float size)
    {
        var s = UChild(p, name); Place(s, .5f, .5f, .5f, .5f, x, y, w, w * UI("sign").rect.height / UI("sign").rect.width); Pic(s, "sign", false); var t = Txt(s, "Chu", text, size, Color.white, 0, w * .012f, w * .62f, w * .2f, TextAlignmentOptions.Capline, _matTitle, key); t.enableVertexGradient = true; t.colorGradient = new VertexGradient(Hex("FFF7B8"), Hex("FFF7B8"), Hex("FFB400"), Hex("FFB400")); t.characterSpacing = 3;
    }

    private static void Grid(RectTransform c, string manager, string oldTitle, string scroll, float x, int cols, float w)
    {
        var m = (RectTransform)c.Find(manager); Place(m, .5f, .5f, .5f, .5f, x, -118, 0, 0); var ot = m.Find(oldTitle); if (ot != null) ot.gameObject.SetActive(false); float h = CARD_H * 2 + CARD_ROW + 44; var s = (RectTransform)m.Find(scroll); Place(s, .5f, .5f, .5f, .5f, 0, 0, w, h);
        var si = s.GetComponent<Image>(); si.color = new Color(1, 1, 1, 0); si.raycastTarget = true; var sr = s.GetComponent<ScrollRect>(); sr.horizontal = false; sr.vertical = true; sr.movementType = ScrollRect.MovementType.Clamped; var v = (RectTransform)s.Find("Viewport"); Full(v); var con = (RectTransform)v.Find("Content"); con.localScale = Vector3.one;
        foreach (var l in con.GetComponents<HorizontalOrVerticalLayoutGroup>()) UnityEngine.Object.DestroyImmediate(l); con.anchorMin = new Vector2(0, 1); con.anchorMax = new Vector2(1, 1); con.pivot = new Vector2(.5f, 1); con.anchoredPosition = Vector2.zero; con.sizeDelta = Vector2.zero; var g = Ensure<GridLayoutGroup>(con.gameObject); g.cellSize = new Vector2(CARD_W, CARD_H); g.spacing = new Vector2(cols > 2 ? 23 : 28, CARD_ROW); g.padding = new RectOffset(0, 0, 22, 22); g.childAlignment = TextAnchor.UpperCenter; g.constraint = GridLayoutGroup.Constraint.FixedColumnCount; g.constraintCount = cols; g.startAxis = GridLayoutGroup.Axis.Horizontal; g.startCorner = GridLayoutGroup.Corner.UpperLeft;
        var f = Ensure<ContentSizeFitter>(con.gameObject); f.horizontalFit = ContentSizeFitter.FitMode.Unconstrained; f.verticalFit = ContentSizeFitter.FitMode.PreferredSize;
    }

    private static void Card(RectTransform k, ItemIconSetSO set)
    {
        k.sizeDelta = new Vector2(CARD_W, CARD_H); var g = Ensure<CanvasGroup>(k.gameObject); var li = (RectTransform)k.Find("Image_Light"); Place(li, .5f, .5f, .5f, .5f, 0, 0, CARD_W * (1 + CARD_RING * 2 / 272f), CARD_H * (1 + CARD_RING * 2 / 344f)); Pic(li, "card_ring", false); Ref(Ensure<UIGlowPulse>(li.gameObject), "_MinAlpha", .93f); li.gameObject.SetActive(false); var bg = (RectTransform)k.Find("Button_Exchange_BG"); Place(bg, .5f, .5f, .5f, .5f, 0, 0, CARD_W, CARD_H); var face = Pic(bg, "card", true); Press(bg.gameObject, k);
        var n = Restyle(k.Find("Text_Name_Item"), 25, BROWN, 0, 74, 134, 58); n.enableAutoSizing = true; n.fontSizeMax = 25; n.fontSizeMin = 16; n.lineSpacing = -30; n.alignment = TextAlignmentOptions.Center; Icon(k, "Image_Item_Rep_Dynamic", "ic_rice", 0, 0, 110, 92);
        var b = (RectTransform)k.Find("Button_Exchange"); Place(b, .5f, .5f, .5f, .5f, 0, -77, 158, 54); Pill(b, "btn_green").raycastTarget = true; Press(b.gameObject, k); var ot = b.Find("Content_Exchange"); if (ot != null) ot.gameObject.SetActive(false); var p = Txt(b, "Gia", "500", 29, Color.white, -17, 2, 98, 44, TextAlignmentOptions.Capline, _matButton); Icon(b, "Hinh_Tien", "ic_money", 49, 1, 43, 37);
        var hv = UChild(k, "Dang_Co"); Badge(k, "Dang_Co", 56, 34, 72, 43, "x3", 25); var ht = hv.Find("Chu").GetComponent<TMP_Text>(); var tick = UChild(k, "Dau_Chon"); Place(tick, 1, 1, .5f, .5f, -14, -12, 62, 62); Pic(tick, "tick", false); tick.SetAsLastSibling(); tick.gameObject.SetActive(false);
        Ref(k.GetComponent<ItemButtonExchangeManager>(), "_SpriteBuy", UI("btn_green"), "_SpriteSell", UI("btn_orange"), "_TextPrice", p, "_HaveBadge", hv.gameObject, "_TextHave", ht, "_CanvasGroup", g, "_IconSet", set, "_SpriteLocked", UI("btn_grey"), "_LockedAlpha", .92f, "_SelectedMark", tick.gameObject, "_ImageCard", face, "_SpriteCard", UI("card"), "_SpriteCardSelected", UI("card_sel"));
    }

    private static void Exchange(RectTransform m, ItemIconSetSO set)
    {
        Place(m, .5f, .5f, .5f, .5f, 0, 0, 0, 0); var p = (RectTransform)m.Find("Exchange_Panel"); Place(p, .5f, .5f, .5f, .5f, 0, 0, 0, 0); var pi = p.GetComponent<Image>(); if (pi != null) pi.enabled = false; Ensure<UIPopIn>(p.gameObject);
        var dim = UChild(p, "Nen_Toi"); Place(dim, .5f, .5f, .5f, .5f, 0, 0, 6000, 4000); UFlat(dim, DIM, true); dim.SetAsFirstSibling(); Off(p, "Image_BG_Overall"); var bo = (RectTransform)p.Find("Image_BG_Panel_Static"); Place(bo, .5f, .5f, .5f, .5f, 0, -20, 1060, 720); Sliced(bo, "board_lotus", 1.3f, true);
        var hd = (RectTransform)p.Find("Header"); Place(hd, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Off(hd, "Text_Title"); var cl = (RectTransform)hd.Find("Button_Close"); Place(cl, .5f, .5f, .5f, .5f, 506, 316, 108, 108); Btn(cl, "close");
        var it = (RectTransform)p.Find("Item_Information"); Place(it, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Off(it, "Text_ItemType_Static"); var ib = (RectTransform)it.Find("Image_Item_BG_Static"); Place(ib, .5f, .5f, .5f, .5f, -286, -6, 330, 420); Pic(ib, "card", false); Icon(it, "Image_Item", "ic_rice", -286, 4, 214, 196);
        var nm = Restyle(it.Find("Text_Item_Name"), 38, BROWN, -286, 134, 236, 88); nm.enableAutoSizing = true; nm.fontSizeMax = 38; nm.fontSizeMin = 22; nm.lineSpacing = -28; nm.alignment = TextAlignmentOptions.Center; var have = Txt(it, "Dang_Co", "Đang có: 3", 30, Hex("8A5226"), -286, -136, 268, 48);

        var e = (RectTransform)p.Find("Exchange_Information"); Place(e, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Off(e, "UI_Static"); var rb = UChild(p, "Dai_Tieu_De"); Place(rb, .5f, .5f, .5f, .5f, 0, 316, 500, 500 * UI("ribbon_green").rect.height / UI("ribbon_green").rect.width); var rbi = Pic(rb, "ribbon_green", false); rb.SetSiblingIndex(bo.GetSiblingIndex() + 1);
        var mode = Restyle(e.Find("Text_Exchange_Mode"), 60, Color.white, 0, 329, 340, 90); Bold(mode); e.SetAsLastSibling();
        Line(e, "Dong_Gia", 162, "Đơn giá", "shop.unit"); Line(e, "Dong_So_Luong", 62, "Số lượng", "shop.amount"); Line(e, "Dong_Tong", -44, "Tổng tiền", "shop.total");
        var up = Restyle(e.Find("Text_Unit_Price"), 42, Hex("2C6414"), 296, 163, 160, 60); up.alignment = TextAlignmentOptions.CaplineRight; Icon(e, "Hinh_Gia", "ic_money", 420, 162, 66, 58);
        var mi = (RectTransform)e.Find("Button_Minus"); Place(mi, .5f, .5f, .5f, .5f, 200, 62, 82, 82); Btn(mi, "sq_green"); PlusMinus(mi, "-"); var pu = (RectTransform)e.Find("Button_Plus"); Place(pu, .5f, .5f, .5f, .5f, 414, 62, 82, 82); Btn(pu, "sq_green"); PlusMinus(pu, "+"); Restyle(e.Find("Text_Amount"), 46, BROWN, 307, 63, 124, 64);
        var tp = UChild(e, "Nen_Tong"); Place(tp, .5f, .5f, .5f, .5f, 306, -44, 300, 88); Pill(tp, "pill_green"); tp.SetAsFirstSibling(); var tt = Restyle(e.Find("Text_Total_Price"), 48, Hex("2C6414"), 276, -43, 190, 70); tt.alignment = TextAlignmentOptions.CaplineRight; tt.enableAutoSizing = true; tt.fontSizeMax = 48; tt.fontSizeMin = 24; Icon(e, "Hinh_Tong", "ic_money", 414, -43, 72, 62);
        var np = (RectTransform)e.Find("Exchange_Notify_Parent"); Place(np, .5f, .5f, .5f, .5f, 170, -124, 560, 54); foreach (var i in np.GetComponentsInChildren<Image>(true)) i.enabled = false; var nt = Restyle(np.Find("Text_Exchange_Notify"), 28, BROWN, 0, 0, 560, 54); nt.enableAutoSizing = true; nt.fontSizeMax = 28; nt.fontSizeMin = 18;
        var cf = (RectTransform)p.Find("Button_Confirm"); Place(cf, .5f, .5f, .5f, .5f, 170, -222, 380, 116); var ci = Btn(cf, "btn_green"); ci.type = Image.Type.Sliced; ci.pixelsPerUnitMultiplier = UI("btn_green").rect.height / 116f; var ctx = Restyle(cf.Find("Text (TMP)"), 54, Color.white, 0, 3, 320, 90); Bold(ctx); cf.SetAsLastSibling();
        Ref(m.GetComponent<ExchangePanelManager>(), "_TextConfirm", ctx, "_ImageConfirm", ci, "_ImageModeRibbon", rbi, "_SpriteConfirmBuy", UI("btn_green"), "_SpriteConfirmSell", UI("btn_orange"), "_SpriteRibbonBuy", UI("ribbon_green"), "_SpriteRibbonSell", UI("ribbon_orange"), "_TextHave", have, "_ColorSuccess", Hex("2E8B1E"), "_ColorFail", Hex("D2341E"), "_IconSet", set);
    }
    private static void Line(RectTransform p, string name, float y, string text, string key) { var t = Txt(p, name, text, 36, BROWN, 0, y, 240, 60, TextAlignmentOptions.CaplineLeft, null, key); t.rectTransform.anchoredPosition = new Vector2(12, y); }
    private static void PlusMinus(RectTransform b, string s) { var t = Restyle(b.Find("Text (TMP)"), 64, Color.white, 0, 4, 80, 80); Bold(t); t.text = s; }
    private static void Bold(TMP_Text t) { t.font = _titleFont; t.fontSharedMaterial = _matButton; }

    // ================================================================= cài đặt
    private static void Settings(RectTransform center, RectTransform top)
    {
        var r = UChild(center, "UI_Setting"); Place(r, .5f, .5f, .5f, .5f, 0, 0, 0, 0); r.SetAsLastSibling(); var p = UChild(r, "Bang_Cai_Dat"); Place(p, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Ensure<UIPopIn>(p.gameObject);
        var dim = UChild(p, "Nen_Toi"); Place(dim, .5f, .5f, .5f, .5f, 0, 0, 6000, 4000); UFlat(dim, DIM, true); var bo = UChild(p, "Khung_Go"); Place(bo, .5f, .5f, .5f, .5f, 0, -34, 1580, 900); Sliced(bo, "board_lotus", 1.25f, true);
        Sign(p, "Bien_Hieu", 0, 396, 690, "CÀI ĐẶT", "set.title", 78); var cl = UChild(p, "Nut_Dong"); Place(cl, .5f, .5f, .5f, .5f, 752, 372, 116, 116); Btn(cl, "close");

        var a = Column(p, "Am_Thanh", -478, "Âm thanh", "set.sound"); var tm = Toggle(a, "Nhac_Nen", 118, "ic_music", "Nhạc nền", "set.music"); var sm = SliderBar(a, "Keo_Nhac", 46); var ts = Toggle(a, "Hieu_Ung", -36, "ic_sfx", "Hiệu ứng", "set.sfx"); var ss = SliderBar(a, "Keo_Hieu_Ung", -108); var tv = Toggle(a, "Rung", -192, "ic_vibrate", "Rung", "set.vibrate");
        var c = Column(p, "Dieu_Khien", 0, "Điều khiển", "set.control"); Label(c, "Chu_Ben", 128, "Joystick nằm bên", "set.joyside"); var gs = Segment(c, "Chon_Ben", 60, new[] { "Trái", "Phải" }, new[] { "set.left", "set.right" }, 1); Label(c, "Chu_Co", -16, "Cỡ joystick", "set.joysize"); var gz = Segment(c, "Chon_Co", -84, new[] { "Nhỏ", "Vừa", "Lớn" }, new[] { "set.small", "set.medium", "set.big" }, 1); var tw = Toggle(c, "Di_Cham", -192, "ic_joystick", "Đi chậm khi đẩy nhẹ", "set.slow");
        var d = Column(p, "Chung", 478, "Chung", "set.general"); Icon(d, "Hinh_Ngon_Ngu", "ic_globe", -180, 128, 56, 56); var ll = Label(d, "Chu_Ngon_Ngu", 128, "Ngôn ngữ", "set.language"); ll.rectTransform.anchoredPosition = new Vector2(64, 128); var gl = Segment(d, "Chon_Ngon_Ngu", 60, new[] { "Tiếng Việt", "English" }, null, 0); var ta = Toggle(d, "Tu_Dong_Luu", -48, "ic_save", "Tự động lưu", "set.autosave"); var tt = Toggle(d, "Huong_Dan", -146, "ic_bulb", "Hiện hướng dẫn", "set.tutorial");

        var h = Big(p, "Nut_Trang_Chu", -340, "btn_grey", "ic_home", "Trang chủ", "set.home"); h.interactable = false; var hc = h.colors; hc.disabledColor = new Color(1, 1, 1, .6f); h.colors = hc; var hg = Ensure<CanvasGroup>(h.gameObject); hg.alpha = .7f; var rs = Big(p, "Nut_Choi_Lai", 0, "btn_orange", "ic_restart", "Chơi lại", null); var ct = Big(p, "Nut_Tiep_Tuc", 340, "btn_green", null, "Tiếp tục", "set.continue");
        Ref(Ensure<UISettingManager>(r.gameObject), "_Panel", p.gameObject, "_ButtonOpen", top.Find("Nut_Cai_Dat").GetComponent<Button>(), "_ButtonClose", cl.GetComponent<Button>(), "_ButtonContinue", ct, "_ButtonRestart", rs, "_TextRestart", rs.transform.Find("Chu").GetComponent<TMP_Text>(), "_ToggleMusic", tm, "_SliderMusic", sm, "_ToggleSFX", ts, "_SliderSFX", ss, "_ToggleVibration", tv, "_SegmentJoystickSide", gs, "_SegmentJoystickSize", gz, "_ToggleWalkSlow", tw, "_SegmentLanguage", gl, "_ToggleAutoSave", ta, "_ToggleTutorial", tt);
        p.gameObject.SetActive(false);
    }
    private static RectTransform Column(RectTransform p, string name, float x, string text, string key) { Section(p, name, x, 14, 456, 540); var c = (RectTransform)p.Find(name); Txt(c, "Tieu_De", text, 42, Hex("9A4A12"), 0, 218, 430, 64, TextAlignmentOptions.Capline, null, key); return c; }
    private static TextMeshProUGUI Label(RectTransform c, string name, float y, string text, string key) => Txt(c, name, text, 32, BROWN, 0, y, 410, 54, TextAlignmentOptions.CaplineLeft, null, key);
    private static UIToggleSwitch Toggle(RectTransform c, string name, float y, string icon, string text, string key)
    {
        var r = UChild(c, name); Place(r, .5f, .5f, .5f, .5f, 0, y, 430, 84); Icon(r, "Hinh", icon, -180, 0, 58, 58); var t = Txt(r, "Chu", text, 32, BROWN, 0, 1, 222, 84, TextAlignmentOptions.CaplineLeft, null, key); t.rectTransform.anchoredPosition = new Vector2(-32, 1); t.enableAutoSizing = true; t.fontSizeMax = 32; t.fontSizeMin = 20; t.lineSpacing = -28; if (text.Length > 14) t.alignment = TextAlignmentOptions.Left;
        var b = UChild(r, "Cong_Tac"); float w = 124; Place(b, .5f, .5f, .5f, .5f, 150, 0, w, w * UI("toggle_on").rect.height / UI("toggle_on").rect.width); var im = Btn(b, "toggle_on"); var s = Ensure<UIToggleSwitch>(b.gameObject); Ref(s, "_btnExect", b.GetComponent<Button>(), "_Image", im, "_SpriteOn", UI("toggle_on"), "_SpriteOff", UI("toggle_off")); return s;
    }
    private static Slider SliderBar(RectTransform c, string name, float y)
    {
        var r = UChild(c, name); Place(r, .5f, .5f, .5f, .5f, 0, y, 390, 60); var bg = UChild(r, "Ranh"); Place(bg, .5f, .5f, .5f, .5f, 0, 0, 390, 34); Pill(bg, "slider_groove").raycastTarget = true; var fa = UChild(r, "Vung_Day"); Full(fa); fa.offsetMin = new Vector2(0, 13); fa.offsetMax = new Vector2(0, -13); var f = UChild(fa, "Day"); f.anchorMin = Vector2.zero; f.anchorMax = Vector2.one; f.offsetMin = f.offsetMax = Vector2.zero; var fi = Pic(f, "slider_fill", false); fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = UI("slider_fill").rect.height / 34f;
        var ha = UChild(r, "Vung_Num"); Full(ha); ha.offsetMin = new Vector2(24, 0); ha.offsetMax = new Vector2(-24, 0); var h = UChild(ha, "Num"); h.sizeDelta = new Vector2(62, 0); h.anchoredPosition = Vector2.zero; var hi = Pic(h, "knob", true); hi.preserveAspect = true; var s = Ensure<Slider>(r.gameObject); s.fillRect = f; s.handleRect = h; s.targetGraphic = hi; s.direction = Slider.Direction.LeftToRight; s.minValue = 0; s.maxValue = 1; s.value = .8f; return s;
    }
    private static UISegmentGroup Segment(RectTransform c, string name, float y, string[] text, string[] key, int sel)
    {
        var r = UChild(c, name); Place(r, .5f, .5f, .5f, .5f, 0, y, 420, 76); var i = Ensure<Image>(r.gameObject); i.sprite = _round; i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = 1.8f; i.color = SAND_DARK; i.raycastTarget = false; var bs = new UnityEngine.Object[text.Length]; var hs = new UnityEngine.Object[text.Length]; var ts = new UnityEngine.Object[text.Length]; float w = 408f / text.Length;
        for (int k = 0; k < text.Length; k++) { var b = UChild(r, "Lua_Chon_" + k); Place(b, .5f, .5f, .5f, .5f, (k - (text.Length - 1) * .5f) * w, 0, w - 6, 64); var hit = Ensure<Image>(b.gameObject); hit.color = new Color(1, 1, 1, 0); hit.raycastTarget = true; var bt = Ensure<Button>(b.gameObject); bt.transition = Selectable.Transition.None; bt.targetGraphic = hit; var h = UChild(b, "Sang"); Full(h); var hi = Pill(h, "btn_orange"); hi.enabled = k == sel; var t = Txt(b, "Chu", text[k], 30, k == sel ? Color.white : Hex("6B4A2A"), 0, 1, w - 16, 54, TextAlignmentOptions.Capline, null, key?[k]); bs[k] = bt; hs[k] = hi; ts[k] = t; }
        var g = Ensure<UISegmentGroup>(r.gameObject); Ref(g, "_Buttons", bs, "_Highlights", hs, "_Texts", ts, "_Index", sel, "_ColorNormal", Hex("6B4A2A")); return g;
    }
    private static Button Big(RectTransform p, string name, float x, string sprite, string icon, string text, string key)
    {
        var b = UChild(p, name); Place(b, .5f, .5f, .5f, .5f, x, -340, 316, 104); var im = Btn(b, sprite); im.type = Image.Type.Sliced; im.pixelsPerUnitMultiplier = UI(sprite).rect.height / 104f; if (icon != null) Icon(b, "Hinh", icon, -106, 2, 64, 64); var t = Txt(b, "Chu", text, 40, Color.white, icon != null ? 30 : 0, 3, icon != null ? 200 : 270, 70, TextAlignmentOptions.Capline, _matButton, key); t.enableAutoSizing = true; t.fontSizeMax = 40; t.fontSizeMin = 24; return b.GetComponent<Button>();
    }

    // ================================================================= nhân vật, camera
    private static void PlayerAndCamera(ItemDefinition water)
    {
        foreach (var inv in UnityEngine.Object.FindObjectsOfType<PlayerInventory>(true))
        {
            if (!inv.gameObject.activeInHierarchy) continue; var so = new SerializedObject(inv); var l = so.FindProperty("items"); bool has = false; for (int i = 0; i < l.arraySize; i++) if (l.GetArrayElementAtIndex(i).FindPropertyRelative("ItemDefinitionSO").objectReferenceValue == water) has = true;
            if (!has) { l.arraySize++; var e = l.GetArrayElementAtIndex(l.arraySize - 1); e.FindPropertyRelative("ItemDefinitionSO").objectReferenceValue = water; e.FindPropertyRelative("Amount").intValue = 3; so.ApplyModifiedPropertiesWithoutUndo(); }
            var act = inv.transform.root.GetComponentInChildren<PlayerPlantActionManager>(true); if (act != null) Ref(act, "_NeedWater", true);
        }
        var cam = Camera.main; cam.orthographicSize = 9.6f; var f = cam.GetComponentInParent<CameraFollower>(); Ref(f, "_ClampByMap", true, "_MapRect", new Rect(-127.5f, -71f, 217f, 166f)); EditorUtility.SetDirty(cam);
    }

    // ================================================================= dữ liệu
    private static ItemDefinition WaterItem()
    {
        const string P = "Assets/_Data/Resources/SO/Item/10.WaterBottle.asset"; var w = AssetDatabase.LoadAssetAtPath<ItemDefinition>(P); if (w == null) { w = ScriptableObject.CreateInstance<ItemDefinition>(); w.ItemType = ItemType.WaterBottle; w.Throwable = false; AssetDatabase.CreateAsset(w, P); }
        w.Icon = UI("ic_wateringcan"); EditorUtility.SetDirty(w);
        // món bán ở cửa hàng: bình tưới (không phải nước uống)
        var x = AssetDatabase.LoadAssetAtPath<ItemExchangeDataSO>("Assets/_Data/Resources/SO/Market/ItemExchange/12.CleanWater_Exchange.asset"); Ref(x, "_Icon", w.Icon, "_ItemName_Vie", "Bình tưới nước", "_ItemName_Eng", "Watering Can"); return w;
    }
    private static ItemIconSetSO IconSet()
    {
        const string D = "Assets/_Data/Resources/SO/UI"; if (!AssetDatabase.IsValidFolder(D)) AssetDatabase.CreateFolder("Assets/_Data/Resources/SO", "UI"); var s = AssetDatabase.LoadAssetAtPath<ItemIconSetSO>(D + "/ItemIconSet_Landscape.asset"); if (s == null) { s = ScriptableObject.CreateInstance<ItemIconSetSO>(); AssetDatabase.CreateAsset(s, D + "/ItemIconSet_Landscape.asset"); }
        s.Icons.Clear(); void A(ItemType t, string n) => s.Icons.Add(new ItemIconSetSO.ItemIcon { Type = t, Icon = UI(n) });
        A(ItemType.HarvestedRice, "ic_rice"); A(ItemType.HarvestedCabbage, "ic_cabbage"); A(ItemType.HarvestedPumpkin, "ic_pumpkin"); A(ItemType.Fish, "ic_fish"); A(ItemType.Slipper, "ic_slippers"); A(ItemType.Banana, "ic_banana"); A(ItemType.RiceSeeds, "ic_seed_rice"); A(ItemType.CabbageSeeds, "ic_seed_cabbage"); A(ItemType.PumpkinSeeds, "ic_seed_pumpkin"); A(ItemType.SuperFishingBait, "ic_bait"); A(ItemType.AdvancedFishingRod, "ic_superrod"); A(ItemType.WaterBottle, "ic_wateringcan");
        EditorUtility.SetDirty(s); return s;
    }
    private static void Languages()
    {
        string[,] t =
        {
            { "hud.fish.start", "Câu cá", "Fish" }, { "hud.fish.stop", "Thu cần", "Reel in" }, { "hud.water", "Bình tưới", "Water" }, { "farm.nowater", "Hết bình tưới rồi! Ra cửa hàng mua thêm nhé.", "No watering cans left! Buy more at the shop." }, { "farm.watertip", "Gieo hạt rồi đứng cạnh ô đất để tưới.", "Plant seeds, then stand by the plot to water." },
            { "shop.title", "CỬA HÀNG", "SHOP" }, { "shop.sell", "BÁN", "SELL" }, { "shop.buy", "MUA", "BUY" }, { "shop.greeting", "Có gì cần bán hay mua không cháu?", "Selling or buying today?" }, { "shop.unit", "Đơn giá", "Price" }, { "shop.amount", "Số lượng", "Amount" }, { "shop.total", "Tổng tiền", "Total" }, { "shop.have", "Đang có: {0}", "You have: {0}" },
            { "shop.ok", "Giao dịch thành công!", "Deal done!" }, { "shop.nomoney", "Không đủ tiền rồi!", "Not enough money!" }, { "shop.nogoods", "Không đủ hàng để bán!", "Not enough goods to sell!" }, { "shop.soon", "Món này chưa có hàng, cháu quay lại sau nhé!", "Out of stock, please come back later!" },
            { "set.title", "CÀI ĐẶT", "SETTINGS" }, { "set.sound", "Âm thanh", "Sound" }, { "set.music", "Nhạc nền", "Music" }, { "set.sfx", "Hiệu ứng", "Effects" }, { "set.vibrate", "Rung", "Vibration" }, { "set.control", "Điều khiển", "Controls" }, { "set.joyside", "Joystick nằm bên", "Joystick side" }, { "set.left", "Trái", "Left" }, { "set.right", "Phải", "Right" },
            { "set.joysize", "Cỡ joystick", "Joystick size" }, { "set.small", "Nhỏ", "Small" }, { "set.medium", "Vừa", "Medium" }, { "set.big", "Lớn", "Large" }, { "set.slow", "Đi chậm khi đẩy nhẹ", "Walk on light push" }, { "set.general", "Chung", "General" }, { "set.language", "Ngôn ngữ", "Language" }, { "set.autosave", "Tự động lưu", "Auto save" }, { "set.tutorial", "Hiện hướng dẫn", "Show tips" },
            { "set.home", "Trang chủ", "Home" }, { "set.restart", "Chơi lại", "Restart" }, { "set.restart.sure", "Chắc chưa?", "Sure?" }, { "set.continue", "Tiếp tục", "Continue" }
        };
        for (int col = 1; col <= 2; col++)
        {
            var so = new SerializedObject(AssetDatabase.LoadAssetAtPath<LanguageConfigSO>("Assets/_Data/Resources/SO/System/Language/" + (col == 1 ? "VietnameseSO" : "EnglishSO") + ".asset")); var l = so.FindProperty("_LanguageDatas"); var at = new Dictionary<string, int>(); for (int i = 0; i < l.arraySize; i++) at[l.GetArrayElementAtIndex(i).FindPropertyRelative("Key").stringValue] = i;
            for (int r = 0; r < t.GetLength(0); r++) { if (at.TryGetValue(t[r, 0], out int old)) { if (t[r, 0] == "hud.water" || t[r, 0] == "farm.nowater") l.GetArrayElementAtIndex(old).FindPropertyRelative("Value").stringValue = t[r, col]; continue; } l.arraySize++; var e = l.GetArrayElementAtIndex(l.arraySize - 1); e.FindPropertyRelative("Key").stringValue = t[r, 0]; e.FindPropertyRelative("Value").stringValue = t[r, col]; }
            so.ApplyModifiedPropertiesWithoutUndo();
        }
    }
    // Font cho chữ có viền dày (tiêu đề, chữ trên nút): lề SDF rộng gấp đôi font thường nên viền không bị nhoè. Chỉ chứa các chữ đang dùng cho nhẹ.
    private static TMP_FontAsset TitleFont()
    {
        const string P = UI_DIR + "Baloo2_Title SDF.asset"; var set = new SortedSet<char>("0123456789+-x.?!_ …" + GATE_NAME);
        foreach (var f in new[] { "VietnameseSO", "EnglishSO" }) foreach (var d in AssetDatabase.LoadAssetAtPath<LanguageConfigSO>("Assets/_Data/Resources/SO/System/Language/" + f + ".asset").LanguageDatas) if (d.Key == "hud.water" || d.Key == "shop.title" || d.Key == "shop.sell" || d.Key == "shop.buy" || d.Key == "set.title" || d.Key == "set.home" || d.Key.StartsWith("set.restart") || d.Key == "set.continue") foreach (char c in d.Value) set.Add(c);
        var need = new string(new List<char>(set).ToArray()); var a = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(P); if (a != null && a.HasCharacters(need)) return a; if (a != null) AssetDatabase.DeleteAsset(P);
        var ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold.ttf"); a = TMP_FontAsset.CreateFontAsset(ttf, 88, 18, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 1024, 1024, AtlasPopulationMode.Dynamic, false); a.TryAddCharacters(need, out string miss); if (!string.IsNullOrEmpty(miss)) Debug.LogError("[UI] font tieu de thieu chu: " + miss);
        a.atlasPopulationMode = AtlasPopulationMode.Static; AssetDatabase.CreateAsset(a, P); a.atlasTexture.name = "Baloo2_Title Atlas"; AssetDatabase.AddObjectToAsset(a.atlasTexture, a); a.material.name = "Baloo2_Title Material"; AssetDatabase.AddObjectToAsset(a.material, a); a.fallbackFontAssetTable = new List<TMP_FontAsset> { _uiFont }; EditorUtility.SetDirty(a); AssetDatabase.SaveAssets(); return a;
    }

    private static Material TextMat(string name, Color outline, float width, float dilate, bool under)
    {
        string p = UI_DIR + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(_titleFont.material) { name = name }; AssetDatabase.CreateAsset(m, p); }
        m.shader = _titleFont.material.shader; m.CopyPropertiesFromMaterial(_titleFont.material); m.SetFloat("_FaceDilate", dilate); m.SetFloat("_OutlineWidth", width); m.SetColor("_OutlineColor", outline.linear); m.EnableKeyword("OUTLINE_ON"); if (under) { m.EnableKeyword("UNDERLAY_ON"); m.SetColor("_UnderlayColor", Hex("3E1403").linear); m.SetFloat("_UnderlayOffsetX", 0); m.SetFloat("_UnderlayOffsetY", -.42f); m.SetFloat("_UnderlayDilate", .5f); m.SetFloat("_UnderlaySoftness", 0); }
        EditorUtility.SetDirty(m); return m;
    }

    // ================================================================= đồ nghề
    private static Color Hex(string h) { ColorUtility.TryParseHtmlString("#" + h, out var c); return c; }
    private static T Ensure<T>(GameObject g) where T : Component { var c = g.GetComponent<T>(); return c != null ? c : g.AddComponent<T>(); }
    private static RectTransform Deep(Transform r, string n) { foreach (var t in r.GetComponentsInChildren<Transform>(true)) if (t.name == n) return t as RectTransform; Debug.LogError("[UI] thieu " + n); return null; }
    private static RectTransform UChild(Transform p, string n) { var t = p.Find(n) as RectTransform; if (t != null) return t; var g = new GameObject(n, typeof(RectTransform)) { layer = 5 }; t = (RectTransform)g.transform; t.SetParent(p, false); return t; }
    private static void Off(Transform p, string n) { var t = p.Find(n); if (t != null) t.gameObject.SetActive(false); }
    private static void Place(RectTransform t, float ax, float ay, float px, float py, float x, float y, float w, float h) { t.anchorMin = t.anchorMax = new Vector2(ax, ay); t.pivot = new Vector2(px, py); t.sizeDelta = new Vector2(w, h); t.anchoredPosition3D = new Vector3(x, y, 0); t.localScale = Vector3.one; t.localRotation = Quaternion.identity; }
    private static void Full(RectTransform t) { t.anchorMin = Vector2.zero; t.anchorMax = Vector2.one; t.pivot = new Vector2(.5f, .5f); t.offsetMin = t.offsetMax = Vector2.zero; t.anchoredPosition3D = Vector3.zero; t.localScale = Vector3.one; t.localRotation = Quaternion.identity; }
    private static void Corner(RectTransform t, float x, float y, float w, float h) { Place(t, 0, 0, .5f, .5f, x, y, w, h); Ensure<UISideMirror>(t.gameObject); }
    private static Image Pic(RectTransform t, string s, bool ray) { var i = Ensure<Image>(t.gameObject); i.enabled = true; i.sprite = UI(s); i.type = Image.Type.Simple; i.preserveAspect = false; i.color = Color.white; i.raycastTarget = ray; return i; }
    private static Image Pill(RectTransform t, string s) { var i = Pic(t, s, false); i.type = Image.Type.Sliced; float h = t.rect.height > 1 ? t.rect.height : t.sizeDelta.y; i.pixelsPerUnitMultiplier = UI(s).rect.height / Mathf.Max(1, h); return i; }
    private static Image Sliced(RectTransform t, string s, float k, bool ray) { var i = Pic(t, s, ray); i.type = Image.Type.Sliced; i.pixelsPerUnitMultiplier = k; return i; }
    private static void UFlat(RectTransform t, Color c, bool ray) { var i = Ensure<Image>(t.gameObject); i.sprite = null; i.color = c; i.raycastTarget = ray; }
    private static Image Icon(Transform p, string n, string s, float x, float y, float w, float h, float ax = .5f, float axX = 0) { var t = UChild(p, n); Place(t, ax, .5f, .5f, .5f, ax == .5f ? x : axX, y, w, h); var i = Pic(t, s, false); i.preserveAspect = true; return i; }
    private static Image Btn(RectTransform t, string s) { var i = Pic(t, s, true); var b = Ensure<Button>(t.gameObject); b.targetGraphic = i; b.transition = Selectable.Transition.ColorTint; var c = b.colors; c.normalColor = c.highlightedColor = c.selectedColor = Color.white; c.pressedColor = new Color(.88f, .88f, .88f); c.disabledColor = new Color(.72f, .72f, .72f, .75f); b.colors = c; Press(t.gameObject, t); return i; }
    private static void RoundButton(RectTransform parent, string n, string s) { var t = UChild(parent, n); Full(t); Btn(t, s); Press(t.gameObject, parent); }
    private static void Press(GameObject g, Transform target) => Ref(Ensure<UIPressEffect>(g), "_Target", target);
    private static TMP_Text Badge(RectTransform p, string n, float x, float y, float w, float h, string text, float size) { var t = UChild(p, n); Place(t, .5f, .5f, .5f, .5f, x, y, w, h); Pill(t, "badge"); return Txt(t, "Chu", text, size, Color.white, 0, 1, w - 8, h); }
    private static TextMeshProUGUI Txt(Transform p, string n, string text, float size, Color c, float x, float y, float w, float h, TextAlignmentOptions al = TextAlignmentOptions.Capline, Material mat = null, string key = null)
    {
        var r = UChild(p, n); var t = Ensure<TextMeshProUGUI>(r.gameObject); t.text = text; Restyle(r, size, c, x, y, w, h); t.alignment = al; if (mat != null) { t.font = _titleFont; t.fontSharedMaterial = mat; } if (key != null) Key(t, key, text); return t;
    }
    private static TextMeshProUGUI Restyle(Transform r, float size, Color c, float x, float y, float w, float h)
    {
        var t = r.GetComponent<TextMeshProUGUI>(); t.font = _uiFont; t.fontSharedMaterial = _uiFont.material; t.fontStyle = FontStyles.Normal; t.enableAutoSizing = false; t.fontSize = size; t.color = c; t.enableVertexGradient = false; t.alignment = TextAlignmentOptions.Capline; t.enableWordWrapping = true; t.overflowMode = TextOverflowModes.Overflow; t.margin = Vector4.zero; t.raycastTarget = false; t.characterSpacing = 0; t.lineSpacing = 0; Place((RectTransform)r, .5f, .5f, .5f, .5f, x, y, w, h); return t;
    }
    private static void Key(TMP_Text t, string key, string text) { t.text = text; Ref(Ensure<LocalizedText>(t.gameObject), "_Key", key, "_Text", t); }
    private static void Row(RectTransform t, int pad, float gap) { var l = Ensure<HorizontalLayoutGroup>(t.gameObject); l.padding = new RectOffset(pad, pad, 0, 0); l.spacing = gap; l.childAlignment = TextAnchor.MiddleCenter; l.childControlWidth = l.childControlHeight = true; l.childForceExpandWidth = l.childForceExpandHeight = false; }

    private static void Ref(UnityEngine.Object c, params object[] kv)
    {
        var so = new SerializedObject(c); for (int i = 0; i < kv.Length; i += 2) { var p = so.FindProperty((string)kv[i]); if (p == null) { Debug.LogError("[UI] " + c.GetType().Name + " khong co " + kv[i]); continue; } UPut(p, kv[i + 1]); }
        so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(c);
    }
    private static void UPut(SerializedProperty p, object v)
    {
        if (p.isArray && p.propertyType != SerializedPropertyType.String) { var l = (IList)v; p.arraySize = l.Count; for (int i = 0; i < l.Count; i++) UPut(p.GetArrayElementAtIndex(i), l[i]); return; }
        switch (v) { case null: p.objectReferenceValue = null; break; case bool b: p.boolValue = b; break; case int n: p.intValue = n; break; case float f: p.floatValue = f; break; case string s: p.stringValue = s; break; case Color c: p.colorValue = c; break; case Vector2 w: p.vector2Value = w; break; case Rect r: p.rectValue = r; break; case UnityEngine.Object o: p.objectReferenceValue = o; break; default: Debug.LogError("[UI] chua ho tro " + v.GetType()); break; }
    }
}
#endif
