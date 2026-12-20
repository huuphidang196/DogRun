// Dựng làng tự nhiên vào scene đang mở.
//   Tools/Village Natural/1. Bake Ground      : vẽ lại nền (chỉ cần khi đổi đường, sân, ao, kênh)
//   Tools/Village Natural/2. Build Village    : xoá bản "Village_Natural" cũ rồi dựng lại (Ctrl+Z được)
//   Tools/Village Natural/3. Place Player...  : đưa Player + 7 chó vào làng, chỉnh giới hạn camera
//   Tools/Village Natural/Remove Village
//
// Vật cản nằm ở layer Obstacle (DogVision dùng layer này để chặn tầm nhìn -> nấp sau nhà, rào, đống rơm được).
// Đồ cao (nhà, cây) có SortingGroup đặt ở chân vật, cùng Sorting Layer với Player -> đi ra sau thì bị che.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class VillageNatural
{
    public const string ROOT = "Village_Natural";
    private const string GROUND_LAYER = "Default", UPRIGHT_LAYER = "Layer 3";
    private const int UPRIGHT_ORDER = 2;                 // bằng Player
    private const float FOOT = .95f;                     // tâm Player cao hơn chân khoảng này
    private const float FENCE_PX = .0118f;               // 1 px rào = ? unit (không phụ thuộc PPU đã chỉnh)

    private static Transform _root;
    private static Dictionary<string, Transform> _groups;
    private static Dictionary<string, string> _paths;
    private static Material _mat, _windTree, _windBush, _flag;
    private static Sprite _shadow;
    private static int _obstacle;
    private static List<Rect> _foot;                     // vùng ảnh đã chiếm, để rải cây không chồng lên nhà
    private static List<Vector3> _solid;                 // (x, y, r) vật đã đặt

    [MenuItem("Tools/Village Natural/2. Build Village (dung lang)")]
    public static void Build()
    {
        if (_gDirt == null) BuildFields();
        IndexSprites();
        Remove();
        _obstacle = LayerMask.NameToLayer("Obstacle");
        _mat = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat");
        _shadow = Load<Sprite>("Objects/Shadow.png"); _windTree = Load<Material>("Materials/M_Wind_Tree.mat"); _windBush = Load<Material>("Materials/M_Wind_Bush.mat"); _flag = Load<Material>("Materials/M_Flag.mat"); _walkId = new Dictionary<string, int>();
        _groups = new Dictionary<string, Transform>(); _foot = new List<Rect>(); _look = new List<Vector2>(); _solid = new List<Vector3>();

        var go = new GameObject(ROOT); Undo.RegisterCreatedObjectUndo(go, "Build Village Natural");
        _root = go.transform; _root.position = ORIGIN;
        foreach (var g in new[] { "Water", "Ground", "Railway", "Buildings", "Fences", "Market", "Trees", "Bushes", "Crops", "Props", "Water_Deco", "Characters_Sub", "Effects", "Colliders" }) Group(g);

        PlaceWaterAndGround();
        PlaceObjects();
        Scatter();
        WaterColliders();
        Extras();
        AssetDatabase.SaveAssets();
        EditorSceneManager.MarkSceneDirty(go.scene);
        Debug.Log("[Village Natural] Dựng xong: " + _root.GetComponentsInChildren<SpriteRenderer>().Length + " sprite, " + _root.GetComponentsInChildren<Collider2D>().Length + " collider.");
    }

    [MenuItem("Tools/Village Natural/Remove Village")]
    public static void Remove()
    {
        GameObject o;
        while ((o = GameObject.Find(ROOT)) != null) Undo.DestroyObjectImmediate(o);
    }

    // ---------------------------------------------------------------- tiện ích
    private static Transform Group(string n)
    {
        if (_groups.TryGetValue(n, out var t)) return t;
        t = new GameObject(n).transform; t.SetParent(_root, false); _groups[n] = t; return t;
    }

    private static void IndexSprites()
    {
        _paths = new Dictionary<string, string>();
        foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { SPR.TrimEnd('/') }))
        {
            string p = AssetDatabase.GUIDToAssetPath(g);
            if (p.Contains("_sprites/") || p.StartsWith(GEN)) _paths[Path.GetFileNameWithoutExtension(p)] = p;
        }
        foreach (var g in AssetDatabase.FindAssets("t:Sprite", new[] { A4.TrimEnd('/') })) { string p = AssetDatabase.GUIDToAssetPath(g); if (!p.Contains("/Characters/")) _paths[Path.GetFileNameWithoutExtension(p)] = p; }
    }

    private static Sprite Spr(string key)
    {
        if (!_paths.TryGetValue(key, out var p)) { Debug.LogWarning("[Village Natural] Thiếu sprite " + key); return null; }
        return AssetDatabase.LoadAssetAtPath<Sprite>(p);
    }

    private static SpriteRenderer Render(GameObject go, Sprite s, string layer, int order)
    {
        var r = go.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingLayerName = layer; r.sortingOrder = order;
        if (_mat != null) r.sharedMaterial = _mat;
        return r;
    }

    // x: giữa, y: chân vật, w: bề rộng mong muốn.
    // col: H nhà, B hộp thấp, S tròn nhỏ, T gốc cây, P cột, G cổng, M cối nước, N không va chạm
    private static GameObject Put(string group, string key, float x, float y, float w, char col = 'N', bool flip = false, string name = null, float tone = 1f)
    {
        if (w < .1f) return null;
        var s = Spr(key); if (s == null) return null;
        return PutSprite(group, s, x + _shift.x, y + _shift.y, w, col, flip, name ?? key, tone);
    }

    private static GameObject PutSprite(string group, Sprite s, float x, float y, float w, char col, bool flip, string name, float tone)
    {
        float k = w / s.bounds.size.x, h = s.bounds.size.y * k;
        bool tall = h > 2.6f;
        var go = new GameObject(name); go.transform.SetParent(Group(group), false);
        float pivot = tall ? FOOT : h * .5f;             // gốc object cách chân vật bao nhiêu
        go.transform.localPosition = new Vector3(x, y + pivot, 0);
        if (tall) { var sg = go.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER; }

        if (_shadow != null && group != "Crops")
        {
            var sh = new GameObject("Shadow"); sh.transform.SetParent(go.transform, false);
            bool house = col == 'H' || col == 'M' || col == 'G';
            float sw = house ? w * 1.06f : col == 'T' ? w * .78f : w * .92f, st = house ? h * .30f : Mathf.Clamp(sw * .34f, .4f, 2.6f);
            sh.transform.localPosition = new Vector3(0, -pivot + (house ? h * .055f : .16f), 0);
            sh.transform.localScale = new Vector3(sw / 2f, st / 2f, 1);
            var r = Render(sh, _shadow, tall ? UPRIGHT_LAYER : GROUND_LAYER, tall ? -1 : 20); r.color = new Color(1, 1, 1, house ? .34f : .30f);
        }
        GameObject vis = go;
        if (tall) { vis = new GameObject("Sprite"); vis.transform.SetParent(go.transform, false); vis.transform.localPosition = new Vector3(0, h * .5f - pivot, 0); }
        var sr = Render(vis, s, UPRIGHT_LAYER, tall ? 0 : UPRIGHT_ORDER); sr.flipX = flip; sr.color = new Color(tone, tone, tone, 1);
        if (group == "Trees") sr.sharedMaterial = _windTree; else if (group == "Bushes" || group == "Crops") sr.sharedMaterial = _windBush; else if (s.name.StartsWith("Flag_")) sr.sharedMaterial = _flag;
        if (tall) vis.transform.localScale = new Vector3(k, k, 1);
        else
        {
            vis.transform.localScale = new Vector3(k, k, 1);
            if (go.transform.childCount > 0)             // bù scale cho bóng
            {
                var c = go.transform.GetChild(0); c.localScale = new Vector3(c.localScale.x / k, c.localScale.y / k, 1); c.localPosition /= k;
            }
        }

        float u = tall ? 1f : 1f / k;                    // collider nằm trên go: đổi về hệ toạ độ của go
        if (col != 'N')
        {
            go.layer = _obstacle; Vector2 O(float cx, float cy) => new Vector2(cx, cy - pivot) * u;
            switch (col)
            {
                case 'H': Box(go, O(0, h * .25f + .15f), new Vector2(w * .88f, h * .5f) * u); break;
                case 'B': Box(go, O(0, h * .22f), new Vector2(w * .80f, Mathf.Min(h * .4f, 1.8f)) * u); break;
                case 'S': Circle(go, O(0, w * .24f), w * .30f * u); break;
                case 'T': Circle(go, O(0, .5f), Mathf.Clamp(w * .085f, .4f, .75f) * u); break;
                case 'P': Circle(go, O(-w * (group == "Props" && name.StartsWith("Flag") ? .34f * (flip ? -1 : 1) : 0), .3f), .28f * u); break;
                case 'G': Box(go, O(-w * .36f, h * .14f), new Vector2(w * .17f, h * .24f) * u); Box(go, O(w * .36f, h * .14f), new Vector2(w * .17f, h * .24f) * u); break;
                case 'M': Box(go, O(flip ? w * .18f : -w * .18f, h * .24f), new Vector2(w * .58f, h * .42f) * u); break;
            }
        }
        _foot.Add(new Rect(x - w * .5f, y - .7f, w, h + .7f)); _solid.Add(new Vector3(x, y, col == 'T' ? 1.2f : w * .5f));
        return go;
    }

    private static void Box(GameObject g, Vector2 o, Vector2 s) { var c = g.AddComponent<BoxCollider2D>(); c.offset = o; c.size = s; }
    private static void Circle(GameObject g, Vector2 o, float r) { var c = g.AddComponent<CircleCollider2D>(); c.offset = o; c.radius = r; }

    private static void Deco(string key, float x, float y, float w, bool flip = false)
    {
        var s = Spr(key); if (s == null) return;
        var go = new GameObject(key); go.transform.SetParent(Group("Water_Deco"), false); go.transform.localPosition = new Vector3(x, y, 0);
        float k = w / s.bounds.size.x; go.transform.localScale = new Vector3(k, k, 1); Render(go, s, GROUND_LAYER, 10).flipX = flip;
    }

    // Hàng rào theo đường gấp khúc; mỗi đoạn lệch nhẹ nên không bị vuông thước
    private static void Fence(string kit, params float[] p)
    {
        var line = new GameObject("Fence_" + kit); line.transform.SetParent(Group("Fences"), false); line.layer = _obstacle;
        var poly = line.AddComponent<PolygonCollider2D>(); poly.pathCount = p.Length / 2 - 1;
        Sprite sh = Spr(kit + "_Horizontal"), sv = Spr(kit + "_Vertical"), post = Spr(kit + "_GatePost_L");
        for (int i = 0; i < p.Length; i++) p[i] += i % 2 == 0 ? _shift.x : _shift.y;
        for (int i = 0; i + 3 < p.Length; i += 2)
        {
            Vector2 a = new Vector2(p[i], p[i + 1]), b = new Vector2(p[i + 2], p[i + 3]), d = b - a; float len = d.magnitude;
            bool hor = Mathf.Abs(d.x) >= Mathf.Abs(d.y);
            Vector2 n = hor ? new Vector2(0, .34f) : new Vector2(.36f, 0), off = new Vector2(0, hor ? .34f : .2f);
            poly.SetPath(i / 2, new[] { a + off - n, b + off - n, b + off + n, a + off + n });
            if (hor)
            {
                if (d.x < 0) { var t = a; a = b; b = t; d = -d; }
                float pw = sh.rect.width * FENCE_PX * .93f; int c = Mathf.Max(1, Mathf.RoundToInt(len / pw));
                float sx = len / (c * pw), ang = Mathf.Atan2(d.y, d.x) * Mathf.Rad2Deg;
                for (int j = 0; j < c; j++) Piece(line.transform, sh, Vector2.Lerp(a, b, (j + .5f) / c), sx, ang);
            }
            else
            {
                if (d.y > 0) { var t = a; a = b; b = t; }                        // từ trên xuống
                float ph = sv.rect.height * FENCE_PX * .80f; int c = Mathf.Max(1, Mathf.RoundToInt(len / ph));
                for (int j = 0; j < c; j++) Piece(line.transform, sv, Vector2.Lerp(a, b, (j + 1f) / c), 1, 0);
            }
            if (i == 0) Piece(line.transform, post, new Vector2(p[0], p[1]), 1, 0);
            Piece(line.transform, post, new Vector2(p[i + 2], p[i + 3]), 1, 0);
            _foot.Add(Rect.MinMaxRect(Mathf.Min(a.x, b.x) - .5f, Mathf.Min(a.y, b.y) - .5f, Mathf.Max(a.x, b.x) + .5f, Mathf.Max(a.y, b.y) + 1.2f));
        }
    }

    private static void Piece(Transform parent, Sprite s, Vector2 foot, float sx, float ang)
    {
        float k = FENCE_PX * s.pixelsPerUnit, h = s.rect.height * FENCE_PX;
        var go = new GameObject(s.name); go.transform.SetParent(parent, false);
        go.transform.localPosition = new Vector3(foot.x, foot.y + h * .5f, 0); go.transform.localRotation = Quaternion.Euler(0, 0, ang);
        go.transform.localScale = new Vector3(k * sx, k, 1); Render(go, s, UPRIGHT_LAYER, UPRIGHT_ORDER);
    }

    // ---------------------------------------------------------------- nền + nước
    private static void PlaceWaterAndGround()
    {
        Flat2("Mat_Nuoc", Load<Mesh>("Ground/Water_Mesh.asset"), "M_Water", -20, "Water");
        Flat2("Nen_Lang", Load<Mesh>("Ground/Ground_Mesh.asset"), "M_Ground", 0, "Ground");
        Flat2("Dai_Co_Ven_Duong", Load<Mesh>("Ground/Grass_Fringe.asset"), "M_GrassFringe", 1, "Ground");
        Flat2("Ke_Da_Ven_Nuoc", Load<Mesh>("Ground/Stone_Bank.asset"), "M_StoneBank", 2, "Ground");
    }

    // Cụm cỏ, hoa dại nằm sát đất: gộp hết vào một lưới -> 1 lần vẽ
    private static void Tufts()
    {
        var rnd = new System.Random(77); float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a); var l = new List<Vector4>();
        for (int i = 0; i < 26000 && l.Count < 1150; i++)
        {
            float x = F(X0 + 2, 82), y = F(Y0 + 2, Y1 - 2), dw = _gWater.At(x, y), dd = _gDirt.At(x, y); if (dd < .9f || dw < 1.3f || Mathf.Abs(x - TRACK_X) < 3.4f || OnBuiltGround(x, y, 1f) || Blocked(x, y, .4f) || x > -103.4f && x < -99 && y > -5.5f && y < 20.6f) continue;
            if (Paddy(x, y, dw, dd, out _) > .35f) continue; float n = Fbm(x * .12f, y * .12f + 33, 2); if (F(0, 1) > .12f + 1.1f * Smooth(.42f, .66f, n)) continue;
            int k = n > .56f ? new[] { 1, 2, 4, 1, 4, 0 }[rnd.Next(6)] : new[] { 0, 0, 5, 3, 0, 2, 5 }[rnd.Next(7)]; l.Add(new Vector4(x, y, k == 3 ? F(.8f, 1.2f) : F(.75f, 1.15f), k));
        }
        l.Sort((a, b) => b.y.CompareTo(a.y)); var m = new MeshB();
        foreach (var t in l)
        {
            int k = (int)t.w; float u = k % 3 / 3f + .012f, v = (1 - k / 3) * .5f + .012f, du = 1 / 3f - .024f, dv = .5f - .024f, h = t.z * .5f; bool fl = Hash((int)(t.x * 9), k) > .5f; float ua = fl ? u + du : u, ub = fl ? u : u + du;
            m.Quad(m.Vert(t.x - h, t.y, ua, v), m.Vert(t.x - h, t.y + h * 2, ua, v + dv), m.Vert(t.x + h, t.y + h * 2, ub, v + dv), m.Vert(t.x + h, t.y, ub, v));
        }
        Flat2("Co_Hoa_Dai", m.Save("Tufts_Mesh"), "M_Tufts", 6, "Ground");
    }

    // ---------------------------------------------------------------- tách lớp trên của sprite ghép sẵn (tán đa, mái cổng, chuồng chó) ra PNG riêng
    private static Sprite Cut(string key, string name, float[] px)
    {
        var src = Spr(key); string path = GEN + name + ".png"; AssetDatabase.DeleteAsset(GEN + name + ".asset");
        var t = new Texture2D(2, 2, TextureFormat.RGBA32, false); t.LoadImage(File.ReadAllBytes(AssetDatabase.GetAssetPath(src.texture)));
        float q = t.width / (float)src.texture.width; int H = (int)src.rect.height, W = (int)src.rect.width;
        var v = new Vector2[px.Length / 2]; float x0 = 1e9f, y0 = 1e9f, x1 = 0, y1 = 0;
        for (int i = 0; i < v.Length; i++)
        {
            v[i] = new Vector2(Mathf.Clamp(px[i * 2], 0, W), Mathf.Clamp(H - px[i * 2 + 1], 0, H));   // px tính từ góc trên trái
            x0 = Mathf.Min(x0, v[i].x); y0 = Mathf.Min(y0, v[i].y); x1 = Mathf.Max(x1, v[i].x); y1 = Mathf.Max(y1, v[i].y);
        }
        x0 = Mathf.Floor(x0); y0 = Mathf.Floor(y0); x1 = Mathf.Ceil(x1); y1 = Mathf.Ceil(y1);
        int w = (int)((x1 - x0) * q), h = (int)((y1 - y0) * q), ox = (int)((src.rect.x + x0) * q), oy = (int)((src.rect.y + y0) * q);
        var all = t.GetPixels32(); var o = new Color32[w * h];
        for (int y = 0; y < h; y++)
            for (int x = 0; x < w; x++)
            {
                int hit = 0; for (int s = 0; s < 4; s++) if (InPoly(v, x0 + (x + .25f + .5f * (s & 1)) / q, y0 + (y + .25f + .5f * (s >> 1)) / q)) hit++;
                var c = all[(y + oy) * t.width + x + ox]; c.a = (byte)(c.a * hit / 4); o[y * w + x] = c;
            }
        var d = new Texture2D(w, h, TextureFormat.RGBA32, false); d.SetPixels32(o); File.WriteAllBytes(path, d.EncodeToPNG());
        Object.DestroyImmediate(d); Object.DestroyImmediate(t);
        AssetDatabase.ImportAsset(path); ImportArtSprite(path, src.pixelsPerUnit * q);
        return AssetDatabase.LoadAssetAtPath<Sprite>(path);
    }
    // Đặt một sprite ghép nằm bẹp trên nền, trả về hàm đổi pixel (gốc trên trái) -> toạ độ thiết kế
    private static GameObject Flat(string key, float x, float bottom, float w, out System.Func<float, float, Vector2> map)
    {
        var s = Spr(key); float k = w / s.bounds.size.x, h = s.bounds.size.y * k, u = w / s.rect.width;
        var go = new GameObject(key); go.transform.SetParent(Group("Buildings"), false); go.transform.localPosition = new Vector3(x, bottom + h * .5f, 0);
        var v = new GameObject("Base"); v.transform.SetParent(go.transform, false); v.transform.localScale = new Vector3(k, k, 1); Render(v, s, GROUND_LAYER, 30);
        float H = s.rect.height;
        map = (px, py) => new Vector2(x - w * .5f + px * u, bottom + (H - py) * u);
        _foot.Add(new Rect(x - w * .5f, bottom, w, h));
        return go;
    }

    // Lớp phủ: đúng các pixel đó vẽ lại ở lớp nhân vật, chân tại footPy
    private static void Overlay(GameObject flat, string key, string name, System.Func<float, float, Vector2> map, float footPy, float[] px)
    {
        var s = Cut(key, name, px); float x0 = 1e9f, y0 = 1e9f, x1 = -1e9f, y1 = -1e9f;
        for (int i = 0; i < px.Length; i += 2) { x0 = Mathf.Min(x0, px[i]); x1 = Mathf.Max(x1, px[i]); y0 = Mathf.Min(y0, px[i + 1]); y1 = Mathf.Max(y1, px[i + 1]); }
        x0 = Mathf.Max(0, x0); y0 = Mathf.Max(0, y0); var full = Spr(key).rect; x1 = Mathf.Min(x1, full.width); y1 = Mathf.Min(y1, full.height);
        Vector2 a = map(Mathf.Floor(x0), Mathf.Ceil(y1)), b = map(Mathf.Ceil(x1), Mathf.Floor(y0)), c = (a + b) * .5f; float foot = map(0, footPy).y + FOOT;
        var go = new GameObject(name); go.transform.SetParent(flat.transform, false);
        go.transform.position = _root.TransformPoint(new Vector3(c.x, foot, 0));
        var sg = go.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER;
        var v = new GameObject("Sprite"); v.transform.SetParent(go.transform, false); v.transform.position = _root.TransformPoint(c);
        float k = (b.x - a.x) / s.bounds.size.x; v.transform.localScale = new Vector3(k, k, 1); Render(v, s, UPRIGHT_LAYER, 0);
    }

    private static void Solid(GameObject parent, string name, System.Func<float, float, Vector2> map, float cx, float cy, float rx, float ry)
    {
        var g = new GameObject("Col_" + name); g.transform.SetParent(parent.transform, false); g.layer = _obstacle;
        var c = g.AddComponent<PolygonCollider2D>(); var p = new Vector2[14];
        for (int i = 0; i < p.Length; i++)
        {
            float a = i * Mathf.PI * 2 / p.Length; Vector2 q = map(cx + Mathf.Cos(a) * rx, cy + Mathf.Sin(a) * ry);
            p[i] = g.transform.InverseTransformPoint(_root.TransformPoint(q));
        }
        c.SetPath(0, p);
    }

    private static void SolidPath(GameObject parent, string name, System.Func<float, float, Vector2> map, params float[] px)
    {
        var g = new GameObject("Col_" + name); g.transform.SetParent(parent.transform, false); g.layer = _obstacle;
        var c = g.AddComponent<PolygonCollider2D>(); var p = new Vector2[px.Length / 2];
        for (int i = 0; i < p.Length; i++) p[i] = g.transform.InverseTransformPoint(_root.TransformPoint(map(px[i * 2], px[i * 2 + 1])));
        c.SetPath(0, p);
    }

    // toạ độ đo trên ảnh phóng: (x - ox) / s, (y - oy) / s -> pixel gốc
    private static float[] Px(float ox, float oy, float s, params float[] v)
    {
        var r = new float[v.Length]; for (int i = 0; i < v.Length; i++) r[i] = (v[i] - (i % 2 == 0 ? ox : oy)) / s; return r;
    }

    private static void BuildBanyan(float x, float bottom, float w)
    {
        var go = Flat("Banyan_Square", x, bottom, w, out var map); go.name = "Cay_Da_Gieng_Lang"; const float OX = 803, OY = 20, S = .9624f;
        float[] cut = Px(OX, OY, S, 1080,520, 1128,470, 1136,385, 1110,335, 1062,312, 1010,322, 960,318, 905,322, 835,312, 808,262, 845,178, 885,128, 945,66, 1030,44,
            1150,36, 1225,16, 1305,40, 1400,62, 1445,118, 1515,165, 1560,205, 1560,295, 1480,320, 1400,300, 1335,312, 1282,338, 1256,385, 1262,440, 1292,490, 1306,525, 1200,540);
        Overlay(go, "Banyan_Square", "Banyan_Canopy", map, (520 - OY) / S, cut);
        void E(string n, float cx, float cy, float rx, float ry) => Solid(go, n, map, (cx - OX) / S, (cy - OY) / S, rx / S, ry / S);
        E("Bon_Cay", 1184, 508, 148, 74); E("Gieng", 1187, 705, 66, 48); E("Ghe_1", 945, 665, 48, 26); E("Ghe_2", 1424, 665, 48, 26); E("Ghe_3", 978, 478, 38, 18); E("Ghe_4", 1390, 478, 38, 18);
        E("Hoa_1", 1030, 745, 56, 24); E("Hoa_2", 1350, 745, 56, 24); E("Hoa_3", 852, 560, 34, 24); E("Hoa_4", 1512, 560, 34, 24);
    }

    private static void BuildGate(float x, float bottom, float w)
    {
        var go = Flat("Village_Gate_Bridge", x, bottom, w, out var map); go.name = "Cong_Lang_Va_Cau"; const float OX = 803, OY = 840, S = 1.0352f;
        float[] cut = Px(OX, OY, S, 878,1232, 880,1082, 850,1048, 852,1003, 900,958, 962,962, 962,900, 1040,884, 1044,843, 1242,843, 1242,890, 1318,902, 1320,958, 1382,962, 1438,1008,
            1434,1062, 1404,1082, 1404,1192, 1302,1195, 1302,1242, 1230,1242, 1234,1092, 1190,1060, 1140,1044, 1092,1060, 1052,1092, 1052,1242, 985,1242, 985,1192, 940,1232);
        Overlay(go, "Village_Gate_Bridge", "Gate_Roof", map, (1238 - OY) / S, cut);
        SolidPath(go, "Tru_Trai", map, Px(OX, OY, S, 806,1390, 806,1195, 985,1190, 1050,1195, 1050,1242, 1020,1262, 955,1440, 955,1545, 935,1545, 935,1440, 985,1390));
        SolidPath(go, "Tru_Phai", map, Px(OX, OY, S, 1478,1390, 1478,1195, 1302,1190, 1236,1195, 1236,1242, 1264,1262, 1332,1440, 1332,1545, 1352,1545, 1352,1440, 1300,1390));
    }

    private static void BuildDock(float x, float bottom, float w)
    {
        var go = Flat("20_Dock_NoWater", x, bottom, w, out var map); go.name = "Ben_Thuyen"; const float OX = 3, OY = 20, S = .609f;
        SolidPath(go, "Bo_Tren", map, Px(OX, OY, S, 20,130, 60,70, 160,40, 360,30, 555,22, 560,60, 430,130, 335,230, 350,300, 440,375, 455,380, 455,442, 520,435, 530,612, 500,612, 505,470, 435,470, 435,408, 350,405, 345,486, 200,488, 178,472, 60,484, 40,400));
        SolidPath(go, "Bo_Duoi", map, Px(OX, OY, S, 60,604, 130,565, 180,575, 520,575, 520,618, 275,618, 275,660, 400,830, 530,890, 530,920, 250,910, 110,810, 55,660));
    }

    private static void BuildDogHouse(float x, float y, float w)
    {
        const float OX = 3, OY = 840, S = .5537f;
        var s = Cut("DogYard_Compound", "Dog_House", Px(OX, OY, S, 349,912, 407,873, 472,908, 470,942, 466,946, 467,1001, 353,1001, 355,944, 349,940));
        PutSprite("Buildings", s, x, y, w, 'B', false, "Chuong_Cho", 1f);
    }

    // ---------------------------------------------------------------- rải cây bụi vào phần đất trống
    private static readonly string[] YardTrees = { "Tree_Mango", "Tree_Shade", "Tree_Banana", "Tree_Blossom", "Tree_Shade", "Tree_Mango", "09_Tree_B_05", "09_Tree_B_06", "Tree_Coconut" };
    private static readonly string[] EdgeTrees = { "Bamboo_Clump", "Bamboo_Clump", "Tree_Coconut", "Tree_Banana", "Bamboo_Clump", "Tree_Coconut" };
    private static readonly string[] RoadTrees = { "Tree_Flamboyant", "Tree_Shade", "09_Tree_B_05", "Tree_Mango", "Tree_Blossom" };
    private static readonly string[] FlowerBush = { "Bush_Azalea", "Bush_Jasmine", "Bush_Marigold", "Bush_Lavender", "Bush_Rose", "Hibiscus_Bush" };
    private static float TreeW(string k, float r) => (k == "Tree_Coconut" ? 5.2f : k == "Tree_Banana" ? 4.2f : k == "Bamboo_Clump" ? 4.6f : k == "Tree_Flamboyant" ? 7f : 6.1f) * (.88f + .24f * r);

    // chỗ đứng và đường đi của NPC: không để tán cây, bụi hoa mọc che
    private static List<Vector2> _look;
    private static bool HidesNpc(float x, float y, float w, float h) { foreach (var p in _look) if (Mathf.Abs(p.x - x) < w && y < p.y && y > p.y - h) return true; return false; }

    // cây đứng ở (x, y) có che mặt tiền một căn nhà ngay phía sau không
    private static bool Covers(float x, float y)
    {
        foreach (var f in _foot) if (f.height > 6.5f && f.width < 30 && x > f.xMin - 1.6f && x < f.xMax + 1.6f && y < f.yMin + .8f && y > f.yMin - 5.5f) return true;
        return false;
    }

    // behind: cho phép gốc cây nằm khuất sau mái nhà, chỉ ló tán lên
    private static bool Blocked(float x, float y, float r, bool behind = false)
    {
        foreach (var f in _foot) if (x + r > f.xMin && x - r < f.xMax && y > f.yMin - .2f && y < f.yMax - (behind && f.height > 6.5f ? 2.4f : 0)) return true;
        return false;
    }

    private static bool OnBuiltGround(float x, float y, float pad)
    {
        foreach (var b in _brick) if (b.Dist(x, y) < pad) return true;
        foreach (var b in _soil) if (b.Dist(x, y) < pad) return true;
        return false;
    }

    private static void Scatter()
    {
        var rnd = new System.Random(2026); float F(float a, float b) => a + (float)rnd.NextDouble() * (b - a);
        var trees = new List<Vector2>(); var bush = new List<Vector2>();
        foreach (var s in _solid) if (Mathf.Abs(s.z - 1.2f) < .001f) trees.Add(s);
        for (int i = 0; i < 13000; i++)
        {
            float x = F(-92, 80), y = F(-55, 84); if (!InPoly(_ring, x, y)) continue;
            float dd = _gDirt.At(x, y), dw = _gWater.At(x, y);
            if (dd < 1f || _gClear.At(x, y) < .75f || dw < 1.9f || Blocked(x, y, 1.1f, true) || OnBuiltGround(x, y, 1.2f) || InYard(x, y)) continue;
            bool near = false; foreach (var t in trees) if ((t - new Vector2(x, y)).sqrMagnitude < (dw < 7 ? 4.3f * 4.3f : 3.5f * 3.5f)) { near = true; break; }
            if (near) continue;
            // tán cây chỉ được ló nhẹ ra đường, không che mất lòng đường
            bool hide = false;
            foreach (float o in new[] { -1.8f, 0, 1.8f }) { if (_gDirt.At(x + o, y + 3.2f) < -1.1f || _gDirt.At(x + o, y + 5.4f) < -2.2f) hide = true; if (Covers(x + o, y)) hide = true; }
            if (hide || HidesNpc(x, y, 3.3f, 6.6f)) continue;
            bool edge = dw < 7; var set = edge ? EdgeTrees : dd < 2.6f ? RoadTrees : YardTrees;
            string key = set[rnd.Next(set.Length)]; float w = TreeW(key, F(0, 1));
            Put("Trees", key, x, y, w, 'T', rnd.Next(2) == 0, null, F(.94f, 1f)); _foot.RemoveAt(_foot.Count - 1); _foot.Add(new Rect(x - 1.3f, y - .5f, 2.6f, 2.2f));
            trees.Add(new Vector2(x, y));
        }
        int trunks = trees.Count;
        for (int i = 0; i < 18000; i++)
        {
            float x = F(-92, 80), y = F(-55, 84); if (!InPoly(_ring, x, y)) continue;
            float dd = _gDirt.At(x, y), dw = _gWater.At(x, y);
            if (dd < .7f || dw < 1.5f || Blocked(x, y, .9f) || OnBuiltGround(x, y, 1.1f) || InYard(x, y)) continue;
            if (Fbm(x * .13f + 70, y * .13f, 2) < .45f) continue;                                   // mọc theo cụm, chừa khoảng cỏ trống
            bool near = false; foreach (var t in bush) if ((t - new Vector2(x, y)).sqrMagnitude < 2.1f * 2.1f) { near = true; break; }
            if (near || _gDirt.At(x, y + 1.3f) < -.4f || HidesNpc(x, y, 1.7f, 2.8f)) continue;
            string key = dw < 3 && F(0, 1) < .6f ? "Reed_Clump" : F(0, 1) < .68f ? FlowerBush[(int)(Fbm(x * .05f, y * .05f + 50, 2) * 11 + F(0, 1.6f)) % 6] : "Bush_Round";
            Put("Bushes", key, x, y, key == "Bush_Round" ? F(2.1f, 2.9f) : F(1.6f, 2.4f), 'N', rnd.Next(2) == 0, null, F(.9f, 1f)); _foot.RemoveAt(_foot.Count - 1);
            bush.Add(new Vector2(x, y));
        }
        // ngoài kênh: dừa, tre, chuối trên bờ ruộng và quanh ga; cò đứng trong ruộng
        var far = new List<Vector2>(); int egret = 0;
        for (int i = 0; i < 9000; i++)
        {
            float x = F(X0 + 3, 78), y = F(Y0 + 3, Y1 - 8), dw = _gWater.At(x, y), dd = _gDirt.At(x, y); if (dw < 1.8f || InPoly(_ring, x, y) || _gClear.At(x, y) < .9f || dd < 1.1f || Blocked(x, y, 1.2f) || Covers(x, y) || HidesNpc(x, y, 3, 6) || x > -103.6f && x < -86.5f && y > -8 && y < 19) continue;
            float e = Paddy(x, y, dw, dd, out _); bool grass = e < .2f, close = false; float sp = grass ? (x < -84 && x > -103 ? 4.6f : 7.5f) : 13f; foreach (var t in far) if ((t - new Vector2(x, y)).sqrMagnitude < sp * sp) { close = true; break; }
            if (close) continue;
            if (grass) { string key = new[] { "Tree_Coconut", "Bamboo_Clump", "Tree_Banana", "Tree_Coconut", "Tree_Flamboyant", "Tree_Shade" }[rnd.Next(6)]; Put("Trees", key, x, y, TreeW(key, F(0, 1)), 'T', rnd.Next(2) == 0); _foot.RemoveAt(_foot.Count - 1); far.Add(new Vector2(x, y)); trunks++; }
            else if (e > 1.4f && egret < 16) { Put("Props", "Egret_Stand", x, y, F(.75f, .95f), 'N', rnd.Next(2) == 0, "Co_Trang"); egret++; far.Add(new Vector2(x, y)); }
        }
        Tufts();
        // sen súng trên kênh: thưa, lệch nhau
        foreach (var l in _waterLines)
            for (int i = 4; i < l.line.Length; i += rnd.Next(3, 8))
            {
                Vector2 p = l.line[i] + new Vector2(F(-1.1f, 1.1f), F(-.9f, .9f));
                if (p.x > 74 || Mathf.Abs(p.x) < 9 && p.y < 0 || p.x < -70 && p.y > -10 && p.y < 4 || NearBridge(p, 8, 4)) continue;
                Deco(F(0, 1) < .55f ? "LilyPads_Lotus" : "LilyPads_Small", p.x, p.y, F(1.4f, 2.3f), rnd.Next(2) == 0);
            }
        Debug.Log("[Village Natural] Rải " + trunks + " cây, " + bush.Count + " bụi.");
    }

    // sân chó và khu trồng trọt giữ trống
    private static bool InYard(float x, float y) => x > 22.5f && x < 58 && y > 19.5f && y < 40.5f || x > FarmYard.xMin - .6f && x < FarmYard.xMax + .6f && y > FarmYard.yMin - 2.6f && y < FarmYard.yMax + .6f;
    private static bool NearBridge(Vector2 p, float rx, float ry) { foreach (var b in Bridges) if (Mathf.Abs(p.x - b.x) < rx && Mathf.Abs(p.y - b.y) < ry) return true; return false; }


    // ---------------------------------------------------------------- viền nước và viền bản đồ
    private static void WaterColliders()
    {
        int water = GameObject.Find("Village/TILEMAP/River") != null ? GameObject.Find("Village/TILEMAP/River").layer : LayerMask.NameToLayer("Water");
        var rail = new List<Vector2>();                      // hai đầu khe ở cầu cổng làng, nối lại dọc lan can
        for (int l = 0; l < _cWater.loops.Count; l++)
        {
            var run = new List<Vector2>(); var src = _cWater.loops[l]; int n = src.Length + (_cWater.closed[l] ? 1 : 0); var last = new Vector2(1e9f, 0);
            for (int i = 0; i < n; i++)
            {
                var p = src[i % src.Length];
                bool gate = Mathf.Abs(p.x) < 4.3f && p.y < -53 && p.y > -63, gap = gate || p.x > 65 && p.x < 87 && p.y > -47 && p.y < -11.5f || NearBridge(p, 7, 1.75f);   // cầu làng, bến thuyền, hai cầu gỗ
                if (gap) { if (gate) rail.Add(p); Edge(run, water); run.Clear(); last = new Vector2(1e9f, 0); continue; }
                if ((p - last).sqrMagnitude > .5f || i == n - 1) { run.Add(p); last = p; }
            }
            Edge(run, water);
        }
        for (int s = -1; s <= 1; s += 2) { float lo = 1e9f, hi = -1e9f; foreach (var p in rail) if (p.x * s > 3.4f) { lo = Mathf.Min(lo, p.y); hi = Mathf.Max(hi, p.y); } if (hi > lo) Edge(new List<Vector2> { new Vector2(4.5f * s, lo - .5f), new Vector2(4.5f * s, hi + .5f) }, water); }
        Edge(new List<Vector2> { new Vector2(X0 + 1, Y0 + 1), new Vector2(X1 - 1, Y0 + 1), new Vector2(X1 - 1, Y1 - 1), new Vector2(X0 + 1, Y1 - 1), new Vector2(X0 + 1, Y0 + 1) }, _obstacle, "Map_Edge");
    }

    private static void Edge(List<Vector2> p, int layer, string name = "Water_Edge")
    {
        if (p.Count < 2) return;
        var g = new GameObject(name); g.transform.SetParent(Group("Colliders"), false); g.layer = layer;
        var e = g.AddComponent<EdgeCollider2D>(); e.SetPoints(p); e.edgeRadius = .15f;
    }

    // ---------------------------------------------------------------- nhân vật chính + camera
    [MenuItem("Tools/Village Natural/3. Place Player, Dogs, Camera")]
    public static void PlaceActors()
    {
        var dogs = new Dictionary<string, Vector2> {       // toạ độ scene, đều nằm trong Patrol_Area
            { "Dog_Leader", new Vector2(29.6f, 26.2f) }, { "Dog_Clever", new Vector2(30.4f, 29.4f) }, { "Dog_Listener", new Vector2(32.2f, 27.4f) }, { "Dog_Sleeper", new Vector2(32.6f, 33f) },
            { "Dog_Tracker", new Vector2(33.4f, 25.2f) }, { "Dog_Alarm", new Vector2(35.4f, 30.4f) }, { "Dog_Patrol", new Vector2(37f, 32.8f) } };
        var start = new Vector2(9.6f, 27.5f);              // ngõ phía tây sân chó
        foreach (var m in Object.FindObjectsOfType<MonoBehaviour>(false))
        {
            string t = m.GetType().Name; Vector2 to;
            if (t == "PlayerCtrl") to = start;
            else if (t == "DogObjCtrl" && dogs.TryGetValue(m.name, out to)) { }
            else if (t == "CameraFollower")
            {
                var so = new SerializedObject(m);
                so.FindProperty("minX").floatValue = X0 + ORIGIN.x + 14.1f; so.FindProperty("maxX").floatValue = X1 + ORIGIN.x - 14.1f;
                so.FindProperty("minY").floatValue = Y0 + ORIGIN.y + 25f; so.FindProperty("maxY").floatValue = Y1 + ORIGIN.y - 25f;
                so.ApplyModifiedProperties(); to = start;
            }
            else continue;
            Undo.RecordObject(m.transform, "Place actors"); m.transform.position = new Vector3(to.x, to.y, m.transform.position.z);
            PrefabUtility.RecordPrefabInstancePropertyModifications(m.transform);
        }
        EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
    }
}
#endif
