// Player 04: cậu bé nông thôn thấp, mập hơn (ảnh vẽ bằng ChatGPT, nguồn ở ArtSource/Player04).
// Chép Player_NonLa thành Player_NonLa_04, chỉ thay hình (Char_Model) và animator. Player_NonLa giữ nguyên, chỉ tắt đi.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VillageNatural
{
    private const string H4_RAW = "ArtSource/Player04/", H4_ART = A4 + "Player04/", H4_CTRL = "Assets/_Data/Animation/Sprite_Model_04.controller", H4_NAME = "Player_NonLa_04";

    // Thước chung cho mọi động tác: bề rộng phần vàng rơm của vành nón, tính bằng unit trong toạ độ Player.
    // Bằng đúng Player_03 khi đo cùng một cách, nên nón giữ cỡ cũ còn người thấp và tròn hơn.
    private const float H4_HAT = 1.614f;

    [MenuItem("Tools/Village Natural/10. Import Player 04 (cau be thap, map)")]
    public static void ImportHero04Menu() => Debug.Log("[Village Natural] " + ImportHero04());

    public static string ImportHero04()
    {
        Directory.CreateDirectory(H4_ART); var l = new List<string>();
        // số cuối: bề rộng nón đo trên ảnh gốc (px). Sheet ném vẽ nón hơi nhỏ so với người nên lấy trung bình với chiều cao 2 khung đứng.
        l.Add(Hero04("Player_04_Idle", 4, 2, Anchor.Foot, H4_RAW + "idle.png", 229, null));
        l.Add(Hero04("Player_04_Run", 4, 2, Anchor.Body, H4_RAW + "run.png", 233, null));
        l.Add(Hero04("Player_04_Throw", 3, 2, Anchor.Foot, H4_RAW + "throw.png", 251, null));
        l.Add(Hero04("Player_04_Fishing", 2, 2, Anchor.Foot, H4_RAW + "fishing.png", 301, Fishing04));

        // số khung, thời gian giữ (giây)
        HeroClip04("Player_04_Idle", true, 0, .55f, 1, .25f, 3, .45f, 1, .25f, 0, .45f, 4, .14f, 0, .50f, 2, .60f, 1, .25f);   // thở, chớp mắt, cười
        HeroClip04("Player_04_Run", true, 0, .09f, 1, .09f, 2, .09f, 3, .09f, 4, .09f, 5, .09f, 6, .09f, 7, .09f);               // một sải chạy 0,72 giây
        HeroClip04("Player_04_Throw", false, 0, .08f, 1, .10f, 2, .14f, 3, .13f, 4, .09f, 5, .08f);                               // 0,62 giây, bằng clip ném cũ
        HeroClip04("Player_04_Fishing", true, 0, .70f, 1, .35f, 2, .90f, 1, .35f, 0, .50f, 3, .15f, 0, .50f, 4, 1.0f, 1, .35f, 5, 1.0f, 1, .35f); // ngồi yên: thở, chớp mắt, nhìn phao, cười

        // animator: chép nguyên bản Player_03 (state, tham số, chuyển tiếp, tag) rồi chỉ thay clip
        if (AssetDatabase.LoadAssetAtPath<AnimatorController>(H4_CTRL) == null) AssetDatabase.CopyAsset(HERO_CTRL, H4_CTRL);
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(H4_CTRL);
        foreach (var s in ac.layers[0].stateMachine.states)
        {
            var c = AssetDatabase.LoadAssetAtPath<AnimationClip>(HERO_ANIM + "Player_04_" + s.state.name.Replace("Player_", "") + ".anim");
            if (c == null) { l.Add("thiếu clip cho " + s.state.name); continue; }
            s.state.motion = c;
        }
        EditorUtility.SetDirty(ac); AssetDatabase.SaveAssets(); return string.Join("\n", l);
    }

    // Giữa vành nón (px trong hình): dòng có nhiều màu vàng rơm nhất ở nửa trên. Dùng làm trục lật hình chung cho mọi động tác.
    private static float HatCenter(Img g)
    {
        int best = -1; float mid = g.w * .5f;
        for (int y = Mathf.FloorToInt(g.h * .45f); y < g.h; y++)
        {
            int l = int.MaxValue, r = -1;
            for (int x = 0; x < g.w; x++)
            {
                var c = g.p[y * g.w + x];
                if (c.a > 200 && c.r > 200 && c.g > 140 && c.b < 150 && c.r - c.b > 70 && c.g > c.b + 40 && c.r >= c.g) { l = Mathf.Min(l, x); r = Mathf.Max(r, x); }
            }
            if (r - l > best) { best = r - l; mid = (l + r) * .5f; }
        }
        return mid;
    }

    private static string Hero04(string name, int cols, int rows, Anchor anchor, string file, float hatPx, Func<List<Figure>, List<Figure>> post)
    {
        float ppu = HERO_PPU, k = H4_HAT * ppu / hatPx; var src = Img.Load(file).Clean(.1f, .6f);
        var all = Split(src, cols, rows, anchor);
        float hatX = (HatCenter(all[0].img) - all[0].x) * k;                 // giữa nón khung đầu, tính từ điểm neo
        if (post != null) all = post(all);
        var fig = new List<Figure>();
        foreach (var g in all) { int w = Mathf.Max(1, Mathf.RoundToInt(g.img.w * k)), h = Mathf.Max(1, Mathf.RoundToInt(g.img.h * k)); g.img = g.img.Resize(w, h); g.x *= k; g.y *= k; fig.Add(g); }

        // khung chung đủ chứa mọi dáng quanh điểm neo
        float L = 0, R = 0, D = 0, U = 0; foreach (var g in fig) { L = Mathf.Max(L, g.x); R = Mathf.Max(R, g.img.w - g.x); D = Mathf.Max(D, g.y); U = Mathf.Max(U, g.img.h - g.y); }
        int fw = Mathf.CeilToInt(L) + Mathf.CeilToInt(R) + 2, fh = Mathf.CeilToInt(D) + Mathf.CeilToInt(U) + 2, PAD = 4, best = 1, W = 0, H = 0; long area = long.MaxValue;
        for (int c = 1; c <= fig.Count; c++) { int r = (fig.Count + c - 1) / c, w = Mathf.NextPowerOfTwo(c * (fw + PAD)), h = Mathf.NextPowerOfTwo(r * (fh + PAD)); if (w > 2048 || h > 2048) continue; if ((long)w * h < area || (long)w * h == area && Mathf.Abs(w - h) < Mathf.Abs(W - H)) { area = (long)w * h; best = c; W = w; H = h; } }

        // trục lật = giữa nón khung đầu: nón đứng yên khi đổi động tác hoặc quay mặt. Chân thấp hơn tâm HERO_FOOT như Player cũ để khớp collider.
        var pivot = new Vector2((Mathf.CeilToInt(L) + hatX) / fw, (HERO_FOOT * ppu + Mathf.CeilToInt(D)) / fh); var o = new Img(W, H); var meta = new SpriteMetaData[fig.Count];
        for (int i = 0; i < fig.Count; i++)
        {
            int x = i % best * (fw + PAD) + PAD / 2, y = H - (i / best + 1) * (fh + PAD) + PAD / 2;
            o.Blit(fig[i].img, x + Mathf.CeilToInt(L) - Mathf.RoundToInt(fig[i].x), y + Mathf.CeilToInt(D) - Mathf.RoundToInt(fig[i].y));
            meta[i] = new SpriteMetaData { name = name + "_" + i, rect = new Rect(x, y, fw, fh), alignment = (int)SpriteAlignment.Custom, pivot = pivot };
        }
        string p = H4_ART + name + ".png"; o.Save(p); ImportArtSprite(p, ppu, meta, true, 2048, TextureImporterFormat.ASTC_4x4);
        var im = (TextureImporter)AssetImporter.GetAtPath(p); im.filterMode = FilterMode.Trilinear; im.mipMapBias = -.5f; im.SaveAndReimport();
        return name + " " + W + "x" + H + " khung " + fw + "x" + fh + " " + new FileInfo(p).Length / 1024 + "KB";
    }

    // Bốn khung câu cá vẽ cùng một dáng ngồi, chỉ khác mặt. Thêm cần trúc, nhịp thở và ngọn cần nhún nhẹ.
    private static List<Figure> Fishing04(List<Figure> src)
    {
        var o = new List<Figure>();
        void Add(int face, float breath, float tip) { var f = new Figure { img = src[face].img, x = src[face].x, y = 0, row = 0 }; WithRod04(f, breath, tip); o.Add(f); }
        Add(0, 0, 0); Add(0, .5f, 5); Add(0, 1, 9); Add(1, .5f, 4); Add(2, .5f, -4); Add(3, 1, -8); return o;
    }

    // Như WithRod của Player_03, chỉnh theo hình mới: nắm tay ở (283, 150) px tính từ góc dưới trái, mọi kích thước nhân S theo cỡ nón.
    // pull, dip, wave (chỉ dùng cho khung cá cắn câu): ngọn cần bị kéo xuống, phao chìm (1 = gần ngập hẳn), gợn nước loang rộng hơn. Để 0 thì y như khung câu thường.
    private static void WithRod04(Figure f, float breath, float tip, float pull = 0, float dip = 0, float wave = 0)
    {
        // DOWN: chừa chỗ dưới phao cho đoạn dây chìm dưới nước
        const float S = .947f; int PX = 20, DOWN = Mathf.RoundToInt(310 * S), TOP = 20; float FLOAT = -96 * S; var g = f.img;
        float Lift(float y) => breath * 6 * S * Smooth(75 * S, 185 * S, y);
        var hand = new Vector2(283, 150 + Lift(150)); var end = hand + new Vector2(1150 * S, (236 + tip - pull) * S); var mid = hand + new Vector2(560 * S, (196 - pull * .35f) * S);
        const int N = 120; var q = new Vector2[N + 1]; for (int i = 0; i <= N; i++) { float t = i / (float)N; q[i] = (1 - t) * (1 - t) * hand + 2 * t * (1 - t) * mid + t * t * end; }
        float wl0 = FLOAT + tip * S, rs = 1 + .5f * wave, ra = 1 + .3f * wave;                                         // mặt nước, độ loang và độ đậm của gợn
        var o = new Img((int)end.x + 90 + Mathf.RoundToInt(40 * wave) + PX, g.h + DOWN + TOP); var flo = new Vector2(end.x, wl0 - dip * 24 * S);     // +90: đủ chỗ cho vành gợn ngoài cùng
        Color gold = new Color(.93f, .70f, .27f), shade = new Color(.72f, .45f, .12f), ring = new Color(.55f, .32f, .09f), ink = new Color(.24f, .12f, .05f);
        System.Threading.Tasks.Parallel.For(0, o.h, yy =>
        {
            for (int xx = 0; xx < o.w; xx++)
            {
                var p = new Vector2(xx - PX + .5f, yy - DOWN + .5f); Color c = new Color(0, 0, 0, 0);
                void Over(Color t, float a) { if (a <= 0) return; float A = a + c.a * (1 - a); c = new Color((t.r * a + c.r * c.a * (1 - a)) / A, (t.g * a + c.g * c.a * (1 - a)) / A, (t.b * a + c.b * c.a * (1 - a)) / A, A); }
                float wl = wl0, fy = flo.y, fr = 16.5f * S, deep = 200 * S;          // mặt nước, tâm phao (thấp hơn mặt nước khi phao bị kéo chìm), bán kính phao, độ dài dây chìm
                Color water = new Color(.12f, .48f, .62f), foam = new Color(.94f, .99f, 1f);
                // dây chìm dưới nước: nhạt dần, lượn nhẹ theo nước, cuối dây là mồi mờ
                if (p.y < fy - fr * .5f && p.y > fy - fr - deep - 14 * S && Mathf.Abs(p.x - flo.x) < 16 * S)
                {
                    float t = Mathf.Clamp01((fy - fr - p.y) / deep), lx = flo.x + Mathf.Sin(t * 4 + tip * .3f) * 3 * S * t, d = Mathf.Abs(p.x - lx);
                    if (t < 1) Over(new Color(.86f, .95f, .98f), .85f * Mathf.Pow(1 - t, .9f) * (1 - Smooth(1.3f, 2.6f, d)));
                    var bait = new Vector2(flo.x + Mathf.Sin(4 + tip * .3f) * 3 * S, fy - fr - deep - 4 * S); var e = new Vector2((p.x - bait.x) / (6.5f * S), (p.y - bait.y) / (10 * S));
                    Over(Color.Lerp(new Color(.92f, .45f, .40f), water, .35f), .6f * (1 - Smooth(.8f, 1.1f, e.magnitude)));
                }
                // vành gợn quanh phao (dẹt theo phối cảnh): nửa sau vẽ trước phao, nửa trước vẽ sau
                float er = new Vector2(p.x - flo.x, (p.y - wl) / .33f).magnitude;
                float Ripple() => Mathf.Clamp01(ra * (.85f * (1 - Smooth(2.2f * S, 4.2f * S, Mathf.Abs(er - 30 * S * rs))) + .5f * (1 - Smooth(2f * S, 3.8f * S, Mathf.Abs(er - (52 + tip * .6f) * S * rs))) + .22f * (1 - Smooth(1.8f * S, 3.4f * S, Mathf.Abs(er - (74 + tip) * S * rs)))));
                if (p.y >= wl) Over(foam, Ripple());
                // dây câu (đoạn dưới mặt nước mờ đi khi phao bị kéo chìm)
                if (Mathf.Abs(p.x - end.x) < 12 && p.y < end.y && p.y > flo.y) { float d = Mathf.Abs(p.x - end.x), u = p.y < wl ? .55f : 1; Over(new Color(.35f, .33f, .32f), u * .55f * (1 - Smooth(2.4f, 3.8f, d))); Over(p.y < wl ? Color.Lerp(new Color(.98f, .98f, .97f), water, .45f) : new Color(.98f, .98f, .97f), u * (1 - Smooth(1.5f, 2.6f, d))); }
                // phao: nửa dưới chìm trong nước nên ngả màu nước, mờ hơn
                float r = (p - flo).magnitude; if (r < 30 * S)
                {
                    bool under = p.y < wl; float k = under ? .78f : 1;
                    Color Sub(Color x) => under ? Color.Lerp(x, water, .5f) : x;
                    Over(Sub(ink), k * (1 - Smooth(19.5f * S, 21 * S, r))); Over(Sub(p.y > flo.y + 1 ? new Color(.90f, .20f, .17f) : new Color(.98f, .97f, .95f)), k * (1 - Smooth(15 * S, 16.5f * S, r)));
                    if (p.y > flo.y + 4) Over(Sub(new Color(1, .62f, .55f)), k * .8f * (1 - Smooth(3, 5, (p - flo - new Vector2(-6, 8) * S).magnitude)));
                }
                if (Mathf.Abs(p.x - flo.x) < 8 && p.y > flo.y + 16 * S && p.y < flo.y + 32 * S)
                {
                    bool under = p.y < wl; float k = under ? .78f : 1; Color Sub(Color x) => under ? Color.Lerp(x, water, .5f) : x;
                    Over(Sub(ink), k * (1 - Smooth(5, 6.4f, Mathf.Abs(p.x - flo.x)))); Over(Sub(new Color(.80f, .16f, .14f)), k * (1 - Smooth(2.2f, 3.4f, Mathf.Abs(p.x - flo.x))));
                }
                if (p.y < wl) Over(foam, Ripple());
                // cần trúc
                if (p.x > hand.x - 14 && p.x < end.x + 14 && p.y > hand.y - 24 && p.y < Mathf.Max(end.y, mid.y) + 40)
                {
                    int at = Mathf.Clamp(Mathf.RoundToInt((p.x - hand.x) / (end.x - hand.x) * N), 0, N); float best = 1e9f, bt = 0, side = 0;
                    for (int i = Mathf.Max(0, at - 8); i < Mathf.Min(N, at + 8); i++) { Vector2 e = q[i + 1] - q[i], w = p - q[i]; float h = Mathf.Clamp01(Vector2.Dot(w, e) / e.sqrMagnitude), d = (w - e * h).magnitude; if (d < best) { best = d; bt = (i + h) / N; side = (e.x * w.y - e.y * w.x) / e.magnitude; } }
                    float k = Mathf.Abs(Mathf.Repeat(bt * 10.5f + .5f, 1) - .5f) / 10.5f * 1160 * S, rad = Mathf.Lerp(8.2f, 3.0f, bt) * S * (1 + .22f * (1 - Smooth(3, 7, k))), line = Mathf.Lerp(3.6f, 2.4f, bt) * S;
                    Over(ink, 1 - Smooth(rad + line - .8f, rad + line + .8f, best)); Over(Color.Lerp(Color.Lerp(shade, gold, Smooth(-.7f, .5f, side / rad)), ring, .75f * (1 - Smooth(1.8f, 3.4f, k))), 1 - Smooth(rad - .8f, rad + .8f, best));
                }
                // cậu bé đè lên trên, thân trên nhích theo nhịp thở
                float sy = p.y; sy -= Lift(sy); Color m = g.Sample(p.x - .5f, sy - .5f); Over(m, m.a); if (c.a > .004f) o.p[yy * o.w + xx] = c;
            }
        });
        f.img = o; f.x += PX; f.y = DOWN;
    }

    // beat: số khung, thời gian giữ, số khung, thời gian giữ...
    private static void HeroClip04(string name, bool loop, params float[] beat)
    {
        var sp = SheetSprites(H4_ART + name + ".png"); var c = new AnimationClip { frameRate = 60, name = name }; int n = beat.Length / 2; var k = new ObjectReferenceKeyframe[n + 1]; float t = 0;
        for (int i = 0; i < n; i++) { k[i] = new ObjectReferenceKeyframe { time = t, value = sp[(int)beat[i * 2]] }; t += beat[i * 2 + 1]; }
        k[n] = new ObjectReferenceKeyframe { time = t, value = k[n - 1].value };
        AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), k);
        var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = loop; AnimationUtility.SetAnimationClipSettings(c, st); SaveAsset(c, HERO_ANIM + name + ".anim");
    }

    [MenuItem("Tools/Village Natural/11. Create Player 04 (ban sao Player_NonLa)")]
    public static void CreateHero04Menu() => Debug.Log("[Village Natural] " + CreateHero04());

    public static string CreateHero04()
    {
        GameObject src = null, old = null;
        foreach (var r in EditorSceneManager.GetActiveScene().GetRootGameObjects()) { if (r.name == HERO_NAME && r.GetComponent<PlayerCtrl>() != null) src = r; if (r.name == H4_NAME) old = r; }
        if (src == null) return "Không thấy " + HERO_NAME + " trong scene";
        if (old != null) return H4_NAME + " đã có, giữ nguyên";
        bool on = src.activeSelf; src.SetActive(true);
        var go = UnityEngine.Object.Instantiate(src, src.transform.parent); go.name = H4_NAME;
        go.transform.SetSiblingIndex(src.transform.GetSiblingIndex() + 1); go.transform.position = src.transform.position; Undo.RegisterCreatedObjectUndo(go, "Create Player 04");

        var m = go.transform.Find("Model/Char_Model"); var sr = m.GetComponent<SpriteRenderer>(); var an = m.GetComponent<Animator>();
        Undo.RecordObject(sr, "Create Player 04"); Undo.RecordObject(an, "Create Player 04");
        sr.sprite = SheetSprites(H4_ART + "Player_04_Idle.png")[0]; an.runtimeAnimatorController = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(H4_CTRL);
        EditorUtility.SetDirty(sr); EditorUtility.SetDirty(an);

        // các object khác trong scene đang trỏ vào player cũ (camera, chó, UI...) thì chuyển sang bản mới, cùng đường dẫn và cùng loại component
        int moved = RetargetReferences(src.transform, go.transform);
        Undo.RecordObject(src, "Create Player 04"); src.SetActive(false); EditorSceneManager.MarkSceneDirty(go.scene); Selection.activeGameObject = go;
        return "Đã tạo " + H4_NAME + ", chuyển " + moved + " tham chiếu, tắt " + HERO_NAME + " (trước đó " + (on ? "đang bật" : "đang tắt") + ")";
    }

    private static int RetargetReferences(Transform from, Transform to)
    {
        string Path(Transform t) { string s = ""; while (t != from && t != null) { s = "/" + t.name + s; t = t.parent; } return s.TrimStart('/'); }
        UnityEngine.Object Map(UnityEngine.Object v)
        {
            GameObject g = v as GameObject; Component c = v as Component; var t = g != null ? g.transform : c != null ? c.transform : null;
            if (t == null || !(t == from || t.IsChildOf(from))) return null;
            var nt = Path(t) == "" ? to : to.Find(Path(t)); if (nt == null) return null;
            if (g != null) return nt.gameObject;
            var same = t.GetComponents(c.GetType()); int idx = Array.IndexOf(same, c); var dst = nt.GetComponents(c.GetType());
            return idx >= 0 && idx < dst.Length ? dst[idx] : null;
        }
        int n = 0;
        foreach (var root in from.gameObject.scene.GetRootGameObjects())
            foreach (var comp in root.GetComponentsInChildren<Component>(true))
            {
                if (comp == null || comp.transform == from || comp.transform.IsChildOf(from) || comp.transform == to || comp.transform.IsChildOf(to)) continue;
                var so = new SerializedObject(comp); var it = so.GetIterator(); bool changed = false;
                while (it.Next(true))
                {
                    if (it.propertyType != SerializedPropertyType.ObjectReference || it.objectReferenceValue == null) continue;
                    var nv = Map(it.objectReferenceValue); if (nv == null) continue;
                    if (!changed) Undo.RecordObject(comp, "Create Player 04"); it.objectReferenceValue = nv; changed = true; n++;
                    Debug.Log("[Village Natural] " + comp.name + "." + comp.GetType().Name + "." + it.propertyPath + " -> " + H4_NAME, comp);
                }
                if (changed) so.ApplyModifiedProperties();
            }
        return n;
    }
}
#endif
