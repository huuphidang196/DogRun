// Bản hoàn chỉnh, phần 3: các bảng và thanh thông tin của cốt truyện, dùng chung bộ hình với cửa hàng và Cài đặt.
#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private static void StUi()
    {
        var ui = GameObject.Find("Canvas").transform.Find("UI_Overall"); var safe = (RectTransform)ui.Find("Vung_An_Toan"); var center = (RectTransform)ui.Find("UI_Center_Manager"); var top = safe.Find("UI_Top_Manager");
        foreach (var n in new[] { "Muc_Tieu", "The_Chi_Dan", "Mui_Ten_Chi_Duong" }) { var o = safe.Find(n); if (o != null) Object.DestroyImmediate(o.gameObject); } var old = center.Find("UI_Story"); if (old != null) Object.DestroyImmediate(old.gameObject);
        var root = UChild(center, "UI_Story"); Full(root); root.SetAsLastSibling();

        StObjective(safe); StAreaCard(safe); StArrow(safe);
        var guide = StGuidePanel(root); var dialog = StDialogPanel(root); var win = StWinPanel(root); var over = StOverPanel(root); var end = StEndPanel(root);
        Ref(Object.FindObjectOfType<MissionManager>(), "_DialogPanel", dialog, "_CompletePanel", win, "_EndingPanel", end); Ref(Object.FindObjectOfType<GameFlowManager>(), "_GameOverPanel", over); Ref(Object.FindObjectOfType<AreaGuideManager>(), "_Panel", guide, "_Card", safe.Find("The_Chi_Dan").GetComponent<UIAreaCard>());

        // đang mở bảng nào thì ẩn các nút và joystick cho gọn
        var hud = ui.GetComponent<UIHudVisibility>(); var so = new SerializedObject(hud); var l = so.FindProperty("_Panels"); var keep = new List<Object>(); for (int i = 0; i < l.arraySize; i++) { var o = l.GetArrayElementAtIndex(i).objectReferenceValue; if (o != null) keep.Add(o); } foreach (Transform t in root) keep.Add(t.Find("Bang").gameObject); Ref(hud, "_Panels", keep);

        // nút Trang chủ trong Cài đặt giờ dùng được
        var set = center.Find("UI_Setting"); var home = set.Find("Bang_Cai_Dat/Nut_Trang_Chu"); var hb = home.GetComponent<Button>(); hb.interactable = true; var hi = home.GetComponent<Image>(); hi.sprite = UI("btn_orange"); home.GetComponent<CanvasGroup>().alpha = 1; EditorUtility.SetDirty(hi); Ref(set.GetComponent<UISettingManager>(), "_ButtonHome", hb);
        foreach (var t in home.GetComponentsInChildren<TextMeshProUGUI>(true)) { t.font = _titleFont; t.fontSharedMaterial = _matButton; EditorUtility.SetDirty(t); }
    }

    // ================================================================= thanh thông tin
    private static void StObjective(RectTransform safe)
    {
        var r = UChild(safe, "Muc_Tieu"); Place(r, 0, 1, 0, 1, 34, -146, 560, 88); Pill(r, "pill_cream"); var g = Ensure<CanvasGroup>(r.gameObject); g.blocksRaycasts = false; g.alpha = 0;
        var ic = StIcon(r, "Hinh", "it_ball", 0, 0, 70, 70); Place(ic.rectTransform, 0, .5f, .5f, .5f, 52, 1, 70, 70); var t = Txt(r, "Chu", "", 27, BROWN, 0, 0, 350, 70, TextAlignmentOptions.Left); Place(t.rectTransform, 0, .5f, 0, .5f, 96, 1, 352, 74); t.enableAutoSizing = true; t.fontSizeMax = 27; t.fontSizeMin = 18; t.lineSpacing = -26;
        var d = Txt(r, "Khoang_Cach", "", 30, Hex("C2571A"), 0, 0, 96, 60, TextAlignmentOptions.CaplineRight); Place(d.rectTransform, 1, .5f, 1, .5f, -26, 1, 92, 60); Ref(r.gameObject.AddComponent<UIObjectiveHud>(), "_Group", g, "_Icon", ic, "_TextObjective", t, "_TextDistance", d);
    }

    private static void StAreaCard(RectTransform safe)
    {
        var r = UChild(safe, "The_Chi_Dan"); Place(r, .5f, 1, .5f, 1, 0, -236, 620, 100); Pill(r, "pill_green"); var g = Ensure<CanvasGroup>(r.gameObject); g.blocksRaycasts = false; g.alpha = 0; var ic = StIcon(r, "Hinh", "sign_fish", 0, 0, 104, 104); Place(ic.rectTransform, 0, .5f, .5f, .5f, 66, 10, 108, 108);
        var t = Txt(r, "Chu", "", 34, Hex("2C5A12"), 0, 0, 380, 80); Place(t.rectTransform, .5f, .5f, .5f, .5f, 14, 1, 372, 76); t.enableAutoSizing = true; t.fontSizeMax = 34; t.fontSizeMin = 20; var a = UChild(r, "Mui_Ten"); Place(a, 1, .5f, .5f, .5f, -60, 1, 66, 66); var ai = StIcon(a, "Hinh", "mark_arrow", 0, 0, 66, 66); ai.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        Ref(r.gameObject.AddComponent<UIAreaCard>(), "_Root", r, "_Group", g, "_Icon", ic, "_Text", t, "_Arrow", a);
    }

    private const float ST_ARROW_GAP = 104f;      // vòng tròn 59 px và mũi tên thò ra ngoài
    private static void StArrow(RectTransform safe)
    {
        var r = UChild(safe, "Mui_Ten_Chi_Duong"); Full(r); var g = Ensure<CanvasGroup>(r.gameObject); g.blocksRaycasts = false; g.interactable = false; g.alpha = 0; var a = UChild(r, "Vong"); Place(a, .5f, .5f, .5f, .5f, 0, 0, 118, 118); var p = UChild(a, "Huong"); Place(p, .5f, .5f, .5f, .5f, 0, 0, 10, 10); var pi = StIcon(p, "Hinh", "mark_arrow", 82, 0, 64, 64); pi.rectTransform.localRotation = Quaternion.Euler(0, 0, 90);
        var bg = UChild(a, "Nen"); Full(bg); Pic(bg, "knob", false); var ic = StIcon(a, "Mon_Do", "it_ball", 0, 2, 76, 76); var avoid = new List<Object> { safe.Find("Muc_Tieu"), safe.Find("The_Chi_Dan"), safe.Find("Dong_Nhac"), safe.parent.Find("Fixed Joystick") }; void Add(Transform c) { if (!(c is RectTransform q)) return; if (q.rect.width > 700) foreach (Transform k in q) Add(k); else avoid.Add(q); } Add(safe.Find("UI_Bottom_Manager")); avoid.RemoveAll(x => x == null); var arrow = r.gameObject.AddComponent<UITargetArrow>(); StSet(arrow, "_AvoidGap", ST_ARROW_GAP); Ref(arrow, "_Arrow", a, "_Pointer", p, "_Icon", ic, "_Group", g, "_Avoids", avoid);
    }

    // ================================================================= khung chung của các bảng
    private static RectTransform StPanel(RectTransform root, string name, float w, float h, string title, string key, float titleSize)
    {
        var r = UChild(root, name); Place(r, .5f, .5f, .5f, .5f, 0, 0, 0, 0); var p = UChild(r, "Bang"); Place(p, .5f, .5f, .5f, .5f, 0, 0, 0, 0); var dim = UChild(p, "Nen_Toi"); Place(dim, .5f, .5f, .5f, .5f, 0, 0, 6000, 4000); UFlat(dim, DIM, true);
        var pop = UChild(p, "Khung"); Place(pop, .5f, .5f, .5f, .5f, 0, 0, 0, 0); Ensure<UIPopIn>(pop.gameObject); var bo = UChild(pop, "Khung_Go"); Place(bo, .5f, .5f, .5f, .5f, 0, -30, w, h); Sliced(bo, "board_lotus", 1.25f, true); if (title != null) Sign(pop, "Bien_Hieu", 0, h * .5f - 34, titleSize, title, key, 70); var tt = title != null ? pop.Find("Bien_Hieu/Chu").GetComponent<TMP_Text>() : null; if (tt != null) { tt.enableAutoSizing = true; tt.fontSizeMax = 70; tt.fontSizeMin = 34; tt.enableWordWrapping = false; }
        return pop;
    }

    // tranh bo góc, viền nâu
    private static Image StPicture(RectTransform p, string name, string sprite, float x, float y, float w, float h)
    {
        var f = UChild(p, name); Place(f, .5f, .5f, .5f, .5f, x, y, w + 18, h + 18); var fi = Ensure<Image>(f.gameObject); fi.sprite = _round; fi.type = Image.Type.Sliced; fi.pixelsPerUnitMultiplier = 2f; fi.color = Hex("8A4A1C"); fi.raycastTarget = false;
        var m = UChild(f, "Mat_Na"); Place(m, .5f, .5f, .5f, .5f, 0, 0, w, h); var mi = Ensure<Image>(m.gameObject); mi.sprite = _round; mi.type = Image.Type.Sliced; mi.pixelsPerUnitMultiplier = 2.3f; mi.color = Color.white; mi.raycastTarget = false; Ensure<Mask>(m.gameObject).showMaskGraphic = false; var im = UChild(m, "Tranh"); Full(im); return StPic(im, sprite);
    }

    private static Button StButton(RectTransform p, string name, float x, float y, float w, string sprite, string text, string key) { var b = Big(p, name, x, sprite, null, text, key); Place((RectTransform)b.transform, .5f, .5f, .5f, .5f, x, y, w, 112); b.GetComponent<Image>().pixelsPerUnitMultiplier = UI(sprite).rect.height / 112f; var t = b.transform.Find("Chu").GetComponent<TMP_Text>(); t.fontSizeMax = 46; t.rectTransform.sizeDelta = new Vector2(w - 46, 80); return b; }

    // ================================================================= hướng dẫn
    private static UIGuidePanel StGuidePanel(RectTransform root)
    {
        var p = StPanel(root, "Huong_Dan", 1600, 860, "CÁCH CHƠI", "", 760); Object.DestroyImmediate(p.Find("Bien_Hieu/Chu").GetComponent<LocalizedText>()); var pic = StPicture(p, "Khung_Tranh", "guide_move", -352, -2, 704, 440); var rows = new List<Object>(); var texts = new List<Object>();
        for (int i = 0; i < 3; i++) { var r = UChild(p, "Dong_" + i); Place(r, .5f, .5f, .5f, .5f, 396, 146 - i * 142, 620, 130); Icon(r, "Dau", "tick", -270, 0, 62, 62); var t = Txt(r, "Chu", "", 36, BROWN, 0, 0, 520, 128, TextAlignmentOptions.Left); t.rectTransform.anchoredPosition = new Vector2(40, 0); t.enableAutoSizing = true; t.fontSizeMax = 36; t.fontSizeMin = 24; t.lineSpacing = -18; rows.Add(r.gameObject); texts.Add(t); }
        var b = StButton(p, "Nut_Tiep", 396, -322, 380, "btn_green", "Đã hiểu", null); var pg = Txt(p, "So_Trang", "", 36, Hex("9A4A12"), -352, -300, 200, 60); var c = root.Find("Huong_Dan").gameObject.AddComponent<UIGuidePanel>();
        Ref(c, "_Panel", root.Find("Huong_Dan/Bang").gameObject, "_ImagePicture", pic, "_TextTitle", p.Find("Bien_Hieu/Chu").GetComponent<TMP_Text>(), "_TextLines", texts, "_LineRows", rows, "_ButtonNext", b, "_TextButton", b.transform.Find("Chu").GetComponent<TMP_Text>(), "_TextPage", pg); root.Find("Huong_Dan/Bang").gameObject.SetActive(false); return c;
    }

    // ================================================================= hội thoại
    private static UIDialogPanel StDialogPanel(RectTransform root)
    {
        var r = UChild(root, "Hoi_Thoai"); Full(r); var p = UChild(r, "Bang"); Full(p); var dim = UChild(p, "Nen_Toi"); Place(dim, .5f, .5f, .5f, .5f, 0, 0, 6000, 4000); UFlat(dim, new Color(.13f, .07f, .02f, .34f), false);
        Image Face(string n, float x, bool flip) { var k = UChild(p, n); Place(k, .5f, 0, .5f, 0, x, 282, 440, 464); k.localScale = new Vector3(flip ? -1 : 1, 1, 1); var f = UChild(k, "Hinh"); Full(f); f.pivot = new Vector2(.5f, 0); var i = StPic(f, "por_ti"); i.preserveAspect = true; i.enabled = false; i.sprite = null; return i; }
        var le = Face("Nguoi_Trai", -560, false); var ri = Face("Nguoi_Phai", 560, true); var bo = UChild(p, "Khung_Chu"); Place(bo, .5f, 0, .5f, .5f, 0, 178, 1640, 300); Sliced(bo, "board", 1.45f, false);
        var nb = UChild(p, "Ten"); Place(nb, .5f, 0, .5f, .5f, -470, 330, 370, 84); Pill(nb, "btn_orange"); var nt = Txt(nb, "Chu", "", 42, Color.white, 0, 3, 330, 64, TextAlignmentOptions.Capline, _matButton); nt.enableAutoSizing = true; nt.fontSizeMax = 42; nt.fontSizeMin = 26;
        var tx = Txt(p, "Loi", "", 42, BROWN, 0, 0, 1380, 190, TextAlignmentOptions.Left); Place(tx.rectTransform, .5f, 0, .5f, .5f, 0, 172, 1400, 190); tx.enableAutoSizing = true; tx.fontSizeMax = 42; tx.fontSizeMin = 28; tx.lineSpacing = -10;
        var nx = UChild(p, "Dau_Tiep"); Place(nx, .5f, 0, .5f, .5f, 712, 92, 62, 62); StPic(nx, "mark_arrow"); var fl = Ensure<UIFloat>(nx.gameObject); Ref(fl, "_Rect", nx, "_Move", new Vector2(0, 7), "_MoveSpeed", new Vector2(1, 6)); var hit = UChild(p, "Cham_De_Tiep"); Full(hit); UFlat(hit, new Color(0, 0, 0, 0), true); var bt = Ensure<Button>(hit.gameObject); bt.transition = Selectable.Transition.None;
        var c = r.gameObject.AddComponent<UIDialogPanel>(); Ref(c, "_Panel", p.gameObject, "_ImageLeft", le, "_ImageRight", ri, "_NameBox", nb, "_TextName", nt, "_TextContent", tx, "_ButtonNext", bt, "_NextMark", nx.gameObject); p.gameObject.SetActive(false); return c;
    }

    // ================================================================= hoàn thành nhiệm vụ
    private static UIMissionCompletePanel StWinPanel(RectTransform root)
    {
        var p = StPanel(root, "Xong_Nhiem_Vu", 1560, 850, "XONG NHIỆM VỤ!", "win.title", 820); StPicture(p, "Khung_Tranh", "Panel_Win", -350, -14, 690, 459); var it = StIcon(p, "Mon_Do", "it_ball", 396, 176, 150, 150); var tt = Txt(p, "Ten_Mon", "", 42, BROWN, 396, 74, 600, 60); tt.enableAutoSizing = true; tt.fontSizeMax = 42; tt.fontSizeMin = 26; Section(p, "Nen_Thuong", 396, -70, 580, 190); Txt(p, "Tieu_De_Thuong", "Phần thưởng", 32, Hex("9A4A12"), 396, 0, 400, 50, TextAlignmentOptions.Capline, null, "win.reward");
        RectTransform Row(string n, string icon, float x, out TextMeshProUGUI t) { var r = UChild(p, n); Place(r, .5f, .5f, .5f, .5f, 396 + x, -92, 180, 90); Icon(r, "Hinh", icon, -48, 0, 78, 78); t = Txt(r, "Chu", "+1", 38, Hex("2C6414"), 42, 1, 110, 60); t.enableAutoSizing = true; t.fontSizeMax = 38; t.fontSizeMin = 24; return r; }
        Row("Tien", "ic_money", -180, out var tm); var rs = Row("Dep", "ic_slipper", 10, out var ts); var rb = Row("Chuoi", "ic_banana", 186, out var tb); var pr = Txt(p, "Tien_Do", "", 32, Hex("8A5226"), 396, -196, 560, 50); var b = StButton(p, "Nut_Tiep_Tuc", 396, -306, 400, "btn_green", "Tiếp tục", "win.next");
        var c = root.Find("Xong_Nhiem_Vu").gameObject.AddComponent<UIMissionCompletePanel>(); Ref(c, "_Panel", root.Find("Xong_Nhiem_Vu/Bang").gameObject, "_ImageItem", it, "_TextItem", tt, "_TextMoney", tm, "_RowSlipper", rs.gameObject, "_TextSlipper", ts, "_RowBanana", rb.gameObject, "_TextBanana", tb, "_TextProgress", pr, "_ButtonContinue", b); root.Find("Xong_Nhiem_Vu/Bang").gameObject.SetActive(false); return c;
    }

    // ================================================================= End Game: đi tiêm phòng dại
    private static UIGameOverPanel StOverPanel(RectTransform root)
    {
        var p = StPanel(root, "End_Game", 1600, 870, "BỊ CHÓ CẮN RỒI!", "over.title", 880); StPicture(p, "Khung_Tranh", "Panel_GameOver", -362, 22, 690, 459); var t = Txt(p, "Loi", "", 38, BROWN, 396, 172, 620, 130, TextAlignmentOptions.Center); t.enableAutoSizing = true; t.fontSizeMax = 38; t.fontSizeMin = 24; t.lineSpacing = -12;
        var fe = UChild(p, "Tien_Tiem"); Place(fe, .5f, .5f, .5f, .5f, 396, 66, 480, 86); Pill(fe, "pill_green"); StIcon(fe, "Hinh", "it_syringe", -186, 2, 78, 78); var ft = Txt(fe, "Chu", "", 36, Hex("2C6414"), 24, 1, 340, 60); ft.enableAutoSizing = true; ft.fontSizeMax = 36; ft.fontSizeMin = 22; Section(p, "Nen_Meo", 396, -108, 640, 218); Icon(p, "Den", "ic_bulb", 396 - 264, -108, 72, 72); var tp = Txt(p, "Meo", "", 30, BROWN, 440, -108, 500, 196, TextAlignmentOptions.Left); tp.enableAutoSizing = true; tp.fontSizeMax = 30; tp.fontSizeMin = 20; tp.lineSpacing = -14;
        var h = StButton(p, "Nut_Trang_Chu", -362, -318, 380, "btn_orange", "Trang chủ", "set.home"); var b = StButton(p, "Nut_Lam_Lai", 396, -318, 420, "btn_green", "Làm lại", "over.continue"); var c = root.Find("End_Game").gameObject.AddComponent<UIGameOverPanel>(); Ref(c, "_Panel", root.Find("End_Game/Bang").gameObject, "_TextBody", t, "_TextFee", ft, "_TextTip", tp, "_ButtonContinue", b, "_ButtonHome", h); root.Find("End_Game/Bang").gameObject.SetActive(false); return c;
    }

    // ================================================================= đoạn kết
    private static UIEndingPanel StEndPanel(RectTransform root)
    {
        var p = StPanel(root, "Doan_Ket", 1560, 960, "HỘI LÀNG", "end.title", 700); StPicture(p, "Khung_Tranh", "Panel_Ending", 0, 66, 960, 540); var t = Txt(p, "Loi", "", 32, BROWN, 0, -276, 1240, 110, TextAlignmentOptions.Center, null, "end.text"); t.enableAutoSizing = true; t.fontSizeMax = 32; t.fontSizeMin = 22; t.lineSpacing = -12;
        var h = StButton(p, "Nut_Trang_Chu", -250, -392, 380, "btn_orange", "Trang chủ", "set.home"); var b = StButton(p, "Nut_Choi_Tiep", 250, -392, 440, "btn_green", "Dạo chơi tiếp", "end.continue"); var c = root.Find("Doan_Ket").gameObject.AddComponent<UIEndingPanel>(); Ref(c, "_Panel", root.Find("Doan_Ket/Bang").gameObject, "_ButtonContinue", b, "_ButtonHome", h); root.Find("Doan_Ket/Bang").gameObject.SetActive(false); return c;
    }
}
#endif
