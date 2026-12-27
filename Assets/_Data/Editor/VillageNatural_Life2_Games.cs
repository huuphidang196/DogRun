// Đời sống trong làng, phần trò chơi: khung chung và sân chơi của tạt lon, đá bóng, nhảy dây, thả diều, ô ăn quan.
// Toạ độ lấy theo hình nền (gốc ở giữa hình). Điểm để được một, hai, ba sao nằm ở ô _StarScores của từng trò.
#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private static RectTransform _gm;      // sân chơi đang dựng

    private static T LfGame<T>(RectTransform root, string name, string id, string key, string title, string how, string back, float w, float h, Vector3Int stars) where T : UIMiniGame
    {
        var r = UChild(root, name); Full(r); var p = UChild(r, "Bang"); Full(p); var dim = LfBox(p, "Nen_Toi", 0, 0, 6000, 4000); UFlat(dim, new Color(.10f, .06f, .02f, .82f), true); var k = LfBox(p, "Khung", 0, 0, 0, 0); Ensure<UIPopIn>(k.gameObject);
        var bo = LfBox(k, "Vien", 0, 0, w + 28, h + 28); var bi = Ensure<Image>(bo.gameObject); bi.sprite = _round; bi.type = Image.Type.Sliced; bi.pixelsPerUnitMultiplier = 1.6f; bi.color = Hex("8A4A1C"); bi.raycastTarget = true; var st = LfBox(k, "San_Choi", 0, 0, w, h); Ensure<RectMask2D>(st.gameObject); if (back != null) { var bg = LfBox(st, "Nen", 0, 0, w, h); LfPic(bg, LfSpr(back), false); } _gm = st;

        var sc = LfBox(k, "Diem", -w * .5f + 150, h * .5f - 62, 230, 80); Pill(sc, "pill_green"); LfIcon(sc, "Hinh", "ui_sao", -70, 2, 66, 66); var tx = LfTxt(sc, "Chu", "0", 46, 26, LF_GREEN, 32, 1, 130, 66); var inf = LfBox(k, "Dong_Bao", 0, h * .5f - 62, 620, 76); Pill(inf, "pill_cream"); var ti = LfTxt(inf, "Chu", "", 34, 20, BROWN, 0, 1, 580, 62);

        // cách chơi
        var g = LfBox(k, "Cach_Choi", 0, 0, 0, 0); var gb = LfBox(g, "Khung_Go", 0, -20, 1000, 600); Sliced(gb, "board_lotus", 1.4f, true); Sign(g, "Bien_Hieu", 0, 254, 640, title, "game." + key + ".title", 60); var gt = g.Find("Bien_Hieu/Chu").GetComponent<TMP_Text>(); gt.enableAutoSizing = true; gt.fontSizeMax = 60; gt.fontSizeMin = 30; LfTxt(g, "Loi", how, 38, 24, BROWN, 0, 40, 820, 230, TextAlignmentOptions.Center, "game." + key + ".how"); LfTxt(g, "Thuong_Doi", "Buổi chiều: thưởng gấp đôi", 28, 18, LF_NOTE, 0, -112, 700, 46, TextAlignmentOptions.Center, "game.double"); var go = StButton(g, "Nut_Choi", 0, -210, 360, "btn_green", "Chơi", "game.start");

        // kết quả
        var e = LfBox(k, "Ket_Qua", 0, 0, 0, 0); var eb = LfBox(e, "Khung_Go", 0, -20, 960, 620); Sliced(eb, "board_lotus", 1.4f, true); var ss = LfStars(e, 0, 150, 176, 220); var rt = LfTxt(e, "Loi", "", 40, 24, BROWN, 0, 14, 800, 70); var mo = LfBox(e, "Tien", 0, -82, 300, 84); Pill(mo, "pill_green"); LfIcon(mo, "Hinh", "ic_dong_xu", -90, 2, 70, 70); var mt = LfTxt(mo, "Chu", "+0", 44, 26, LF_GREEN, 34, 1, 180, 66); var ag = StButton(e, "Nut_Choi_Lai", 210, -212, 340, "btn_green", "Chơi lại", "game.again"); var ex = StButton(e, "Nut_Thoi", -210, -212, 300, "btn_orange", "Thôi", "game.exit"); e.gameObject.SetActive(false);

        var c = r.gameObject.AddComponent<T>(); Ref(c, "_Panel", p.gameObject, "_Id", id, "_Stage", st, "_TextScore", tx, "_TextInfo", ti, "_ButtonClose", LfClose(k, w * .5f - 40, h * .5f - 44), "_Intro", g.gameObject, "_ButtonStart", go, "_Result", e.gameObject, "_Stars", ss, "_StarOn", LfSpr("ui_sao"), "_StarOff", LfSpr("ui_sao_trong"), "_TextResult", rt, "_TextMoney", mt, "_ButtonAgain", ag, "_ButtonExit", ex); StSet(c, "_StarScores", stars); p.gameObject.SetActive(false); return c;
    }

    private static Image LfActorUi(string name, Sprite s, float x, float y, float h, bool flip = false) { var t = LfBox(_gm, name, x, y, h * 1.2f, h); t.pivot = new Vector2(.5f, 0); t.anchoredPosition = new Vector2(x, y); var i = LfPic(t, s); if (flip) t.localScale = new Vector3(-1, 1, 1); return i; }
    private static Image LfShade(string name, float x, float y, float w) { var t = LfBox(_gm, name, x, y, w, w * .28f); var i = LfPic(t, _shadow, false); i.color = new Color(1, 1, 1, .5f); return i; }
    private static List<Object> LfList(string n, int from, int to) { var l = new List<Object>(); for (int i = from; i <= to; i++) l.Add(LfSpr(n + "_" + i)); return l; }

    private static void LfGames(RectTransform root)
    {
        var games = new List<Object>(); var boy = LfBoy(); const string HERO = "Assets/_Data/Sprites/4.Village_Asset_04/Player04/";

        // ================================================================= tạt lon ở sân đình
        {
            var c = LfGame<UICanGame>(root, "Tro_Tat_Lon", "tat_lon", "can", "TẠT LON", "Bấm Ném khi kim nằm trong vùng xanh.", "Nen_San_Dinh", 1440, 960, new Vector3Int(8, 16, 24)); LfShade("Bong", -560, -226, 200); var b = LfActorUi("Ti", boy, -560, -236, 330); var line = LfBox(_gm, "Vach_Phan", -440, -250, 12, 90); UFlat(line, new Color(1, 1, 1, .85f), false); line.localRotation = Quaternion.Euler(0, 0, -14);
            var bar = LfBox(_gm, "Thanh_Luc", 0, -392, 656, 50); Pill(bar, "slider_groove"); var zone = LfBox(bar, "Vung_Xanh", 0, 0, 90, 34); var zi = Ensure<Image>(zone.gameObject); zi.sprite = _round; zi.type = Image.Type.Sliced; zi.pixelsPerUnitMultiplier = 3.4f; zi.color = Hex("6CCB3C"); zi.raycastTarget = false; var pin = LfBox(bar, "Kim", 0, 46, 58, 58); StPic(pin, "mark_arrow"); var go = StButton(_gm, "Nut_Nem", 540, -376, 280, "btn_orange", "Ném!", "game.can.do");
            var shots = new List<Object>(); foreach (var s in SheetSprites(HERO + "Player_04_Throw.png")) shots.Add(s); Ref(c, "_ButtonThrow", go, "_Boy", b, "_BoyIdle", boy, "_BoyThrow", shots, "_CanSprite", LfSpr("lon_dung"), "_SlipperSprite", UI("ic_slipper"), "_DustSprite", LfSpr("lon_bui"), "_PowerPointer", pin, "_PowerZone", zone, "_PowerWidth", 620f); games.Add(c);
        }
        // ================================================================= đá bóng, Tèo bắt gôn
        {
            var c = LfGame<UIFootballGame>(root, "Tro_Da_Bong", "da_bong", "ball", "ĐÁ BÓNG", "Bấm Sút khi Tèo đứng xa vòng ngắm.", "Nen_San_Bong", 1440, 960, new Vector3Int(1, 3, 5)); var aim = LfIcon(_gm, "Vong_Ngam", "ic_vong_ngam", 0, 90, 104, 104); var kp = LfActorUi("Teo", LfSpr("thu_mon_0"), 0, -46, 230); var ball = LfIcon(_gm, "Bong", "ic_bong_da", 0, -262, 104, 104); var go = StButton(_gm, "Nut_Sut", 520, -376, 300, "btn_orange", "Sút!", "game.ball.do");
            Ref(c, "_ButtonShoot", go, "_Aim", aim.rectTransform, "_Ball", ball.rectTransform, "_Keeper", kp, "_KeeperFrames", LfList("thu_mon", 0, 5), "_KeeperHeight", 230f, "_KeeperY", -46f, "_BallHome", new Vector2(0, -262)); games.Add(c);
        }
        // ================================================================= nhảy dây dưới gốc đa
        {
            var c = LfGame<UIRopeGame>(root, "Tro_Nhay_Day", "nhay_day", "rope", "NHẢY DÂY", "Bấm Nhảy lúc dây sắp quét xuống chân.", "Nen_Goc_Da", 1440, 960, new Vector3Int(10, 25, 45));
            UIRope Rope(string name) { var t = LfBox(_gm, name, 0, -196, 10, 10); var q = t.gameObject.AddComponent<UIRope>(); q.raycastTarget = false; q.color = Hex("B9813F"); Ref(q, "_From", new Vector2(-392, 0), "_To", new Vector2(392, 0), "_Up", 300f, "_Down", 128f, "_HandUp", 46f, "_Width", 11f); return q; }
            LfShade("Bong_Trai", -480, -334, 190); LfShade("Bong_Phai", 480, -334, 190); var back = Rope("Day_Sau"); var le = LfActorUi("Ban_Trai", LfSpr("nhay_nu_0"), -480, -344, 320); var ri = LfActorUi("Ban_Phai", LfSpr("nhay_nam_0"), 480, -344, 320); var sh = LfShade("Bong_Ti", 0, -330, 190); var b = LfActorUi("Ti", boy, 0, -340, 320); var front = Rope("Day_Truoc"); var go = StButton(_gm, "Nut_Nhay", 0, -424, 320, "btn_orange", "Nhảy!", "game.rope.do"); ((RectTransform)go.transform).sizeDelta = new Vector2(320, 84);
            Ref(c, "_ButtonJump", go, "_Boy", b.rectTransform, "_BoyShadow", sh.rectTransform, "_Left", le, "_Right", ri, "_LeftFrames", LfList("nhay_nu", 0, 3), "_RightFrames", LfList("nhay_nam", 0, 3), "_RopeBack", back, "_RopeFront", front); games.Add(c);
        }
        // ================================================================= thả diều
        {
            var c = LfGame<UIKiteGame>(root, "Tro_Tha_Dieu", "tha_dieu", "kite", "THẢ DIỀU", "Giữ bên trái hoặc bên phải để lái diều.", null, 1440, 960, new Vector3Int(80, 160, 240)); var sky = UChild(_gm, "Nen_Troi"); Place(sky, .5f, 0, .5f, 0, 0, 0, 1440, 2160); LfPic(sky, LfSpr("Nen_Troi"), false);
            var st = LfBox(_gm, "Day_Dieu", 0, 0, 10, 10); var rope = st.gameObject.AddComponent<UIRope>(); rope.raycastTarget = false; rope.color = new Color(1, 1, 1, .9f); Ref(rope, "_Up", 200f, "_Down", 260f, "_HandUp", 0f, "_Width", 4f); var kite = LfIcon(_gm, "Dieu", "dieu_to", 0, -250, 170, 190);
            UIHoldArea Side(string name, float x) { var t = LfBox(_gm, name, x, 0, 720, 960); UFlat(t, new Color(0, 0, 0, 0), true); return t.gameObject.AddComponent<UIHoldArea>(); } var hl = Side("Giu_Trai", -360); var hr = Side("Giu_Phai", 360); var gl = LfIcon(_gm, "Hinh_Trai", "mui_ten_trai", -600, -370, 130, 110); gl.color = new Color(1, 1, 1, .8f); var gr = LfIcon(_gm, "Hinh_Phai", "mui_ten_phai", 600, -370, 130, 110); gr.color = new Color(1, 1, 1, .8f);
            var bx = LfBox(_gm, "O_Day_Cang", 0, -430, 560, 64); Pill(bx, "pill_cream"); LfTxt(bx, "Chu", "Dây căng", 27, 16, LF_NOTE, -186, 1, 140, 44, TextAlignmentOptions.Center, "fish.strain"); var fill = LfBar(bx, "Thanh", 74, 0, 300, 22, out var fi); var wb = LfBox(_gm, "O_Gio", 590, 300, 150, 100); Sliced(wb, "sq_cream", 2f, false); var wind = LfIcon(wb, "Gio", "dieu_gio", 0, 0, 116, 78);
            Ref(c, "_Sky", sky, "_Kite", kite.rectTransform, "_String", rope, "_HoldLeft", hl, "_HoldRight", hr, "_StrainFill", fill, "_StrainImage", fi, "_StrainWidth", 300f, "_WindArrow", wind.rectTransform, "_BirdSprite", LfSpr("dieu_en"), "_CloudSprite", LfSpr("dieu_giong"), "_PoleSprite", LfSpr("dieu_cot"), "_RingSprite", LfSpr("dieu_vong")); StSet(c, "_StrainColor", LfGrad("5DBB3A", "F5B62E", "E5482E")); games.Add(c);
        }
        // ================================================================= ô ăn quan với ông Năm
        {
            var c = LfGame<UIMandarinGame>(root, "Tro_O_An_Quan", "o_an_quan", "quan", "Ô ĂN QUAN", "Chọn một ô bên mình rồi chọn hướng rải.", "Nen_O_An_Quan", 1536, 1000, new Vector3Int(1, 2, 3)); ((RectTransform)_gm.Find("Nen")).sizeDelta = new Vector2(1536, 1024);
            var pits = new List<Vector2>(); pits.Add(new Vector2(-600, -30)); for (int i = 0; i < 5; i++) pits.Add(new Vector2(-400 + i * 200, -123)); pits.Add(new Vector2(600, -30)); for (int i = 0; i < 5; i++) pits.Add(new Vector2(400 - i * 200, 66));
            var btns = new List<Object>(); for (int i = 1; i <= 5; i++) { var t = LfBox(_gm, "O_Dan_" + i, pits[i].x, pits[i].y, 186, 178); UFlat(t, new Color(1, 1, 1, 0), true); var b = Ensure<Button>(t.gameObject); b.transition = Selectable.Transition.None; btns.Add(b); } var sel = LfBox(_gm, "O_Dang_Chon", 0, 0, 214, 204); var si = Ensure<Image>(sel.gameObject); si.sprite = _round; si.type = Image.Type.Sliced; si.pixelsPerUnitMultiplier = 1.8f; si.color = new Color(1, .9f, .3f, .38f); si.raycastTarget = false; si.enabled = false;
            Button Way(string name, string sprite) { var t = LfBox(_gm, name, 0, 0, 132, 100); LfPic(t, LfSpr(sprite), true, true); var b = Ensure<Button>(t.gameObject); b.targetGraphic = t.GetComponent<Image>(); return b; } var al = Way("Rai_Trai", "mui_ten_trai"); var ar = Way("Rai_Phai", "mui_ten_phai");
            var rv = LfBox(_gm, "Ong_Nam", 0, 262, 420, 104); Sliced(rv, "sq_cream", 1.8f, false); var rf = LfBox(rv, "Hinh", -150, 4, 100, 100); StPic(rf, "por_nam").preserveAspect = true; LfTxt(rv, "Ten", "Ông Năm", 30, 18, BROWN, 6, 1, 190, 50, TextAlignmentOptions.Center, "npc.nam"); var rt = LfTxt(rv, "Diem", "0", 46, 26, LF_TITLE, 152, 1, 90, 64); var stones = new List<Object> { LfSpr("soi_0"), LfSpr("soi_1"), LfSpr("soi_2") };
            Ref(c, "_PitPoints", pits, "_PitButtons", btns, "_StoneSprites", stones, "_QuanSprite", LfSpr("quan"), "_Font", _titleFont, "_ArrowLeft", al, "_ArrowRight", ar, "_Select", si, "_TextRival", rt); games.Add(c);
        }
        Ref(Object.FindObjectOfType<MiniGameHub>(true), "_Games", games);
    }
}
#endif
