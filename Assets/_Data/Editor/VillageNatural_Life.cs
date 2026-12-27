// Phần "sống" của làng: nhân vật phụ có hoạt ảnh, cối xay quay, lò gạch cháy, tàu, cầu, khói, bướm, cò bay.
// Tất cả chạy bằng AnimationClip / ParticleSystem / shader, KHÔNG cần script runtime.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.Rendering;

public static partial class VillageNatural
{
    private static Dictionary<string, int> _walkId;
    private static void Cv(AnimationClip c, string path, System.Type t, string prop, AnimationCurve k) => AnimationUtility.SetEditorCurve(c, EditorCurveBinding.FloatCurve(path, t, prop), k);

    private static RuntimeAnimatorController Controller(string name) => AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(A4 + "Anim/" + name + ".controller");

    private static Animator Anim(GameObject go, RuntimeAnimatorController c)
    {
        var a = go.AddComponent<Animator>(); a.runtimeAnimatorController = c; a.cullingMode = AnimatorCullingMode.CullCompletely; a.applyRootMotion = false; return a;
    }

    // Các hình vẽ kèm diều, trâu, thuyền có người to hơn hẳn dân làng: thu lại cho người cao đều khoảng 2,2 - 2,4 unit
    private static readonly Dictionary<string, float> NPC_SIZE = new Dictionary<string, float> { { "NPC_Kite_Girl", .76f }, { "NPC_Buffalo_Boy", .76f }, { "NPC_Buffalo_Plow", .64f }, { "NPC_Rower_Boat", .7f } };

    // (x, y) = chân nhân vật. Cỡ đã chốt lúc nhập ảnh nên scale = 1 (trừ các hình trong NPC_SIZE).
    private static GameObject Npc(string key, float x, float y, string job, bool flip = false, bool still = false, string group = "Characters_Sub")
    {
        var sp = SheetSprites(A4 + "Characters/" + key + ".png"); if (sp.Length == 0) { Debug.LogWarning("[Village Natural] Thiếu nhân vật " + key); return null; }
        var go = new GameObject(key + " (" + job + ")"); go.transform.SetParent(Group(group), false); go.transform.localPosition = new Vector3(x, y + FOOT, 0);
        var sg = go.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER;
        float w = sp[0].bounds.size.x, h = sp[0].bounds.size.y; bool swim = key.StartsWith("Duck") || key.StartsWith("NPC_Rower");
        if (!swim)
        {
            var sh = new GameObject("Shadow"); sh.transform.SetParent(go.transform, false); sh.transform.localPosition = new Vector3(0, -FOOT + .08f, 0); float sw = Mathf.Min(w * .8f, h * 1.25f);
            sh.transform.localScale = new Vector3(sw / 2f, Mathf.Clamp(sw * .30f, .35f, 1.2f) / 2f, 1); Render(sh, _shadow, UPRIGHT_LAYER, -1).color = new Color(1, 1, 1, .42f);
        }
        _look.Add(new Vector2(x, y));
        _foot.Add(new Rect(x - w * .5f - .3f, y - 1f, w + .6f, h + .6f));
        var v = new GameObject("Sprite"); v.transform.SetParent(go.transform, false); v.transform.localPosition = new Vector3(0, -FOOT, 0); if (flip) v.transform.localScale = new Vector3(-1, 1, 1);
        Render(v, sp[0], UPRIGHT_LAYER, 0); if (!still) Anim(v, Controller(key));
        if (NPC_SIZE.TryGetValue(key, out float size)) { go.transform.localScale = Vector3.one * size; go.transform.localPosition -= new Vector3(0, FOOT * (1 - size), 0); }
        return go;
    }

    // Đi theo đường gấp khúc (toạ độ thiết kế). loop: khép kín; không thì đi tới cuối rồi quay lại.
    private static GameObject Walk(string key, string job, float speed, bool loop, params float[] xy) => Walk(key, job, speed, loop, false, xy);
    private static GameObject Walk(string key, string job, float speed, bool loop, float x0, float y0, float x1, float y1, bool nativeLeft) => Walk(key, job, speed, loop, nativeLeft, new[] { x0, y0, x1, y1 });
    private static GameObject Walk(string key, string job, float speed, bool loop, bool nativeLeft, float[] xy)
    {
        var go = Npc(key, xy[0], xy[1], job); if (go == null) return null;
        foreach (var q in Curve(xy, 2, loop)) _look.Add(q);
        PathAnim(go, key, xy, speed, loop, nativeLeft, 1f, true); return go;
    }

    private static void PathAnim(GameObject go, string key, float[] xy, float speed, bool loop, bool nativeLeft, float scale, bool foot)
    {
        var p = new List<Vector2>(); foreach (var q in Curve(xy, 2.5f, loop)) p.Add(q + new Vector2(0, foot ? FOOT : 0));
        if (loop) p.Add(p[0]); else for (int i = p.Count - 2; i >= 0; i--) p.Add(p[i]);
        var kx = new List<Keyframe>(); var ky = new List<Keyframe>(); var ks = new List<Keyframe>(); float t = 0; float face = 0;
        for (int i = 0; i < p.Count; i++)
        {
            if (i > 0) t += (p[i] - p[i - 1]).magnitude / speed;
            kx.Add(new Keyframe(t, p[i].x)); ky.Add(new Keyframe(t, p[i].y));
            float dx = i + 1 < p.Count ? p[i + 1].x - p[i].x : 0, f = Mathf.Abs(dx) < .12f ? face : Mathf.Sign(dx) * (nativeLeft ? -1 : 1);
            if (f != 0 && f != face) { ks.Add(new Keyframe(t, f * scale)); face = f; }
        }
        if (ks.Count == 0) ks.Add(new Keyframe(0, scale)); else { var k0 = ks[0]; k0.time = 0; ks[0] = k0; }
        var c = new AnimationClip { frameRate = 30 };
        AnimationCurve Lin(List<Keyframe> k, bool step) { var a = new AnimationCurve(k.ToArray()); for (int i = 0; i < a.length; i++) { var m = step ? AnimationUtility.TangentMode.Constant : AnimationUtility.TangentMode.Linear; AnimationUtility.SetKeyLeftTangentMode(a, i, m); AnimationUtility.SetKeyRightTangentMode(a, i, m); } return a; }
        Cv(c, "", typeof(Transform), "m_LocalPosition.x", Lin(kx, false)); Cv(c, "", typeof(Transform), "m_LocalPosition.y", Lin(ky, false)); Cv(c, "", typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0, t, 0));
        Cv(c, "Sprite", typeof(Transform), "m_LocalScale.x", Lin(ks, true)); Cv(c, "Sprite", typeof(Transform), "m_LocalScale.y", AnimationCurve.Constant(0, t, scale)); Cv(c, "Sprite", typeof(Transform), "m_LocalScale.z", AnimationCurve.Constant(0, t, 1));
        _walkId.TryGetValue(key, out int id); _walkId[key] = id + 1; c.name = "Path_" + key + "_" + (id + 1);
        Loop(c, A4 + "Anim/Paths/" + c.name + ".anim"); Anim(go, Controller("Paths/" + c.name));
    }

    // ---------------------------------------------------------------- cối xay nước
    private static void BuildMill(float x, float y)
    {
        const float K = 13f / 1455f; var go = Put("Buildings", "Water_Mill", x, y, 13, 'H', name: "Coi_Xay_Nuoc");
        var hub = new GameObject("Wheel"); hub.transform.SetParent(go.transform, false); hub.transform.localPosition = new Vector3((345 - 772) * K, (960 - 645) * K - FOOT, 0);
        Render(hub, Spr("Mill_Wheel"), UPRIGHT_LAYER, 1);
        var c = new AnimationClip { frameRate = 30, name = "Mill_Wheel_Spin" }; Cv(c, "", typeof(Transform), "localEulerAnglesRaw.z", AnimationCurve.Linear(0, 0, 9, 360)); Loop(c, A4 + "Anim/Mill_Wheel_Spin.anim"); Anim(hub, Controller("Mill_Wheel_Spin"));
        // nước bắn ở chân bánh xe
        var ps = Particles("Water_Splash", go.transform, new Vector3(-4.6f, -FOOT + .3f, 0), "Puff", UPRIGHT_LAYER, 2, 14, .9f, new Color(.86f, .98f, 1, .85f), .12f, .30f, 1.1f, new Vector3(1.6f, .1f, 0));
        var m = ps.main; m.gravityModifier = .35f; var s = ps.shape; s.rotation = new Vector3(-90, 0, 0);
    }

    // ---------------------------------------------------------------- lò gạch: lửa trong cửa lò, khói ở ống khói
    private static void BuildKiln(float x, float y)
    {
        var go = Put("Buildings", "Brick_Kiln", x, y, 13, 'H', name: "Lo_Gach"); var sp = SheetSprites(A4 + "Objects/Kiln_Fire.png");
        var gl = new GameObject("Fire_Glow"); gl.transform.SetParent(go.transform, false); gl.transform.localPosition = new Vector3(0, 1.9f - FOOT, 0); gl.transform.localScale = new Vector3(3.1f, 2.5f, 1); Render(gl, Spr("Puff"), UPRIGHT_LAYER, 1).color = new Color(1f, .58f, .12f, .55f);
        var f = new GameObject("Fire"); f.transform.SetParent(go.transform, false); f.transform.localPosition = new Vector3(-.05f, 1.25f - FOOT, 0); f.transform.localScale = new Vector3(.82f, .82f, 1); Render(f, sp[0], UPRIGHT_LAYER, 2); Anim(f, Controller("Kiln_Fire"));
        Smoke("Kiln_Smoke", go.transform, new Vector3(.05f, 9.75f - FOOT, 0), 3.2f, 1.0f, 2.8f, 4.5f, new Color(.95f, .95f, .97f, .62f));
    }

    // ---------------------------------------------------------------- cầu gỗ ngang kênh
    private static void BuildBridge(float x, float y)
    {
        Sprite deck = Spr("Bridge_Deck"), rail = Spr("Bridge_Rail"); float h = deck.bounds.size.y, k = BRIDGE_W / 2060f, bottom = y - (895 - 478) * k;      // y = tim lối đi
        var go = new GameObject("Cau_Go"); go.transform.SetParent(Group("Railway"), false); go.transform.localPosition = new Vector3(x, bottom + h * .5f, 0); Render(go, deck, GROUND_LAYER, 30);
        var f = new GameObject("Lan_Can_Truoc"); f.transform.SetParent(go.transform, false); f.transform.localPosition = new Vector3(0, -h * .5f + .75f + FOOT, 0); var sg = f.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER;
        var v = new GameObject("Sprite"); v.transform.SetParent(f.transform, false); v.transform.position = go.transform.position; Render(v, rail, UPRIGHT_LAYER, 0);
        go.layer = _obstacle; float top = (895 - 235) * k - h * .5f, low = (895 - 730) * k - h * .5f;
        Box(go, new Vector2(0, top + .25f), new Vector2(BRIDGE_W * .86f, .5f)); Box(go, new Vector2(0, low - .25f), new Vector2(BRIDGE_W * .93f, .5f));
        _look.Add(new Vector2(x - 7.6f, y)); _look.Add(new Vector2(x + 7.6f, y));                 // không rải cây che miệng cầu
        _foot.Add(new Rect(x - BRIDGE_W * .5f, bottom, BRIDGE_W, h)); _solid.Add(new Vector3(x, y, 4));
    }

    // ---------------------------------------------------------------- đường ray + tàu
    private const float RAIL_W = 5.4f;
    private static void BuildRailway()
    {
        var m = new MeshB(); float len = Y1 - Y0; int n = Mathf.RoundToInt(len / 13f); const int SEG = 22;
        for (int i = 0; i <= SEG; i++) { float y = Y0 + len * i / SEG, v = n * i / (float)SEG; int a = m.Vert(TRACK_X - RAIL_W * .5f, y, 0, v), b = m.Vert(TRACK_X + RAIL_W * .5f, y, 1, v); if (i > 0) m.Quad(a - 2, a, b, b - 2); }
        Flat2("Duong_Ray", m.Save("Rail_Mesh"), "M_Rail", 4, "Railway");
    }

    // Thềm ga: dải lát dọc theo đường ray (sát đất, đi lên được)
    private static void BuildPlatform(float x, float y0, float y1)
    {
        const float W = 3.5f; var t = Load<Texture2D>("Train/Platform.png"); float tile = W * t.height / t.width; int n = Mathf.Max(1, Mathf.RoundToInt((y1 - y0) / tile)); var m = new MeshB();
        m.Quad(m.Vert(x - W * .5f, y0, 0, 0), m.Vert(x - W * .5f, y1, 0, n), m.Vert(x + W * .5f, y1, 1, n), m.Vert(x + W * .5f, y0, 1, 0)); Flat2("Them_Ga", m.Save("Platform_Mesh"), "M_Platform", 5, "Railway");
    }

    // frontY: mũi tàu. Tàu chạy xuống dưới (trục -y); script di chuyển sau này chỉ cần đổi vị trí của object "Tau_Hoa".
    private static void BuildTrain(float frontY)
    {
        var root = new GameObject("Tau_Hoa"); root.transform.SetParent(Group("Railway"), false); root.transform.localPosition = new Vector3(TRACK_X, frontY, 0);
        string[] keys = { "Train_Loco", "Train_Car", "Train_Car", "Train_Freight", "Train_Freight" }; float y = 0; var clipRun = new AnimationClip { frameRate = 30, name = "Train_Run" }; var clipIdle = new AnimationClip { frameRate = 30, name = "Train_Idle" };
        for (int i = 0; i < keys.Length; i++)
        {
            var s = Spr(keys[i]); float h = s.bounds.size.y, w = s.bounds.size.x; string nm = (i == 0 ? "Dau_May" : i < 3 ? "Toa_Khach_" + i : "Toa_Hang_" + (i - 2));
            var go = new GameObject(nm); go.transform.SetParent(root.transform, false); go.transform.localPosition = new Vector3(0, y + FOOT, 0); var sg = go.AddComponent<SortingGroup>(); sg.sortingLayerName = UPRIGHT_LAYER; sg.sortingOrder = UPRIGHT_ORDER;
            var sh = new GameObject("Shadow"); sh.transform.SetParent(go.transform, false); sh.transform.localPosition = new Vector3(.25f, h * .47f - FOOT, 0); sh.transform.localScale = new Vector3((w + 1.5f) / 2f, (h + 1f) / 2f, 1); Render(sh, _shadow, UPRIGHT_LAYER, -1).color = new Color(1, 1, 1, .5f);
            var v = new GameObject("Sprite"); v.transform.SetParent(go.transform, false); v.transform.localPosition = new Vector3(0, h * .5f - FOOT, 0); Render(v, s, UPRIGHT_LAYER, 0);
            go.layer = _obstacle; Box(go, new Vector2(0, h * .46f - FOOT), new Vector2(w * .86f, h * .90f));
            // rung nhẹ, lệch pha giữa các toa
            foreach (var run in new[] { true, false })
            {
                float amp = run ? .055f : .012f, T = .6f; var cx = new AnimationCurve(); var cy = new AnimationCurve(); var cr = new AnimationCurve();
                for (int q = 0; q <= 12; q++) { float t = q / 12f, a = (t * 2 + i * .23f) * Mathf.PI * 2; cx.AddKey(new Keyframe(t * T, amp * Mathf.Sin(a))); cy.AddKey(new Keyframe(t * T, h * .5f - FOOT + amp * .9f * Mathf.Sin(a * 2 + 1))); cr.AddKey(new Keyframe(t * T, (run ? .35f : .05f) * Mathf.Sin(a + 2))); }
                for (int q = 0; q < cx.length; q++) { cx.SmoothTangents(q, 0); cy.SmoothTangents(q, 0); cr.SmoothTangents(q, 0); }
                var c = run ? clipRun : clipIdle; Cv(c, nm + "/Sprite", typeof(Transform), "m_LocalPosition.x", cx); Cv(c, nm + "/Sprite", typeof(Transform), "m_LocalPosition.y", cy); Cv(c, nm + "/Sprite", typeof(Transform), "m_LocalPosition.z", AnimationCurve.Constant(0, T, 0)); Cv(c, nm + "/Sprite", typeof(Transform), "localEulerAnglesRaw.z", cr);
            }
            if (i == 0)
            {
                // ống khói ở ~52% chiều dài đầu máy; đèn pha ở hai góc mũi
                var smoke = Smoke("Khoi_Tau", go.transform, new Vector3(-.05f, h * .52f - FOOT, 0), 7f, .8f, 2.6f, 2.6f, new Color(1, 1, 1, .7f)); var mn = smoke.main; mn.startSpeed = new ParticleSystem.MinMaxCurve(.8f, 1.6f); var fo = smoke.forceOverLifetime; fo.enabled = true; fo.y = 2.2f; fo.x = .5f;
                foreach (float sx in new[] { -1f, 1f })
                {
                    var l = new GameObject(sx < 0 ? "Den_Trai" : "Den_Phai"); l.transform.SetParent(go.transform, false); l.transform.localPosition = new Vector3(sx * w * .31f, h * .175f - FOOT, 0); l.transform.localScale = new Vector3(1.5f, 1.5f, 1); Render(l, Spr("Puff"), UPRIGHT_LAYER, 3).color = new Color(1, .93f, .55f, .6f);
                    var al = new AnimationCurve(new Keyframe(0, .45f), new Keyframe(.3f, .75f), new Keyframe(.6f, .45f)); Cv(clipRun, nm + "/" + l.name, typeof(SpriteRenderer), "m_Color.a", al); Cv(clipIdle, nm + "/" + l.name, typeof(SpriteRenderer), "m_Color.a", AnimationCurve.Constant(0, .6f, .25f));
                }
                // bụi tung hai bên bánh khi chạy
                var dust = Particles("Bui_Banh_Xe", go.transform, new Vector3(0, .4f - FOOT, 0), "Puff", UPRIGHT_LAYER, -1, 9, 1.1f, new Color(.93f, .86f, .74f, .45f), .5f, 1.3f, .5f, new Vector3(w * .9f, .4f, 0)); var df = dust.forceOverLifetime; df.enabled = true; df.y = 3f;
                Cv(clipRun, nm + "/Bui_Banh_Xe", typeof(ParticleSystem), "EmissionModule.rateOverTime.scalar", AnimationCurve.Constant(0, .6f, 9)); Cv(clipIdle, nm + "/Bui_Banh_Xe", typeof(ParticleSystem), "EmissionModule.rateOverTime.scalar", AnimationCurve.Constant(0, .6f, 0));
                Cv(clipRun, nm + "/Khoi_Tau", typeof(ParticleSystem), "EmissionModule.rateOverTime.scalar", AnimationCurve.Constant(0, .6f, 20)); Cv(clipIdle, nm + "/Khoi_Tau", typeof(ParticleSystem), "EmissionModule.rateOverTime.scalar", AnimationCurve.Constant(0, .6f, 2));
            }
            y += h - .42f;                                       // móc nối chồng lên nhau
        }
        var r2 = Loop(clipRun, A4 + "Anim/Train_Run.anim"); var i2 = Loop(clipIdle, A4 + "Anim/Train_Idle.anim"); string cp = A4 + "Anim/Train.controller"; AssetDatabase.DeleteAsset(A4 + "Anim/Train_Run.controller"); AssetDatabase.DeleteAsset(A4 + "Anim/Train_Idle.controller");
        var ac = AssetDatabase.LoadAssetAtPath<AnimatorController>(cp);
        if (ac == null)
        {
            ac = AnimatorController.CreateAnimatorControllerAtPath(cp); ac.AddParameter(new AnimatorControllerParameter { name = "Running", type = AnimatorControllerParameterType.Bool, defaultBool = true }); var sm = ac.layers[0].stateMachine;
            var a = sm.AddState("Train_Run"); a.motion = r2; var b = sm.AddState("Train_Idle"); b.motion = i2; sm.defaultState = a;
            var t1 = a.AddTransition(b); t1.AddCondition(AnimatorConditionMode.IfNot, 0, "Running"); t1.hasExitTime = false; t1.duration = .4f; var t2 = b.AddTransition(a); t2.AddCondition(AnimatorConditionMode.If, 0, "Running"); t2.hasExitTime = false; t2.duration = .4f;
        }
        Anim(root, ac).cullingMode = AnimatorCullingMode.CullUpdateTransforms;
        _foot.Add(new Rect(TRACK_X - 3, Y0, 6, Y1 - Y0));
    }

    // Vạch vôi sân bóng của bọn trẻ: nét đứt, mờ
    private static void PitchLines(float cx, float cy)
    {
        const int W = 320, H = 176; string p = A4 + "Objects/Pitch_Lines.png";
        if (!File.Exists(p))
        {
            var b = new Color32[W * H];
            for (int j = 0; j < H; j++) for (int i = 0; i < W; i++)
                {
                    float u = (i + .5f) / 16f - 10, v = (j + .5f) / 16f - 5.5f; v += (VNoise(u * .4f + 9, 3) - .5f) * .25f; float e = Mathf.Abs(Mathf.Max(Mathf.Abs(u) - 9, Mathf.Abs(v) - 4.9f)); if (Mathf.Abs(v) < 4.9f) e = Mathf.Min(e, Mathf.Abs(u)); e = Mathf.Min(e, Mathf.Abs(Mathf.Sqrt(u * u + v * v) - 1.9f));
                    b[j * W + i] = new Color32(255, 255, 250, (byte)(215 * (1 - Smooth(.06f, .16f, e)) * Smooth(.26f, .45f, VNoise(u * 1.1f + 50, v * 1.1f + 20))));
                }
            Png(p, W, H, b); ImportArtSprite(p, 16);
        }
        var go = new GameObject("Vach_San_Bong"); go.transform.SetParent(Group("Ground"), false); go.transform.localPosition = new Vector3(cx, cy, 0); Render(go, AssetDatabase.LoadAssetAtPath<Sprite>(p), GROUND_LAYER, 4);
    }

    // ---------------------------------------------------------------- hạt: khói, lá rơi, cánh hoa
    private static ParticleSystem Particles(string name, Transform parent, Vector3 pos, string sprite, string layer, int order, float rate, float life, Color col, float s0, float s1, float speed, Vector3 box)
    {
        var go = new GameObject(name); go.transform.SetParent(parent, false); go.transform.localPosition = pos; var ps = go.AddComponent<ParticleSystem>(); ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        var m = ps.main; m.duration = 5; m.loop = true; m.prewarm = true; m.startLifetime = new ParticleSystem.MinMaxCurve(life * .75f, life * 1.2f); m.startSpeed = new ParticleSystem.MinMaxCurve(speed * .6f, speed * 1.2f); m.startSize = new ParticleSystem.MinMaxCurve(s0, s1); m.startColor = col; m.maxParticles = Mathf.CeilToInt(rate * life * 1.5f) + 4; m.simulationSpace = ParticleSystemSimulationSpace.World; m.cullingMode = ParticleSystemCullingMode.PauseAndCatchup; m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2);
        var e = ps.emission; e.rateOverTime = rate; var sh = ps.shape; sh.shapeType = ParticleSystemShapeType.Box; sh.scale = box + new Vector3(.02f, .02f, .02f); sh.rotation = new Vector3(-90, 0, 0);
        var c = ps.colorOverLifetime; c.enabled = true; var g = new Gradient(); g.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .15f), new GradientAlphaKey(.7f, .6f), new GradientAlphaKey(0, 1) }); c.color = g;
        var r = go.GetComponent<ParticleSystemRenderer>(); r.sharedMaterial = Mat("M_Particle_" + sprite, "Universal Render Pipeline/2D/Sprite-Unlit-Default", mm => mm.SetTexture("_MainTex", Load<Texture2D>("Objects/" + sprite + ".png"))); r.sortingLayerName = layer; r.sortingOrder = order;
        ps.Play(); return ps;
    }

    private static ParticleSystem Smoke(string name, Transform parent, Vector3 pos, float rate, float s0, float s1, float life, Color col)
    {
        var ps = Particles(name, parent, pos, "Puff", UPRIGHT_LAYER, 4, rate, life, col, s0 * .7f, s0, 1.1f, new Vector3(.25f, .05f, 0));
        var z = ps.sizeOverLifetime; z.enabled = true; z.size = new ParticleSystem.MinMaxCurve(1, AnimationCurve.EaseInOut(0, .5f, 1, s1 / s0)); var f = ps.forceOverLifetime; f.enabled = true; f.x = .28f; f.y = .05f; return ps;
    }

    private static void Falling(string name, float x, float y, float w, float rate, Color a, Color b)
    {
        var ps = Particles(name, Group("Effects"), new Vector3(x, y, 0), "Leaf", UPRIGHT_LAYER, 60, rate, 5.5f, Color.white, .28f, .46f, 0, new Vector3(w, 2.4f, 0)); var m = ps.main; m.startColor = new ParticleSystem.MinMaxGradient(a, b); m.gravityModifier = 0; m.startSpeed = 0;
        var v = ps.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(.15f, .9f); v.y = new ParticleSystem.MinMaxCurve(-1.5f, -.8f); v.z = new ParticleSystem.MinMaxCurve(0, 0);
        var n = ps.noise; n.enabled = true; n.strength = .5f; n.frequency = .35f; n.quality = ParticleSystemNoiseQuality.Low; var r = ps.rotationOverLifetime; r.enabled = true; r.z = new ParticleSystem.MinMaxCurve(-2.4f, 2.4f);
    }

    private static void Flyer(string group, string sheet, string ctrl, string layerName, int order, float scale, float speed, float shadowDrop, params float[] xy)
    {
        var sp = SheetSprites(sheet); var go = new GameObject(ctrl); go.transform.SetParent(Group(group), false); go.transform.localPosition = new Vector3(xy[0], xy[1], 0); var v = new GameObject("Sprite"); v.transform.SetParent(go.transform, false); v.transform.localScale = Vector3.one * scale; Render(v, sp[0], layerName, order); Anim(v, Controller(ctrl));
        if (shadowDrop > 0) { var s = new GameObject("Shadow"); s.transform.SetParent(go.transform, false); s.transform.localPosition = new Vector3(.6f, -shadowDrop, 0); s.transform.localScale = new Vector3(.8f, .28f, 1); Render(s, _shadow, UPRIGHT_LAYER, order - 1).color = new Color(1, 1, 1, .28f); }
        PathAnim(go, ctrl, xy, speed, true, false, scale, false);
    }

    private static void PlaceEffects()
    {
        PitchLines(20, -19.6f);
        // khói bếp
        foreach (var b in new[] { new Vector2(-57.4f, 34.4f), new Vector2(-12.6f, 55.4f), new Vector2(-30.4f, -33.6f), new Vector2(33, 80.2f), new Vector2(-95.6f, -24.4f), new Vector2(60, -14) }) Smoke("Khoi_Bep", Group("Effects"), new Vector3(b.x, b.y, 0), 1.6f, .7f, 2f, 4.2f, new Color(1, 1, 1, .5f));
        // lá đa, cánh phượng, cánh hoa
        Falling("La_Da_Roi", 0, 11, 15, 2.2f, new Color(1, .86f, .30f), new Color(.66f, .86f, .30f)); Falling("Canh_Gao", 36.4f, -13.6f, 6, 1.4f, new Color(1, .45f, .30f), new Color(1, .62f, .36f)); Falling("Canh_Hoa_Chua", -6, 80, 8, 1.2f, new Color(1, .72f, .84f), new Color(1, .86f, .92f)); Falling("Canh_Giay", -15.6f, 79, 6, 1.2f, new Color(1, .42f, .78f), new Color(1, .62f, .86f));
        // bướm quanh chỗ có hoa
        float[] bf = { -50,48, 8,28, -79,44.6f, -62,62, 46,79, -20,66, 14,-44, -28,6, 58,-6, -40,16, 30,-12, 2,44, -92,24, 24,66 };
        for (int i = 0; i < bf.Length; i += 2) { float x = bf[i], y = bf[i + 1], a = 1.6f + J(i, 3); Flyer("Effects", A4 + "Objects/Butterfly_" + "ABC"[i / 2 % 3] + ".png", "Butterfly_" + "ABC"[i / 2 % 3], UPRIGHT_LAYER, 50, 1f, .9f + J(i, 9) * .4f, 0, x, y, x + a, y + .8f, x + a * .7f, y + 2, x - a * .4f, y + 1.5f, x - a, y + .3f, x - a * .3f, y - .6f); }
        // cò trắng bay ngang làng
        string eg = A4 + "Characters/Egret_Fly.png";
        Flyer("Effects", eg, "Egret_Fly", UPRIGHT_LAYER, 80, 1f, 3.6f, 5f, -116, 60, -70, 50, -20, 58, 40, 46, 90, 60, 60, 92, 0, 84, -70, 95);
        Flyer("Effects", eg, "Egret_Fly", UPRIGHT_LAYER, 80, .9f, 3.3f, 4.6f, -112, 57, -66, 47.4f, -18, 55, 42, 43.4f, 91, 57.6f, 60, 89.6f, 0, 81.6f, -70, 92.6f);
        Flyer("Effects", eg, "Egret_Fly", UPRIGHT_LAYER, 80, 1.05f, 3.9f, 5f, 92, -10, 40, -22, -20, -12, -80, -26, -116, -40, -60, -70, 10, -66, 70, -70);
        // bóng mây
        var m = new MeshB(); m.Quad(m.Vert(X0, Y0, 0, 0), m.Vert(X0, Y1, 0, 0), m.Vert(X1, Y1, 0, 0), m.Vert(X1, Y0, 0, 0)); Flat2("Bong_May", m.Save("Cloud_Mesh", false), "M_CloudShadow", 100, "Effects", UPRIGHT_LAYER);
    }

    // Đặt một lưới phẳng có sorting layer
    private static GameObject Flat2(string name, Mesh mesh, string mat, int order, string group, string layer = GROUND_LAYER)
    {
        var go = new GameObject(name); go.transform.SetParent(Group(group), false); go.AddComponent<MeshFilter>().sharedMesh = mesh; var r = go.AddComponent<MeshRenderer>(); r.sharedMaterial = Load<Material>("Materials/" + mat + ".mat");
        r.sortingLayerName = layer; r.sortingOrder = order; r.shadowCastingMode = ShadowCastingMode.Off; r.receiveShadows = false; r.lightProbeUsage = LightProbeUsage.Off; r.reflectionProbeUsage = ReflectionProbeUsage.Off; return go;
    }

    // ---------------------------------------------------------------- khu trồng trọt: khớp 4 lô vào hệ thống FarmingPlantManager có sẵn
    [MenuItem("Tools/Village Natural/4. Setup Player Farm (4 lo 3x3)")]
    public static void SetupFarm()
    {
        foreach (var m in Object.FindObjectsOfType<MonoBehaviour>(true))
        {
            if (m.GetType().Name != "FarmingPlantManager") continue;
            var so = new SerializedObject(m); var ps = so.FindProperty("_Plots"); ps.arraySize = FarmPlots.Length; Vector3 o = m.transform.position;
            for (int i = 0; i < FarmPlots.Length; i++)
            {
                var e = ps.GetArrayElementAtIndex(i); var g = e.FindPropertyRelative("Origin"); g.vector3IntValue = new Vector3Int(FarmPlots[i].x + Mathf.RoundToInt(ORIGIN.x - o.x), FarmPlots[i].y + Mathf.RoundToInt(ORIGIN.y - o.y), 0);
            }
            var pc = so.FindProperty("m_FarmArea").objectReferenceValue as PolygonCollider2D; so.ApplyModifiedProperties();
            if (pc != null)
            {
                Undo.RecordObject(pc, "Farm area"); Vector2 P(float x, float y) => pc.transform.InverseTransformPoint(new Vector3(x + ORIGIN.x, y + ORIGIN.y, 0)) - (Vector3)pc.offset; var r = FarmYard;
                pc.pathCount = 1; pc.SetPath(0, new[] { P(r.xMax, r.yMax), P(r.xMin, r.yMax), P(r.xMin, r.yMin), P(r.xMax, r.yMin) }); PrefabUtility.RecordPrefabInstancePropertyModifications(pc);
            }
            PrefabUtility.RecordPrefabInstancePropertyModifications(m); UnityEditor.SceneManagement.EditorSceneManager.MarkSceneDirty(m.gameObject.scene);
            Debug.Log("[Village Natural] Khu trồng trọt: " + FarmPlots.Length + " lô 3x3 trong " + m.name);
        }
    }

    // ---------------------------------------------------------------- sprite cũ đang dùng quá lớn so với cỡ lên hình -> răng cưa và nặng. Thu về sát cỡ hiển thị + mipmap.
    [MenuItem("Tools/Village Natural/5. Optimize Old Sprites")]
    public static void OptimizeOldSprites()
    {
        var need = new Dictionary<string, float>(); var root = GameObject.Find(ROOT);
        foreach (var r in root.GetComponentsInChildren<SpriteRenderer>(true))
        {
            if (r.sprite == null) continue; string p = AssetDatabase.GetAssetPath(r.sprite); if (!p.StartsWith(SPR) && !p.StartsWith(A4)) continue;
            float u = r.sprite.bounds.size.y * Mathf.Abs(r.transform.lossyScale.y); if (!need.TryGetValue(p, out float v) || u > v) need[p] = u;
        }
        int n = 0; AssetDatabase.StartAssetEditing();
        try
        {
            foreach (var k in need)
            {
                var im = (TextureImporter)AssetImporter.GetAtPath(k.Key); im.GetSourceTextureWidthAndHeight(out int w, out int h); if (im.spriteImportMode == SpriteImportMode.Multiple && !k.Key.StartsWith(A4)) continue;
                // đưa về ~62 px / unit: vừa nét trên điện thoại, vừa không cần mipmap (có mipmap mà cạnh lẻ thì Unity không nén được)
                float want = k.Value * 62f / h; int max = Mathf.Clamp(Mathf.CeilToInt(Mathf.Max(w, h) * want / 4f) * 4, 64, 2048);
                string fn = Path.GetFileNameWithoutExtension(k.Key); if (k.Key.Contains("Fence_Kit") || fn == "Banyan_Square" || fn == "Village_Gate_Bridge" || fn == "20_Dock_NoWater" || fn == "DogYard_Compound" || k.Key.StartsWith(A4)) max = 2048;   // đo theo pixel gốc, hoặc đã đúng cỡ lúc nhập
                bool mip = max >= Mathf.Max(w, h) && Mathf.IsPowerOfTwo(w) && Mathf.IsPowerOfTwo(h), flag = Path.GetFileName(k.Key).StartsWith("Flag_"); var a = im.GetPlatformTextureSettings("Android");
                if (im.mipmapEnabled == mip && im.maxTextureSize == max && a.overridden && a.maxTextureSize == max && !flag) continue;
                im.maxTextureSize = max; im.mipmapEnabled = mip; im.alphaIsTransparency = true; a.overridden = true; a.maxTextureSize = max; a.format = TextureImporterFormat.ASTC_6x6; im.SetPlatformTextureSettings(a);
                if (flag) { var s = new TextureImporterSettings(); im.ReadTextureSettings(s); s.spriteMeshType = SpriteMeshType.FullRect; im.SetTextureSettings(s); }
                EditorUtility.SetDirty(im); im.SaveAndReimport(); n++;
            }
        }
        finally { AssetDatabase.StopAssetEditing(); }
        Debug.Log("[Village Natural] Tối ưu " + n + "/" + need.Count + " sprite cũ.");
    }
}
#endif
