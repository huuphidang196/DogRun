// Chân cột bến thuyền chìm xuống nước: phần thân cột dưới mặt nước (ngả màu nước, mờ dần, lượn theo sóng),
// vòng gợn lan ra quanh chân cột, và bóng sàn bến đổ xuống mặt nước. Không sửa ảnh bến gốc.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEditor.SceneManagement;
using UnityEngine;

public static partial class VillageNatural
{
    private const string DOCK_DECO = A4 + "Water_Deco/", DOCK_ANIM = A4 + "Anim/", DOCK_GROUP = "Chan_Cot_Mat_Nuoc";
    private const float DOCK_SS = 2f;                                 // vẽ gấp đôi mật độ ảnh bến cho nét
    private const int DOCK_FRAMES = 8;

    // Toạ độ trên ảnh 20_Dock_NoWater (px, gốc trên trái): giữa cột, đáy cột, bề rộng cột
    private static readonly Vector3[] DockPosts = { new Vector3(457, 975, 48), new Vector3(598, 970, 50), new Vector3(716, 970, 48), new Vector3(831, 968, 50) };
    // Bóng sàn trên mặt nước: x0, y0, x1, y1 (px ảnh bến)
    private static readonly Vector4[] DockShadows = { new Vector4(360, 921, 868, 960), new Vector4(844, 716, 876, 958), new Vector4(733, 628, 760, 714) };
    // Thân cột nhô lên khỏi sàn, từ nắp tới chân (px ảnh bến): player không được đi vào. 5 cột mép trước, 2 cột góc phải.
    private static readonly Vector4[] DockPostBlocks = { new Vector4(268, 860, 315, 970), new Vector4(434, 860, 482, 975), new Vector4(574, 862, 624, 972), new Vector4(692, 862, 741, 972), new Vector4(804, 860, 854, 970), new Vector4(689, 592, 735, 732), new Vector4(804, 684, 851, 780) };
    private const string DOCK_POST_COL = "Col_Cot_Ben";

    [MenuItem("Tools/Village Natural/12. Dock posts in water (chan cot chim nuoc)")]
    public static void DockWaterMenu() => Debug.Log("[Village Natural] " + BuildDockWater());

    public static string BuildDockWater()
    {
        Directory.CreateDirectory(DOCK_DECO); Directory.CreateDirectory(DOCK_ANIM);
        float ppu = 100f / 2.4f * DOCK_SS;                            // ảnh bến 100 px/unit, phóng 2.4 lần
        MakeUnderwaterPost(ppu); MakeRipple(ppu); MakeDockShadow(ppu);

        var post = SheetSprites(DOCK_DECO + "Dock_Post_Underwater.png"); var ring = SheetSprites(DOCK_DECO + "Dock_Ripple.png");
        var ctrls = new RuntimeAnimatorController[4];
        for (int ph = 0; ph < 4; ph++)
        {
            var c = new AnimationClip { frameRate = 30, name = "Dock_Post_Water_" + ph }; var a = new ObjectReferenceKeyframe[DOCK_FRAMES + 1]; var b = new ObjectReferenceKeyframe[DOCK_FRAMES + 1];
            for (int i = 0; i <= DOCK_FRAMES; i++) { int f = (i + ph * 2) % DOCK_FRAMES; float t = i * .16f; a[i] = new ObjectReferenceKeyframe { time = t, value = post[f] }; b[i] = new ObjectReferenceKeyframe { time = t, value = ring[f] }; }
            AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("Duoi_Nuoc", typeof(SpriteRenderer), "m_Sprite"), a);
            AnimationUtility.SetObjectReferenceCurve(c, EditorCurveBinding.PPtrCurve("Gon_Song", typeof(SpriteRenderer), "m_Sprite"), b);
            var st = AnimationUtility.GetAnimationClipSettings(c); st.loopTime = true; AnimationUtility.SetAnimationClipSettings(c, st);
            c = SaveAsset(c, DOCK_ANIM + c.name + ".anim");
            string cp = DOCK_ANIM + "Dock_Post_Water_" + ph + ".controller";
            ctrls[ph] = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(cp) ?? AnimatorController.CreateAnimatorControllerAtPathWithClip(cp, c);
        }

        // đặt vào scene, dưới Ben_Thuyen, theo đúng toạ độ ảnh bến
        var dock = GameObject.Find("Village_Natural/Buildings/Ben_Thuyen"); if (dock == null) return "Không thấy Ben_Thuyen";
        var bsr = dock.transform.Find("Base").GetComponent<SpriteRenderer>(); var bt = bsr.transform; var sp = bsr.sprite; float sh = sp.rect.height;
        Vector3 W(float px, float py) => bt.TransformPoint(new Vector3((px - sp.pivot.x) / sp.pixelsPerUnit, (sh - py - sp.pivot.y) / sp.pixelsPerUnit, 0));
        var old = dock.transform.Find(DOCK_GROUP); if (old != null) Undo.DestroyObjectImmediate(old.gameObject);
        var root = new GameObject(DOCK_GROUP); Undo.RegisterCreatedObjectUndo(root, DOCK_GROUP); root.transform.SetParent(dock.transform, false); root.transform.position = bt.position;
        int layer = bsr.sortingLayerID, order = bsr.sortingOrder;
        SpriteRenderer Add(Transform parent, string name, Sprite s, Vector3 pos, int ord)
        {
            var g = new GameObject(name); g.transform.SetParent(parent, false); g.transform.position = pos; g.layer = dock.layer;
            var r = g.AddComponent<SpriteRenderer>(); r.sprite = s; r.sortingLayerID = layer; r.sortingOrder = ord; return r;
        }

        // bóng sàn: tấm mềm kéo giãn (9 mảnh) theo từng mép
        var shadow = AssetDatabase.LoadAssetAtPath<Sprite>(DOCK_DECO + "Dock_Shadow.png");
        for (int i = 0; i < DockShadows.Length; i++)
        {
            var s = DockShadows[i]; var r = Add(root.transform, "Bong_San_" + i, shadow, (W(s.x, s.y) + W(s.z, s.w)) * .5f, order - 3);
            r.drawMode = SpriteDrawMode.Sliced; r.size = new Vector2((s.z - s.x) * .024f, (s.w - s.y) * .024f);
        }
        for (int i = 0; i < DockPosts.Length; i++)
        {
            var p = DockPosts[i]; var g = new GameObject("Cot_" + i); g.transform.SetParent(root.transform, false); g.transform.position = W(p.x, p.z > 0 ? p.y - 3 : p.y); g.layer = dock.layer;
            Add(g.transform, "Duoi_Nuoc", post[0], g.transform.position, order - 2);
            Add(g.transform, "Gon_Song", ring[0], W(p.x, p.y + 2), order - 1);
            var an = g.AddComponent<Animator>(); an.runtimeAnimatorController = ctrls[i % 4]; an.cullingMode = AnimatorCullingMode.CullCompletely;
        }
        // Chặn player đi lên thân cột. Layer Environment như các vùng chặn vô hình khác: không che tầm nhìn chó, không phá đồ ném.
        // Rộng thêm 6px mỗi bên vì hình player rộng hơn collider của nó.
        var oldCol = dock.transform.Find(DOCK_POST_COL); if (oldCol != null) Undo.DestroyObjectImmediate(oldCol.gameObject);
        var cg = new GameObject(DOCK_POST_COL); Undo.RegisterCreatedObjectUndo(cg, DOCK_POST_COL); cg.transform.SetParent(dock.transform, false); cg.transform.position = bt.position; cg.layer = LayerMask.NameToLayer("Environment");
        foreach (var b in DockPostBlocks)
        {
            Vector3 lo = W(b.x - 6, b.w), hi = W(b.z + 6, b.y + 4); var box = cg.AddComponent<BoxCollider2D>();
            box.offset = cg.transform.InverseTransformPoint((lo + hi) * .5f); box.size = new Vector2(Mathf.Abs(hi.x - lo.x), Mathf.Abs(hi.y - lo.y));
        }
        EditorSceneManager.MarkSceneDirty(dock.scene);
        return "Đã thêm " + DockPosts.Length + " chân cột, " + DockShadows.Length + " mảng bóng, " + DockPostBlocks.Length + " vùng chặn cột vào " + dock.name;
    }

    // Thân cột dưới mặt nước: gỗ tròn, sáng bên trái, ngả dần sang màu nước sâu và mờ hẳn, thân lượn theo sóng (khúc xạ)
    private static void MakeUnderwaterPost(float ppu)
    {
        int fw = Mathf.RoundToInt(64 * DOCK_SS), fh = Mathf.RoundToInt(78 * DOCK_SS), W = fw * DOCK_FRAMES; var o = new Img(W, fh); var meta = new SpriteMetaData[DOCK_FRAMES];
        Color wood = new Color(.86f, .58f, .26f), dark = new Color(.42f, .24f, .10f), deep = new Color(.10f, .42f, .56f);
        float r = 24.5f * DOCK_SS;
        for (int f = 0; f < DOCK_FRAMES; f++)
        {
            float ph = f / (float)DOCK_FRAMES * Mathf.PI * 2;
            for (int yy = 0; yy < fh; yy++)
            {
                float t = 1 - (yy + .5f) / fh;                                                  // 0 ở mặt nước, 1 ở đáy khung
                float cx = fw * .5f + Mathf.Sin(t * 7.5f + ph) * 1.8f * DOCK_SS * Smooth(0, .35f, t) + Mathf.Sin(t * 17f - ph * 2) * .6f * DOCK_SS * t;
                float rr = r * (1 - .10f * t);                                                  // nhỏ dần về xa cho có chiều sâu
                for (int x = 0; x < fw; x++)
                {
                    float u = (x + .5f - cx) / rr; if (Mathf.Abs(u) > 1.08f) continue;
                    float light = Mathf.Clamp01(.78f - .42f * u + .10f * Mathf.Sqrt(Mathf.Max(0, 1 - u * u)));
                    Color c = Color.Lerp(dark, wood, light);
                    c = Color.Lerp(c, dark, Smooth(.80f, .98f, Mathf.Abs(u)) * .85f);              // viền nét như cột trên bờ
                    float caustic = .5f + .5f * Mathf.Sin(yy * .32f / DOCK_SS + ph * 2 + u * 1.5f); // vệt sáng nước in lên thân cột
                    c = Color.Lerp(c, deep, .42f + .50f * Smooth(0, 1, t)) + new Color(.10f, .16f, .16f) * caustic * (1 - t) * .55f;
                    float a = Smooth(1.08f, .96f, Mathf.Abs(u)) * (1 - Smooth(.10f, .95f, t)) * .92f;
                    if (a > .004f) o.p[yy * W + f * fw + x] = new Color(c.r, c.g, c.b, a);
                }
            }
            meta[f] = new SpriteMetaData { name = "Dock_Post_Underwater_" + f, rect = new Rect(f * fw, 0, fw, fh), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(.5f, 1) };
        }
        string p = DOCK_DECO + "Dock_Post_Underwater.png"; o.Save(p); ImportArtSprite(p, ppu, meta, true, 2048, TextureImporterFormat.ASTC_4x4);
    }

    // Vòng gợn lan ra quanh chân cột theo phối cảnh (dẹt), kèm vành bọt ôm sát cột
    private static void MakeRipple(float ppu)
    {
        int fw = Mathf.RoundToInt(150 * DOCK_SS), fh = Mathf.RoundToInt(56 * DOCK_SS), W = fw * DOCK_FRAMES; var o = new Img(W, fh); var meta = new SpriteMetaData[DOCK_FRAMES];
        const float FLAT = .36f; float r0 = 25 * DOCK_SS, r1 = 70 * DOCK_SS, th = 2.2f * DOCK_SS;
        for (int f = 0; f < DOCK_FRAMES; f++)
            for (int yy = 0; yy < fh; yy++)
                for (int x = 0; x < fw; x++)
                {
                    float dx = x + .5f - fw * .5f, dy = (yy + .5f - fh * .5f) / FLAT, d = Mathf.Sqrt(dx * dx + dy * dy); float a = 0;
                    for (int k = 0; k < 2; k++)
                    {
                        float q = ((f + k * DOCK_FRAMES / 2f) % DOCK_FRAMES) / DOCK_FRAMES, rad = Mathf.Lerp(r0 + 3 * DOCK_SS, r1, q), w = th * (1 + .6f * q);
                        a = Mathf.Max(a, (1 - Smooth(w * .4f, w, Mathf.Abs(d - rad))) * .62f * Mathf.Pow(1 - q, 1.3f) * Smooth(0, .12f, q));
                    }
                    float collar = (1 - Smooth(1.2f * DOCK_SS, 3.4f * DOCK_SS, Mathf.Abs(d - r0))) * (.50f + .10f * Mathf.Sin(f / (float)DOCK_FRAMES * Mathf.PI * 2 + dx * .05f));
                    a = Mathf.Max(a, collar);
                    if (a > .004f) o.p[yy * W + f * fw + x] = new Color(.94f, .99f, 1f, a);
                }
        for (int f = 0; f < DOCK_FRAMES; f++) meta[f] = new SpriteMetaData { name = "Dock_Ripple_" + f, rect = new Rect(f * fw, 0, fw, fh), alignment = (int)SpriteAlignment.Center, pivot = new Vector2(.5f, .5f) };
        string p = DOCK_DECO + "Dock_Ripple.png"; o.Save(p); ImportArtSprite(p, ppu, meta, true, 2048, TextureImporterFormat.ASTC_4x4);
    }

    // Bóng sàn: tấm xanh sẫm mép mềm, kéo giãn 9 mảnh
    private static void MakeDockShadow(float ppu)
    {
        const int S = 64, B = 20; var o = new Img(S, S); var col = new Color(.03f, .20f, .32f);
        for (int y = 0; y < S; y++) for (int x = 0; x < S; x++) { float e = Mathf.Min(Mathf.Min(x + .5f, S - x - .5f), Mathf.Min(y + .5f, S - y - .5f)); o.p[y * S + x] = new Color(col.r, col.g, col.b, .34f * Smooth(0, B, e)); }
        string p = DOCK_DECO + "Dock_Shadow.png"; o.Save(p); ImportArtSprite(p, ppu); var im = (TextureImporter)AssetImporter.GetAtPath(p); im.spriteBorder = new Vector4(B, B, B, B); im.SaveAndReimport();
    }
}
#endif
