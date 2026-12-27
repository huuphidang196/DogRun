// Kiểm tra thứ tự che khuất của mọi vật đứng trong làng (cây, nhà, hàng rào, người, chó...).
// Quy tắc: vật nào có chân thấp hơn trên màn hình thì đứng trước và phải che vật phía sau.
// Menu 22 in ra Console những cặp đang che sai, tính theo chân thật của hình (bỏ phần trong suốt).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text;
using UnityEditor;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class VillageNatural
{
    /// <summary>Một vật được sắp thứ tự: cả SortingGroup, hoặc một SpriteRenderer đứng riêng.</summary>
    private class SortUnit { public string name; public Transform root; public int layer, order; public float sortY, foot; public Rect box; public List<KeyValuePair<Rect, SpriteRenderer>> parts = new List<KeyValuePair<Rect, SpriteRenderer>>(); public bool moving; }

    [MenuItem("Tools/Village Natural/22. Kiem tra thu tu che khuat")]
    public static void CheckSortingMenu() => Debug.Log(CheckSorting(40));

    // hình -> khung phần nhìn thấy, tính theo đơn vị quanh pivot
    private static Dictionary<Sprite, Rect> _solidRect = new Dictionary<Sprite, Rect>();
    private static void ReadSolid(IEnumerable<Sprite> sprites)
    {
        foreach (var g in sprites.Where(s => s != null && !_solidRect.ContainsKey(s)).Distinct().GroupBy(s => s.texture))
        {
            string p = AssetDatabase.GetAssetPath(g.Key); Texture2D t = null; Color32[] px = null; if (File.Exists(p) && (p.EndsWith(".png") || p.EndsWith(".jpg"))) { t = new Texture2D(2, 2); t.LoadImage(File.ReadAllBytes(p)); px = t.GetPixels32(); }
            foreach (var s in g)
            {
                var r = s.rect; var b = new Rect((0 - s.pivot.x) / s.pixelsPerUnit, (0 - s.pivot.y) / s.pixelsPerUnit, r.width / s.pixelsPerUnit, r.height / s.pixelsPerUnit); _solidRect[s] = b; if (px == null) continue;
                float k = t.width / (float)g.Key.width; int x0 = Mathf.Clamp((int)(r.x * k), 0, t.width - 1), y0 = Mathf.Clamp((int)(r.y * k), 0, t.height - 1), x1 = Mathf.Clamp((int)(r.xMax * k), 1, t.width), y1 = Mathf.Clamp((int)(r.yMax * k), 1, t.height); int ax = x1, ay = y1, bx = x0 - 1, by = y0 - 1;
                for (int y = y0; y < y1; y++) for (int x = x0; x < x1; x++) if (px[y * t.width + x].a > 150) { if (x < ax) ax = x; if (x > bx) bx = x; if (y < ay) ay = y; if (y > by) by = y; }
                if (bx < ax) continue; float u = 1f / (k * s.pixelsPerUnit); _solidRect[s] = Rect.MinMaxRect((ax - x0) * u + b.x, (ay - y0) * u + b.y, (bx + 1 - x0) * u + b.x, (by + 1 - y0) * u + b.y);
            }
            if (t != null) Object.DestroyImmediate(t);
        }
    }

    private static bool IsFlat(string n) => n.StartsWith("Shadow") || n.StartsWith("Bong_") || n.Contains("Quang_Sang") || n.Contains("Vong") || n.Contains("Glow");

    private static List<SortUnit> SortUnits()
    {
        var map = new Dictionary<Object, SortUnit>(); var rs = Object.FindObjectsOfType<SpriteRenderer>().Where(r => r.enabled && r.sprite != null && r.gameObject.activeInHierarchy && r.GetComponentInParent<Canvas>() == null).ToList(); ReadSolid(rs.Select(r => r.sprite)); int up = SortingLayer.GetLayerValueFromName(UPRIGHT_LAYER);
        foreach (var r in rs)
        {
            SortingGroup g = null; foreach (var q in r.GetComponentsInParent<SortingGroup>()) if (q.enabled) g = q;       // nhóm ngoài cùng quyết định
            Object key = g != null ? (Object)g : r; if (!map.TryGetValue(key, out var u))
            {
                u = new SortUnit { root = g != null ? g.transform : r.transform, layer = SortingLayer.GetLayerValueFromID(g != null ? g.sortingLayerID : r.sortingLayerID), order = g != null ? g.sortingOrder : r.sortingOrder, foot = float.MaxValue };
                u.sortY = g != null ? g.transform.position.y : r.spriteSortPoint == SpriteSortPoint.Pivot ? r.transform.position.y : r.bounds.center.y; u.sortY += u.root.position.z; var pr = u.root.parent; u.name = (pr != null ? pr.name + "/" : "") + u.root.name; u.moving = r.GetComponentInParent<DogObjCtrl>() != null || r.GetComponentInParent<PlayerCtrl>() != null; map[key] = u;
            }
            if (IsFlat(r.name) || r.color.a < .5f) continue; var s = _solidRect[r.sprite]; Vector2 a = r.transform.TransformPoint(new Vector3(r.flipX ? -s.xMax : s.xMin, s.yMin)), b = r.transform.TransformPoint(new Vector3(r.flipX ? -s.xMin : s.xMax, s.yMax)); var w = Rect.MinMaxRect(Mathf.Min(a.x, b.x), Mathf.Min(a.y, b.y), Mathf.Max(a.x, b.x), Mathf.Max(a.y, b.y));
            u.parts.Add(new KeyValuePair<Rect, SpriteRenderer>(w, r)); u.foot = Mathf.Min(u.foot, w.yMin); u.box = u.parts.Count == 1 ? w : Rect.MinMaxRect(Mathf.Min(u.box.xMin, w.xMin), Mathf.Min(u.box.yMin, w.yMin), Mathf.Max(u.box.xMax, w.xMax), Mathf.Max(u.box.yMax, w.yMax));
        }
        return map.Values.Where(u => u.parts.Count > 0 && u.layer == up).ToList();
    }

    /// Liệt kê các cặp che sai: chân thấp hơn (đứng trước) mà lại bị vẽ phía sau. Vật nổi trên cao (dấu, bướm, khói: order từ 40) không tính.
    public static string CheckSorting(int max)
    {
        var l = SortUnits(); var up = l.Where(u => u.order < 40).ToList(); var sb = new StringBuilder(); sb.AppendLine("Vat dung trong lang: " + up.Count + ", order khac " + UPRIGHT_ORDER + ": " + string.Join(", ", up.Where(u => u.order != UPRIGHT_ORDER).Select(u => u.name + "=" + u.order).Distinct().Take(20)));
        sb.AppendLine("Lech diem sap xep so voi chan (dung ra " + FOOT + "):"); foreach (var g in up.GroupBy(u => u.root.name.Split('(')[0].TrimEnd(' ', '0', '1', '2', '3', '4', '5', '6', '7', '8', '9', '_')).Select(g => new { n = g.Key, c = g.Count(), d = g.Average(u => u.sortY - u.foot), h = g.Average(u => u.box.height) }).Where(x => Mathf.Abs(x.d - FOOT) > .4f).OrderByDescending(x => Mathf.Abs(x.d - FOOT)).Take(30)) sb.Append(g.n + " x" + g.c + " " + g.d.ToString("0.00") + " (cao " + g.h.ToString("0.0") + "); ");
        var bad = new List<KeyValuePair<float, string>>(); up = up.OrderBy(u => u.box.xMin).ToList();
        for (int i = 0; i < up.Count; i++) for (int j = i + 1; j < up.Count && up[j].box.xMin < up[i].box.xMax; j++)
            {
                SortUnit a = up[i], b = up[j]; if (a.foot > b.foot) { var q = a; a = b; b = q; }       // a đứng trước (chân thấp hơn)
                float ox = Mathf.Min(a.box.xMax, b.box.xMax) - Mathf.Max(a.box.xMin, b.box.xMin), oy = Mathf.Min(a.box.yMax, b.box.yMax) - Mathf.Max(a.box.yMin, b.box.yMin); if (ox < .2f || oy < .2f || b.foot - a.foot < .3f) continue;
                bool ok = a.order != b.order ? a.order > b.order : a.sortY < b.sortY; if (!ok) bad.Add(new KeyValuePair<float, string>(ox * oy, a.name + " (chan " + a.foot.ToString("0.0") + ") bi " + b.name + " (chan " + b.foot.ToString("0.0") + ") de len, tai x " + ((Mathf.Max(a.box.xMin, b.box.xMin) + ox / 2)).ToString("0")));
            }
        sb.AppendLine("\nSo cap che sai: " + bad.Count); foreach (var g in bad.OrderByDescending(x => x.Key).Take(max)) sb.AppendLine("  " + g.Key.ToString("0.0") + "  " + g.Value); return sb.ToString();
    }
}
#endif
