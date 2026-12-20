// Nền làng: KHÔNG vẽ ảnh nền lớn nữa. Thay vào đó:
//   - 2 mặt nạ nhỏ (4 px / unit) ghi khoảng cách tới đường đất, sân gạch, luống, bờ ruộng, mép nước
//   - shader Village/Ground trộn 8 chất liệu 512 px theo mặt nạ -> phóng to vẫn nét
//   - lưới (mesh) men theo kênh, sông cho nước chảy đúng dòng; dải cỏ và bờ đá cũng là lưới uốn theo mép
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEngine;

public static partial class VillageNatural
{
    // Khung bản đồ theo toạ độ thiết kế (tâm cây đa = 0,0)
    public const float X0 = -122f, X1 = 104f, Y0 = -76f, Y1 = 100f;
    private const float RES = 6f;         // độ phân giải lưới khoảng cách (ô / unit)
    private const int MPX = 4;            // pixel mặt nạ trên 1 unit

    private const string SPR = "Assets/_Data/Sprites/3.Village_Asset_03/";
    private const string GEN = SPR + "V3_91_Natural_Ground/";
    private const string A4 = "Assets/_Data/Sprites/4.Village_Asset_04/";

    // ---------------------------------------------------------------- noise
    private static float Hash(int x, int y)
    {
        unchecked
        {
            uint h = (uint)(x * 374761393 + y * 668265263);
            h = (h ^ (h >> 13)) * 1274126177u;
            return ((h ^ (h >> 16)) & 0xffffff) / 16777215f;
        }
    }

    private static float VNoise(float x, float y)
    {
        int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y);
        float fx = x - ix, fy = y - iy;
        fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
        float a = Hash(ix, iy), b = Hash(ix + 1, iy), c = Hash(ix, iy + 1), d = Hash(ix + 1, iy + 1);
        return a + (b - a) * fx + (c - a) * fy + (a - b - c + d) * fx * fy;
    }

    private static float Fbm(float x, float y, int oct)
    {
        float s = 0, a = .5f, n = 0;
        for (int i = 0; i < oct; i++) { s += a * VNoise(x, y); n += a; a *= .5f; x = x * 2.03f + 17.1f; y = y * 2.03f + 9.7f; }
        return s / n;
    }

    private static float Smooth(float a, float b, float x)
    {
        float t = Mathf.Clamp01((x - a) / (b - a));
        return t * t * (3 - 2 * t);
    }

    private static float SMin(float a, float b, float k)
    {
        float h = Mathf.Max(k - Mathf.Abs(a - b), 0f) / k;
        return Mathf.Min(a, b) - h * h * k * .25f;
    }

    // ---------------------------------------------------------------- hình học
    public class Road
    {
        public float w;             // khoảng trống phải giữ (không nhà, rào, cây)
        public float vis;           // bề rộng phần đất nhìn thấy; phần còn lại là cỏ, vẫn chạy được
        public bool rut;            // có vệt bánh xe
        public Vector2[] line;      // tim đường đã làm mượt
        public Rect box;
    }

    private static Vector2[] Curve(float[] xy, float step, bool closed = false)
    {
        var c = new List<Vector2>();
        for (int i = 0; i < xy.Length; i += 2) c.Add(new Vector2(xy[i], xy[i + 1]));
        var r = new List<Vector2>();
        int n = c.Count, segs = closed ? n : n - 1;
        for (int i = 0; i < segs; i++)
        {
            Vector2 p1 = c[i], p2 = c[(i + 1) % n];
            Vector2 p0 = closed ? c[(i - 1 + n) % n] : (i > 0 ? c[i - 1] : p1 * 2 - p2);
            Vector2 p3 = closed ? c[(i + 2) % n] : (i + 2 < n ? c[i + 2] : p2 * 2 - p1);
            int k = Mathf.Max(1, Mathf.CeilToInt((p2 - p1).magnitude / step));
            for (int j = 0; j < k; j++)
            {
                float t = j / (float)k, t2 = t * t, t3 = t2 * t;
                r.Add(.5f * (2 * p1 + (p2 - p0) * t + (2 * p0 - 5 * p1 + 4 * p2 - p3) * t2 + (3 * p1 - p0 - 3 * p2 + p3) * t3));
            }
        }
        if (!closed) r.Add(c[n - 1]);
        return r.ToArray();
    }

    private static float DistLine(Vector2[] l, float x, float y, bool closed = false)
    {
        float best = 1e9f;
        int n = closed ? l.Length : l.Length - 1;
        for (int i = 0; i < n; i++)
        {
            Vector2 a = l[i], b = l[i + 1 == l.Length ? 0 : i + 1];
            float dx = b.x - a.x, dy = b.y - a.y, px = x - a.x, py = y - a.y;
            float q = dx * dx + dy * dy;
            float t = q < 1e-6f ? 0 : Mathf.Clamp01((px * dx + py * dy) / q);
            px -= dx * t; py -= dy * t;
            float d = px * px + py * py;
            if (d < best) best = d;
        }
        return Mathf.Sqrt(best);
    }

    private static bool InPoly(Vector2[] p, float x, float y)
    {
        bool c = false;
        for (int i = 0, j = p.Length - 1; i < p.Length; j = i++)
            if ((p[i].y > y) != (p[j].y > y) && x < (p[j].x - p[i].x) * (y - p[i].y) / (p[j].y - p[i].y) + p[i].x) c = !c;
        return c;
    }

    // Vùng đất/sân: bầu dục (box=false) hoặc chữ nhật bo góc (box=true), xoay rot độ
    public class Blob
    {
        public float x, y, rx, ry, rot; public bool box, crisp;   // crisp: mép gọn, không loang
        public float Dist(float px, float py)
        {
            float a = rot * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            px -= x; py -= y;
            float u = px * c + py * s, v = -px * s + py * c;
            if (!box)
            {
                float k = Mathf.Sqrt(u * u / (rx * rx) + v * v / (ry * ry));
                return (k - 1) * Mathf.Min(rx, ry);
            }
            float R = crisp ? .4f : 1.2f;
            float qx = Mathf.Abs(u) - rx + R, qy = Mathf.Abs(v) - ry + R;
            return Mathf.Sqrt(Mathf.Max(qx, 0) * Mathf.Max(qx, 0) + Mathf.Max(qy, 0) * Mathf.Max(qy, 0)) + Mathf.Min(Mathf.Max(qx, qy), 0) - R;
        }
    }

    private class Grid2
    {
        public int w, h; public float[] v;
        public Grid2() { w = Mathf.CeilToInt((X1 - X0) * RES) + 1; h = Mathf.CeilToInt((Y1 - Y0) * RES) + 1; v = new float[w * h]; }
        public void Fill(Func<float, float, float> f) =>
            Parallel.For(0, h, y => { for (int x = 0; x < w; x++) v[y * w + x] = f(X0 + x / RES, Y0 + y / RES); });
        public float At(float x, float y)
        {
            float u = Mathf.Clamp((x - X0) * RES, 0, w - 1.001f), t = Mathf.Clamp((y - Y0) * RES, 0, h - 1.001f);
            int ix = (int)u, iy = (int)t; float fx = u - ix, fy = t - iy; int i = iy * w + ix;
            return (v[i] * (1 - fx) + v[i + 1] * fx) * (1 - fy) + (v[i + w] * (1 - fx) + v[i + w + 1] * fx) * fy;
        }
    }

    // Đường biên của một vùng (phần bên trong nằm bên trái hướng đi)
    private class Contour
    {
        public readonly List<Vector2[]> loops = new List<Vector2[]>();
        public readonly List<bool> closed = new List<bool>();

        public Contour(Grid2 g)
        {
            var next = new Dictionary<long, long>(); var pts = new Dictionary<long, Vector2>(); var hasPrev = new HashSet<long>();
            int w = g.w, h = g.h;
            for (int y = 0; y < h - 1; y++)
                for (int x = 0; x < w - 1; x++)
                {
                    float bl = g.v[y * w + x], br = g.v[y * w + x + 1], tl = g.v[(y + 1) * w + x], tr = g.v[(y + 1) * w + x + 1];
                    int c = (bl < 0 ? 1 : 0) | (br < 0 ? 2 : 0) | (tr < 0 ? 4 : 0) | (tl < 0 ? 8 : 0);
                    if (c == 0 || c == 15) continue;
                    long B = ((long)(y * w + x) << 1), L = B | 1, T = ((long)((y + 1) * w + x) << 1), R = ((long)(y * w + x + 1) << 1) | 1;
                    Vector2 P(float fx, float fy) => new Vector2(X0 + (x + fx) / RES, Y0 + (y + fy) / RES);
                    void S(long a, long b)
                    {
                        next[a] = b; hasPrev.Add(b);
                        foreach (var e in new[] { a, b })
                            if (!pts.ContainsKey(e))
                                pts[e] = e == B ? P(bl / (bl - br), 0) : e == T ? P(tl / (tl - tr), 1) : e == L ? P(0, bl / (bl - tl)) : P(1, br / (br - tr));
                    }
                    switch (c)
                    {
                        case 1: S(B, L); break; case 2: S(R, B); break; case 3: S(R, L); break; case 4: S(T, R); break;
                        case 5: S(B, L); S(T, R); break; case 6: S(T, B); break; case 7: S(T, L); break; case 8: S(L, T); break;
                        case 9: S(B, T); break; case 10: S(R, B); S(L, T); break; case 11: S(R, T); break; case 12: S(L, R); break;
                        case 13: S(B, R); break; case 14: S(L, B); break;
                    }
                }
            var used = new HashSet<long>();
            var starts = new List<long>();
            foreach (var k in next.Keys) if (!hasPrev.Contains(k)) starts.Add(k);
            foreach (var k in next.Keys) starts.Add(k);
            foreach (var st in starts)
            {
                if (used.Contains(st)) continue;
                var l = new List<Vector2>(); long cur = st; bool cl = false;
                while (true)
                {
                    used.Add(cur); l.Add(pts[cur]);
                    if (!next.TryGetValue(cur, out long nx)) break;
                    if (nx == st) { cl = true; break; }
                    if (used.Contains(nx)) break;
                    cur = nx;
                }
                if (l.Count >= 8) Add(l, cl);
            }
        }

        private void Add(List<Vector2> l, bool cl)
        {
            for (int it = 0; it < 6; it++)
            {
                var m = new List<Vector2>(l); int n = l.Count;
                for (int i = 0; i < n; i++)
                {
                    if (!cl && (i == 0 || i == n - 1)) continue;
                    m[i] = l[i] * .5f + (l[(i - 1 + n) % n] + l[(i + 1) % n]) * .25f;
                }
                l = m;
            }
            loops.Add(l.ToArray()); closed.Add(cl);
        }
    }

    // ---------------------------------------------------------------- dữ liệu dùng chung khi dựng
    private static List<Road> _roads, _waterLines; private static List<Blob> _dirt, _brick, _soil, _ponds, _meadow;
    private static Grid2 _gDirt, _gWater, _gRoad, _gRut, _gClear;
    private static Vector2[] _ring;
    private static Contour _cDirt, _cWater;

    private static Grid2 _gBrick, _gSoil;
    private static void BuildFields()
    {
        _roads = new List<Road>(); _dirt = new List<Blob>(); _brick = new List<Blob>(); _soil = new List<Blob>(); _meadow = new List<Blob>();
        _waterLines = new List<Road>(); _ponds = new List<Blob>();
        DefineGround();
        foreach (var r in _roads) r.box = Bounds2(r.line, 9f + r.w);
        foreach (var r in _waterLines) r.box = Bounds2(r.line, 12f);
        _ring = Curve(CanalRing, 2f);

        _gWater = new Grid2(); _gWater.Fill(WaterDist);
        _gRoad = new Grid2(); _gClear = new Grid2(); _gRut = new Grid2(); _gDirt = new Grid2();
        _gRoad.Fill((x, y) =>
        {
            float d = 50f;
            foreach (var r in _roads) if (r.box.Contains(new Vector2(x, y))) d = SMin(d, DistLine(r.line, x, y) - r.vis * .5f, 2f);
            return d;
        });
        _gClear.Fill((x, y) =>
        {
            float d = 50f;
            foreach (var r in _roads) if (r.box.Contains(new Vector2(x, y))) d = Mathf.Min(d, DistLine(r.line, x, y) - r.w * .5f);
            foreach (var b in _dirt) d = Mathf.Min(d, b.Dist(x, y));
            return Mathf.Min(d, Mathf.Abs(x - TRACK_X) - 3.4f);
        });
        _gRut.Fill((x, y) =>
        {
            float d = 50f;
            foreach (var r in _roads) if (r.rut && r.box.Contains(new Vector2(x, y))) d = Mathf.Min(d, DistLine(r.line, x, y) + 3f * (1 - Smooth(2f, 5f, Mathf.Min((r.line[0] - new Vector2(x, y)).magnitude, (r.line[r.line.Length - 1] - new Vector2(x, y)).magnitude))));
            return d;
        });
        _gDirt.Fill((x, y) =>
        {
            float road = _gRoad.At(x, y), d = road;
            foreach (var b in _dirt) d = SMin(d, b.Dist(x, y) + .45f, 2f);
            d += (Fbm(x * .17f + 40, y * .17f, 3) - .5f) * 1.9f + (VNoise(x * .8f, y * .8f) - .5f) * .55f;
            if (road > .4f && d < 0) d += 2.4f * Smooth(.6f, .78f, Fbm(x * .26f + 90, y * .26f + 31, 2)) * Smooth(.4f, 2f, road);
            foreach (var b in _dirt) if (b.crisp) d = SMin(d, b.Dist(x, y) + (Fbm(x * .5f, y * .5f, 2) - .5f) * .7f, 1.2f);
            return Mathf.Max(d, Mathf.Max(1.5f - _gWater.At(x, y), 3f - Mathf.Abs(x - TRACK_X)));
        });
        DropSpecks(_gDirt, 260);
        _cDirt = new Contour(_gDirt); _cWater = new Contour(_gWater);
        // sân gạch và đất trồng: nền, dải cỏ ven đường và ranh đi lại đều đọc chung từ đây nên luôn khớp nhau
        _gSoil = new Grid2(); _gSoil.Fill((x, y) =>
        {
            float soil = 2; foreach (var s in _soil) soil = Mathf.Min(soil, s.crisp ? s.Dist(x, y) + (VNoise(x * 1.6f, y * 1.6f) - .5f) * .12f : s.Dist(x, y) + (Fbm(x * .5f, y * .5f, 2) - .5f) * 1.2f + (VNoise(x * .21f + 3, y * .21f) - .5f) * Mathf.Min(3f, s.rx * .5f)); return soil;
        });
        _gBrick = new Grid2(); _gBrick.Fill((x, y) =>
        {
            float brick = 2; foreach (var s in _brick) { float q = s.Dist(x, y); if (q < 2.4f) brick = Mathf.Min(brick, s.crisp ? q : q + .35f + (Fbm(x * .33f, y * .33f + 20, 3) - .5f) * 3.2f + (VNoise(x * 2.1f, y * 2.1f) - .5f) * .55f); } return brick;
        });
    }

    // Xoá các đốm đất / đốm cỏ quá nhỏ (dưới minCells ô lưới), để viền cỏ không bị vụn
    private static void DropSpecks(Grid2 g, int minCells)
    {
        var seen = new bool[g.v.Length]; var st = new Stack<int>(); var comp = new List<int>();
        for (int i = 0; i < g.v.Length; i++)
        {
            if (seen[i]) continue;
            bool neg = g.v[i] < 0; comp.Clear(); st.Push(i); seen[i] = true;
            while (st.Count > 0)
            {
                int k = st.Pop(), x = k % g.w, y = k / g.w; comp.Add(k);
                for (int d = 0; d < 4; d++)
                {
                    int nx = x + (d == 0 ? 1 : d == 1 ? -1 : 0), ny = y + (d == 2 ? 1 : d == 3 ? -1 : 0);
                    if (nx < 0 || ny < 0 || nx >= g.w || ny >= g.h) continue;
                    int n = ny * g.w + nx; if (!seen[n] && g.v[n] < 0 == neg) { seen[n] = true; st.Push(n); }
                }
            }
            if (comp.Count < minCells) foreach (int k in comp) g.v[k] = neg ? .4f : -.4f;
        }
    }

    private static Rect Bounds2(Vector2[] l, float pad)
    {
        float a = 1e9f, b = 1e9f, c = -1e9f, d = -1e9f;
        foreach (var p in l) { a = Mathf.Min(a, p.x); b = Mathf.Min(b, p.y); c = Mathf.Max(c, p.x); d = Mathf.Max(d, p.y); }
        return new Rect(a - pad, b - pad, c - a + pad * 2, d - b + pad * 2);
    }

    private static float BankX(float y)
    {
        for (int i = 0; i < RiverBank.Length - 2; i += 2)
            if (y <= RiverBank[i + 1] && y >= RiverBank[i + 3])
                return Mathf.Lerp(RiverBank[i], RiverBank[i + 2], (RiverBank[i + 1] - y) / (RiverBank[i + 1] - RiverBank[i + 3]));
        return 80f;
    }

    private static float WaterDist(float x, float y)
    {
        float d = 12f;
        foreach (var r in _waterLines) if (r.box.Contains(new Vector2(x, y))) d = SMin(d, DistLine(r.line, x, y) - r.w * .5f, 1.5f);
        d = SMin(d, Mathf.Clamp((BankX(y) - x) * .85f, -20f, 20f), 2.5f);
        foreach (var b in _ponds) d = Mathf.Min(d, b.Dist(x, y));
        return d + (Fbm(x * .21f, y * .21f + 70, 2) - .5f) * 1.5f;
    }

    // ---------------------------------------------------------------- mặt nạ
    // khoảng cách vào trong thửa ruộng (bờ ruộng ở ~0.62) và loại ruộng
    private static float Paddy(float x, float y, float dw, float dd, out int type)
    {
        type = 1;
        if (dw < 1.2f || InPoly(_ring, x, y)) return 0;
        float qx = x + (Fbm(x * .05f, y * .05f + 8, 2) - .5f) * 9f, qy = y + (Fbm(x * .05f + 30, y * .05f, 2) - .5f) * 8f;
        const float FH = 10.5f, FW = 17f;
        float v = qy / FH; int r = Mathf.FloorToInt(v); float off = Hash(r, 5) * FW;
        float u = (qx + off) / FW; int c = Mathf.FloorToInt(u); float fu = u - c, fv = v - r;
        float e = Mathf.Min(Mathf.Min(fu, 1 - fu) * FW, Mathf.Min(fv, 1 - fv) * FH) + (VNoise(x * 1.3f, y * 1.3f) - .5f) * .35f;
        float n = (VNoise(x * .7f, y * .7f) - .5f) * .6f;
        e = Mathf.Min(e, dw - 2.1f + n); e = Mathf.Min(e, dd - .9f + n); e = Mathf.Min(e, Mathf.Abs(x - TRACK_X) - 4.2f + n);
        foreach (var b in _meadow) e = Mathf.Min(e, b.Dist(x, y) + n);
        type = PaddyType((c + .5f) * FW - off, (r + .5f) * FH, Hash(r + 31, c + 7));
        return e;
    }

    private static void WriteMasks()
    {
        int W = (int)((X1 - X0) * MPX), H = (int)((Y1 - Y0) * MPX); var a = new Color32[W * H]; var b = new Color32[W * H];
        byte E(float v, float lo, float hi) => (byte)Mathf.Clamp((int)((v - lo) / (hi - lo) * 255f + .5f), 0, 255);
        Parallel.For(0, H, j =>
        {
            for (int i = 0; i < W; i++)
            {
                float x = X0 + (i + .5f) / MPX, y = Y0 + (j + .5f) / MPX, dw = _gWater.At(x, y), dd = _gDirt.At(x, y);
                float soil = _gSoil.At(x, y), brick = _gBrick.At(x, y);
                float e = Paddy(x, y, dw, dd, out int type);
                float tone = .5f + (Fbm(x * .055f, y * .055f, 3) - .5f) * 1.25f + (Fbm(x * .35f + 11, y * .35f, 2) - .5f) * .35f;
                float rut = Mathf.Abs(_gRut.At(x, y) - 1.05f - .25f * (VNoise(x * .2f, y * .2f) - .5f));
                rut = (1 - Smooth(.05f, .6f, rut)) * Smooth(.3f, .55f, VNoise(x * .35f + 8, y * .35f));
                a[j * W + i] = new Color32(E(dd, -2, 2), E(brick, -2, 2), E(soil, -2, 2), E(e, 0, 2));
                b[j * W + i] = new Color32((byte)(type * 85), E(tone, 0, 1), E(rut, 0, 1), E(dw, -1, 3));
            }
        });
        Png(A4 + "Ground/Mask_A.png", W, H, a); Png(A4 + "Ground/Mask_B.png", W, H, b);
    }

    private static void Png(string path, int w, int h, Color32[] p)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path));
        var t = new Texture2D(w, h, TextureFormat.RGBA32, false); t.SetPixels32(p); File.WriteAllBytes(path, t.EncodeToPNG()); UnityEngine.Object.DestroyImmediate(t);
    }

    private static void ImportData(string path, bool repeat, bool mip, TextureImporterFormat android)
    {
        AssetDatabase.ImportAsset(path); var im = (TextureImporter)AssetImporter.GetAtPath(path);
        im.textureType = TextureImporterType.Default; im.sRGBTexture = false; im.alphaSource = TextureImporterAlphaSource.FromInput; im.alphaIsTransparency = false;
        im.mipmapEnabled = mip; im.npotScale = TextureImporterNPOTScale.None; im.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp; im.filterMode = FilterMode.Bilinear;
        im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.CompressedHQ;
        var s = im.GetPlatformTextureSettings("Android"); s.overridden = true; s.maxTextureSize = 2048; s.format = android; im.SetPlatformTextureSettings(s);
        im.SaveAndReimport();
    }

    // Vân nước lặp 256 px: R = mạng gợn (Worley), G = loang mềm
    private static void WriteWave()
    {
        const int N = 256; var p = new Color32[N * N];
        Vector2 Cell(int x, int y, int n, int sd) { int a = ((x % n) + n) % n, b = ((y % n) + n) % n; return new Vector2(x + .15f + .7f * Hash(a + sd, b * 3 + sd), y + .15f + .7f * Hash(a * 5 + sd, b + 71 + sd)); }
        float Edge(float u, float v, int n, int sd)
        {
            u *= n; v *= n; int cx = Mathf.FloorToInt(u), cy = Mathf.FloorToInt(v); float f1 = 9, f2 = 9;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
            { float d = (Cell(cx + i, cy + j, n, sd) - new Vector2(u, v)).magnitude; if (d < f1) { f2 = f1; f1 = d; } else if (d < f2) f2 = d; }
            return f2 - f1;
        }
        float PN(float u, float v, int n, int sd)
        {
            u *= n; v *= n; int ix = Mathf.FloorToInt(u), iy = Mathf.FloorToInt(v); float fx = u - ix, fy = v - iy; fx = fx * fx * (3 - 2 * fx); fy = fy * fy * (3 - 2 * fy);
            float H(int a, int b) => Hash(((a % n) + n) % n + sd * 7, ((b % n) + n) % n + sd * 13);
            return Mathf.Lerp(Mathf.Lerp(H(ix, iy), H(ix + 1, iy), fx), Mathf.Lerp(H(ix, iy + 1), H(ix + 1, iy + 1), fx), fy);
        }
        Parallel.For(0, N, y =>
        {
            for (int x = 0; x < N; x++)
            {
                float u = (x + .5f) / N, v = (y + .5f) / N, g = PN(u, v, 4, 1) * .5f + PN(u, v, 8, 2) * .3f + PN(u, v, 16, 3) * .2f;
                float wu = u + (PN(u, v, 5, 4) - .5f) * .12f, wv = v + (PN(u, v, 5, 5) - .5f) * .12f;
                float e = 1 - Smooth(.02f, .30f, Edge(wu, wv, 6, 9));
                p[y * N + x] = new Color32((byte)(255 * Mathf.Clamp01(e * (.35f + g))), (byte)(255 * Mathf.Clamp01((g - .5f) * 1.7f + .5f)), 0, 255);
            }
        });
        Png(A4 + "Ground/Wave.png", N, N, p);
    }

    // ---------------------------------------------------------------- lưới
    private class MeshB
    {
        public List<Vector3> v = new List<Vector3>(); public List<Vector2> uv = new List<Vector2>(), uv2 = new List<Vector2>(); public List<Color32> c = new List<Color32>(); public List<int> t = new List<int>();
        public int Vert(float x, float y, float u, float w, float alpha = 1, float speed = 1) { v.Add(new Vector3(x, y)); uv.Add(new Vector2(u, w)); uv2.Add(new Vector2(speed, 0)); c.Add(new Color32(255, 255, 255, (byte)(255 * Mathf.Clamp01(alpha)))); return v.Count - 1; }
        public void Quad(int a, int b, int c0, int d) { t.Add(a); t.Add(b); t.Add(c0); t.Add(a); t.Add(c0); t.Add(d); }
        public Mesh Save(string name, bool wantUv = true, bool wantUv2 = false)
        {
            string path = A4 + "Ground/" + name + ".asset"; var m = AssetDatabase.LoadAssetAtPath<Mesh>(path); bool isNew = m == null; if (isNew) m = new Mesh();
            m.Clear(); m.name = name; m.indexFormat = v.Count > 65000 ? UnityEngine.Rendering.IndexFormat.UInt32 : UnityEngine.Rendering.IndexFormat.UInt16;
            m.SetVertices(v); if (wantUv) { m.SetUVs(0, uv); m.SetColors(c); } if (wantUv2) m.SetUVs(1, uv2); m.SetTriangles(t, 0); m.RecalculateBounds();
            if (isNew) AssetDatabase.CreateAsset(m, path); else EditorUtility.SetDirty(m);
            return m;
        }
    }

    // Lấy lại mẫu đường theo bước đều
    private static List<Vector2> Resample(Vector2[] l, bool closed, float step, out float len)
    {
        int n = l.Length; len = 0; for (int i = 0; i < (closed ? n : n - 1); i++) len += (l[(i + 1) % n] - l[i]).magnitude;
        int k = Mathf.Max(2, Mathf.RoundToInt(len / step)); float st = len / k, want = 0, run = 0; var r = new List<Vector2>();
        for (int i = 0; i < (closed ? n : n - 1) && r.Count < k + (closed ? 0 : 1); i++)
        {
            Vector2 a = l[i], b = l[(i + 1) % n]; float q = (b - a).magnitude;
            while (want <= run + q + 1e-4f && r.Count < k + (closed ? 0 : 1)) { r.Add(Vector2.Lerp(a, b, q < 1e-6f ? 0 : (want - run) / q)); want += st; }
            run += q;
        }
        return r;
    }

    // Dải uốn theo đường biên. outer: bề rộng phía ngoài vùng, inner: phía trong; v = 1 ở mép ngoài
    private static void StripMesh(Contour c, string name, float outer, float inner, float tile, float outerAlpha, Func<Vector2, bool> keep)
    {
        var m = new MeshB();
        for (int l = 0; l < c.loops.Count; l++)
        {
            var p = Resample(c.loops[l], c.closed[l], .55f, out float len); int n = p.Count; bool cl = c.closed[l]; if (n < 6) continue;
            float k = cl ? Mathf.Max(1, Mathf.Round(len / tile)) / len : 1 / tile, s = 0, off = cl ? 0 : Hash(l, 3); int pa = -1, pb = -1;
            for (int i = 0; i <= (cl ? n : n - 1); i++)
            {
                Vector2 q = p[i % n]; if (i > 0) s += (q - p[i - 1]).magnitude;
                Vector2 t0 = cl ? p[(i - 2 + n) % n] : p[Mathf.Max(0, i - 2)], t1 = cl ? p[(i + 2) % n] : p[Mathf.Min(n - 1, i + 2)], t = (t1 - t0).normalized, nr = new Vector2(t.y, -t.x);
                if (!keep(q)) { pa = -1; continue; }
                Vector2 o = q + nr * outer, w = q - nr * inner; float u = s * k + off;
                int a = m.Vert(o.x, o.y, u, 1, outerAlpha), b = m.Vert(w.x, w.y, u, 0);
                if (pa >= 0) m.Quad(pa, a, b, pb);
                pa = a; pb = b;
            }
        }
        m.Save(name);
        Debug.Log("[Village Natural] " + name + ": " + m.v.Count + " đỉnh");
    }

    private static void BuildMeshes()
    {
        Directory.CreateDirectory(A4 + "Ground");
        // nền: lưới ô 8 unit, bỏ ô toàn nước
        const float C = 8f; var g = new MeshB();
        for (float y = Y0; y < Y1; y += C)
            for (float x = X0; x < X1; x += C)
            {
                float x1 = Mathf.Min(x + C, X1), y1 = Mathf.Min(y + C, Y1); bool land = false;
                for (float b = y; b <= y1 && !land; b += 1f) for (float a = x; a <= x1; a += 1f) if (_gWater.At(a, b) > -.6f) { land = true; break; }
                if (land) g.Quad(g.Vert(x, y, 0, 0), g.Vert(x, y1, 0, 0), g.Vert(x1, y1, 0, 0), g.Vert(x1, y, 0, 0));
            }
        g.Save("Ground_Mesh", false);

        // nước: kênh men theo tim dòng, sông men theo bờ, ao gần như đứng yên
        var r = new MeshB(); float[] lat = { -9, -4, 1, 7, 15, 30 }; int cols = lat.Length; float s = 0; int prev = -1;
        for (float y = Y1; y >= Y0 - .1f; y -= 2f)
        {
            float bx = 0, bw = 0; for (float q = -26; q <= 26; q += 2) { float k = 1 - Mathf.Abs(q) / 28f; bx += BankX(Mathf.Clamp(y + q, Y0, Y1)) * k; bw += k; } bx /= bw; int at = r.v.Count;
            for (int i = 0; i < cols; i++) { float vx = i == cols - 1 ? X1 : Mathf.Min(bx + lat[i], X1 - cols + i); r.Vert(vx, y, s, vx - bx, 1, .8f); };
            if (prev >= 0) for (int i = 0; i < cols - 1; i++) r.Quad(prev + i, prev + i + 1, at + i + 1, at + i);
            prev = at; s += 2f;
        }
        foreach (var w in _waterLines)
        {
            var p = Resample(w.line, false, 1.5f, out _); float h = 5.2f; float[] lt = { -h, -1.8f, 1.8f, h }; prev = -1; s = 0;
            for (int i = 0; i < p.Count; i++)
            {
                Vector2 t = (p[Mathf.Min(p.Count - 1, i + 2)] - p[Mathf.Max(0, i - 2)]).normalized, nr = new Vector2(-t.y, t.x); if (i > 0) s += (p[i] - p[i - 1]).magnitude;
                float al = 1 - Smooth(BankX(p[i].y) - 3f, BankX(p[i].y) + 6f, p[i].x); int at = r.v.Count;
                for (int j = 0; j < 4; j++) r.Vert(p[i].x + nr.x * lt[j], p[i].y + nr.y * lt[j], s, lt[j], al, 1f);
                if (prev >= 0 && al + r.c[prev].a > 0) for (int j = 0; j < 3; j++) r.Quad(prev + j, prev + j + 1, at + j + 1, at + j);
                prev = at;
            }
        }
        foreach (var b in _ponds)
        {
            float w = b.rx + 1.6f, h = b.ry + 1.6f;
            r.Quad(r.Vert(b.x - w, b.y - h, 0, 0, 1, .14f), r.Vert(b.x - w, b.y + h, 0, h * 2, 1, .14f), r.Vert(b.x + w, b.y + h, w * 2, h * 2, 1, .14f), r.Vert(b.x + w, b.y - h, w * 2, 0, 1, .14f));
        }
        r.Save("Water_Mesh", true, true);

        StripMesh(_cDirt, "Grass_Fringe", .62f, .34f, 13f, 0f, p => _gWater.At(p.x, p.y) > .9f && !InSoil(p, .3f) && _gBrick.At(p.x, p.y) > .5f);
        StripMesh(_cWater, "Stone_Bank", .42f, .62f, 11f, 1f, p => p.x < X1 - .6f && p.y < Y1 - .6f && p.y > Y0 + .6f);
    }

    private static bool InSoil(Vector2 p, float pad) { foreach (var b in _soil) if (b.Dist(p.x, p.y) < pad) return true; return false; }

    [MenuItem("Tools/Village Natural/1. Bake Ground (ve lai nen)")]
    public static void BakeGround()
    {
        var sw = System.Diagnostics.Stopwatch.StartNew();
        BuildFields(); WriteMasks(); if (!File.Exists(A4 + "Ground/Wave.png")) WriteWave();
        ImportData(A4 + "Ground/Mask_A.png", false, false, TextureImporterFormat.ASTC_4x4); ImportData(A4 + "Ground/Mask_B.png", false, false, TextureImporterFormat.ASTC_4x4);
        ImportData(A4 + "Ground/Wave.png", true, true, TextureImporterFormat.ASTC_5x5);
        BuildMeshes(); GroundMaterials(); AssetDatabase.SaveAssets();
        Debug.Log("[Village Natural] Vẽ nền xong trong " + sw.ElapsedMilliseconds + " ms");
    }

    private static Material Mat(string name, string shader, Action<Material> set)
    {
        Directory.CreateDirectory(A4 + "Materials"); string p = A4 + "Materials/" + name + ".mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); var sh = Shader.Find(shader);
        bool isNew = m == null; if (isNew) m = new Material(sh); else if (m.shader != sh) m.shader = sh;
        if (isNew) { set(m); AssetDatabase.CreateAsset(m, p); } else { set(m); EditorUtility.SetDirty(m); }
        return m;
    }

    private static T Load<T>(string rel) where T : UnityEngine.Object => AssetDatabase.LoadAssetAtPath<T>(A4 + rel);
    private static Vector4 MapRect => new Vector4(X0 + ORIGIN.x, Y0 + ORIGIN.y, X1 - X0, Y1 - Y0);

    private static void GroundMaterials()
    {
        Mat("M_Ground", "Village/Ground", m => { m.SetTexture("_Mats", Load<Texture2DArray>("Ground/Ground_Materials.png")); m.SetTexture("_MaskA", Load<Texture2D>("Ground/Mask_A.png")); m.SetTexture("_MaskB", Load<Texture2D>("Ground/Mask_B.png")); m.SetVector("_MapRect", MapRect); });
        Mat("M_Water", "Village/Water", m => { m.SetTexture("_Wave", Load<Texture2D>("Ground/Wave.png")); m.SetTexture("_MaskB", Load<Texture2D>("Ground/Mask_B.png")); m.SetVector("_MapRect", MapRect); });
        Mat("M_CloudShadow", "Village/Cloud Shadow", m => m.SetTexture("_Wave", Load<Texture2D>("Ground/Wave.png")));
        const string U = "Universal Render Pipeline/2D/Sprite-Unlit-Default";
        Mat("M_GrassFringe", U, m => m.SetTexture("_MainTex", Load<Texture2D>("Ground/Strip_Grass.png")));
        Mat("M_StoneBank", U, m => m.SetTexture("_MainTex", Load<Texture2D>("Ground/Strip_Stone.png")));
        Mat("M_Rail", U, m => m.SetTexture("_MainTex", Load<Texture2D>("Train/Rail.png")));
        Mat("M_Platform", U, m => m.SetTexture("_MainTex", Load<Texture2D>("Train/Platform.png")));
        Mat("M_Tufts", U, m => m.SetTexture("_MainTex", Load<Texture2D>("Nature/Tufts.png")));
        Mat("M_Wind_Tree", "Village/Sprite Wind", m => { });
        Mat("M_Wind_Bush", "Village/Sprite Wind", m => m.SetFloat("_Sway", .09f));
        Mat("M_Flag", "Village/Sprite Wind", m => { m.SetFloat("_Sway", 0); m.SetFloat("_Flag", .03f); });
    }
}
#endif
