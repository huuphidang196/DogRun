// Cắt các tờ hình UI (ChatGPT vẽ, để ở ArtSource/UI_Landscape) thành sprite rồi gom vào 2 atlas:
//   UI_Kit.png  : biểu tượng, nút, ô chữ, công tắc, thẻ hàng
//   UI_Shop.png : mái hiên, biển hiệu, khung gỗ, ông chủ quán
// Chỉ cần chạy lại khi thay hình gốc. Tên sprite giữ nguyên nên scene không mất liên kết.
#if UNITY_EDITOR
#pragma warning disable 618
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class VillageNatural
{
    private const string UI_DIR = "Assets/_Data/Sprites/UI/Landscape/", UI_RAW = "ArtSource/UI_Landscape/";
    private static readonly Color32 CREAM = new Color32(255, 243, 217, 255);

    private class UIPiece { public string name; public Img img; public Vector4 border; public int x, y; }

    [MenuItem("Tools/Village Natural/15. Import UI landscape (cat hinh UI)")]
    public static void ImportUIArt()
    {
        var kit = new List<UIPiece>(); var shop = new List<UIPiece>();
        string[][] icons =
        {
            new[] { "money", "clock", "gear", "slipper", "banana", "fish" }, new[] { "hoe", "can", "sickle", "rod", "", "swap" },
            new[] { "rice", "cabbage", "pumpkin", "seed_rice", "seed_cabbage", "seed_pumpkin" }, new[] { "bait", "superrod", "slippers", "music", "sfx", "vibrate" },
            new[] { "home", "restart", "globe", "joystick", "bulb", "save" }
        };
        for (int s = 0; s < 5; s++) { var sheet = Raw("icons" + (s + 1)); for (int i = 0; i < 6; i++) if (icons[s][i] != "") kit.Add(P("ic_" + icons[s][i], Fit(Cell(sheet, 3, 2, i), 228, 228))); }

        var b = Raw("buttons"); string[] bn = { "round_orange", "round_green", "round_blue", "close", "sq_cream", "sq_green" };
        for (int i = 0; i < 6; i++) { int size = i < 3 ? 336 : 200; kit.Add(P(bn[i], Fit(Cell(b, 3, 2, i), size, size), i < 3 || i == 3 ? 0 : 72)); }

        // ô chữ, nút dài: giữ hai đầu, phần giữa rút ngắn vì Unity tự kéo dài (9-slice)
        var r = Raw("bars"); string[] rn = { "pill_cream", "pill_green", "btn_green", "btn_orange", "btn_cream", "btn_grey", "ribbon_orange", "ribbon_green" };
        for (int i = 0; i < 8; i++)
        {
            var c = Cell(r, 2, 4, i); if (i >= 6) { kit.Add(P(rn[i], Fit(c, 440, 130))); continue; }
            c = c.Scale(112f / c.h); kit.Add(new UIPiece { name = rn[i], img = Slim(c, 84, 84, 0, 0, 20, 0), border = new Vector4(84, 0, 84, 0) });
        }

        var k = Raw("controls"); kit.Add(P("toggle_on", Fit(Cell(k, 2, 3, 0), 200, 100))); kit.Add(P("toggle_off", Fit(Cell(k, 2, 3, 1), 200, 100)));
        foreach (int i in new[] { 2, 3 }) { var c = Cell(k, 2, 3, i); c = c.Scale(44f / c.h); kit.Add(new UIPiece { name = i == 2 ? "slider_groove" : "slider_fill", img = Slim(c, 34, 34, 0, 0, 20, 0), border = new Vector4(34, 0, 34, 0) }); }
        kit.Add(P("knob", Fit(Cell(k, 2, 3, 4), 96, 96))); { var c = Cell(k, 2, 3, 5); c = c.Scale(72f / c.h); kit.Add(new UIPiece { name = "badge", img = Slim(c, 34, 34, 0, 0, 16, 0), border = new Vector4(34, 0, 34, 0) }); }

        var d = Raw("cards"); kit.Add(P("card", Fit(Cell(d, 3, 1, 0), 300, 344))); kit.Add(P("card_sel", Fit(Cell(d, 3, 1, 1), 300, 344))); kit.Add(P("bubble", Fit(Cell(d, 3, 1, 2), 430, 330)));
        var x = Raw("extras"); kit.Add(P("tick", Fit(Cell(x, 3, 2, 0), 128, 128))); kit.Add(P("ic_wateringcan", Fit(Cell(x, 3, 2, 1), 228, 228))); kit.Add(P("card_ring", CardRing(272, 344, 51)));

        shop.Add(P("awning", Fit(LongAwning(Raw("awning").Trim(), 8), 2016, 400))); shop.Add(P("keeper", Fit(Raw("keeper").Trim(), 520, 730))); shop.Add(P("sign", Fit(Raw("sign").Trim(), 930, 300)));
        { var c = FillHole(Raw("board")).Trim().Scale(.8f); shop.Add(new UIPiece { name = "board_lotus", img = Slim(c, 286, 286, 150, 190, 24, 24), border = new Vector4(286, 190, 286, 150) }); }
        { var c = FillHole(Raw("board2")).Trim().Scale(.9f); shop.Add(new UIPiece { name = "board", img = Slim(c, 470, 180, 180, 180, 24, 24), border = new Vector4(470, 180, 180, 180) }); }

        Pack(kit, "UI_Kit", 2048, 2048); Pack(shop, "UI_Shop", 2048, 1024); AssetDatabase.SaveAssets();
    }

    private static Img Raw(string n) { var s = Img.Load(UI_RAW + n + ".png"); for (int i = 0; i < s.p.Length; i++) { float a = Smooth(.06f, .94f, s.p[i].a / 255f); s.p[i].a = (byte)(a * 255); if (s.p[i].a < 4) s.p[i] = new Color32(0, 0, 0, 0); } return s; }
    private static Img Cell(Img s, int cols, int rows, int i) { int w = s.w / cols, h = s.h / rows; return s.Crop(i % cols * w, s.h - (i / cols + 1) * h, w, h).Trim(); }
    private static Img Fit(Img s, int w, int h) => s.Scale(Mathf.Min(w / (float)s.w, h / (float)s.h));
    private static UIPiece P(string n, Img i, float border = 0) => new UIPiece { name = n, img = i, border = Vector4.one * border };

    // Viền thẻ đang chọn: băng xanh lá đậm nét có viền nâu như các hình khác, ngoài cùng là quầng sáng. CARD_RING: phần nhô ra ngoài thẻ (px)
    private const int CARD_RING = 34;
    private static Img CardRing(int w, int h, float radius)
    {
        const float BAND = 13, LINE = 17; var o = new Img(w + CARD_RING * 2, h + CARD_RING * 2);
        for (int y = 0; y < o.h; y++) for (int x = 0; x < o.w; x++)
            {
                float qx = Mathf.Abs(x + .5f - o.w * .5f) - w * .5f + radius, qy = Mathf.Abs(y + .5f - o.h * .5f) - h * .5f + radius, d = new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - radius; if (d > CARD_RING) continue;
                Color c = Color.Lerp(Hex("2FC21A"), Hex("8CF03A"), (y / (float)o.h) * (1 - Mathf.Clamp01(d / BAND) * .5f)); c = Color.Lerp(c, Hex("4A1C06"), Mathf.Clamp01(d - BAND + .5f)); float glow = 1 - Smooth(0, 1, (d - LINE) / (CARD_RING - LINE)); if (d > LINE - .5f) { float k = Mathf.Clamp01(d - LINE + .5f); c = Color.Lerp(c, Hex("FFFBD8"), k); c.a = Mathf.Lerp(1, .95f * glow, k); }
                o.p[y * o.w + x] = c;
            }
        return o;
    }

    // Giữ 4 mép, rút phần giữa còn midW x midH (0 = giữ nguyên chiều đó)
    private static Img Slim(Img s, int l, int r, int t, int b, int midW, int midH)
    {
        int W = midW > 0 ? l + midW + r : s.w, H = midH > 0 ? b + midH + t : s.h; var o = new Img(W, H);
        for (int y = 0; y < H; y++) for (int x = 0; x < W; x++)
            {
                int sx = midW <= 0 || x < l ? x : x >= l + midW ? s.w - (W - x) : l + (s.w - l - r) / 2 + (x - l) - midW / 2, sy = midH <= 0 || y < b ? y : y >= b + midH ? s.h - (H - y) : b + (s.h - t - b) / 2 + (y - b) - midH / 2;
                o.p[y * W + x] = s.p[Mathf.Clamp(sy, 0, s.h - 1) * s.w + Mathf.Clamp(sx, 0, s.w - 1)];
            }
        return o;
    }

    // Ruột khung bị thủng: loang từ tâm ra tới đường viền, tô kín màu kem
    private static Img FillHole(Img s)
    {
        var seen = new bool[s.p.Length]; var q = new Stack<int>(); q.Push(s.h / 2 * s.w + s.w / 2);
        while (q.Count > 0)
        {
            int i = q.Pop(); if (seen[i]) continue; var c = s.p[i]; float mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)), mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b));
            if (!(c.a < 236 || (mx > 205 && (mx - mn) / mx < .40f))) continue;
            seen[i] = true; s.p[i] = CREAM; int x = i % s.w, y = i / s.w;
            if (x > 0) q.Push(i - 1); if (x < s.w - 1) q.Push(i + 1); if (y > 0) q.Push(i - s.w); if (y < s.h - 1) q.Push(i + s.w);
        }
        // vệt lẻ còn sót trong ruột: phần nào không nối với khung ngoài thì tô nốt
        var outer = new bool[s.p.Length]; q.Push(0);
        while (q.Count > 0)
        {
            int i = q.Pop(); if (outer[i] || seen[i]) continue; outer[i] = true; int x = i % s.w, y = i / s.w;
            if (x > 0) q.Push(i - 1); if (x < s.w - 1) q.Push(i + 1); if (y > 0) q.Push(i - s.w); if (y < s.h - 1) q.Push(i + s.w);
        }
        for (int i = 0; i < s.p.Length; i++) if (!outer[i] && !seen[i]) s.p[i] = CREAM;
        return s;
    }

    // Mái hiên 14 sọc -> thêm 2 * k sọc ở giữa (lặp cặp đỏ - trắng gần tâm, nơi sọc thẳng đứng)
    private static Img LongAwning(Img s, int k)
    {
        int Line(int from, int to) { int best = from; float lum = 1e9f; for (int x = from; x < to; x++) { float l = 0; for (int y = (int)(s.h * .35f); y < s.h * .65f; y += 4) { var c = s.p[y * s.w + x]; l += c.r + c.g + c.b; } if (l < lum) { lum = l; best = x; } } return best; }
        float u = s.w / 14f; int c0 = Line((int)(u * 5.7f), (int)(u * 6.3f)), c1 = Line((int)(u * 7.7f), (int)(u * 8.3f)), tile = c1 - c0; var o = new Img(s.w + tile * k, s.h);
        for (int y = 0; y < s.h; y++) for (int x = 0; x < o.w; x++) { int sx = x < c1 ? x : x < c1 + tile * k ? c0 + (x - c1) % tile : x - tile * k; o.p[y * o.w + x] = s.p[y * s.w + sx]; }
        return o;
    }

    private static void Pack(List<UIPiece> l, string name, int W, int H)
    {
        const int PAD = 8; var order = new List<UIPiece>(l); order.Sort((a, b) => b.img.h.CompareTo(a.img.h)); int x = PAD, y = PAD, row = 0; var o = new Img(W, H);
        // xếp theo kệ, kệ cao thì chồng thêm hình thấp vào chỗ trống phía dưới cột
        var free = new List<RectInt> { new RectInt(PAD, PAD, W - PAD, H - PAD) };
        foreach (var p in order)
        {
            int best = -1; long score = long.MaxValue; for (int i = 0; i < free.Count; i++) { var f = free[i]; if (f.width < p.img.w + PAD || f.height < p.img.h + PAD) continue; long s = (long)f.y * 4096 + f.x; if (s < score) { score = s; best = i; } }
            if (best < 0) { Debug.LogError("[UI] " + name + ": het cho cho " + p.name + " " + p.img.w + "x" + p.img.h); continue; }
            var r = free[best]; free.RemoveAt(best); p.x = r.x; p.y = r.y; o.Blit(p.img, p.x, p.y); int w = p.img.w + PAD, h = p.img.h + PAD; row = Mathf.Max(row, r.y + h);
            if (r.width - w > 24) free.Add(new RectInt(r.x + w, r.y, r.width - w, h)); if (r.height - h > 24) free.Add(new RectInt(r.x, r.y + h, r.width, r.height - h));
        }
        var meta = new SpriteMetaData[l.Count]; for (int i = 0; i < l.Count; i++) meta[i] = new SpriteMetaData { name = l[i].name, rect = new Rect(l[i].x, l[i].y, l[i].img.w, l[i].img.h), border = l[i].border, alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f, .5f) };
        Bleed(o, 4); string path = UI_DIR + name + ".png"; o.Save(path); ImportArtSprite(path, 100, meta, true, 2048, TextureImporterFormat.ASTC_5x5); FixSpriteIds(path);
        Debug.Log("[UI] " + name + " " + W + "x" + H + ", " + l.Count + " sprite, cao dung " + row + ", " + new FileInfo(path).Length / 1024 + "KB");
    }

    // Sprite thêm vào tờ hình đã có sẵn bị Unity để mã 0 (mỗi lần nhập lại một mã khác, scene sẽ mất hình): cấp mã cố định cho chúng, sprite cũ giữ nguyên mã
    private static void FixSpriteIds(string path)
    {
        var im = (TextureImporter)AssetImporter.GetAtPath(path); var f = new UnityEditor.U2D.Sprites.SpriteDataProviderFactories(); f.Init(); var dp = f.GetSpriteEditorDataProviderFromObject(im); dp.InitSpriteEditorDataProvider(); var rects = dp.GetSpriteRects(); int n = 0;
        foreach (var r in rects) { var s = r.spriteID.ToString(); if (s.Trim('0') == "" || s == "00000000000000000800000000000000") { r.spriteID = GUID.Generate(); n++; } }
        if (n == 0) return; dp.SetSpriteRects(rects); var pairs = new List<SpriteNameFileIdPair>(); foreach (var r in rects) pairs.Add(new SpriteNameFileIdPair(r.name, r.spriteID)); dp.GetDataProvider<UnityEditor.U2D.Sprites.ISpriteNameFileIdDataProvider>().SetNameFileIdPairs(pairs); dp.Apply(); im.SaveAndReimport(); Debug.Log("[UI] cap ma cho " + n + " sprite moi trong " + Path.GetFileName(path));
    }

    // Kéo màu viền ra vùng trong suốt sát mép để khi thu nhỏ không bị viền đen
    private static void Bleed(Img s, int times)
    {
        for (int t = 0; t < times; t++)
        {
            var src = (Color32[])s.p.Clone();
            for (int y = 1; y < s.h - 1; y++) for (int x = 1; x < s.w - 1; x++)
                {
                    int i = y * s.w + x; if (src[i].a > 0 || src[i].r + src[i].g + src[i].b > 0) continue; int r = 0, g = 0, b = 0, n = 0;
                    foreach (int j in new[] { i - 1, i + 1, i - s.w, i + s.w }) { var c = src[j]; if (c.a == 0 && c.r + c.g + c.b == 0) continue; r += c.r; g += c.g; b += c.b; n++; }
                    if (n > 0) s.p[i] = new Color32((byte)(r / n), (byte)(g / n), (byte)(b / n), 0);
                }
        }
    }

    private static Dictionary<string, Sprite> _uiSprites;
    private static Sprite UI(string name)
    {
        if (_uiSprites == null || _uiSprites.Count == 0 || !_uiSprites.TryGetValue(name, out var s) || s == null)
        {
            _uiSprites = new Dictionary<string, Sprite>(); foreach (var f in new[] { "UI_Kit", "UI_Shop" }) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(UI_DIR + f + ".png")) if (o is Sprite q) _uiSprites[q.name] = q;
            if (!_uiSprites.TryGetValue(name, out s)) Debug.LogError("[UI] khong co sprite " + name);
        }
        return s;
    }
}
#endif
