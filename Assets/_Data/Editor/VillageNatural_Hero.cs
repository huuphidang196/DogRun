// Player mới (cậu bé đội nón lá, khăn rằn): xử lý ảnh, tạo 4 clip, bản sao animator, rồi nhân bản Player trong scene.
// Prefab Player gốc và animator gốc KHÔNG bị đụng tới. Trên bản sao chỉ phần hình (Char_Model) thay đổi.
#if UNITY_EDITOR
#pragma warning disable 618
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VillageNatural
{
    private const string HERO_ART = A4 + "Player/", HERO_ANIM = "Assets/_Data/Animation/1.Player/", HERO_CTRL = "Assets/_Data/Animation/Sprite_Model_03.controller", HERO_NAME = "Player_NonLa";
    private const float HERO_PPU = 88f;                    // Player có scale .8 nên khoảng 110 px / unit: gần gấp đôi mật độ màn hình điện thoại, kèm mipmap nên nét mà không răng cưa
    private const float HERO_FOOT = 1.28f;                 // bàn chân thấp hơn tâm bấy nhiêu, bằng Player cũ để khớp collider
    private const float HERO_HAT = 1.80f;                  // bề rộng vành nón (unit trong toạ độ của Player): thước chung để mọi động tác cùng một cỡ người

    private enum Anchor { Foot, Body }                     // Foot: giữ mũi chân trước đứng yên; Body: giữ thân áo đứng yên (khi chạy)

    public static string ImportHero(string raw)
    {
        Directory.CreateDirectory(HERO_ART); var skin = Img.Load(raw + "/h2_idle.png"); var l = new List<string>();
        // hat: bề rộng vành nón đo trên ảnh gốc (pixel) ở khung đội nón ngay ngắn
        l.Add(Hero("Player_03_Idle", 4, 2, Anchor.Foot, null, new[] { 0, 1, 2, 7 }, null, raw + "/h2_idle.png:286"));
        // 8 khung chạy (nón nhún theo bước) + 4 khung khác mắt: khép hờ, chớp, liếc lại phía sau
        l.Add(Hero("Player_03_Run", 4, 2, Anchor.Body, skin, new[] { 0, 1, 2, 3, 4, 5, 6, 7, 10, 11, 13, 14 }, RunBob, raw + "/h6_runb.png:294", raw + "/h6_eyesb.png:294"));
        l.Add(Hero("Player_03_Throw", 3, 2, Anchor.Foot, skin, null, null, raw + "/h5_throwb.png:301"));
        l.Add(Hero("Player_03_Fishing", 2, 2, Anchor.Foot, skin, null, null, raw + "/h6_sitb.png:355"));

        // số khung, thời gian giữ (giây)
        HeroClip("Player_03_Idle", true, 0, .50f, 1, .20f, 2, .45f, 1, .20f, 0, .45f, 3, .60f);                                // hít vào, thở ra, mỉm cười
        HeroClip("Player_03_Run", true, 0, .095f, 1, .095f, 2, .095f, 3, .095f, 4, .095f, 5, .095f, 6, .095f, 7, .095f,               // một vòng chạy ~0,76 giây
            0, .095f, 1, .095f, 8, .095f, 9, .095f, 4, .095f, 10, .095f, 11, .095f, 7, .095f);                                      // vòng thứ hai: chớp mắt, rồi liếc lại sau
        HeroClip("Player_03_Throw", false, 0, .09f, 1, .10f, 2, .13f, 3, .13f, 4, .09f, 5, .06f);                                       // 0,6 giây, gần bằng clip ném cũ
        HeroClip("Player_03_Fishing", true, 0, .70f, 1, .35f, 2, .90f, 1, .35f, 0, .55f, 3, .16f, 0, .50f, 4, .35f, 5, 1.1f, 4, .35f);   // ngồi yên: thở nhẹ, chớp mắt, nhìn phao

        // animator: chép nguyên bản gốc (state, tham số, chuyển tiếp, tag) rồi chỉ thay clip
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(HERO_CTRL) == null) AssetDatabase.CopyAsset("Assets/_Data/Animation/Sprite_Model.controller", HERO_CTRL);
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(HERO_CTRL);
        foreach (var s in ac.layers[0].stateMachine.states) { var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(HERO_ANIM + "Player_03_" + s.state.name.Replace("Player_", "") + ".anim"); if (c == null) { l.Add("thiếu clip cho " + s.state.name); continue; } s.state.motion = c; }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets(); return string.Join("\n", l);
    }

    // Cân màu áo đỏ, quần xanh theo bộ ảnh chuẩn (mỗi lần sinh ảnh đậm nhạt hơi khác nhau)
    private static void MatchCloth(Img s, Img target)
    {
        float Red(Color c) => Smooth(2.6f, 3.2f, c.r / Mathf.Max(.02f, Mathf.Max(c.g, c.b))) * Smooth(.18f, .32f, c.r);
        float Green(Color c) => Smooth(.96f, 1.06f, c.g / Mathf.Max(.02f, c.r)) * Smooth(1.2f, 1.5f, c.g / Mathf.Max(.02f, c.b)) * Smooth(.10f, .2f, c.g);
        float Skin(Color c) => Smooth(.55f, .68f, c.r) * Smooth(1.06f, 1.12f, c.r / Mathf.Max(.02f, c.g)) * (1 - Smooth(1.5f, 1.7f, c.r / Mathf.Max(.02f, c.g))) * Smooth(1.06f, 1.14f, c.g / Mathf.Max(.02f, c.b));
        Vector3 Mean(Img i, Func<Color, float> w) { Vector3 v = Vector3.zero; float n = 1e-4f; for (int k = 0; k < i.p.Length; k += 3) if (i.p[k].a > 200) { Color c = i.p[k]; float m = w(c); if (m > .5f) { v += new Vector3(c.r, c.g, c.b); n++; } } return v / n; }
        foreach (var w in new Func<Color, float>[] { Red, Green, Skin })
        {
            Vector3 a = Mean(s, w), b = Mean(target, w); var g = b - a;                                  // dời màu chứ không nhân, để lưỡi và má hồng không bị ám
            for (int k = 0; k < s.p.Length; k++) { if (s.p[k].a < 6) continue; Color c = s.p[k]; float m = w(c); if (m <= 0) continue; var o = new Color(Mathf.Clamp01(c.r + g.x * Mathf.Clamp01(c.maxColorComponent * 1.6f)), Mathf.Clamp01(c.g + g.y * Mathf.Clamp01(c.maxColorComponent * 1.6f)), Mathf.Clamp01(c.b + g.z * Mathf.Clamp01(c.maxColorComponent * 1.6f)), c.a); s.p[k] = Color.Lerp(c, o, m); }
        }
    }

    private class Figure { public Img img; public float x, y; public int row; }      // x, y: điểm neo trong img (px ảnh gốc)

    // Tách từng nhân vật theo mảng hình liền nhau: tay, khăn có lấn sang ô bên cạnh cũng không bị cắt; giọt mồ hôi, hơi thở nhập vào người gần nhất
    private static List<Figure> Split(Img s, int cols, int rows, Anchor anchor)
    {
        int W = s.w, H = s.h; var id = new int[W * H]; var box = new List<RectInt>(); var area = new List<int>(); var st = new Stack<int>();
        for (int i = 0; i < id.Length; i++)
        {
            if (id[i] != 0 || s.p[i].a < 30) continue; int n = box.Count + 1, x0 = W, y0 = H, x1 = 0, y1 = 0, a = 0; st.Push(i); id[i] = n;
            while (st.Count > 0) { int k = st.Pop(), x = k % W, y = k / W; a++; x0 = Mathf.Min(x0, x); x1 = Mathf.Max(x1, x); y0 = Mathf.Min(y0, y); y1 = Mathf.Max(y1, y); for (int dy = -1; dy <= 1; dy++) for (int dx = -1; dx <= 1; dx++) { int u = x + dx, v = y + dy; if (u < 0 || v < 0 || u >= W || v >= H) continue; int q = v * W + u; if (id[q] == 0 && s.p[q].a >= 30) { id[q] = n; st.Push(q); } } }
            box.Add(new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1)); area.Add(a);
        }
        var order = new List<int>(); for (int i = 0; i < box.Count; i++) order.Add(i); order.Sort((a, b) => area[b].CompareTo(area[a])); var main = order.GetRange(0, cols * rows);
        main.Sort((a, b) => { int ra = Mathf.FloorToInt((H - box[a].center.y) / (H / (float)rows)), rb = Mathf.FloorToInt((H - box[b].center.y) / (H / (float)rows)); return ra != rb ? ra.CompareTo(rb) : box[a].center.x.CompareTo(box[b].center.x); });
        var owner = new int[box.Count + 1]; for (int i = 0; i < box.Count; i++)
        {
            int best = main.IndexOf(i); if (best < 0 && area[i] > 12) { float d0 = 1e9f; for (int m = 0; m < main.Count; m++) { var b = box[main[m]]; var c = box[i].center; float dx = Mathf.Max(0, Mathf.Max(b.xMin - c.x, c.x - b.xMax)), dy = Mathf.Max(0, Mathf.Max(b.yMin - c.y, c.y - b.yMax)), d = dx * dx + dy * dy; if (d < d0) { d0 = d; best = m; } } if (d0 > 90 * 90) best = -1; }
            owner[i + 1] = best + 1;
        }
        var l = new List<Figure>();
        for (int m = 0; m < main.Count; m++)
        {
            int x0 = W, y0 = H, x1 = 0, y1 = 0; for (int i = 0; i < box.Count; i++) if (owner[i + 1] == m + 1) { var b = box[i]; x0 = Mathf.Min(x0, b.xMin); y0 = Mathf.Min(y0, b.yMin); x1 = Mathf.Max(x1, b.xMax); y1 = Mathf.Max(y1, b.yMax); }
            var g = new Img(x1 - x0, y1 - y0); for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (id[y * W + x] != 0 && owner[id[y * W + x]] == m + 1) g.p[(y - y0) * g.w + x - x0] = s.p[y * W + x];
            var mb = box[main[m]]; float ax = 0, ay = mb.yMin - y0;
            if (anchor == Anchor.Body) { double sx = 0, n = 0; for (int k = 0; k < g.p.Length; k++) { var c = g.p[k]; if (c.a > 200 && c.r > 110 && c.r > c.g * 2.3f && c.r > c.b * 2.1f && k / g.w < g.h * .55f) { sx += k % g.w; n++; } } ax = (float)(sx / Math.Max(1, n)); }
            else { int band = Mathf.Max(3, mb.height / 22), lim = g.w; for (int y = (int)ay; y < ay + band; y++) for (int x = 0; x < lim; x++) if (g.p[y * g.w + x].a > 150) ax = Mathf.Max(ax, x); }
            l.Add(new Figure { img = g, x = ax, y = ay + y0, row = m / cols }); l[l.Count - 1].y = y0;      // tạm giữ đáy trên ảnh gốc, quy về mặt đất từng hàng ở dưới
        }
        // mặt đất của mỗi hàng = bàn chân thấp nhất trong hàng: khung đang bay vẫn ở trên không
        for (int r = 0; r < rows; r++) { float ground = 1e9f; foreach (var f in l) if (f.row == r) ground = Mathf.Min(ground, f.y); foreach (var f in l) if (f.row == r) f.y = (anchor == Anchor.Foot ? f.y : ground) - f.y; }
        return l;
    }

    // nhấp nhô (unit) và độ nghiêng đầu (độ, dương là ngửa ra sau) cho từng khung chạy
    private static readonly float[] RunBob = { .045f, 2.6f, .01f, .6f, -.03f, -2.6f, .015f, -.4f, .045f, 2.6f, .01f, .6f, -.03f, -2.6f, .015f, -.4f };

    // Nghiêng phần đầu + nón quanh cổ, phần thân giữ nguyên
    private static void HeadTilt(Figure f, float deg)
    {
        var g = f.img; const int P = 14; var o = new Img(g.w + P * 2, g.h + P); float nx = f.x + P, ny = g.h * .50f;
        for (int y = 0; y < o.h; y++)
            for (int x = 0; x < o.w; x++)
            {
                float a = -deg * Mathf.Deg2Rad * Smooth(ny, ny + 46, y), dx = x - nx, dy = y - ny, sx = nx + dx * Mathf.Cos(a) - dy * Mathf.Sin(a) - P, sy = ny + dx * Mathf.Sin(a) + dy * Mathf.Cos(a);
                o.p[y * o.w + x] = g.Sample(sx, sy);
            }
        f.img = o; f.x += P;
    }

    // Câu cá điềm đạm: mọi khung dùng chung MỘT hình ngồi, chỉ thay vùng mặt nên người không bị rung.
    // Cần câu dựng riêng thành một đường cong liền từ nắm tay tới ngọn, nằm sau nắm tay nên nhìn như đang cầm.
    private static List<Figure> CalmFishing(List<Figure> src)
    {
        var o = new List<Figure>(); var b = src[0];
        void Add(int face, float breath, float tip) { var f = new Figure { img = Face(b.img, src[face].img), x = b.x, y = 0, row = 0 }; WithRod(f, breath, tip); o.Add(f); }
        Add(0, 0, 0); Add(0, .5f, 5); Add(2, 1, 9); Add(1, 0, 0); Add(3, .5f, -4); Add(3, 1, -8); return o;
    }

    private static Img Face(Img a, Img b)
    {
        if (a == b) return a; var o = new Img(a.w, a.h); Array.Copy(a.p, o.p, a.p.Length); const float CX = 201, CY = 312, RX = 98, RY = 68; int bx = 0, by = 0; float best = 1e18f;
        for (int dy = -8; dy <= 8; dy++) for (int dx = -8; dx <= 8; dx++)            // căn theo tóc và vành mặt quanh vùng thay
            {
                float s = 0; for (int y = (int)(CY - RY * 1.5f); y < CY + RY * 1.5f; y += 3) for (int x = (int)(CX - RX * 1.5f); x < CX + RX * 1.5f; x += 3)
                    {
                        float r = new Vector2((x - CX) / RX, (y - CY) / RY).magnitude; if (r < .9f || x < 0 || y < 0 || x >= a.w || y >= a.h || x + dx < 0 || y + dy < 0 || x + dx >= b.w || y + dy >= b.h) continue;
                        var p = a.p[y * a.w + x]; var q = b.p[(y + dy) * b.w + x + dx]; s += Mathf.Abs(p.r - q.r) + Mathf.Abs(p.g - q.g) + Mathf.Abs(p.b - q.b) + Mathf.Abs(p.a - q.a);
                    }
                if (s < best) { best = s; bx = dx; by = dy; }
            }
        for (int y = 0; y < a.h; y++) for (int x = 0; x < a.w; x++)
            {
                float m = 1 - Smooth(.82f, 1.04f, new Vector2((x - CX) / RX, (y - CY) / RY).magnitude); int u = x + bx, v = y + by; if (m <= 0 || u < 0 || v < 0 || u >= b.w || v >= b.h) continue;
                if (a.p[y * a.w + x].a > 200 && b.p[v * b.w + u].a > 200) o.p[y * a.w + x] = Color32.Lerp(a.p[y * a.w + x], b.p[v * b.w + u], m);
            }
        return o;
    }

    // breath: 0..1 thân trên nhích lên theo nhịp thở; tip: ngọn cần và phao nhích lên (pixel ảnh gốc)
    private static void WithRod(Figure f, float breath, float tip)
    {
        const int PX = 20, DOWN = 150, TOP = 20, FLOAT = -96; var g = f.img; float Lift(float y) => breath * 6 * Smooth(75, 185, y);
        var hand = new Vector2(292, 166 + Lift(166)); var end = hand + new Vector2(1150, 236 + tip); var mid = hand + new Vector2(560, 196);          // dốc lên từ tay, thoải dần về ngọn
        const int N = 120; var q = new Vector2[N + 1]; for (int i = 0; i <= N; i++) { float t = i / (float)N; q[i] = (1 - t) * (1 - t) * hand + 2 * t * (1 - t) * mid + t * t * end; }
        var o = new Img((int)end.x + 60 + PX, g.h + DOWN + TOP); var flo = new Vector2(end.x, FLOAT + tip);
        Color gold = new Color(.93f, .70f, .27f), shade = new Color(.72f, .45f, .12f), ring = new Color(.55f, .32f, .09f), ink = new Color(.24f, .12f, .05f);
        System.Threading.Tasks.Parallel.For(0, o.h, yy =>
        {
            for (int xx = 0; xx < o.w; xx++)
            {
                var p = new Vector2(xx - PX + .5f, yy - DOWN + .5f); Color c = new Color(0, 0, 0, 0);
                void Over(Color t, float a) { if (a <= 0) return; float A = a + c.a * (1 - a); c = new Color((t.r * a + c.r * c.a * (1 - a)) / A, (t.g * a + c.g * c.a * (1 - a)) / A, (t.b * a + c.b * c.a * (1 - a)) / A, A); }
                // dây câu
                if (Mathf.Abs(p.x - end.x) < 12 && p.y < end.y && p.y > flo.y) { float d = Mathf.Abs(p.x - end.x); Over(new Color(.35f, .33f, .32f), .55f * (1 - Smooth(2.4f, 3.8f, d))); Over(new Color(.98f, .98f, .97f), 1 - Smooth(1.5f, 2.6f, d)); }
                // phao
                float r = (p - flo).magnitude; if (r < 30) { Over(ink, 1 - Smooth(19.5f, 21, r)); Over(p.y > flo.y + 1 ? new Color(.90f, .20f, .17f) : new Color(.98f, .97f, .95f), 1 - Smooth(15, 16.5f, r)); if (p.y > flo.y + 4) Over(new Color(1, .62f, .55f), .8f * (1 - Smooth(3, 5, (p - flo - new Vector2(-6, 8)).magnitude))); }
                if (Mathf.Abs(p.x - flo.x) < 8 && p.y > flo.y + 16 && p.y < flo.y + 32) { Over(ink, 1 - Smooth(5, 6.4f, Mathf.Abs(p.x - flo.x))); Over(new Color(.80f, .16f, .14f), 1 - Smooth(2.2f, 3.4f, Mathf.Abs(p.x - flo.x))); }
                // cần trúc
                if (p.x > hand.x - 14 && p.x < end.x + 14 && p.y > hand.y - 24 && p.y < Mathf.Max(end.y, mid.y) + 40)
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt((p.x - hand.x) / (end.x - hand.x) * N), 0, N); float best = 1e9f, bt = 0, side = 0;
                    for (int i = Mathf.Max(0, at - 8); i < Mathf.Min(N, at + 8); i++) { Vector2 e = q[i + 1] - q[i], w = p - q[i]; float h = Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude), d = (w - e * h).magnitude; if (d < best) { best = d; bt = (i + h) / N; side = (e.x * w.y - e.y * w.x) / e.magnitude; } }
                    float k = Mathf.Abs(Mathf.Repeat(bt * 10.5f + .5f, 1) - .5f) / 10.5f * 1160, rad = Mathf.Lerp(8.2f, 3.0f, bt) * (1 + .22f * (1 - Smooth(3, 7, k))), line = Mathf.Lerp(3.6f, 2.4f, bt);
                    Over(ink, 1 - Smooth(rad + line - .8f, rad + line + .8f, best)); Over(Color.Lerp(Color.Lerp(shade, gold, Smooth(-.7f, .5f, side / rad)), ring, .75f * (1 - Smooth(1.8f, 3.4f, k))), 1 - Smooth(rad - .8f, rad + .8f, best));
                }
                // cậu bé đè lên trên
                float sy = p.y; sy -= Lift(sy); Color m = g.Sample(p.x - .5f, sy - .5f); Over(m, m.a); if (c.a > .004f) o.p[yy * o.w + xx] = c;
            }
        });
        f.img = o; f.x += PX; f.y = DOWN;
    }

    private static string Hero(string name, int cols, int rows, Anchor anchor, Img match, int[] pick, float[] bob, params string[] files)
    {
        var fig = new List<Figure>(); float ppu = HERO_PPU;
        foreach (var f in files)
        {
            int cut = f.LastIndexOf(':'); float k = HERO_HAT * ppu / float.Parse(f.Substring(cut + 1), System.Globalization.CultureInfo.InvariantCulture); var src = Img.Load(f.Substring(0, cut)); if (match != null) MatchCloth(src, match); src.Clean(.25f, .75f);
            var all = Split(src, cols, rows, anchor); if (cols == 2) all = CalmFishing(all);
            foreach (var g in all) { if (bob != null) HeadTilt(g, bob[all.IndexOf(g) % 8 * 2 + 1]); int w = Mathf.Max(1, Mathf.RoundToInt(g.img.w * k)), h = Mathf.Max(1, Mathf.RoundToInt(g.img.h * k)); g.img = g.img.Resize(w, h); g.x *= k; g.y *= k; if (bob != null) g.y -= bob[all.IndexOf(g) % 8 * 2] * ppu; fig.Add(g); }
        }
        if (pick != null) { var t = new List<Figure>(); foreach (int i in pick) t.Add(fig[i]); fig = t; }
        // khung chung đủ chứa mọi dáng quanh điểm neo
        float L = 0, R = 0, D = 0, U = 0; foreach (var g in fig) { L = Mathf.Max(L, g.x); R = Mathf.Max(R, g.img.w - g.x); D = Mathf.Max(D, g.y); U = Mathf.Max(U, g.img.h - g.y); }
        int fw = Mathf.CeilToInt(L) + Mathf.CeilToInt(R) + 2, fh = Mathf.CeilToInt(D) + Mathf.CeilToInt(U) + 2, PAD = 4, best = 1; int W = 0, H = 0; long area = long.MaxValue;
        for (int c = 1; c <= fig.Count; c++) { int r = (fig.Count + c - 1) / c, w = Mathf.NextPowerOfTwo(c * (fw + PAD)), h = Mathf.NextPowerOfTwo(r * (fh + PAD)); if (w > 2048 || h > 2048) continue; if ((long)w * h < area || (long)w * h == area && Mathf.Abs(w - h) < Mathf.Abs(W - H)) { area = (long)w * h; best = c; W = w; H = h; } }
        // trục lật hình: giữa vành nón lúc đứng thẳng. Bù theo điểm neo để chân không trượt khi đổi động tác.
        float mid = anchor == Anchor.Body ? Mathf.CeilToInt(L) + .06f * ppu : Mathf.CeilToInt(L) - (cols == 2 ? .98f : .50f) * ppu; var pivot = new Vector2(mid / fw, (HERO_FOOT * ppu + Mathf.CeilToInt(D)) / fh); var o = new Img(W, H); var meta = new SpriteMetaData[fig.Count];
        for (int i = 0; i < fig.Count; i++)
        {
            int x = i % best * (fw + PAD) + PAD / 2, y = H - (i / best + 1) * (fh + PAD) + PAD / 2; o.Blit(fig[i].img, x + Mathf.CeilToInt(L) - Mathf.RoundToInt(fig[i].x), y + Mathf.CeilToInt(D) - Mathf.RoundToInt(fig[i].y));
            meta[i] = new SpriteMetaData { name = name + "_" + i, rect = new Rect(x, y, fw, fh), alignment = (int)SpriteAlignment.Custom, pivot = pivot };
        }
        string p = HERO_ART + name + ".png"; o.Save(p); ImportArtSprite(p, ppu, meta, true, 2048, TextureImporterFormat.ASTC_4x4);
        var im = (TextureImporter)AssetImporter.GetAtPath(p); im.filterMode = FilterMode.Trilinear; im.mipMapBias = -.5f; im.SaveAndReimport(); return name + " " + W + "x" + H + " khung " + fw + "x" + fh + " " + new FileInfo(p).Length / 1024 + "KB";
    }

    // beat: số khung, thời gian giữ, số khung, thời gian giữ...
    private static void HeroClip(string name, bool loop, params float[] beat)
    {
        var sp = SheetSprites(HERO_ART + name + ".png"); var c = new AnimationClip { frameRate = 60, name = name }; int n = beat.Length / 2; var k = new ObjectReferenceKeyframe[n + 1]; float t = 0;
        for (int i = 0; i < n; i++) { k[i] = new ObjectReferenceKeyframe { time = t, value = sp[(int)beat[i * 2]] }; t += beat[i * 2 + 1]; }
        k[n] = new ObjectReferenceKeyframe { time = t, value = k[n - 1].value };
        AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k);
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = loop; AnimationUtility.SetAnimationClipSettings(c, st); SaveAsset(c, HERO_ANIM + name + ".anim");
    }

    [MenuItem("Tools/Village Natural/9. Create Player Non La (ban sao, khong dung prefab goc)")]
    public static void CreateHero()
    {
        GameObject src = null, old = null;
        foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects()) { if (r.name == "Player" && r.GetComponent<PlayerCtrl>() != null) src = r; if (r.name == HERO_NAME) old = r; }
        if (src == null) { Debug.LogError("[Village Natural] Không thấy Player gốc trong scene"); return; }
        if (old != null) { Debug.LogWarning("[Village Natural] " + HERO_NAME + " đã có, giữ nguyên"); return; }
        bool on = src.activeSelf; src.SetActive(true); var go = UnityEngine.Object.Instantiate(src, src.transform.parent); go.name = HERO_NAME; if (PrefabUtility.IsPartOfPrefabInstance(go)) PrefabUtility.UnpackPrefabInstance(go, PrefabUnpackMode.Completely, InteractionMode.AutomatedAction);
        go.transform.SetSiblingIndex(src.transform.GetSiblingIndex() + 1); go.transform.position = src.transform.position; Undo.RegisterCreatedObjectUndo(go, "Create Player Non La");

        var m = go.transform.Find("Model/Char_Model"); var sr = m.GetComponent<SpriteRenderer>(); sr.sprite = SheetSprites(HERO_ART + "Player_03_Idle.png")[0]; m.GetComponent<Animator>().runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(HERO_CTRL);
        foreach (var c in m.GetComponentsInChildren<MonoBehaviour>(true)) if (c != null && c.GetType().Namespace != null && c.GetType().Namespace.StartsWith("UnityEngine.U2D")) c.enabled = false;      // xương và IK để đó, chỉ tắt vì hình mới là chuỗi ảnh
        src.SetActive(false); EditorSceneManager.MarkSceneDirty(go.scene); Selection.activeGameObject = go; Debug.Log("[Village Natural] Đã tạo " + HERO_NAME + ", Player gốc tắt đi (trước đó " + (on ? "đang bật" : "đang tắt") + ")");
    }
}
#endif
