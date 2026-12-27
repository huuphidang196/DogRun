// Ba công trình có chi tiết riêng: cổng làng "Xã Lệ Thủy" + cầu, cối xay nước quay theo dòng chảy, máy xát gạo đang chạy.
// Hình gốc (ChatGPT vẽ) ở ArtSource/Landmarks. Menu 17 cắt hình, vẽ các khung hình chuyển động rồi đặt vào scene đang mở; chạy lại được nhiều lần.
#if UNITY_EDITOR
#pragma warning disable 618
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.SceneManagement;

public static partial class VillageNatural
{
    private const string LM = A4 + "Landmarks/", LM_RAW = "ArtSource/Landmarks/";
    private const string GATE_NAME = "Xã Lệ Thủy";
    private const float GATE_W = 17f, BRIDGE_V_W = 5.7f, MILL_W = 10.8f, SHED_W = 9.3f;

    [MenuItem("Tools/Village Natural/17. Landmarks (cong lang, coi nuoc, may xat)")]
    public static void LandmarksMenu() { ImportLandmarks(""); BuildLandmarks(); }

    // ================================================================= cắt hình
    // only: "" = tất cả, hoặc cong / nha / banhxe / lua để chỉ cắt lại một phần cho nhanh
    public static void ImportLandmarks(string only)
    {
        Directory.CreateDirectory(LM); bool Do(string k) => only == "" || only == k;
        if (Do("cong")) { LmSprite("Lm_Gate", LmRaw("gate").Trim(), GATE_W); LmSprite("Lm_Bridge", LmRaw("bridge").Trim(), BRIDGE_V_W); var dr = LmRaw("gatedoor").Trim(); LmSprite("Lm_Gate_Door", dr, 5.15f, 5.75f); LmSprite("Lm_Gate_Door_Side", dr.Crop((int)(dr.w * .15f), 0, (int)(dr.w * .70f), dr.h), 2.25f, 4.05f); }
        if (Do("nha")) { LmSprite("Lm_Mill_House", MillHouse(LmRaw("millhouse")).Trim(), MILL_W); LmSprite("Lm_Mill_Axle", Cell(LmRaw("millparts"), 3, 1, 2), 2.2f); }
        if (Do("banhxe")) LmSheet("Lm_Mill_Wheel", WheelFrames(LmRaw("wheel"), Cell(LmRaw("millparts"), 3, 1, 1), Cell(LmRaw("millparts"), 3, 1, 2)), 6, 10, new Vector2(.5f, .5f));
        if (Do("lua"))
        {
            LmSprite("Lm_Rice_Shed", LmRaw("shed").Trim(), SHED_W); var parts = LmKey(LmRaw("riceparts")); string[] n = { "Rice_Machine", "Rice_Flywheel", "Rice_Engine", "Rice_Pulley", "Rice_Basket" }; float[] w = { 2.5f, 1.9f, 2.05f, .78f, 1.3f }; for (int i = 0; i < 5; i++) LmSprite("Lm_" + n[i], Cell(parts, 3, 2, i), w[i]);
            LmSheet("Lm_Rice_Belt", BeltFrames(), 3, 0, new Vector2(.5f, .5f)); LmSheet("Lm_Rice_Stream", StreamFrames(), 6, 0, new Vector2(.5f, 1f));      // không cần clip riêng: clip Lm_Rice_Mill điều khiển cả cụm
        }
        AssetDatabase.SaveAssets();
    }
    private static Img LmRaw(string n) { var s = Img.Load(LM_RAW + n + ".png"); if (n == "riceparts") return s; for (int i = 0; i < s.p.Length; i++) { s.p[i].a = (byte)(255 * Smooth(.08f, .92f, s.p[i].a / 255f)); if (s.p[i].a < 4) s.p[i] = new Color32(0, 0, 0, 0); } return s; }
    private static void LmSprite(string name, Img s, float w, float h = 0) { s = h > 0 ? s.Resize(Mathf.RoundToInt(w * PPU_BUILD), Mathf.RoundToInt(h * PPU_BUILD)) : s.Scale(w * PPU_BUILD / s.w); string p = LM + name + ".png"; s.Save(p); ImportArtSprite(p, PPU_BUILD); }
    private static void LmSheet(string name, List<Img> f, int cols, float fps, Vector2 pivot)
    {
        int fw = f[0].w, fh = f[0].h, rows = Mathf.CeilToInt(f.Count / (float)cols); const int PAD = 2; int W = (cols * (fw + PAD * 2) + 3) / 4 * 4, H = (rows * (fh + PAD * 2) + 3) / 4 * 4; var o = new Img(W, H); var meta = new SpriteMetaData[f.Count];
        for (int i = 0; i < f.Count; i++) { int x = i % cols * (fw + PAD * 2) + PAD, y = H - (i / cols + 1) * (fh + PAD * 2) + PAD; o.Blit(f[i], x, y); meta[i] = new SpriteMetaData { name = name + "_" + i, rect = new Rect(x, y, fw, fh), alignment = (int)SpriteAlignment.Custom, pivot = pivot }; }
        string p = LM + name + ".png"; o.Save(p); ImportArtSprite(p, PPU_BUILD, meta); if (fps > 0) MakeClip(name, p, fps);
    }

    // Ổ trục vẽ ở vách trước không nối với bánh xe (trục cắm vào đầu hồi bên trái): che bằng đúng ô cửa sổ cạnh cửa ra vào
    private static Img MillHouse(Img s)
    {
        var p = (Color32[])s.p.Clone(); Color32 At(int x, int y) => p[(s.h - 1 - y) * s.w + x]; void To(int x, int y, Color32 c) => s.p[(s.h - 1 - y) * s.w + x] = c;      // toạ độ tính từ trên xuống như khi xem ảnh
        for (int y = 592; y <= 712; y++) for (int x = 236; x <= 356; x++) To(x, y, Color32.Lerp(At(x, 590 - (y - 592) * 76 / 120), At(x, 714 + (712 - y) * 54 / 120), Smooth(632, 672, y)));      // vá lại vách gỗ bằng thớ gỗ ngay trên và dưới
        for (int y = 517; y <= 666; y++) for (int x = 453; x <= 565; x++) To(x - 216, y, At(x, y)); return s;
    }

    // Tờ chi tiết máy xát có nền trắng: loang từ mép và từ các lỗ của bánh đà, gỡ màu trắng lẫn trong nét viền
    private static Img LmKey(Img s)
    {
        bool Bg(Color32 c) { int mn = Mathf.Min(c.r, Mathf.Min(c.g, c.b)), mx = Mathf.Max(c.r, Mathf.Max(c.g, c.b)); return mn > 228 && mx - mn < 9; }
        var bg = new bool[s.p.Length]; var q = new Stack<int>(); void Seed(int x, int y) { if (x >= 0 && y >= 0 && x < s.w && y < s.h) q.Push(y * s.w + x); }
        for (int x = 0; x < s.w; x += 4) { Seed(x, 0); Seed(x, s.h - 1); } for (int y = 0; y < s.h; y += 4) { Seed(0, y); Seed(s.w - 1, y); }
        int cw = s.w / 3, ch = s.h / 2; foreach (var c in new[] { new Vector3(1, 1, 5), new Vector3(0, 0, 4) }) { var b = Cell2(s, (int)c.x, (int)c.y, cw, ch, Bg); for (int k = 0; k < c.z; k++) { float a = Mathf.PI / 2 + (k + .5f) * Mathf.PI * 2 / c.z; Seed((int)(b.x + Mathf.Cos(a) * b.z * .58f), (int)(b.y + Mathf.Sin(a) * b.z * .58f)); } Seed((int)b.x, (int)b.y); }
        for (int x = 200; x < 330; x += 30) Seed(x, s.h - 411);          // khoảng trống giữa hai chân máy
        while (q.Count > 0) { int i = q.Pop(); if (bg[i] || !Bg(s.p[i])) continue; bg[i] = true; int x = i % s.w, y = i / s.w; Seed(x - 1, y); Seed(x + 1, y); Seed(x, y - 1); Seed(x, y + 1); }
        var o = new Img(s.w, s.h); for (int y = 0; y < s.h; y++) for (int x = 0; x < s.w; x++)
            {
                int i = y * s.w + x; if (bg[i]) continue; var c = s.p[i]; bool edge = false; for (int dy = -2; dy <= 2 && !edge; dy++) for (int dx = -2; dx <= 2; dx++) { int a = x + dx, b = y + dy; if (a >= 0 && b >= 0 && a < s.w && b < s.h && bg[b * s.w + a]) { edge = true; break; } }
                if (!edge) { c.a = 255; o.p[i] = c; continue; }
                float lum = (c.r * .3f + c.g * .59f + c.b * .11f), al = Mathf.Clamp01((250 - lum) / 150f); if (al < .03f) continue; float U(float v) => Mathf.Clamp((v - 250 * (1 - al)) / al, 0, 255); o.p[i] = new Color32((byte)U(c.r), (byte)U(c.g), (byte)U(c.b), (byte)(al * 255));
            }
        return o;
    }
    // tâm và bán kính hình tròn trong ô (cột, hàng tính từ dưới)
    private static Vector3 Cell2(Img s, int col, int row, int cw, int ch, Func<Color32, bool> bg) { int x0 = 9999, x1 = 0, y0 = 9999, y1 = 0; for (int y = row * ch; y < (row + 1) * ch; y++) for (int x = col * cw; x < (col + 1) * cw; x++) if (!bg(s.p[y * s.w + x])) { x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); } return new Vector3((x0 + x1) * .5f, (y0 + y1) * .5f, (x1 - x0) * .5f); }

    // ================================================================= vẽ khung hình
    private class Cv2                                          // khung vẽ mịn gấp 3, màu đã nhân alpha
    {
        public const int SS = 3; public int w, h, W, H; public float ppu, ox, oy; public Vector4[] p;
        public Cv2(int w, int h, float ppu, float ox, float oy) { this.w = w; this.h = h; W = w * SS; H = h * SS; this.ppu = ppu * SS; this.ox = ox * SS; this.oy = oy * SS; p = new Vector4[W * H]; }
        public void Paint(float x0, float y0, float x1, float y1, Func<float, float, Color> f)
        {
            int a = Mathf.Clamp((int)(x0 * ppu + ox) - 1, 0, W), b = Mathf.Clamp((int)(x1 * ppu + ox) + 2, 0, W), c = Mathf.Clamp((int)(y0 * ppu + oy) - 1, 0, H), d = Mathf.Clamp((int)(y1 * ppu + oy) + 2, 0, H);
            Parallel.For(c, d, y => { for (int x = a; x < b; x++) { var q = f((x + .5f - ox) / ppu, (y + .5f - oy) / ppu); if (q.a <= .003f) continue; int i = y * W + x; p[i] = new Vector4(q.r * q.a, q.g * q.a, q.b * q.a, q.a) + p[i] * (1 - q.a); } });
        }
        // hình bình hành: gốc o, hai cạnh a, b; f nhận (dọc a, dọc b) trong 0..1
        public void Quad(Vector2 o, Vector2 a, Vector2 b, Func<float, float, Color> f)
        {
            float det = a.x * b.y - a.y * b.x; if (Mathf.Abs(det) < 1e-5f) return; Vector2 c = o + a, d = o + b, e = c + b;
            Paint(Mathf.Min(Mathf.Min(o.x, c.x), Mathf.Min(d.x, e.x)), Mathf.Min(Mathf.Min(o.y, c.y), Mathf.Min(d.y, e.y)), Mathf.Max(Mathf.Max(o.x, c.x), Mathf.Max(d.x, e.x)), Mathf.Max(Mathf.Max(o.y, c.y), Mathf.Max(d.y, e.y)),
                (x, y) => { float px = x - o.x, py = y - o.y, s = (px * b.y - py * b.x) / det, t = (a.x * py - a.y * px) / det; return s < 0 || t < 0 || s > 1 || t > 1 ? Color.clear : f(s, t); });
        }
        public Img Done()
        {
            var r = new Img(w, h); for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var s = Vector4.zero; for (int j = 0; j < SS; j++) for (int i = 0; i < SS; i++) s += p[(y * SS + j) * W + x * SS + i]; s /= SS * SS; if (s.w > .004f) r.p[y * w + x] = new Color(s.x / s.w, s.y / s.w, s.z / s.w, s.w); }
            return r;
        }
    }
    private static Color Mul(Color c, float k) => new Color(Mathf.Clamp01(c.r * k), Mathf.Clamp01(c.g * k), Mathf.Clamp01(c.b * k), c.a);

    // Bánh xe nước: mặt bánh là hình vẽ, bề dày (gầu, tang gỗ, trục) dựng đúng phối cảnh. Kênh chảy từ bắc xuống nam nên trục nằm ngang đông - tây, đáy bánh bị nước đẩy về phía người xem.
    private const float WR = 2.72f, WK = .46f, WS = .17f, WDX = 1.30f, WDY = .17f, WATER = .80f; private const int WHEEL_FRAMES = 12;
    private static List<Img> WheelFrames(Img raw, Img board, Img log)
    {
        // lấy nửa múi (từ nan đứng sang trái 30 độ) rồi soi gương thành 6 múi giống hệt nhau, nên quay 60 độ là khớp lại khung đầu
        raw = raw.Trim(); const int F = 640; var face = new Img(F, F); float half = Mathf.Min(raw.w, raw.h) * .5f, cx0 = raw.w * .5f, cy0 = raw.h * .5f + 4;
        for (int y = 0; y < F; y++) for (int x = 0; x < F; x++) { float u = (x + .5f - F / 2f) / (F / 2f), v = (y + .5f - F / 2f) / (F / 2f), r = Mathf.Sqrt(u * u + v * v); if (r > 1) continue; float a = (Mathf.Abs(Mathf.Repeat(Mathf.Atan2(v, u) * Mathf.Rad2Deg - 60, 60) - 30) + 90) * Mathf.Deg2Rad; Color c = Color.clear; for (int k = 0; k < 4; k++) { float dx = (k % 2 - .5f) * .9f, dy = (k / 2 - .5f) * .9f; var q = raw.Sample(cx0 + Mathf.Cos(a) * r * half + dx, cy0 + Mathf.Sin(a) * r * half + dy); c += new Color(q.r * q.a, q.g * q.a, q.b * q.a, q.a) * .25f; } if (c.a > .01f) face.p[y * F + x] = new Color(c.r / c.a, c.g / c.a, c.b / c.a, c.a); }
        board = board.Resize(180, 100); log = log.Resize(240, 70); var list = new List<Img>(); int W = Mathf.CeilToInt((WR * WK * 2 + WDX + .9f) * PPU_BUILD), H = Mathf.CeilToInt((WR * 2 + .9f) * PPU_BUILD); float ox = (WR * WK + .3f) * PPU_BUILD, oy = (WR + .35f) * PPU_BUILD;
        Vector2 P(float r, float a, float w) => new Vector2(WK * r * Mathf.Cos(a) + w * WDX, r * Mathf.Sin(a) - WS * r * Mathf.Cos(a) + w * WDY);
        for (int f = 0; f < WHEEL_FRAMES; f++)
        {
            float phi = f / (float)WHEEL_FRAMES * Mathf.PI / 3; var c = new Cv2(W, H, PPU_BUILD, ox, oy);
            void Face(float w, float mul) { float cs = Mathf.Cos(phi), sn = Mathf.Sin(phi), dx = w * WDX, dy = w * WDY; c.Paint(dx - WR * WK, dy - WR * 1.2f, dx + WR * WK, dy + WR * 1.2f, (x, y) => { float u = (x - dx) / WK, v = y - dy + WS * u; if (u * u + v * v > WR * WR) return Color.clear; float a = (u * cs + v * sn) / WR, b = (-u * sn + v * cs) / WR; return Mul(face.Sample((a * .5f + .5f) * F - .5f, (b * .5f + .5f) * F - .5f), mul); }); }
            // tang gỗ nối hai vành + 12 tấm gầu. mặt ngoài quay về người xem thì vẽ sau
            void Shell(bool front)
            {
                const int N = 72; var it = new List<KeyValuePair<float, Action>>();      // 24 thanh gỗ, mỗi thanh 3 đoạn cong, đi theo bánh xe
                for (int i = 0; i < N; i++) { float a0 = phi + i / (float)N * Mathf.PI * 2, a1 = phi + (i + 1) / (float)N * Mathf.PI * 2, am = (a0 + a1) * .5f; bool outer = Mathf.Cos(am) * .82f + Mathf.Sin(am) * .50f > 0; if (outer != front) continue; bool seam = i % 3 == 0; float grain = (i / 3 * 7 % 5 - 2) * .025f, lit = (outer ? .86f + .20f * Mathf.Sin(am) : .56f) + grain; var o = P(WR * .70f, a0, 0); it.Add(new KeyValuePair<float, Action>(Mathf.Cos(am), () => c.Quad(o, (P(WR * .70f, a1, 0) - o) * 1.05f, P(WR * .70f, a0, 1) - o, (s, t) => Mul(new Color(.83f, .53f, .23f, 1), (seam && s < .28f ? .62f : 1) * lit * (t < .05f || t > .95f ? .62f : 1))))); }
                for (int i = 0; i < 12; i++) { float a = i * Mathf.PI / 6 + phi; bool outer = Mathf.Cos(a) * .82f + Mathf.Sin(a) * .50f > 0; if (outer != front) continue; var o = P(WR * .76f, a, 0); float up = Mathf.Cos(a) * .5f + .5f, lit = .74f + .34f * up; it.Add(new KeyValuePair<float, Action>(Mathf.Cos(a) + .02f, () => c.Quad(o, P(WR * .985f, a, 0) - o, P(WR * .76f, a, 1) - o, (s, t) => { var q = board.Sample(t * 179, s * 99); return new Color(q.r * lit, q.g * lit, q.b * lit, q.a); }))); }
                it.Sort((x, y) => x.Key.CompareTo(y.Key)); foreach (var x in it) x.Value();
            }
            Face(1, .60f); Shell(false); { var ax = new Vector2(WDX, WDY); var n = new Vector2(-ax.y, ax.x).normalized; c.Quad(-n * .19f + ax * .02f, ax * 1.45f, n * .38f, (s, t) => Mul(log.Sample(s * 239, t * 69), .92f)); } Shell(true); Face(0, 1);
            // phần chìm dưới nước: ngả màu nước, mờ dần, có viền bọt trắng chuyển động
            float ph = f / (float)WHEEL_FRAMES * Mathf.PI * 2; for (int y = 0; y < c.H; y++) for (int x = 0; x < c.W; x++) { int i = y * c.W + x; if (c.p[i].w <= 0) continue; float X = (x - c.ox) / c.ppu, Y = (y - c.oy) / c.ppu, line = -WR * WATER - WS * .55f * Mathf.Clamp(X / WK, -WR, WR) + .045f * Mathf.Sin(X * 3.6f + ph) + .02f * Mathf.Sin(X * 7.5f - ph), foam = .07f + .035f * Mathf.Sin(X * 5.1f - ph), d = line - Y; if (d < 0) continue; var q = c.p[i]; float lum = Mathf.Clamp01((q.x * .3f + q.y * .59f + q.z * .11f) / Mathf.Max(.01f, q.w) * 1.5f), al = d < foam ? 1 : .85f * (1 - Smooth(0, .48f, d)); var col = Vector4.Lerp(new Vector4(.04f, .40f, .70f, 1), new Vector4(.16f, .70f, .93f, 1), lum) * q.w; if (d < foam) col = Vector4.Lerp(col, new Vector4(.94f, .99f, 1, 1) * q.w, .9f); c.p[i] = col * al; }
            list.Add(c.Done());
        }
        return list;
    }

    // Dây cu roa ôm bánh đà và bánh nhỏ, vân trên dây chạy vòng
    private static readonly Vector2 FLY = new Vector2(-.12f, 2.26f), PUL = new Vector2(1.52f, 1.56f); private const float FLY_R = .90f, PUL_R = .36f;
    private static List<Img> BeltFrames()
    {
        const int N = 6; Vector2 mid = (FLY + PUL) * .5f, d = PUL - FLY; float L = d.magnitude, ang = Mathf.Atan2(d.y, d.x), be = Mathf.Acos((FLY_R - PUL_R) / L); var pts = new List<Vector2>();
        for (int i = 0; i <= 40; i++) { float a = ang + be + (Mathf.PI * 2 - be * 2) * i / 40f; pts.Add(FLY - mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * FLY_R); } for (int i = 0; i <= 24; i++) { float a = ang - be + be * 2 * i / 24f; pts.Add(PUL - mid + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * PUL_R); } pts.Add(pts[0]);
        float len = 0; var acc = new float[pts.Count]; for (int i = 1; i < pts.Count; i++) { len += (pts[i] - pts[i - 1]).magnitude; acc[i] = len; } int teeth = Mathf.RoundToInt(len / .34f); var list = new List<Img>();
        for (int f = 0; f < N; f++)
        {
            var c = new Cv2(204, 150, PPU_BUILD, 102, 75); float sh = f / (float)N;
            c.Paint(-1.82f, -1.33f, 1.82f, 1.33f, (x, y) => { float best = 9, s = 0; for (int i = 1; i < pts.Count; i++) { Vector2 a = pts[i - 1], b = pts[i] - a; float q = Mathf.Clamp01(((x - a.x) * b.x + (y - a.y) * b.y) / Mathf.Max(1e-6f, b.sqrMagnitude)), dx = x - a.x - b.x * q, dy = y - a.y - b.y * q, e = dx * dx + dy * dy; if (e < best) { best = e; s = acc[i - 1] + (acc[i] - acc[i - 1]) * q; } } best = Mathf.Sqrt(best); if (best > .085f) return Color.clear; if (best > .055f) return new Color(.20f, .12f, .08f, 1); float u = Mathf.Repeat(s / len * teeth - sh, 1); return u < .30f ? new Color(.62f, .47f, .36f, 1) : new Color(.38f, .27f, .21f, 1); });
            list.Add(c.Done());
        }
        return list;
    }

    // Dòng gạo rơi từ máng xuống thúng
    private static List<Img> StreamFrames()
    {
        const int N = 6; const float H = .74f; var rnd = new System.Random(5); var g = new List<Vector4>(); for (int i = 0; i < 26; i++) g.Add(new Vector4((float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble(), (float)rnd.NextDouble())); var list = new List<Img>();
        for (int f = 0; f < N; f++)
        {
            var c = new Cv2(34, 46, PPU_BUILD, 17, 44); float t = f / (float)N;
            c.Paint(-.28f, -H, .28f, .02f, (x, y) => { float k = -y / H, w = Mathf.Lerp(.11f, .15f, k) * Mathf.Sqrt(Mathf.Clamp01((1 - k) / .12f)) + .012f * Mathf.Sin(k * 18 - t * Mathf.PI * 2); return Mathf.Abs(x) > w ? Color.clear : Mathf.Abs(x) > w - .022f ? new Color(.80f, .66f, .42f, 1) : new Color(1, .965f, .86f, 1); });
            foreach (var q in g) { float k = Mathf.Repeat(q.y + t, 1), x0 = (q.x - .5f) * Mathf.Lerp(.22f, .40f, k), y0 = -k * H, r = q.z * 1.2f - .6f; float cs = Mathf.Cos(r), sn = Mathf.Sin(r); c.Paint(x0 - .07f, y0 - .07f, x0 + .07f, y0 + .07f, (x, y) => { float a = (x - x0) * cs + (y - y0) * sn, b = -(x - x0) * sn + (y - y0) * cs, e = a * a / .0011f + b * b / .0036f; return e > 1 ? Color.clear : e > .5f ? new Color(.84f, .70f, .46f, 1) : new Color(1, .99f, .94f, 1); }); }
            list.Add(c.Done());
        }
        return list;
    }

    // ================================================================= đặt vào scene
    public static void BuildLandmarks()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode || !Attach(false)) return; _titleFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(UI_DIR + "Baloo2_Title SDF.asset"); if (_titleFont == null || !_titleFont.HasCharacters(GATE_NAME)) { Debug.LogError("[Village Natural] Font tieu de chua co chu cho ten cong, chay menu 16 truoc."); return; }
        foreach (var r in _root.Find("Trees").GetComponentsInChildren<SpriteRenderer>()) if (r.name == "Sprite") { _windTree = r.sharedMaterial; break; } foreach (var r in _root.Find("Bushes").GetComponentsInChildren<SpriteRenderer>()) if (r.sharedMaterial.name.StartsWith("M_Wind_Bush")) { _windBush = r.sharedMaterial; break; }
        Gate(); WaterMill(); RiceMill(); EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene()); Debug.Log("[Village Natural] Da dung cong lang, coi nuoc, may xat.");
    }
    private static Sprite LmSpr(string n) => AssetDatabase.LoadAssetAtPath<Sprite>(LM + n + ".png");
    private static void LmClear(Transform t) { for (int i = t.childCount - 1; i >= 0; i--) UnityEngine.Object.DestroyImmediate(t.GetChild(i).gameObject); }
    private static SpriteRenderer LmAdd(Transform p, string n, Sprite s, float x, float y, string layer, int order) { var g = new GameObject(n); g.transform.SetParent(p, false); g.transform.localPosition = new Vector3(x, y, 0); g.layer = p.gameObject.layer; return Render(g, s, layer, order); }
    private static void LmShadow(Transform p, float x, float y, float w, float h, float a) { var s = LmAdd(p, "Shadow", _shadow, x, y, UPRIGHT_LAYER, -5); s.transform.localScale = new Vector3(w / 2, h / 2, 1); s.color = new Color(1, 1, 1, a); }

    private static void Gate()
    {
        const float X = -10f, FEET = -52.35f, TOP = -52.55f; var root = _root.Find("Buildings/Cong_Lang_Va_Cau"); LmClear(root); root.position = new Vector3(X, FEET, 0);
        var br = LmSpr("Lm_Bridge"); float bh = br.bounds.size.y; LmAdd(root, "Cau", br, 0, TOP - FEET - bh * .5f, GROUND_LAYER, 30); var bs = LmAdd(root, "Bong_Cau", _shadow, .15f, TOP - FEET - bh * .56f, GROUND_LAYER, 29); bs.transform.localScale = new Vector3(3.75f, 4.3f, 1); bs.color = new Color(1, 1, 1, .5f);
        var g = new GameObject("Cong"); g.transform.SetParent(root, false); g.transform.localPosition = new Vector3(0, FOOT, 0); var sg = g.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER;
        var gs = LmSpr("Lm_Gate"); float h = gs.bounds.size.y, k = GATE_W / 814f; foreach (float x in new[] { -6.98f, -3.36f, 3.36f, 6.98f }) LmShadow(g.transform, x, -FOOT + .10f, Mathf.Abs(x) > 5 ? 2.1f : 2.7f, .75f, .30f); LmAdd(g.transform, "Sprite", gs, 0, h * .5f - FOOT, UPRIGHT_LAYER, 0);
        // cửa gỗ đóng kín ba vòm: player không ra khỏi làng (vùng chặn sẵn có của ranh cỏ) nên cửa phải nói rõ điều đó. Vẽ sau lưng tường, mép cửa được trụ cổng che
        foreach (float x in new[] { -5.37f, 0, 5.37f }) { var ds = LmSpr(x == 0 ? "Lm_Gate_Door" : "Lm_Gate_Door_Side"); float dh = ds.bounds.size.y; LmAdd(g.transform, "Canh_Cua", ds, x, .34f + dh * .5f - FOOT, UPRIGHT_LAYER, -2).flipX = x > 0; var th = LmAdd(g.transform, "Bong_Cua", _shadow, x, .32f - FOOT, UPRIGHT_LAYER, -1); th.transform.localScale = new Vector3(ds.bounds.size.x * .52f, .17f, 1); th.color = new Color(1, 1, 1, .6f); }
        // tên cổng: chữ thật nên không sai dấu, muốn đổi thì sửa ngay trên object Ten_Cong
        var tg = new GameObject("Ten_Cong"); tg.transform.SetParent(g.transform, false); tg.transform.localPosition = new Vector3(0, (535 - 213) * k - FOOT, 0); var t = tg.AddComponent<TextMeshPro>(); t.font = _titleFont; t.fontSharedMaterial = TextMat("Text_Gate", Hex("5E1A08"), .30f, .30f, true); t.text = GATE_NAME; t.color = Color.white; t.enableVertexGradient = true; t.colorGradient = new VertexGradient(Hex("FFF0A8"), Hex("FFF0A8"), Hex("FFC23A"), Hex("FFC23A"));
        t.rectTransform.sizeDelta = new Vector2(5.3f, 2f); t.alignment = TextAlignmentOptions.Midline; t.enableAutoSizing = false; t.fontSize = 9.6f; t.enableWordWrapping = false; t.characterSpacing = 3; var mr = tg.GetComponent<MeshRenderer>(); mr.sortingLayerName = UPRIGHT_LAYER; mr.sortingOrder = 1;
        // cả hàng cổng (cửa đóng), rồi lan can cầu và mép nước hai bên cầu
        foreach (float d in new[] { -1f, 1f })
        {
            void Poly(string n, params float[] v) { var c = new GameObject(n + (d < 0 ? "_Trai" : "_Phai")); c.transform.SetParent(root, false); c.layer = _obstacle; var pc = c.AddComponent<PolygonCollider2D>(); var pts = new Vector2[v.Length / 2]; for (int i = 0; i < pts.Length; i++) pts[i] = new Vector2(v[i * 2] * d, v[i * 2 + 1]); pc.points = pts; }
            Poly("Col_Cong", 0, .2f, 2.38f, .2f, 2.38f, 0, 7.85f, 0, 7.85f, .85f, 0, .85f);
            Poly("Col_Lan_Can", 2.2f, -.25f, 2.95f, -.25f, 2.95f, -2.7f, 4.75f, -2.7f, 4.75f, -8.5f, 2.95f, -8.5f, 2.95f, -10.5f, 2.2f, -10.5f);
        }
        // cây và hoa hai bên dùng đúng cây trong làng, mỗi cây tự xếp lớp theo gốc của nó nên che nhân vật đúng. Bên trái đã có sẵn cây dừa, bên phải thêm một cây cho cân
        foreach (var n in new[] { "Cong_Cay_Trai", "Cong_Cay_Phai" }) { var o = _root.Find("Trees/" + n); if (o != null) UnityEngine.Object.DestroyImmediate(o.gameObject); } foreach (var n in new[] { "Cong_Hoa_1", "Cong_Hoa_2", "Cong_Hoa_3", "Cong_Hoa_4" }) { var o = _root.Find("Bushes/" + n); if (o != null) UnityEngine.Object.DestroyImmediate(o.gameObject); }
        Sprite S(string key) => Spr(key); PutSprite("Trees", S("Tree_Coconut"), 12.2f, -53.1f, 4.1f, 'T', true, "Cong_Cay_Phai", 1f); PutSprite("Bushes", S("Bush_Azalea"), -8.6f, -53.6f, 2.3f, 'N', false, "Cong_Hoa_1", 1f); PutSprite("Bushes", S("Bush_Marigold"), -5.2f, -53.9f, 1.8f, 'N', false, "Cong_Hoa_2", 1f); PutSprite("Bushes", S("Bush_Azalea"), 8.6f, -53.6f, 2.3f, 'N', true, "Cong_Hoa_3", 1f); PutSprite("Bushes", S("Bush_Marigold"), 5.2f, -53.9f, 1.8f, 'N', true, "Cong_Hoa_4", 1f);
    }

    private static void WaterMill()
    {
        var root = _root.Find("Buildings/Coi_Xay_Nuoc"); LmClear(root); const float FEET = -4.85f, HX = -85.86f, WX = -93.92f, WY = -.75f; root.position = new Vector3(HX, FEET + FOOT, 0); var hs = LmSpr("Lm_Mill_House"); float h = hs.bounds.size.y;
        LmShadow(root, .1f, -FOOT + .35f, MILL_W * .98f, 2.3f, .34f); LmAdd(root, "Nha", hs, 0, h * .5f - FOOT, UPRIGHT_LAYER, 2); var box = root.GetComponent<BoxCollider2D>(); box.size = new Vector2(10.1f, 4.0f); box.offset = new Vector2(.05f, 1.2f);
        // bóng bánh xe trên mặt nước, bánh xe, bọt trắng trôi xuôi dòng, tia nước bắn và giọt rơi từ gầu
        float lx = WX - HX, ly = WY - FEET - FOOT; var sw = LmAdd(root, "Bong_Nuoc", _shadow, lx + .7f, ly - WR * .86f, GROUND_LAYER, 24); sw.transform.localScale = new Vector3(2.1f, .62f, 1); sw.color = new Color(.35f, .75f, 1f, .55f);
        var ax = LmAdd(root, "Truc", LmSpr("Lm_Mill_Axle"), lx + WDX + 1.15f, ly + WDY * 1.6f, UPRIGHT_LAYER, -1); ax.transform.localRotation = Quaternion.Euler(0, 0, Mathf.Atan2(WDY, WDX) * Mathf.Rad2Deg);
        var fr = SheetSprites(LM + "Lm_Mill_Wheel.png"); var pv = new Vector3(((WR * WK + .3f) * PPU_BUILD - fr[0].rect.width * .5f) / PPU_BUILD, ((WR + .35f) * PPU_BUILD - fr[0].rect.height * .5f) / PPU_BUILD, 0); var w = LmAdd(root, "Banh_Xe", fr[0], lx - pv.x, ly - pv.y, UPRIGHT_LAYER, 0); Anim(w.gameObject, Controller("Lm_Mill_Wheel"));
        var a = Particles("Bot_Troi", root, new Vector3(lx + .65f, ly - WR * .93f, 0), "Puff", GROUND_LAYER, 26, 13, 1.9f, new Color(1, 1, 1, .60f), .22f, .55f, 0, new Vector3(2.3f, .15f, 0)); var v = a.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-.12f, .12f); v.y = new ParticleSystem.MinMaxCurve(-1.5f, -.9f); v.z = new ParticleSystem.MinMaxCurve(0, 0); var sz = a.sizeOverLifetime; sz.enabled = true; sz.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .7f, 1, 1.5f));
        var b = Particles("Nuoc_Ban", root, new Vector3(lx + .75f, ly - WR * .84f, 0), "Puff", UPRIGHT_LAYER, 1, 20, .62f, new Color(.90f, .98f, 1, .92f), .08f, .20f, 2.1f, new Vector3(2.2f, .1f, 0)); var bm = b.main; bm.gravityModifier = .75f; var bs = b.shape; bs.rotation = new Vector3(-90, 0, 0);
        var d = Particles("Giot_Roi", root, new Vector3(lx + 1.55f, ly + .55f, 0), "Puff", UPRIGHT_LAYER, 1, 12, .85f, new Color(.72f, .93f, 1, .95f), .06f, .12f, 0, new Vector3(1.1f, 1.9f, 0)); var dm = d.main; dm.gravityModifier = .62f; dm.startSpeed = 0;
    }

    private static void RiceMill()
    {
        var root = _root.Find("Buildings/May_Xay_Xat"); LmClear(root); const float FEET = 51.95f, CX = 51.6f; root.position = new Vector3(CX, FEET + FOOT, 0); var ss = LmSpr("Lm_Rice_Shed"); float h = ss.bounds.size.y; var box = root.GetComponent<BoxCollider2D>(); box.size = new Vector2(8.4f, 3.5f); box.offset = new Vector2(0, .95f);
        LmShadow(root, 0, -FOOT + .3f, SHED_W * 1.02f, 2.1f, .34f); LmAdd(root, "Nha", ss, 0, h * .5f - FOOT, UPRIGHT_LAYER, 0); var m = new GameObject("May").transform; m.SetParent(root, false); m.gameObject.layer = root.gameObject.layer; m.localPosition = new Vector3(0, -FOOT, 0);
        SpriteRenderer Part(string n, string s, float x, float feet, int o) { var q = LmSpr(s); return LmAdd(m, n, q, x, feet + q.bounds.size.y * .5f, UPRIGHT_LAYER, o); }
        foreach (var q in new[] { new Vector4(-1.35f, .98f, 2.6f, .5f), new Vector4(2.38f, .74f, 2.1f, .45f), new Vector4(-2.62f, .16f, 1.4f, .35f) }) { var sh = LmAdd(m, "Bong", _shadow, q.x, q.y, UPRIGHT_LAYER, 1); sh.transform.localScale = new Vector3(q.z / 2, q.w / 2, 1); sh.color = new Color(1, 1, 1, .45f); }
        Part("Than_May", "Lm_Rice_Machine", -1.35f, .92f, 3); Part("Dong_Co", "Lm_Rice_Engine", 2.38f, .70f, 4); LmAdd(m, "Banh_Da", LmSpr("Lm_Rice_Flywheel"), FLY.x, FLY.y, UPRIGHT_LAYER, 5); LmAdd(m, "Puli", LmSpr("Lm_Rice_Pulley"), PUL.x, PUL.y, UPRIGHT_LAYER, 5);
        var bs = SheetSprites(LM + "Lm_Rice_Belt.png"); LmAdd(m, "Day_Cu_Roa", bs[0], (FLY.x + PUL.x) * .5f, (FLY.y + PUL.y) * .5f, UPRIGHT_LAYER, 6); var st = SheetSprites(LM + "Lm_Rice_Stream.png"); LmAdd(m, "Dong_Gao", st[0], -2.44f, 1.50f, UPRIGHT_LAYER, 7); Part("Thung_Gao", "Lm_Rice_Basket", -2.62f, .10f, 6);

        // một clip điều khiển cả cụm: bánh đà, puli quay đúng tỉ lệ, thân máy và động cơ rung, dây và gạo chạy
        const float T = 3f; var c = new AnimationClip { frameRate = 30, name = "Lm_Rice_Mill" }; Cv(c, "Banh_Da", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Linear(0, 0, T, -360 * 3)); Cv(c, "Puli", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Linear(0, 0, T, -360 * 7));
        void Shake(string n, float amp, int hz) { var t = m.Find(n).localPosition; var kx = new List<Keyframe>(); var ky = new List<Keyframe>(); int N = (int)(T * hz) * 2; for (int i = 0; i <= N; i++) { float s = i == N ? 0 : Mathf.Sin(i * 2.399f), e = i % 2 == 0 ? 1 : -1; kx.Add(new Keyframe(i * T / N, t.x + (i == 0 || i == N ? 0 : s * amp * .6f))); ky.Add(new Keyframe(i * T / N, t.y + (i == 0 || i == N ? 0 : e * amp * (.7f + .3f * s)))); } Cv(c, n, typeof(Transform), "m_LocalPosition.x", new AnimationCurve(kx.ToArray())); Cv(c, n, typeof(Transform), "m_LocalPosition.y", new AnimationCurve(ky.ToArray())); Cv(c, n, typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0, T, 0)); }
        Shake("Than_May", .022f, 7); Shake("Dong_Co", .030f, 9); void Swap(string n, Sprite[] s, float fps) { int N = Mathf.RoundToInt(T * fps); var k = new ObjectReferenceKeyframe[N + 1]; for (int i = 0; i <= N; i++) k[i] = new ObjectReferenceKeyframe { time = i / fps, value = s[i % s.Length] }; AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve(n, typeof(SpriteRenderer), "m_Sprite"), k); }
        Swap("Day_Cu_Roa", bs, 16); Swap("Dong_Gao", st, 14); Loop(c, A4 + "Anim/Lm_Rice_Mill.anim"); Anim(m.gameObject, Controller("Lm_Rice_Mill"));
        var sm = Smoke("Khoi_Dong_Co", m, new Vector3(3.24f, 2.62f, 0), 3.4f, .20f, .62f, 1.7f, new Color(.93f, .93f, .95f, .55f)); sm.GetComponent<ParticleSystemRenderer>().sortingOrder = 8;
        var du = Particles("Bui_Cam", m, new Vector3(-2.5f, 1.12f, 0), "Puff", UPRIGHT_LAYER, 8, 6, 1.1f, new Color(1, .96f, .84f, .42f), .16f, .38f, .35f, new Vector3(.5f, .1f, 0));
    }
}
#endif
