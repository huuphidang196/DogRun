// Xử lý ảnh cho phần bổ sung: tile cây trồng, cờ phẳng + cán cờ, gian hàng ông lão, khung thoại, cần chắn tàu.
// Chỉ cần chạy lại khi thay ảnh gốc: VillageNatural.ImportExtras("thư mục ảnh gốc").
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Tilemaps;

public static partial class VillageNatural
{
    public static string ImportExtras(string raw)
    {
        var l = new List<string> { CropTiles(raw), Flags(raw), ShopArt(raw), BarrierArt() }; AssetDatabase.SaveAssets(); return string.Join("\n", l);
    }

    private static void SetPivot(string path, Vector2 pivot, Vector4? border = null)
    {
        var im = (TextureImporter)AssetImporter.GetAtPath(path); var s = new TextureImporterSettings(); im.ReadTextureSettings(s);
        s.spriteAlignment = (int)SpriteAlignment.Custom; s.spritePivot = pivot; if (border.HasValue) s.spriteBorder = border.Value; im.SetTextureSettings(s); im.SaveAndReimport();
    }

    // ---------------------------------------------------------------- 9 tile cây trồng, mỗi tile đúng 1 ô (1 unit), dùng chung một ảnh 256x256
    private static readonly string[] CropNames = { "Rice", "Pumpkin", "Cabbage" }, StageNames = { "1_Seed", "2_Growing", "3_Mature" };
    public static string CropTiles(string raw)
    {
        const int CELL = 72, STEP = 80, W = 256; float[] fill = { .52f, .92f, .97f };
        var src = Img.Load(raw + "/crop_tiles.png").Clean(.4f, .8f); int[] cx = Gaps(src, true), cy = Gaps(src, false); var o = new Img(W, W); var meta = new List<SpriteMetaData>();
        for (int r = 0; r < 3; r++)
            for (int c = 0; c < 3; c++)
            {
                var g = src.Crop(cx[c], cy[2 - r], cx[c + 1] - cx[c], cy[3 - r] - cy[2 - r]).Trim(); g = g.Scale(CELL * fill[c] / Mathf.Max(g.w, g.h));
                int x = 8 + c * STEP, y = W - 8 - CELL - r * STEP; o.Blit(g, x + (CELL - g.w) / 2, y + (CELL - g.h) / 2);
                meta.Add(new SpriteMetaData { name = "Crop_" + CropNames[r] + "_" + StageNames[c], rect = new Rect(x, y, CELL, CELL), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f, .5f) });
            }
        Directory.CreateDirectory(A4 + "Crops/Tiles"); string p = A4 + "Crops/Crop_Tiles.png"; o.Save(p); ImportArtSprite(p, CELL, meta.ToArray());
        var sp = new Dictionary<string, Sprite>(); foreach (var a in AssetDatabase.LoadAllAssetsAtPath(p)) if (a is Sprite s) sp[s.name] = s;
        foreach (var g in AssetDatabase.FindAssets("t:CropDefinitionSO"))
        {
            var so = AssetDatabase.LoadAssetAtPath<CropDefinitionSO>(AssetDatabase.GUIDToAssetPath(g)); int r = System.Array.IndexOf(CropNames, so.CropType.ToString()); if (r < 0) continue; var t = new TileBase[3];
            for (int c = 0; c < 3; c++)
            {
                string n = CropNames[r] + "_" + StageNames[c]; var tile = ScriptableObject.CreateInstance<Tile>(); tile.name = n; tile.sprite = sp["Crop_" + n]; tile.colliderType = Tile.ColliderType.Grid;
                t[c] = SaveAsset(tile, A4 + "Crops/Tiles/" + n + ".asset");
            }
            so.SeedTile = t[0]; so.GrowingTile = t[1]; so.MatureTile = t[2]; EditorUtility.SetDirty(so);
        }
        return "Crop_Tiles " + new FileInfo(p).Length / 1024 + "KB";
    }

    // Ảnh sinh ra thường không chia ô đều: tìm khe trống rộng nhất quanh mốc 1/3 và 2/3 để cắt
    private static int[] Gaps(Img s, bool columns)
    {
        int n = columns ? s.w : s.h, m = columns ? s.h : s.w; var r = new[] { 0, 0, 0, n };
        for (int k = 1; k < 3; k++)
        {
            int best = -1, run = 0;
            for (int i = n * k / 3 - n / 8; i < n * k / 3 + n / 8; i++)
            {
                bool empty = true; for (int j = 0; j < m && empty; j++) if (s.p[columns ? j * s.w + i : i * s.w + j].a > 60) empty = false;
                run = empty ? run + 1 : 0; if (run > best) { best = run; r[k] = i - run / 2; }
            }
        }
        return r;
    }

    // ---------------------------------------------------------------- cờ: vải phẳng (shader sẽ uốn sóng) + cán riêng
    public static string Flags(string raw)
    {
        var vn = Img.Load(raw + "/flag_vn_flat.png").Clean(.4f, .8f); var b = vn.Box(); vn = vn.Crop(b.x, b.y, b.width, b.height);
        // ảnh gốc hơi dài: bớt phần đỏ trơn hai bên ngôi sao cho đúng tỉ lệ 3:2, không bóp méo ngôi sao
        int cut = Mathf.Max(0, (vn.w - Mathf.RoundToInt(vn.h * 1.5f)) / 2), at = vn.w / 12; var v = new Img(vn.w - cut * 2, vn.h);
        for (int y = 0; y < v.h; y++) for (int x = 0; x < v.w; x++) { int sx = x < at ? x : x < v.w - at ? x + cut : x + cut * 2; v.p[y * v.w + x] = vn.p[y * vn.w + sx]; }
        var fe = Img.Load(raw + "/flag_fest_flat.png").Clean(.4f, .8f); b = fe.Box(); fe = fe.Crop(b.x, b.y, b.width, b.height);
        Cloth(v, "Flag_Cloth_VN", 88, .19f, 1.15f); Cloth(fe, "Flag_Cloth_Fest", 104, .15f, 1f);

        // cán cờ: xoá phần vải vẽ sẵn trong ảnh cũ (toạ độ pixel tính từ góc trên trái)
        Erase("Flag_Vietnam", "Flag_Pole_VN", null, new[] { 46.8f, 28, 185, 26, 185, 156, 70, 156, 56, 130, 46.8f, 130 });
        Erase("Flag_Festival", "Flag_Pole_Fest", i =>
        {   // vải che mất đoạn giữa cán: lấy đoạn cán sạch ngay bên dưới đắp lên
            for (int y = 34; y < 188; y++)
                for (int x = 0; x < i.w; x++) { int s = 188 + Mathf.RoundToInt(Mathf.PingPong(187 - y, 28)); i.p[(i.h - 1 - y) * i.w + x] = x >= 10 && x <= 36 ? i.p[(i.h - 1 - s) * i.w + x] : new Color32(0, 0, 0, 0); }
        }, new[] { 37f, 0, 163, 0, 163, 215, 37, 215 }, new[] { 33f, 24, 60, 24, 60, 36, 33, 36 });
        Erase("Banyan_Square", "Banyan_Square_NoFlag", null, new[] { 0f, 343, 94.2f, 343, 94.2f, 428, 0, 428 }, new[] { 692.4f, 343, 787, 343, 787, 428, 692.4f, 428 });
        Erase("13_Public_Buildings_04", "Uy_Ban_Xa_NoFlag", null, new[] { 251.6f, 14, 330, 14, 330, 78, 251.6f, 78 });
        return "Flags ok";
    }

    private static void Cloth(Img cloth, string name, int h, float amp, float waves)
    {
        int w = Mathf.RoundToInt(h * cloth.w / (float)cloth.h), L = 3, V = Mathf.CeilToInt(w * .30f), W = (w + L + Mathf.CeilToInt(w * .12f) + 3) / 4 * 4, H = (h + V * 2 + 3) / 4 * 4; var o = new Img(W, H); o.Blit(cloth.Resize(w, h), L, V);
        string p = A4 + "Objects/" + name + ".png"; o.Save(p); ImportArtSprite(p, 60);
        Mat("M_" + name, "Village/Flag Wave", m => { m.SetTexture("_MainTex", AssetDatabase.LoadAssetAtPath<Texture2D>(p)); m.SetVector("_Cloth", new Vector4(L / (float)W, V / (float)H, (L + w) / (float)W, (V + h) / (float)H)); m.SetFloat("_Amp", amp); m.SetFloat("_Waves", waves); });
    }

    // Chép ảnh cũ sang ảnh mới rồi xoá các vùng đa giác. Ảnh cũ giữ nguyên vì cảnh khác còn dùng.
    private static void Erase(string key, string name, System.Action<Img> edit, params float[][] polys)
    {
        IndexSprites(); var src = Spr(key); string sp = AssetDatabase.GetAssetPath(src), path = A4 + "Objects/" + name + ".png"; var i = Img.Load(sp); edit?.Invoke(i);
        foreach (var f in polys)
        {
            var v = new Vector2[f.Length / 2]; for (int k = 0; k < v.Length; k++) v[k] = new Vector2(f[k * 2], i.h - f[k * 2 + 1]);
            for (int y = 0; y < i.h; y++) for (int x = 0; x < i.w; x++) if (i.p[y * i.w + x].a > 0 && InPoly(v, x + .5f, y + .5f)) i.p[y * i.w + x] = new Color32(0, 0, 0, 0);
        }
        i.Save(path); var old = (TextureImporter)AssetImporter.GetAtPath(sp); ImportArtSprite(path, i.w / src.bounds.size.x, null, true, old.maxTextureSize);
    }

    // ---------------------------------------------------------------- gian hàng
    public static string ShopArt(string raw)
    {
        var l = new List<string> { Sheet(raw, "ani_stall", "Stall_OldMan", STALL_W * 539f / 618f, 6, 2, 2, 2, PPU_BUILD, .4f, -1, "Objects/") }; var sp = SheetSprites(A4 + "Objects/Stall_OldMan.png");
        AssetDatabase.DeleteAsset(A4 + "Anim/Stall_OldMan.controller"); AssetDatabase.DeleteAsset(A4 + "Anim/Stall_OldMan.anim");
        // Idle: đứng bán hàng, khoảng 5 giây tự vẫy một cái. Greet: vẫy lâu hơn, đi cùng lời chào.
        var order = new List<int>(); for (int i = 0; i < 26; i++) order.Add(0); order.AddRange(new[] { 1, 2, 3, 2, 3, 1 });
        var idle = Frames("Stall_Idle", sp, 6, order.ToArray()); var greet = Frames("Stall_Greet", sp, 6, 1, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 2, 3, 1);
        string cp = A4 + "Anim/Stall_Shop.controller"; AssetDatabase.DeleteAsset(cp); var ac = AnimatorController.CreateAnimatorControllerAtPath(cp); ac.AddParameter("Greet", AnimatorControllerParameterType.Trigger); var sm = ac.layers[0].stateMachine;
        var a = sm.AddState("Idle"); a.motion = idle; var g = sm.AddState("Greet"); g.motion = greet; sm.defaultState = a;
        var t1 = a.AddTransition(g); t1.AddCondition(AnimatorConditionMode.If, 0, "Greet"); t1.hasExitTime = false; t1.duration = 0; var t2 = g.AddTransition(a); t2.hasExitTime = true; t2.exitTime = 1; t2.duration = 0;

        l.Add(One(raw, "shop_icon", "Objects/", "Shop_Icon", 2f, 64)); l.Add(One(raw, "shop_mat", "Objects/", "Shop_Mat", 11f, 46)); l.Add(One(raw, "shop_arch", "Objects/", "Shop_Arch", 13.5f, 50));
        Bubble(); return string.Join("\n", l);
    }

    private static AnimationClip Frames(string name, Sprite[] sp, float fps, params int[] order)
    {
        var c = new AnimationClip { frameRate = fps, name = name }; var k = new ObjectReferenceKeyframe[order.Length + 1];
        for (int i = 0; i <= order.Length; i++) k[i] = new ObjectReferenceKeyframe { time = i / fps, value = sp[order[Mathf.Min(i, order.Length - 1)]] };
        AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k);
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, st); return SaveAsset(c, A4 + "Anim/" + name + ".anim");
    }

    // Khung thoại kéo giãn 9 mảnh + đuôi: vẽ bằng công thức nên nét và chỉ vài KB
    private static void Bubble()
    {
        var fill = new Color(1f, .985f, .93f); var line = new Color(.36f, .19f, .09f); const int N = 64, T = 32; var o = new Img(N, N);
        Color32 Ink(float d) { var c = Color.Lerp(fill, line, Smooth(-4.6f, -3.4f, d)); c.a = 1 - Smooth(-.6f, .6f, d); return c; }                  // d: khoảng cách tới mép, âm là bên trong
        for (int y = 0; y < N; y++)
            for (int x = 0; x < N; x++)
            {
                float qx = Mathf.Abs(x + .5f - 32) - 10, qy = Mathf.Abs(y + .5f - 32) - 10;
                o.p[y * N + x] = Ink(new Vector2(Mathf.Max(qx, 0), Mathf.Max(qy, 0)).magnitude + Mathf.Min(Mathf.Max(qx, qy), 0) - 20);
            }
        string p = A4 + "Objects/Bubble.png"; o.Save(p); ImportArtSprite(p, 64); SetPivot(p, new Vector2(.5f, .5f), new Vector4(24, 24, 24, 24));

        var t = new Img(T, T); Vector2 A = new Vector2(3, 33), B = new Vector2(23, 33), C = new Vector2(28, 2);                                       // mũi nhọn ở C, cạnh trên để hở cho liền với khung
        for (int y = 0; y < T; y++)
            for (int x = 0; x < T; x++)
            {
                float E(Vector2 a, Vector2 b) { var e = b - a; return ((x + .5f - a.x) * e.y - (y + .5f - a.y) * e.x) / e.magnitude; }
                t.p[y * T + x] = Ink(Mathf.Max(E(A, C), E(C, B)));
            }
        p = A4 + "Objects/Bubble_Tail.png"; t.Save(p); ImportArtSprite(p, 64); SetPivot(p, new Vector2(C.x / T, C.y / T));
    }

    // ---------------------------------------------------------------- tách cần chắn tàu khỏi trụ, thêm ảnh đèn đỏ
    public static string BarrierArt()
    {
        var s = Img.Load(A4 + "Train/Rail_Barrier.png"); Vector2 piv = new Vector2(73.5f, 174.4f), d = new Vector2(.628f, -.777f), n = new Vector2(.777f, .628f);
        var q = new[] { piv + d * 8 - n * 18, piv + d * 232 - n * 18, piv + d * 232 + n * 14, piv + d * 8 + n * 14 }; for (int i = 0; i < 4; i++) q[i].y = s.h - q[i].y; piv.y = s.h - piv.y; var arm = new Img(s.w, s.h);
        for (int y = 0; y < s.h; y++)
            for (int x = 0; x < s.w; x++)
            {
                var c = new Vector2(x + .5f, y + .5f); if (c.x < 66 || (c - piv).magnitude < 13.4f || !InPoly(q, c.x, c.y)) continue;
                arm.p[y * s.w + x] = s.p[y * s.w + x]; s.p[y * s.w + x] = new Color32(0, 0, 0, 0);
            }
        string a = A4 + "Train/Rail_Barrier_Base.png", b = A4 + "Train/Rail_Barrier_Arm.png"; s.Save(a); ImportArtSprite(a, PPU_CHAR); arm.Save(b); ImportArtSprite(b, PPU_CHAR); SetPivot(b, new Vector2(piv.x / s.w, piv.y / s.h));

        var g = Img.Load(A4 + "Train/Rail_Signal.png");
        for (int y = 0; y < g.h; y++)
            for (int x = 0; x < g.w; x++)
            {
                float yt = g.h - y - .5f, red = new Vector2(x + .5f - 43, yt - 62).magnitude, green = new Vector2(x + .5f - 43, yt - 117).magnitude; Color c = g.p[y * g.w + x]; float al = c.a;
                if (red < 20) c = Color.Lerp(c, new Color(Mathf.Min(1, c.r * 2.6f + .12f), c.g * 1.7f, c.b * 1.5f), 1 - Smooth(17, 20, red));
                if (green < 22 && (c.g > c.r * 1.15f || c.g > .62f)) c = Color.Lerp(c, new Color(c.r * .35f, c.g * .33f, c.b * .4f), 1 - Smooth(19, 22, green));
                c.a = al; g.p[y * g.w + x] = c;
            }
        string z = A4 + "Train/Rail_Signal_Red.png"; g.Save(z); ImportArtSprite(z, PPU_CHAR); return "Barrier ok";
    }
}
#endif
