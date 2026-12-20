// Biến ảnh gốc (tạo bằng ChatGPT, 1-2 MB mỗi tấm) thành sprite nhỏ cho game:
//   lọc viền mờ -> cắt sát -> căn các khung hình khớp nhau -> thu nhỏ đúng cỡ lên hình -> nhập vào Unity (mipmap + ASTC) -> tạo clip, animator.
// Chỉ cần chạy lại khi thay ảnh gốc: VillageNatural.ImportArt("thư mục ảnh gốc").
#if UNITY_EDITOR
#pragma warning disable 618
using System;
using System.Collections.Generic;
using System.IO;
using System.Threading.Tasks;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;

public static partial class VillageNatural
{
    private const float PPU_CHAR = 72f, PPU_BUILD = 56f;      // màn hình điện thoại hiện khoảng 48-60 px / unit

    private class Img
    {
        public int w, h; public Color32[] p;                  // hàng 0 = đáy ảnh
        public Img(int w, int h) { this.w = w; this.h = h; p = new Color32[w * h]; }
        public static Img Load(string f)
        {
            var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(f));
            var i = new Img(t.width, t.height) { p = t.GetPixels32() }; UnityEngine.Object.DestroyImmediate(t); return i;
        }
        public Img Crop(int x, int y, int cw, int ch)
        {
            var r = new Img(cw, ch);
            for (int j = 0; j < ch; j++) for (int i = 0; i < cw; i++) { int a = x + i, b = y + j; if (a >= 0 && b >= 0 && a < w && b < h) r.p[j * cw + i] = p[b * w + a]; }
            return r;
        }
        public Img Clean(float lo, float hi)                  // bỏ quầng mờ quanh hình
        {
            for (int i = 0; i < p.Length; i++) { float a = Smooth(lo, hi, p[i].a / 255f); p[i].a = (byte)(a * 255); if (p[i].a < 6) p[i] = new Color32(0, 0, 0, 0); }
            return this;
        }
        public RectInt Box(int th = 60)
        {
            int x0 = w, y0 = h, x1 = -1, y1 = -1; var row = new int[h]; var col = new int[w];
            for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) if (p[y * w + x].a > th) { row[y]++; col[x]++; }
            for (int y = 0; y < h; y++) if (row[y] > 1) { y0 = Mathf.Min(y0, y); y1 = y; }
            for (int x = 0; x < w; x++) if (col[x] > 1) { x0 = Mathf.Min(x0, x); x1 = x; }
            return x1 < 0 ? new RectInt(0, 0, 1, 1) : new RectInt(x0, y0, x1 - x0 + 1, y1 - y0 + 1);
        }
        public Img Trim() { var b = Box(); return Crop(b.x - 2, b.y - 2, b.width + 4, b.height + 4); }
        public Img Resize(int nw, int nh, bool wrap = false)  // trung bình theo diện tích, màu nhân alpha
        {
            var r = new Img(nw, nh); float sx = w / (float)nw, sy = h / (float)nh;
            Parallel.For(0, nh, y =>
            {
                for (int x = 0; x < nw; x++)
                {
                    float fx0 = x * sx, fx1 = fx0 + sx, fy0 = y * sy, fy1 = fy0 + sy, R = 0, G = 0, B = 0, A = 0, W = 0;
                    for (int j = Mathf.FloorToInt(fy0); j < fy1; j++)
                        for (int i = Mathf.FloorToInt(fx0); i < fx1; i++)
                        {
                            float k = (Mathf.Min(i + 1, fx1) - Mathf.Max(i, fx0)) * (Mathf.Min(j + 1, fy1) - Mathf.Max(j, fy0)); if (k <= 0) continue;
                            var c = p[Mathf.Min(j, h - 1) * w + Mathf.Min(i, w - 1)]; float a = c.a * k; R += c.r * a; G += c.g * a; B += c.b * a; A += a; W += k;
                        }
                    if (A > 1e-3f) r.p[y * nw + x] = new Color32((byte)(R / A + .5f), (byte)(G / A + .5f), (byte)(B / A + .5f), (byte)(A / W + .5f));
                }
            });
            return r;
        }
        public Img Scale(float k) => Resize(Mathf.Max(1, Mathf.RoundToInt(w * k)), Mathf.Max(1, Mathf.RoundToInt(h * k)));
        public void Blit(Img s, int x, int y) { for (int j = 0; j < s.h; j++) for (int i = 0; i < s.w; i++) if (x + i >= 0 && y + j >= 0 && x + i < w && y + j < h) p[(y + j) * w + x + i] = s.p[j * s.w + i]; }
        // Vá mép cho ảnh lặp: hoà 1 dải mép phải/trên vào mép trái/dưới
        public Img Heal(int band, bool horizontal, bool vertical)
        {
            Img r = this;
            if (horizontal) { int W = r.w - band; var o = new Img(W, r.h); for (int y = 0; y < r.h; y++) for (int x = 0; x < W; x++) { var a = r.p[y * r.w + x]; o.p[y * W + x] = x < band ? Color32.Lerp(r.p[y * r.w + x + W], a, Smooth(0, 1, (x + .5f) / band)) : a; } r = o; }
            if (vertical) { int H = r.h - band; var o = new Img(r.w, H); for (int y = 0; y < H; y++) for (int x = 0; x < r.w; x++) { var a = r.p[y * r.w + x]; o.p[y * r.w + x] = y < band ? Color32.Lerp(r.p[(y + H) * r.w + x], a, Smooth(0, 1, (y + .5f) / band)) : a; } r = o; }
            return r;
        }
        // tỉ lệ lệch màu ở mép nối so với lệch giữa hai hàng kề nhau: ~1 là liền mạch
        public float Seam(bool vertical)
        {
            float D(Color32 a, Color32 b) => Mathf.Abs(a.r - b.r) + Mathf.Abs(a.g - b.g) + Mathf.Abs(a.b - b.b);
            float s = 0, n = 0; if (vertical) for (int x = 0; x < w; x++) { s += D(p[x], p[(h - 1) * w + x]); n += D(p[(h / 2) * w + x], p[(h / 2 + 1) * w + x]) + D(p[(h / 3) * w + x], p[(h / 3 + 1) * w + x]); }
            else for (int y = 0; y < h; y++) { s += D(p[y * w], p[y * w + w - 1]); n += D(p[y * w + w / 2], p[y * w + w / 2 + 1]) + D(p[y * w + w / 3], p[y * w + w / 3 + 1]); }
            return s / Mathf.Max(1, n * .5f);
        }
        public void Save(string f) => Png(f, w, h, p);
        public Color Sample(float x, float y)                // nội suy mượt, ngoài ảnh là trong suốt
        {
            int ix = Mathf.FloorToInt(x), iy = Mathf.FloorToInt(y); float u = x - ix, v = y - iy, R = 0, G = 0, B = 0, A = 0;
            for (int j = 0; j < 2; j++) for (int i = 0; i < 2; i++) { int a = ix + i, b = iy + j; if (a < 0 || b < 0 || a >= w || b >= h) continue; Color c = p[b * w + a]; float k = (i == 0 ? 1 - u : u) * (j == 0 ? 1 - v : v) * c.a; R += c.r * k; G += c.g * k; B += c.b * k; A += k; }
            return A < .004f ? new Color(0, 0, 0, 0) : new Color(R / A, G / A, B / A, A);
        }
    }

    // ---------------------------------------------------------------- nhập sprite
    private static void ImportArtSprite(string path, float ppu, SpriteMetaData[] sheet = null, bool fullRect = true, int max = 2048, TextureImporterFormat fmt = TextureImporterFormat.ASTC_6x6, bool repeat = false)
    {
        AssetDatabase.ImportAsset(path); var im = (TextureImporter)AssetImporter.GetAtPath(path);
        im.textureType = TextureImporterType.Sprite; im.spriteImportMode = sheet != null ? SpriteImportMode.Multiple : SpriteImportMode.Single; im.spritePixelsPerUnit = ppu;
        // Unity không nén được ảnh cạnh lẻ khi bật mipmap (âm thầm giữ RGBA32, nặng gấp ~9 lần). Ảnh đã đúng cỡ hiển thị nên chỉ ảnh cạnh luỹ thừa 2 mới bật mipmap.
        im.GetSourceTextureWidthAndHeight(out int sw, out int sh); im.mipmapEnabled = Mathf.IsPowerOfTwo(sw) && Mathf.IsPowerOfTwo(sh); im.mipmapFilter = TextureImporterMipFilter.KaiserFilter; im.mipMapBias = -.4f; im.alphaIsTransparency = true; im.filterMode = FilterMode.Bilinear; im.wrapMode = repeat ? TextureWrapMode.Repeat : TextureWrapMode.Clamp;
        im.maxTextureSize = max; im.textureCompression = TextureImporterCompression.CompressedHQ; if (sheet != null) im.spritesheet = sheet;
        var s = new TextureImporterSettings(); im.ReadTextureSettings(s); s.spriteMeshType = fullRect ? SpriteMeshType.FullRect : SpriteMeshType.Tight; s.spriteAlignment = (int)SpriteAlignment.Center; s.spriteGenerateFallbackPhysicsShape = false; im.SetTextureSettings(s);
        var a = im.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = max; a.format = fmt; im.SetPlatformTextureSettings(a);
        im.SaveAndReimport();
    }

    // Dịch từng khung sao cho trùng khung đầu nhất (chữ hình vẽ hay lệch vài pixel giữa các khung)
    private static Vector2Int AlignTo(Img a, Img b, int range, bool vertical)
    {
        const int K = 4; Img sa = a.Scale(1f / K), sb = b.Scale(1f / K); int best = int.MaxValue; var at = Vector2Int.zero; int R = range / K, V = vertical ? R : 0;
        for (int dy = -V; dy <= V; dy++)
            for (int dx = -R; dx <= R; dx++)
            {
                int s = 0;
                for (int y = 0; y < sa.h; y++)
                    for (int x = 0; x < sa.w; x++)
                    {
                        var c = sa.p[y * sa.w + x]; int bx = x - dx, by = y - dy; var d = bx < 0 || by < 0 || bx >= sb.w || by >= sb.h ? new Color32(0, 0, 0, 0) : sb.p[by * sb.w + bx];
                        if (c.a < 30 && d.a < 30) continue; if (c.a < 30 || d.a < 30) { s += 400; continue; }
                        s += Mathf.Abs(c.r - d.r) + Mathf.Abs(c.g - d.g) + Mathf.Abs(c.b - d.b);
                    }
                if (s < best) { best = s; at = new Vector2Int(dx * K, dy * K); }
            }
        return at;
    }

    // raw: tên file gốc; height: chiều cao khung đầu tính bằng unit; align: 0 không, 1 ngang, 2 ngang + dọc
    private static string Sheet(string rawDir, string raw, string name, float height, float fps, int align, int cols = 3, int rows = 2, float ppu = PPU_CHAR, float lo = .45f, int onlyRow = -1, string dir = "Characters/")
    {
        var src = Img.Load(rawDir + "/" + raw + ".png").Clean(lo, Mathf.Min(1, lo + .35f)); int cw = src.w / cols, ch = src.h / rows; var f = new List<Img>();
        if (raw == "npc_Fisherman") for (int i = 0; i < src.p.Length; i++) { var c = src.p[i]; if (c.r > 140 && c.b > 110 && c.g < 105 && c.b > c.g * 1.5f) src.p[i] = new Color32(0, 0, 0, 0); }
        for (int r = 0; r < rows; r++) for (int c = 0; c < cols; c++) if (onlyRow < 0 || onlyRow == r) f.Add(src.Crop(c * cw, src.h - (r + 1) * ch, cw, ch));
        for (int i = 1; i < f.Count && align > 0; i++) { var d = AlignTo(f[0], f[i], 40, align == 2); if (d != Vector2Int.zero) f[i] = f[i].Crop(-d.x, -d.y, cw, ch); }
        var b0 = f[0].Box(); int x0 = b0.x, y0 = b0.y, x1 = b0.xMax, y1 = b0.yMax;
        foreach (var g in f) { var b = g.Box(); x0 = Mathf.Min(x0, b.x); y0 = Mathf.Min(y0, b.y); x1 = Mathf.Max(x1, b.xMax); y1 = Mathf.Max(y1, b.yMax); }
        float k = height * ppu / b0.height; int fw = Mathf.CeilToInt((x1 - x0) * k), fh = Mathf.CeilToInt((y1 - y0) * k); const int PAD = 3; int cc = Mathf.Min(cols, f.Count), rr = Mathf.CeilToInt(f.Count / (float)cc);
        int W = (cc * (fw + PAD * 2) + 3) / 4 * 4, H = (rr * (fh + PAD * 2) + 3) / 4 * 4; var o = new Img(W, H); var meta = new SpriteMetaData[f.Count];
        var pivot = new Vector2((b0.center.x - x0) / (x1 - x0), (b0.y - y0) / (float)(y1 - y0));          // chân nhân vật ở khung đầu
        for (int i = 0; i < f.Count; i++)
        {
            int x = (i % cc) * (fw + PAD * 2) + PAD, y = H - (i / cc + 1) * (fh + PAD * 2) + PAD;
            o.Blit(f[i].Crop(x0, y0, x1 - x0, y1 - y0).Resize(fw, fh), x, y);
            meta[i] = new SpriteMetaData { name = name + "_" + i, rect = new Rect(x, y, fw, fh), alignment = (int)SpriteAlignment.Custom, pivot = pivot };
        }
        string p = A4 + dir + name + ".png"; o.Save(p); ImportArtSprite(p, ppu, meta); MakeClip(name, p, fps);
        return name + " " + W + "x" + H + " " + new FileInfo(p).Length / 1024 + "KB";
    }

    private static Sprite[] SheetSprites(string path)
    {
        var l = new List<Sprite>(); foreach (var o in AssetDatabase.LoadAllAssetsAtPath(path)) if (o is Sprite s) l.Add(s);
        l.Sort((a, b) => int.Parse(a.name.Substring(a.name.LastIndexOf('_') + 1)).CompareTo(int.Parse(b.name.Substring(b.name.LastIndexOf('_') + 1)))); return l.ToArray();
    }

    private static T SaveAsset<T>(T o, string path) where T : UnityEngine.Object
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)); var old = AssetDatabase.LoadAssetAtPath<T>(path);
        if (old == null) { AssetDatabase.CreateAsset(o, path); return o; }
        EditorUtility.CopySerialized(o, old); EditorUtility.SetDirty(old); return old;
    }

    private static AnimationClip MakeClip(string name, string sheetPath, float fps)
    {
        var sp = SheetSprites(sheetPath); var c = new AnimationClip { frameRate = fps, name = name }; var k = new ObjectReferenceKeyframe[sp.Length + 1];
        for (int i = 0; i <= sp.Length; i++) k[i] = new ObjectReferenceKeyframe { time = i / fps, value = sp[i % sp.Length] };
        k[sp.Length].value = sp[sp.Length - 1]; k[sp.Length].time = (sp.Length - .02f) / fps;
        AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k);
        return Loop(c, A4 + "Anim/" + name + ".anim");
    }

    private static AnimationClip Loop(AnimationClip c, string path)
    {
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, st);
        c = SaveAsset(c, path); Ctrl(Path.ChangeExtension(path, ".controller"), c); return c;
    }

    private static AnimatorController Ctrl(string path, AnimationClip c)
    {
        var a = AssetDatabase.LoadAssetAtPath<AnimatorController>(path); if (a != null) { a.layers[0].stateMachine.defaultState.motion = c; return a; }
        return AnimatorController.CreateAnimatorControllerAtPathWithClip(path, c);
    }

    private static string One(string rawDir, string raw, string dir, string name, float width, float ppu, float lo = .45f, RectInt? cell = null)
    {
        var s = Img.Load(rawDir + "/" + raw + ".png"); if (cell.HasValue) s = s.Crop(cell.Value.x, cell.Value.y, cell.Value.width, cell.Value.height);
        s = s.Clean(lo, Mathf.Min(1, lo + .35f)).Trim(); s = s.Scale(width * ppu / s.w); string p = A4 + dir + name + ".png"; s.Save(p); ImportArtSprite(p, ppu);
        return name + " " + s.w + "x" + s.h + " " + new FileInfo(p).Length / 1024 + "KB";
    }

    private static void Set(List<string> log, string rawDir, string raw, string dir, float ppu, float lo, params object[] nameWidth)
    {
        for (int i = 0; i < 6; i++) log.Add(One(rawDir, raw, dir, (string)nameWidth[i * 2], Convert.ToSingle(nameWidth[i * 2 + 1]), ppu, lo, new RectInt(i % 3 * 512, (1 - i / 3) * 512, 512, 512)));
    }

    // ---------------------------------------------------------------- toàn bộ
    public static string ImportCharacters(string raw)
    {
        var l = new List<string>(); float b = 60;
        l.Add(Sheet(raw, "npc_Boy_Football", "NPC_Boy_Football", 1.85f, 8, 2)); l.Add(Sheet(raw, "npc_Buffalo_Plow", "NPC_Buffalo_Plow", 4.2f, 7, 2, ppu: 52)); l.Add(Sheet(raw, "npc_Farmer_Hoe", "NPC_Farmer_Hoe", 2.25f, 6, 0));
        l.Add(Sheet(raw, "npc_Farmer_RakeRice", "NPC_Farmer_RakeRice", 2.35f, 6, 2)); l.Add(Sheet(raw, "npc_Farmer_Transplant", "NPC_Farmer_Transplant", 2.2f, 5, 2)); l.Add(Sheet(raw, "npc_Fisherman", "NPC_Fisherman", 2.05f, 4, 2));
        l.Add(Sheet(raw, "npc_Girl_JumpRope", "NPC_Girl_JumpRope", 2.1f, 9, 1)); l.Add(Sheet(raw, "npc_OldMan_BaGac", "NPC_OldMan_BaGac", 2.5f, 8, 2, ppu: b)); l.Add(Sheet(raw, "npc_OldWoman_Broom", "NPC_OldWoman_Broom", 2.2f, 6, 2));
        l.Add(Sheet(raw, "npc_Rower_Boat", "NPC_Rower_Boat", 4.6f, 5, 2, ppu: 50)); l.Add(Sheet(raw, "npc_Woman_Basket", "NPC_Woman_Basket", 2.2f, 8, 2)); l.Add(Sheet(raw, "npc_Woman_QuangGanh", "NPC_Woman_QuangGanh", 2.2f, 8, 2));
        l.Add(Sheet(raw, "ani_brickworker", "NPC_Brick_Worker", 2.2f, 8, 2)); l.Add(Sheet(raw, "ani_buffaloboy", "NPC_Buffalo_Boy", 4.0f, 5, 2, ppu: 52)); l.Add(Sheet(raw, "ani_chess", "NPC_Chess_OldMen", 2.1f, 3, 2)); l.Add(Sheet(raw, "ani_duck", "Duck_Family", 1.5f, 5, 2));
        l.Add(Sheet(raw, "ani_egret", "Egret_Fly", 1.7f, 9, 0)); l.Add(Sheet(raw, "ani_hen", "Hen_Chicks", 1.2f, 5, 2)); l.Add(Sheet(raw, "ani_kite", "NPC_Kite_Girl", 3.8f, 5, 2)); l.Add(Sheet(raw, "ani_passenger", "NPC_Passenger", 2.3f, 6, 2));
        l.Add(Sheet(raw, "ani_station", "NPC_Station_Master", 2.35f, 6, 2)); l.Add(Sheet(raw, "ani_teacher", "NPC_School_Kids", 1.85f, 7, 1, lo: .62f));
        for (int i = 0; i < 3; i++) l.Add(Sheet(raw, "ani_butterfly", "Butterfly_" + "ABC"[i], .62f, 12, 0, 4, 3, 96, .4f, i, "Objects/"));
        return string.Join("\n", l);
    }

    public static string ImportBuildings(string raw)
    {
        var l = new List<string>(); string d = "Buildings/";
        l.Add(One(raw, "bld_station", d, "Station", 14.5f, PPU_BUILD)); l.Add(One(raw, "bld_school", d, "School", 15.5f, PPU_BUILD)); l.Add(One(raw, "bld_pagoda", d, "Pagoda", 14, PPU_BUILD)); l.Add(One(raw, "bld_pho", d, "Pho_House", 11.5f, PPU_BUILD));
        l.Add(One(raw, "bld_repair", d, "Bike_Repair", 11, PPU_BUILD)); l.Add(One(raw, "bld_bougain", d, "Bougainvillea_House", 12, PPU_BUILD)); l.Add(One(raw, "bld_stilt", d, "Stilt_House", 11.5f, PPU_BUILD));
        l.Add(One(raw, "bld_kiln", d, "Brick_Kiln", 13, PPU_BUILD)); l.Add(One(raw, "bld_mill", d, "Water_Mill", 13, PPU_BUILD)); l.Add(One(raw, "obj_wheel", d, "Mill_Wheel", 5.8f, PPU_BUILD));
        l.Add(Bridge(raw)); l.Add(Fire(raw));
        d = "Train/"; l.Add(One(raw, "train_loco", d, "Train_Loco", 4.0f, PPU_BUILD)); l.Add(One(raw, "train_car", d, "Train_Car", 3.7f, PPU_BUILD)); l.Add(One(raw, "train_freight", d, "Train_Freight", 4.2f, PPU_BUILD));
        Set(l, raw, "set_rail", d, PPU_CHAR, .45f, "Rail_Barrier", 3f, "Rail_Signal", 1.2f, "Rail_Bench", 3f, "Rail_Crates", 2.8f, "Rail_Lamp", 1.1f, "Rail_Clock", 1.7f);
        return string.Join("\n", l);
    }

    public static string ImportNature(string raw)
    {
        var l = new List<string>(); string d = "Nature/";
        Set(l, raw, "set_tree", d, PPU_BUILD, .5f, "Tree_Flamboyant", 7.4f, "Tree_Coconut", 5.6f, "Tree_Banana", 5f, "Tree_Mango", 6.4f, "Tree_Blossom", 6.4f, "Tree_Shade", 7f);
        Set(l, raw, "set_bush", d, PPU_CHAR, .5f, "Bush_Azalea", 2.4f, "Bush_Jasmine", 2.4f, "Bush_Marigold", 2.3f, "Bush_Lavender", 2.2f, "Bush_Rose", 2.3f, "Bush_Round", 2.4f);
        Set(l, raw, "set_farm", "Objects/", PPU_CHAR, .45f, "Scarecrow", 2.3f, "Tool_Shed", 4.6f, "Watering_Can", 1.7f, "Veggie_Crate", 1.8f, "Wheelbarrow", 2.5f, "Farm_Sign", 1.9f);
        Set(l, raw, "set_stand", "Objects/", PPU_CHAR, .72f, "Egret_Stand", .85f, "Bamboo_Pale", 4.4f, "Swing", 3.6f, "Stone_Table", 3.2f, "Shrine_Post", 1.5f, "Row_Boat", 4.4f);
        l.Add(One(raw, "obj_bamboo", d, "Bamboo_Clump", 4.4f, PPU_BUILD));
        // hoa cỏ rải nền: một tờ 3x2 dùng chung cho một lưới duy nhất
        var t = Img.Load(raw + "/set_tuft.png").Clean(.45f, .8f); var o = new Img(288, 192);
        for (int i = 0; i < 6; i++) { var c = t.Crop(i % 3 * 512, (1 - i / 3) * 512, 512, 512); var b = c.Box(); int q = Mathf.Max(b.width, b.height) + 8; o.Blit(c.Crop((int)b.center.x - q / 2, b.y - 4, q, q).Resize(92, 92), i % 3 * 96 + 2, (1 - i / 3) * 96 + 2); }
        o.Save(A4 + d + "Tufts.png"); ImportArtSprite(A4 + d + "Tufts.png", 72); l.Add("Tufts 288x192");
        return string.Join("\n", l);
    }

    public static string ImportGroundArt(string raw)
    {
        var l = new List<string>(); string[] n = { "grass_a", "tex_dirt", "tex_brick2", "tex_soil", "tex_rice_gold", "tex_rice_green", "tex_rice_seed", "tex_rice_stub" }; const int N = 512; var o = new Img(N * 4, N * 2);
        for (int i = 0; i < 8; i++)
        {
            var s = Img.Load(raw + "/" + n[i] + ".png"); float sh = s.Seam(false), sv = s.Seam(true); bool brick = i == 2;
            if (!brick && (sh > 1.8f || sv > 1.8f)) s = s.Heal(s.w / 12, sh > 1.8f, sv > 1.8f);
            l.Add(n[i] + " mép ngang " + sh.ToString("0.0") + " dọc " + sv.ToString("0.0") + " -> " + s.Seam(false).ToString("0.0") + "/" + s.Seam(true).ToString("0.0"));
            if (brick) { var one = s.Resize(1, 1).p[0]; var warm = Color32.Lerp(one, new Color32(240, 170, 128, 255), .35f); for (int k = 0; k < s.p.Length; k++) s.p[k] = Color32.Lerp(warm, s.p[k], .52f); }
            for (int k = 0; k < s.p.Length; k++) s.p[k].a = 255; o.Blit(s.Resize(N, N), i % 4 * N, (1 - i / 4) * N);
        }
        string p = A4 + "Ground/Ground_Materials.png"; o.Save(p); AssetDatabase.ImportAsset(p); var im = (TextureImporter)AssetImporter.GetAtPath(p);
        im.textureType = TextureImporterType.Default; im.textureShape = TextureImporterShape.Texture2DArray; var st = new TextureImporterSettings(); im.ReadTextureSettings(st); st.textureShape = TextureImporterShape.Texture2DArray; st.flipbookColumns = 4; st.flipbookRows = 2; im.SetTextureSettings(st);
        im.sRGBTexture = true; im.mipmapEnabled = true; im.mipmapFilter = TextureImporterMipFilter.KaiserFilter; im.wrapMode = TextureWrapMode.Repeat; im.filterMode = FilterMode.Bilinear; im.alphaSource = TextureImporterAlphaSource.None; im.maxTextureSize = 2048; im.textureCompression = TextureImporterCompression.CompressedHQ;
        var a = im.GetPlatformTextureSettings("Android"); a.overridden = true; a.maxTextureSize = 2048; a.format = TextureImporterFormat.ASTC_6x6; im.SetPlatformTextureSettings(a); im.SaveAndReimport();
        l.Add("Ground_Materials " + new FileInfo(p).Length / 1024 + "KB");
        // dải cỏ, bờ đá, đường ray
        foreach (var nm in new[] { "Grass", "Stone" })
        {
            var s = Img.Load(raw + "/strip_" + nm.ToLower() + ".png").Clean(.35f, .75f); var b = s.Box(); s = s.Crop(0, b.y - 3, s.w, b.height + 6); float sm = s.Seam(false); if (sm > 1.8f) s = s.Heal(60, true, false);
            s = s.Resize(1024, 64); string f = A4 + "Ground/Strip_" + nm + ".png"; s.Save(f); ImportArtSprite(f, 72, null, true, 1024, TextureImporterFormat.ASTC_6x6, true); l.Add("Strip_" + nm + " cao gốc " + b.height + " mép " + sm.ToString("0.0") + " " + new FileInfo(f).Length / 1024 + "KB");
        }
        var rl = Img.Load(raw + "/tex_rail.png").Clean(.4f, .8f); var rb = rl.Box(); float rs = rl.Seam(true); rl = rl.Crop(rb.x - 4, 0, rb.width + 8, rl.h); l.Add("Rail rộng " + rb.width + " mép dọc " + rs.ToString("0.0")); rl = rl.Resize(256, Mathf.RoundToInt(256f * rl.h / rl.w)); rl.Save(A4 + "Train/Rail.png"); ImportArtSprite(A4 + "Train/Rail.png", 48, null, true, 1024, TextureImporterFormat.ASTC_6x6, true);
        var pl = Img.Load(raw + "/tex_platform.png").Clean(.4f, .8f); var pb = pl.Box(); float ps = pl.Seam(true); pl = pl.Crop(pb.x - 4, 0, pb.width + 8, pl.h); if (ps > 2f) pl = pl.Heal(40, false, true); l.Add("Platform rong " + pb.width + " mep " + ps.ToString("0.0")); pl = pl.Resize(224, Mathf.RoundToInt(224f * pl.h / pl.w)); pl.Save(A4 + "Train/Platform.png"); ImportArtSprite(A4 + "Train/Platform.png", 60, null, true, 1024, TextureImporterFormat.ASTC_6x6, true);
        // đốm mềm dùng cho khói, bụi nước, bóng
        var pf = new Img(64, 64); for (int y = 0; y < 64; y++) for (int x = 0; x < 64; x++) { float r = new Vector2(x - 31.5f, y - 31.5f).magnitude / 32f; pf.p[y * 64 + x] = new Color32(255, 255, 255, (byte)(255 * (1 - Smooth(.25f, 1f, r)))); }
        pf.Save(A4 + "Objects/Puff.png"); ImportArtSprite(A4 + "Objects/Puff.png", 64);
        var sd = new Img(64, 64); for (int i = 0; i < pf.p.Length; i++) sd.p[i] = new Color32(38, 58, 46, pf.p[i].a); sd.Save(A4 + "Objects/Shadow.png"); ImportArtSprite(A4 + "Objects/Shadow.png", 32);
        // chiếc lá bay
        var lf = new Img(32, 32); for (int y = 0; y < 32; y++) for (int x = 0; x < 32; x++) { float u = (x - 15.5f) / 15f, v = (y - 15.5f) / 15f, w = .42f * (1 - u * u); lf.p[y * 32 + x] = new Color32(255, 255, 255, (byte)(255 * (1 - Smooth(w - .12f, w + .02f, Mathf.Abs(v))))); }
        lf.Save(A4 + "Objects/Leaf.png"); ImportArtSprite(A4 + "Objects/Leaf.png", 64);
        return string.Join("\n", l);
    }

    // Cầu gỗ: kéo dài phần sàn ván ở giữa để lòng cầu đủ rộng cho cảnh rượt đuổi, tách lan can trước ra lớp riêng để che chân nhân vật
    private const float BRIDGE_W = 13.5f;
    private static string Bridge(string raw)
    {
        const int CUT = 281, ADD = 250; var s = Img.Load(raw + "/obj_bridge_h.png").Clean(.45f, .8f); var o = new Img(s.w, s.h + ADD); var fr = new Img(s.w, s.h + ADD);
        Color32 Src(int x, float yt) => s.p[(s.h - 1 - Mathf.Clamp(Mathf.RoundToInt(yt), 0, s.h - 1)) * s.w + x];
        for (int yt = 0; yt < o.h; yt++)
            for (int x = 0; x < s.w; x++)
            {
                Color32 c = yt < CUT ? Src(x, yt) : yt >= CUT + ADD ? Src(x, yt - ADD) : x < 262 || x > 1908 ? new Color32(0, 0, 0, 0) : Src(x, CUT - 1 + (yt - CUT) / (float)ADD * 3f);
                int at = (o.h - 1 - yt) * s.w + x; o.p[at] = c;
                float u = (x - 1085) / 850f, rail = x < 250 || x > 1920 ? CUT : 343 + 72 * u * u; if (yt - ADD >= rail) fr.p[at] = c;
            }
        var b = o.Box(); float k = BRIDGE_W * PPU_BUILD / b.width; o = o.Crop(b.x, b.y, b.width, b.height).Scale(k); fr = fr.Crop(b.x, b.y, b.width, b.height).Scale(k);
        o.Save(A4 + "Buildings/Bridge_Deck.png"); ImportArtSprite(A4 + "Buildings/Bridge_Deck.png", PPU_BUILD); fr.Save(A4 + "Buildings/Bridge_Rail.png"); ImportArtSprite(A4 + "Buildings/Bridge_Rail.png", PPU_BUILD, null, false);
        return "Bridge " + o.w + "x" + o.h + " = " + (o.w / PPU_BUILD).ToString("0.0") + "x" + (o.h / PPU_BUILD).ToString("0.0") + " unit";
    }

    // Lửa trong lò: chỉ giữ phần lửa sáng, bỏ vòm đá quanh nó
    private static string Fire(string raw)
    {
        var s = Img.Load(raw + "/ani_fire.png"); const int CX = 108, CY = 120, CW = 300, CH = 285; int w = 132, h = Mathf.RoundToInt(w * CH / (float)CW); const int PAD = 3; int W = (w + PAD * 2) * 3, H = (h + PAD * 2) * 2; W = (W + 3) / 4 * 4; H = (H + 3) / 4 * 4;
        var o = new Img(W, H); var meta = new SpriteMetaData[6];
        for (int i = 0; i < 6; i++)
        {
            var c = s.Crop(i % 3 * 512 + CX, (2 - i / 3) * 512 - CY - CH, CW, CH);
            for (int y = 0; y < CH; y++) for (int x = 0; x < CW; x++)
                {
                    var q = c.p[y * CW + x]; float u = Mathf.Abs(x - CW / 2f) / (CW / 2f), v = y / (float)CH, hot = Smooth(.42f, .80f, (q.r * .55f + q.g * .45f) / 255f), side = 1 - Smooth(.74f, .96f, Mathf.Sqrt(u * u + Mathf.Pow(Mathf.Max(0, v - .45f) / .6f, 2)));
                    q.a = (byte)(255 * hot * side * Smooth(0, .03f, v)); c.p[y * CW + x] = q;
                }
            int px = i % 3 * (w + PAD * 2) + PAD, py = H - (i / 3 + 1) * (h + PAD * 2) + PAD; o.Blit(c.Resize(w, h), px, py); meta[i] = new SpriteMetaData { name = "Kiln_Fire_" + i, rect = new Rect(px, py, w, h), alignment = (int)SpriteAlignment.BottomCenter, pivot = new Vector2(.5f, 0) };
        }
        string p = A4 + "Objects/Kiln_Fire.png"; o.Save(p); ImportArtSprite(p, w / 2.3f, meta); MakeClip("Kiln_Fire", p, 10); return "Kiln_Fire " + W + "x" + H;
    }
}
#endif
