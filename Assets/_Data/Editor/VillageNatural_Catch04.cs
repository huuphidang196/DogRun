// Player 04 câu được cá: phao giật chìm, giật cần, cá vọt khỏi mặt nước, giơ tay mừng, ôm cá; cá to thì đứng bật dậy giơ cá.
// Người vẽ bằng ChatGPT (ArtSource/Player04/catch_seated.png, catch_stand.png), cá và bọt nước ở fish_splash.png.
// Cần trúc, dây, phao, gợn nước dựng bằng code giống hệt khung câu cá để nối liền với Player_04_Fishing.
// Toạ độ làm việc = px của khung câu đầu tiên trong fishing.png (gốc ở góc dưới trái khung, y = 0 ở đường bàn chân),
// mọi khung dựng ở cỡ này rồi mới thu về cỡ sprite (88 px / unit), lưới px sprite thẳng hàng với trục lật nên các khung không rung.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class VillageNatural
{
    // "bề rộng nón" quy đổi của từng ảnh, cùng thước với Player_04_Fishing (301): ngồi đo theo nón, đứng đo theo chiều cao (bằng Idle, 2,84 unit)
    private const float C4_FISH = 301, C4_SEAT = 269, C4_STAND = 464, C4_S = .947f;

    [MenuItem("Tools/Village Natural/14. Build Player 04 catch (cau duoc ca)")]
    public static void BuildCatch04Menu() => Debug.Log("[Village Natural] " + BuildCatch04());

    // ---------------------------------------------------------------- vải vẽ (màu chưa nhân alpha, như WithRod04)
    private class C4Cv
    {
        public readonly int w, h; public readonly float ox, oy; public readonly Color[] c;
        public C4Cv(float x0, float y0, float x1, float y1) { ox = -x0; oy = -y0; w = Mathf.CeilToInt(x1 - x0); h = Mathf.CeilToInt(y1 - y0); c = new Color[w * h]; }
        // chạy qua mọi px trong hộp (toạ độ làm việc), p = tâm px
        public void Each(float x0, float y0, float x1, float y1, Action<int, Vector2> f)
        {
            int i0 = Mathf.Max(0, Mathf.FloorToInt(x0 + ox)), i1 = Mathf.Min(w - 1, Mathf.CeilToInt(x1 + ox)), j0 = Mathf.Max(0, Mathf.FloorToInt(y0 + oy)), j1 = Mathf.Min(h - 1, Mathf.CeilToInt(y1 + oy));
            if (i1 < i0 || j1 < j0) return;
            Parallel.For(j0, j1 + 1, j => { for (int i = i0; i <= i1; i++) f(j * w + i, new Vector2(i + .5f - ox, j + .5f - oy)); });
        }
        public void Over(int k, Color t, float a) { c[k] = C4Over(c[k], t, a); }
    }

    private static Color C4Over(Color c, Color t, float a)
    {
        if (a <= 0) return c; a = Mathf.Min(1, a); float A = a + c.a * (1 - a);
        return new Color((t.r * a + c.r * c.a * (1 - a)) / A, (t.g * a + c.g * c.a * (1 - a)) / A, (t.b * a + c.b * c.a * (1 - a)) / A, A);
    }

    // ảnh đặt lên vải: điểm neo sa (px ảnh, gốc dưới trái) trùng da (toạ độ làm việc), phóng s, xoay rot độ quanh điểm neo.
    // lift: nhích phần thân trên (cao hơn bụng) lên bấy nhiêu px, như nhịp thở của khung câu cá.
    private static void C4Img(C4Cv cv, Img src, Vector2 sa, Vector2 da, float s, float rot = 0, float lift = 0, float alpha = 1)
    {
        var g = src; var a = sa; float sc = s;
        if (s < .999f) { int nw = Mathf.Max(1, Mathf.RoundToInt(src.w * s)), nh = Mathf.Max(1, Mathf.RoundToInt(src.h * s)); g = src.Resize(nw, nh); a = new Vector2(sa.x * nw / src.w, sa.y * nh / src.h); sc = 1; }
        float cs = Mathf.Cos(rot * Mathf.Deg2Rad), sn = Mathf.Sin(rot * Mathf.Deg2Rad);
        float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
        foreach (var k in new[] { new Vector2(0, 0), new Vector2(g.w, 0), new Vector2(0, g.h), new Vector2(g.w, g.h) })
        { var d = (k - a) * sc; var r = new Vector2(cs * d.x - sn * d.y, sn * d.x + cs * d.y) + da; x0 = Mathf.Min(x0, r.x); y0 = Mathf.Min(y0, r.y); x1 = Mathf.Max(x1, r.x); y1 = Mathf.Max(y1, r.y); }
        cv.Each(x0 - 2, y0 - 2, x1 + 2, y1 + 2 + lift, (k, p) =>
        {
            var d = p - da; if (lift != 0) d.y -= lift * Smooth(60, 170, d.y);
            var q = new Vector2(cs * d.x + sn * d.y, -sn * d.x + cs * d.y) / sc + a; Color m = g.Sample(q.x - .5f, q.y - .5f);
            if (m.a > .002f) cv.Over(k, m, m.a * alpha);
        });
    }

    // cần trúc: đường cong bậc hai a -> m -> e (gốc to ở a, ngọn nhỏ ở e), vẽ y như WithRod04: viền mực, sáng phía trên, đốt trúc
    private static void C4Rod(C4Cv cv, Vector2 a, Vector2 m, Vector2 e)
    {
        const float S = C4_S; const int N = 120; var q = new Vector2[N + 1]; float L = 0;
        for (int i = 0; i <= N; i++) { float t = i / (float)N; q[i] = (1 - t) * (1 - t) * a + 2 * t * (1 - t) * m + t * t * e; if (i > 0) L += (q[i] - q[i - 1]).magnitude; }
        float R = 8.2f * S * 1.22f + 3.6f * S + 2; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; foreach (var v in q) { x0 = Mathf.Min(x0, v.x); y0 = Mathf.Min(y0, v.y); x1 = Mathf.Max(x1, v.x); y1 = Mathf.Max(y1, v.y); }
        Color gold = new Color(.93f, .70f, .27f), shade = new Color(.72f, .45f, .12f), ring = new Color(.55f, .32f, .09f), ink = new Color(.24f, .12f, .05f);
        cv.Each(x0 - R, y0 - R, x1 + R, y1 + R, (k, p) =>
        {
            float best = 1e9f, bt = 0, side = 0;
            for (int i = 0; i < N; i++)
            {
                Vector2 s0 = q[i], s1 = q[i + 1]; if (p.x < Mathf.Min(s0.x, s1.x) - R || p.x > Mathf.Max(s0.x, s1.x) + R || p.y < Mathf.Min(s0.y, s1.y) - R || p.y > Mathf.Max(s0.y, s1.y) + R) continue;
                Vector2 ed = s1 - s0, w = p - s0; float hh = Mathf.Clamp01(Vector2.Dot(w, ed) / ed.sqrMagnitude), d = (w - ed * hh).magnitude;
                if (d < best) { best = d; bt = (i + hh) / N; side = (ed.x * w.y - ed.y * w.x) / ed.magnitude; }
            }
            if (best > R) return;
            float kk = Mathf.Abs(Mathf.Repeat(bt * 10.5f + .5f, 1) - .5f) / 10.5f * L, rad = Mathf.Lerp(8.2f, 3.0f, bt) * S * (1 + .22f * (1 - Smooth(3, 7, kk))), line = Mathf.Lerp(3.6f, 2.4f, bt) * S;
            cv.Over(k, ink, 1 - Smooth(rad + line - .8f, rad + line + .8f, best));
            cv.Over(k, Color.Lerp(Color.Lerp(shade, gold, Smooth(-.7f, .5f, side / rad)), ring, .75f * (1 - Smooth(1.8f, 3.4f, kk))), 1 - Smooth(rad - .8f, rad + .8f, best));
        });
    }

    // dây câu theo đường gấp khúc pts; đoạn dưới mặt nước wl mờ dần và ngả màu nước
    private static void C4Line(C4Cv cv, List<Vector2> pts, float wl)
    {
        const float R = 5; float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f; foreach (var v in pts) { x0 = Mathf.Min(x0, v.x); y0 = Mathf.Min(y0, v.y); x1 = Mathf.Max(x1, v.x); y1 = Mathf.Max(y1, v.y); }
        Color water = new Color(.12f, .48f, .62f);
        cv.Each(x0 - R, y0 - R, x1 + R, y1 + R, (k, p) =>
        {
            float best = 1e9f;
            for (int i = 0; i + 1 < pts.Count; i++)
            {
                Vector2 s0 = pts[i], s1 = pts[i + 1]; if (p.x < Mathf.Min(s0.x, s1.x) - R || p.x > Mathf.Max(s0.x, s1.x) + R || p.y < Mathf.Min(s0.y, s1.y) - R || p.y > Mathf.Max(s0.y, s1.y) + R) continue;
                Vector2 ed = s1 - s0, w = p - s0; float hh = ed.sqrMagnitude < 1e-6f ? 0 : Mathf.Clamp01(Vector2.Dot(w, ed) / ed.sqrMagnitude); best = Mathf.Min(best, (w - ed * hh).magnitude);
            }
            if (best > R) return; float u = p.y >= wl ? 1 : .6f * Mathf.Clamp01(1 - (wl - p.y) / 60);
            cv.Over(k, new Color(.35f, .33f, .32f), u * .55f * (1 - Smooth(2.4f, 3.8f, best)));
            cv.Over(k, p.y >= wl ? new Color(.98f, .98f, .97f) : Color.Lerp(new Color(.98f, .98f, .97f), water, .45f), u * (1 - Smooth(1.5f, 2.6f, best)));
        });
    }

    private static List<Vector2> C4Curve(Vector2 a, Vector2 m, Vector2 e, int n = 40)
    {
        var l = new List<Vector2>(); for (int i = 0; i <= n; i++) { float t = i / (float)n; l.Add((1 - t) * (1 - t) * a + 2 * t * (1 - t) * m + t * t * e); } return l;
    }

    // điểm cách đầu cuối của đường gấp khúc một đoạn dist (đo dọc theo đường)
    private static Vector2 C4Along(List<Vector2> pts, float dist)
    {
        for (int i = pts.Count - 1; i > 0; i--) { float l = (pts[i] - pts[i - 1]).magnitude; if (dist <= l) return Vector2.Lerp(pts[i], pts[i - 1], dist / l); dist -= l; }
        return pts[0];
    }

    // phao (như WithRod04): phần dưới mặt nước wl ngả màu nước, mờ hơn
    private static void C4Float(C4Cv cv, Vector2 flo, float wl)
    {
        const float S = C4_S; Color ink = new Color(.24f, .12f, .05f), water = new Color(.12f, .48f, .62f);
        cv.Each(flo.x - 24 * S, flo.y - 24 * S, flo.x + 24 * S, flo.y + 34 * S, (k, p) =>
        {
            bool under = p.y < wl; float kk = under ? .78f : 1; Color Sub(Color x) => under ? Color.Lerp(x, water, .5f) : x;
            float r = (p - flo).magnitude;
            if (r < 30 * S)
            {
                cv.Over(k, Sub(ink), kk * (1 - Smooth(19.5f * S, 21 * S, r))); cv.Over(k, Sub(p.y > flo.y + 1 ? new Color(.90f, .20f, .17f) : new Color(.98f, .97f, .95f)), kk * (1 - Smooth(15 * S, 16.5f * S, r)));
                if (p.y > flo.y + 4) cv.Over(k, Sub(new Color(1, .62f, .55f)), kk * .8f * (1 - Smooth(3, 5, (p - flo - new Vector2(-6, 8) * S).magnitude)));
            }
            if (Mathf.Abs(p.x - flo.x) < 8 && p.y > flo.y + 16 * S && p.y < flo.y + 32 * S)
            { cv.Over(k, Sub(ink), kk * (1 - Smooth(5, 6.4f, Mathf.Abs(p.x - flo.x)))); cv.Over(k, Sub(new Color(.80f, .16f, .14f)), kk * (1 - Smooth(2.2f, 3.4f, Mathf.Abs(p.x - flo.x)))); }
        });
    }

    // vành gợn dẹt theo phối cảnh quanh (cx, wl): back = nửa phía sau (vẽ trước phao, cá), còn lại là nửa phía trước
    private static void C4Ripples(C4Cv cv, float cx, float wl, float scale, float amp, bool back)
    {
        const float S = C4_S; float R = 80 * S * scale + 8; Color foam = new Color(.94f, .99f, 1f);
        cv.Each(cx - R, back ? wl : wl - R * .33f - 4, cx + R, back ? wl + R * .33f + 4 : wl, (k, p) =>
        {
            if (back != (p.y >= wl)) return; float er = new Vector2(p.x - cx, (p.y - wl) / .33f).magnitude;
            float v = .85f * (1 - Smooth(2.2f * S, 4.2f * S, Mathf.Abs(er - 30 * S * scale))) + .5f * (1 - Smooth(2f * S, 3.8f * S, Mathf.Abs(er - 52 * S * scale))) + .22f * (1 - Smooth(1.8f * S, 3.4f * S, Mathf.Abs(er - 74 * S * scale)));
            cv.Over(k, foam, Mathf.Clamp01(v * amp));
        });
    }

    // ---------------------------------------------------------------- ảnh nguồn
    private class C4Src { public Img img; public Vector2 anchor; public float s; public int cx0, cy1; }

    // cắt theo hộp (toạ độ trên-trái, gồm cả biên) + lề; neo: x = cột neo (mũi chân hoặc giữa nón), y = đáy bàn chân
    private static C4Src C4Cut(Img sheet, int x0, int y0, int x1, int y1, float ax, float feet, float s, int M = 8)
    {
        int cx0 = x0 - M, cy1 = y1 + M, w = x1 - x0 + 1 + 2 * M, h = y1 - y0 + 1 + 2 * M;
        return new C4Src { img = sheet.Crop(cx0, sheet.h - 1 - cy1, w, h), anchor = new Vector2(ax - cx0 + .5f, cy1 - feet), s = s, cx0 = cx0, cy1 = cy1 };
    }

    // một điểm trên ảnh nguồn (toạ độ trên-trái) đổi sang toạ độ làm việc khi neo của ảnh đặt tại da
    private static Vector2 C4Map(C4Src b, Vector2 da, float sx, float sy) => da + (new Vector2(sx - b.cx0 + .5f, b.cy1 - sy + .5f) - b.anchor) * b.s;

    private class C4Frame { public Img img; public Vector2 pivot; public string tag; }   // pivot: px trong img

    // thu vải về cỡ sprite: lưới px sprite đặt sao cho trục lật rơi đúng mép px, lấy trung bình theo diện tích
    private static C4Frame C4Down(C4Cv cv, Vector2 pivotW, float step, string tag)
    {
        int bi0 = cv.w, bj0 = cv.h, bi1 = -1, bj1 = -1;
        for (int j = 0; j < cv.h; j++) for (int i = 0; i < cv.w; i++) if (cv.c[j * cv.w + i].a > .01f) { bi0 = Mathf.Min(bi0, i); bi1 = Mathf.Max(bi1, i); bj0 = Mathf.Min(bj0, j); bj1 = Mathf.Max(bj1, j); }
        float bl = bi0 - cv.ox, br = bi1 + 1 - cv.ox, bb = bj0 - cv.oy, bt = bj1 + 1 - cv.oy;
        int mx = Mathf.CeilToInt((pivotW.x - bl) / step) + 1, my = Mathf.CeilToInt((pivotW.y - bb) / step) + 1;
        float X0 = pivotW.x - mx * step, Y0 = pivotW.y - my * step; int nw = Mathf.CeilToInt((br - X0) / step) + 1, nh = Mathf.CeilToInt((bt - Y0) / step) + 1;
        var o = new Img(nw, nh);
        Parallel.For(0, nh, y =>
        {
            for (int x = 0; x < nw; x++)
            {
                float fx0 = X0 + x * step + cv.ox, fx1 = fx0 + step, fy0 = Y0 + y * step + cv.oy, fy1 = fy0 + step, R = 0, G = 0, B = 0, A = 0, W = 0;
                for (int j = Mathf.FloorToInt(fy0); j < fy1; j++)
                    for (int i = Mathf.FloorToInt(fx0); i < fx1; i++)
                    {
                        float k = (Mathf.Min(i + 1, fx1) - Mathf.Max(i, fx0)) * (Mathf.Min(j + 1, fy1) - Mathf.Max(j, fy0)); if (k <= 0) continue; W += k;
                        if (i < 0 || j < 0 || i >= cv.w || j >= cv.h) continue; var c = cv.c[j * cv.w + i]; float a = c.a * k; R += c.r * a; G += c.g * a; B += c.b * a; A += a;
                    }
                if (A > 1e-4f) o.p[y * nw + x] = new Color32((byte)Mathf.Clamp(R / A * 255 + .5f, 0, 255), (byte)Mathf.Clamp(G / A * 255 + .5f, 0, 255), (byte)Mathf.Clamp(B / A * 255 + .5f, 0, 255), (byte)Mathf.Clamp(A / W * 255 + .5f, 0, 255));
            }
        });
        return new C4Frame { img = o, pivot = new Vector2(mx, my), tag = tag };
    }

    // xếp các khung (cỡ khác nhau) vào một ảnh luỹ thừa 2 nhỏ nhất, mỗi sprite giữ trục lật riêng
    private static string C4Pack(string name, List<C4Frame> fr)
    {
        const int PAD = 4; var order = new List<int>(); for (int i = 0; i < fr.Count; i++) order.Add(i); order.Sort((a, b) => fr[b].img.h.CompareTo(fr[a].img.h));
        int W = 0, H = 0; var pos = new Vector2Int[fr.Count]; long area = long.MaxValue;
        foreach (int tw in new[] { 512, 1024, 2048 })
        {
            int x = 0, y = 0, rowH = 0; var ps = new Vector2Int[fr.Count]; bool ok = true;
            foreach (int i in order) { int w = fr[i].img.w + PAD, h = fr[i].img.h + PAD; if (w > tw) { ok = false; break; } if (x + w > tw) { x = 0; y += rowH; rowH = 0; } ps[i] = new Vector2Int(x + PAD / 2, y + PAD / 2); x += w; rowH = Mathf.Max(rowH, h); }
            int th = Mathf.NextPowerOfTwo(y + rowH); if (!ok || th > 2048) continue;
            if ((long)tw * th < area) { area = (long)tw * th; W = tw; H = th; pos = ps; }
        }
        if (W == 0) return name + ": không xếp vừa 2048";
        var o = new Img(W, H); var meta = new SpriteMetaData[fr.Count];
        for (int i = 0; i < fr.Count; i++)
        {
            o.Blit(fr[i].img, pos[i].x, pos[i].y);
            meta[i] = new SpriteMetaData { name = name + "_" + i, rect = new Rect(pos[i].x, pos[i].y, fr[i].img.w, fr[i].img.h), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(fr[i].pivot.x / fr[i].img.w, fr[i].pivot.y / fr[i].img.h) };
        }
        string p = H4_ART + name + ".png"; o.Save(p); ImportArtSprite(p, HERO_PPU, meta, true, 2048, TextureImporterFormat.ASTC_4x4);
        var im = (TextureImporter)AssetImporter.GetAtPath(p); im.filterMode = FilterMode.Trilinear; im.mipMapBias = -.5f; im.SaveAndReimport();
        return name + " " + W + "x" + H + " " + fr.Count + " khung " + new FileInfo(p).Length / 1024 + "KB";
    }

    private static AnimationClip C4Clip(string name, bool loop, params (Sprite s, float t)[] beat)
    {
        var c = new AnimationClip { frameRate = 60, name = name }; var k = new ObjectReferenceKeyframe[beat.Length + 1]; float t = 0;
        for (int i = 0; i < beat.Length; i++) { k[i] = new ObjectReferenceKeyframe { time = t, value = beat[i].s }; t += beat[i].t; }
        k[beat.Length] = new ObjectReferenceKeyframe { time = t, value = beat[beat.Length - 1].s };
        AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k);
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = loop; AnimationUtility.SetAnimationClipSettings(c, st); return SaveAsset(c, HERO_ANIM + name + ".anim");
    }

    // ---------------------------------------------------------------- dựng
    public static string BuildCatch04()
    {
        const float S = C4_S; var log = new List<string>();
        float kF = H4_HAT * HERO_PPU / C4_FISH, step = 1 / kF, seat = C4_FISH / C4_SEAT, stand = C4_FISH / C4_STAND;

        // khung câu cá gốc: toạ độ làm việc = khung đầu, trục lật = giữa nón khung đầu, bàn chân thấp hơn trục HERO_FOOT (y như sheet Fishing)
        var fall = Split(Img.Load(H4_RAW + "fishing.png").Clean(.1f, .6f), 2, 2, Anchor.Foot);
        float toe0 = fall[0].x; var pivotW = new Vector2(HatCenter(fall[0].img), HERO_FOOT * HERO_PPU / kF);
        var foot = new Vector2(toe0, 0);
        var hand0 = new Vector2(283, 150); float FX = hand0.x + 1150 * S, WL = -96 * S;          // chỗ phao và mặt nước của khung câu
        log.Add("mũi chân " + toe0 + ", trục lật " + pivotW);

        // người: hộp, mũi chân / giữa nón, đáy bàn chân đo trên ảnh gốc (toạ độ trên-trái)
        var cs = Img.Load(H4_RAW + "catch_seated.png").Clean(.1f, .6f); var ct = Img.Load(H4_RAW + "catch_stand.png").Clean(.1f, .6f); var fs = Img.Load(H4_RAW + "fish_splash.png").Clean(.1f, .6f);
        var bHook = C4Cut(cs, 90, 41, 401, 460, 401, 460, seat);          // cá cắn: giật mình, hai nắm tay ở ngực
        var bYank = C4Cut(cs, 552, 52, 895, 461, 894, 461, seat);         // giật cần: ngả ra sau
        var bJoy = C4Cut(cs, 1045, 38, 1374, 459, 1374, 459, seat);       // giơ hai tay
        var bHold = C4Cut(cs, 90, 546, 404, 975, 404, 975, seat);         // ngồi ôm cá
        var bHop = C4Cut(cs, 1071, 500, 1357, 938, 1204, 938, seat);      // bật dậy ôm cá (neo giữa nón)
        var bUp0 = C4Cut(ct, 156, 21, 764, 838, 447, 838, stand);         // đứng giơ cá, mắt mở (neo giữa nón)
        var bUp1 = C4Cut(ct, 970, 21, 1577, 838, 1263.5f, 838, stand);    // mắt nhắm cười

        // cá dính lưỡi (hàng trên fish_splash, mỗi ô 1/4 bề ngang) và bọt nước (hàng dưới); neo cá = khoen lưỡi câu, neo bọt = giữa vòng sóng
        float cw = fs.w / 4f; int ch = fs.h / 2;
        C4Src Cell(int i, int row, float ax, float ay, float s) { int x0 = Mathf.RoundToInt(i * cw), x1 = Mathf.RoundToInt((i + 1) * cw) - 1; return C4Cut(fs, x0, row * ch, x1, row * ch + ch - 1, ax, ay, s, 0); }
        const float FISH = .5f, SPL = .68f;
        var fishA = Cell(0, 0, 330, 52, FISH); var fishB = Cell(1, 0, 805, 100, FISH); var fishC = Cell(2, 0, 1263, 182, FISH);
        var spl = new[] { Cell(0, 1, 222, 722, SPL), Cell(1, 1, 650, 735, SPL), Cell(2, 1, 1105, 735, SPL), Cell(3, 1, 1550, 740, SPL) };

        C4Cv New() => new C4Cv(-160, -440, FX + 260, 1040);
        void Boy(C4Cv cv, C4Src b, Vector2 da, float lift = 0) => C4Img(cv, b.img, b.anchor, da, b.s, 0, lift);
        void Splash(C4Cv cv, int i, float x, float sc = 1, float alpha = 1) => C4Img(cv, spl[i].img, spl[i].anchor, new Vector2(x, WL), spl[i].s * sc, 0, 0, alpha);
        void Fish(C4Cv cv, C4Src f, Vector2 hook, float rot) => C4Img(cv, f.img, f.anchor, hook, f.s, rot);

        // cần đã buông nằm trên ván, dây chùng thả phao lại xuống nước
        var rodA = new Vector2(40, 20); var rodM = new Vector2(600, 30); var rodE = new Vector2(1150, 28);
        void RestingRod(C4Cv cv, bool withFloat)
        {
            if (withFloat)
            {
                var flo = new Vector2(1225, WL); C4Ripples(cv, flo.x, WL, .7f, .55f, true); C4Float(cv, flo, WL);
                C4Line(cv, C4Curve(rodE, new Vector2(1205, -5), flo + new Vector2(0, 32 * S)), WL); C4Ripples(cv, flo.x, WL, .7f, .55f, false);
            }
            C4Rod(cv, rodA, rodM, rodE);
        }

        var A = new List<C4Frame>(); var B = new List<C4Frame>();

        // 1. cá cắn câu: dáng câu thường (mặt nhìn phao), ngọn cần bị kéo, phao chìm rồi nổi, gợn loang
        void Bite(float breath, float pull, float dip, float wave, bool splash)
        {
            var f = new Figure { img = fall[2].img, x = fall[2].x, y = 0, row = 0 }; WithRod04(f, breath, 0, pull, dip, wave);
            var cv = New(); C4Img(cv, f.img, new Vector2(f.x, f.y), foot, 1);
            if (splash) Splash(cv, 0, FX, .7f, .95f);
            A.Add(C4Down(cv, pivotW, step, "bite"));
        }
        Bite(.5f, 12, .5f, .4f, false); Bite(.5f, 3, .05f, .9f, false); Bite(.3f, 24, 1.1f, 1.2f, true); Bite(.3f, 9, .4f, 1.5f, false);

        // 2. giật mình nắm chặt cần, ngọn cong gập về phía nước, phao bị lôi chìm hẳn
        {
            var cv = New(); var lf = C4Map(bHook, foot, 322, 335); var rf = C4Map(bHook, foot, 365, 330);
            var tip = new Vector2(1300, 215); var mid = lf + (rf - lf).normalized * 560 + new Vector2(0, 90); var flo = new Vector2(FX - 8, WL - 28);
            C4Ripples(cv, flo.x, WL, 1.35f, 1, true); C4Float(cv, flo, WL); C4Line(cv, new List<Vector2> { tip, flo + new Vector2(0, 32 * S) }, WL);
            Splash(cv, 0, flo.x, .8f); C4Ripples(cv, flo.x, WL, 1.35f, 1, false);
            C4Rod(cv, lf, mid, tip); Boy(cv, bHook, foot); A.Add(C4Down(cv, pivotW, step, "hook"));
        }
        // 3. ngả người giật cần lên, cá vọt khỏi mặt nước giữa quầng bọt, phao bị kéo theo trên dây
        void Yank(float deg, float len, Vector2 tip, C4Src fish, Vector2 hook, float rot, int sp, float ripple)
        {
            var cv = New(); var lf = C4Map(bYank, foot, 768, 298); var mid = lf + new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)) * len;
            var line = new List<Vector2> { tip, hook }; var flo = C4Along(line, 190 * S);
            C4Ripples(cv, FX, WL, ripple, 1, true);
            if (sp == 1) { Fish(cv, fish, hook, rot); Splash(cv, sp, FX); }       // cá còn ló khỏi quầng bọt: bọt che đuôi
            else { Splash(cv, sp, FX); Fish(cv, fish, hook, rot); }
            C4Ripples(cv, FX, WL, ripple, 1, false);
            C4Line(cv, line, -1e9f); C4Float(cv, flo, -1e9f); C4Rod(cv, lf, mid, tip); Boy(cv, bYank, foot); A.Add(C4Down(cv, pivotW, step, "yank"));
        }
        Yank(30, 560, new Vector2(1190, 640), fishA, new Vector2(1405, 175), 8, 1, 1.4f);
        Yank(42, 520, new Vector2(1050, 790), fishB, new Vector2(930, 430), 32, 2, 1.6f);
        // 4. buông cần giơ hai tay mừng, cá bay về phía cậu bé, mặt nước còn loang
        {
            var cv = New(); var hook = new Vector2(600, 480); var line = C4Curve(rodE, new Vector2(990, 540), hook); var flo = C4Along(line, 190 * S);
            C4Ripples(cv, FX, WL, 1.7f, .8f, true); Splash(cv, 3, FX, 1, .9f); C4Ripples(cv, FX, WL, 1.7f, .8f, false);
            C4Rod(cv, rodA, rodM, rodE); C4Line(cv, line, -1e9f); C4Float(cv, flo, -1e9f); Boy(cv, bJoy, foot); Fish(cv, fishC, hook, -10);
            A.Add(C4Down(cv, pivotW, step, "joy"));
        }
        // 5. ngồi ôm cá (2 khung nhấp nhô), bật dậy, đứng giơ cá (mắt mở / nhắm cười)
        void Joy(C4Src b, Vector2 da, float lift, string tag) { var cv = New(); RestingRod(cv, true); Boy(cv, b, da, lift); B.Add(C4Down(cv, pivotW, step, tag)); }
        Joy(bHold, foot, 0, "hold"); Joy(bHold, foot, 6, "hold+");
        Joy(bHop, new Vector2(pivotW.x, 45), 0, "hop");
        Joy(bUp0, new Vector2(pivotW.x, 0), 0, "stand"); Joy(bUp1, new Vector2(pivotW.x, 0), 0, "stand-eyes");

        log.Add(C4Pack("Player_04_Catch", A)); log.Add(C4Pack("Player_04_CatchJoy", B));
        var sa = SheetSprites(H4_ART + "Player_04_Catch.png"); var sb = SheetSprites(H4_ART + "Player_04_CatchJoy.png");
        if (sa.Length != A.Count || sb.Length != B.Count) return string.Join("\n", log) + "\nthiếu sprite sau khi nhập";

        // clip: chuỗi câu được (không lặp, ~1,3 giây) rồi ngồi ôm cá hoặc đứng mừng (lặp) cho tới khi bảng tắt
        var cCatch = C4Clip("Player_04_Catch", false, (sa[0], .10f), (sa[1], .09f), (sa[2], .12f), (sa[3], .09f), (sa[2], .10f), (sa[4], .22f), (sa[5], .10f), (sa[6], .12f), (sa[7], .16f), (sb[0], .20f));
        var cHold = C4Clip("Player_04_CatchHold", true, (sb[0], .45f), (sb[1], .35f));
        var cCheer = C4Clip("Player_04_CatchCheer", true, (sb[2], .20f), (sb[3], .32f), (sb[4], .12f), (sb[3], .30f), (sb[4], .12f), (sb[3], .34f));
        log.Add("clip Catch " + cCatch.length.ToString("0.00") + "s, Hold " + cHold.length.ToString("0.00") + "s, Cheer " + cCheer.length.ToString("0.00") + "s");

        log.Add(C4Animator(cCatch, cHold, cCheer));
        C4Preview(A, B, "Temp/Catch04_preview.png");
        AssetDatabase.SaveAssets(); return string.Join("\n", log);
    }

    // Animator Player 04: thêm tham số và 3 state, chuyển tiếp; chạy lại nhiều lần vẫn ra một kết quả. Sprite_Model_03 không đụng tới.
    private static string C4Animator(AnimationClip cCatch, AnimationClip cHold, AnimationClip cCheer)
    {
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(H4_CTRL); if (ac == null) return "không thấy " + H4_CTRL;
        void Param(string n, AnimatorControllerParameterType t) { foreach (var p in ac.parameters) if (p.name == n) return; ac.AddParameter(n, t); }
        Param("Catch", AnimatorControllerParameterType.Bool); Param("CatchBig", AnimatorControllerParameterType.Bool); Param("CatchStart", AnimatorControllerParameterType.Trigger);
        var sm = ac.layers[0].stateMachine;
        AnimatorState State(string n, Motion m, Vector3 pos) { foreach (var s in sm.states) if (s.state.name == n) { s.state.motion = m; return s.state; } var st = sm.AddState(n, pos); st.motion = m; return st; }
        var sCatch = State("Player_Catch", cCatch, new Vector3(520, 380)); sCatch.tag = "Catch";
        var sHold = State("Player_CatchHold", cHold, new Vector3(800, 330)); var sCheer = State("Player_CatchCheer", cCheer, new Vector3(800, 430));

        foreach (var t in sm.anyStateTransitions) if (t.destinationState == sCatch) sm.RemoveAnyStateTransition(t);
        var a = sm.AddAnyStateTransition(sCatch); a.AddCondition(AnimatorConditionMode.If, 0, "CatchStart"); a.hasExitTime = false; a.duration = 0; a.canTransitionToSelf = false;
        foreach (var t in sCatch.transitions) sCatch.RemoveTransition(t);
        var h = sCatch.AddTransition(sHold); h.hasExitTime = true; h.exitTime = 1; h.duration = 0; h.AddCondition(AnimatorConditionMode.IfNot, 0, "CatchBig");
        var c = sCatch.AddTransition(sCheer); c.hasExitTime = true; c.exitTime = 1; c.duration = 0; c.AddCondition(AnimatorConditionMode.If, 0, "CatchBig");

        // đang mừng thì không bị kéo về Fishing; bảng tắt (Catch = false) thì AnyState -> Fishing đưa về tư thế câu
        int fixedN = 0;
        foreach (var t in sm.anyStateTransitions)
        {
            if (t.destinationState == null || t.destinationState.name != "Player_Fishing") continue; bool has = false;
            foreach (var cd in t.conditions) if (cd.parameter == "Catch") has = true;
            if (!has) { t.AddCondition(AnimatorConditionMode.IfNot, 0, "Catch"); fixedN++; }
        }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets();
        return "animator: 3 state câu được, AnyState->Fishing thêm điều kiện Catch=false (" + fixedN + " chuyển tiếp mới sửa)";
    }

    // ảnh xem trước: mọi khung đặt theo trục lật trên nền nước / ván, để kiểm tra bằng mắt
    private static void C4Preview(List<C4Frame> A, List<C4Frame> B, string path)
    {
        var all = new List<C4Frame>(A); all.AddRange(B); int L = 0, R = 0, D = 0, U = 0;
        foreach (var f in all) { L = Mathf.Max(L, (int)f.pivot.x); R = Mathf.Max(R, f.img.w - (int)f.pivot.x); D = Mathf.Max(D, (int)f.pivot.y); U = Mathf.Max(U, f.img.h - (int)f.pivot.y); }
        int cw = L + R + 8, ch = D + U + 8, cols = 3, rows = (all.Count + cols - 1) / cols; var o = new Img(cw * cols, ch * rows);
        float wlY = D + 4 - (HERO_FOOT * HERO_PPU) - 96 * C4_S * H4_HAT * HERO_PPU / C4_FISH, deckY = D + 4 - HERO_FOOT * HERO_PPU;
        for (int i = 0; i < all.Count; i++)
        {
            int ox = i % cols * cw, oy = (rows - 1 - i / cols) * ch;
            for (int y = 0; y < ch; y++) for (int x = 0; x < cw; x++) o.p[(oy + y) * o.w + ox + x] = y < wlY ? new Color32(54, 128, 150, 255) : y < deckY ? new Color32(150, 112, 72, 255) : new Color32(206, 222, 196, 255);
            var f = all[i]; int bx = ox + L + 4 - (int)f.pivot.x, by = oy + D + 4 - (int)f.pivot.y;
            for (int y = 0; y < f.img.h; y++) for (int x = 0; x < f.img.w; x++) { Color s = f.img.p[y * f.img.w + x]; if (s.a <= 0) continue; int k = (by + y) * o.w + bx + x; Color d = o.p[k]; o.p[k] = Color.Lerp(d, new Color(s.r, s.g, s.b, 1), s.a); }
            for (int d = -6; d <= 6; d++) { int px = ox + L + 4, py = oy + D + 4; o.p[(py) * o.w + px + d] = new Color32(255, 0, 0, 255); o.p[(py + d) * o.w + px] = new Color32(255, 0, 0, 255); }
        }
        o.Save(path);
    }
}
#endif
