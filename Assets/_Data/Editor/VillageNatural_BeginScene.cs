// Bản hoàn chỉnh, phần 4: màn mở đầu Scene_Begin (cảnh sáng sớm trên đê, logo, nút Chơi, Cài đặt)
// và công cụ chụp hình kiểm tra (Shot, ShotGame) dùng trong lúc làm.
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static partial class VillageNatural
{
    [MenuItem("Tools/Village Natural/21. Build begin scene (dung man mo dau)")]
    public static void BuildBeginScene()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Begin] Dang Play, khong dung."); return; }
        if (SceneManager.GetActiveScene().path != ST_BEGIN && !EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;       // scene khác đang sửa dở thì hỏi, Scene_Begin thì dựng lại luôn
        var scene = EditorSceneManager.NewScene(NewSceneSetup.EmptyScene, NewSceneMode.Single); StFonts();

        var cg = new GameObject("Main Camera") { tag = "MainCamera" }; var cam = cg.AddComponent<Camera>(); cam.orthographic = true; cam.orthographicSize = 5; cam.clearFlags = CameraClearFlags.SolidColor; cam.backgroundColor = Hex("BFE3F7"); cg.transform.position = new Vector3(0, 0, -10); cg.AddComponent<AudioListener>();
        var es = new GameObject("EventSystem"); es.AddComponent<EventSystem>(); es.AddComponent<StandaloneInputModule>();
        var am = new GameObject("Audio_Manager").AddComponent<AudioManager>(); Ref(am, "_Library", AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(ST_LIBRARY));

        var go = new GameObject("Canvas", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 }; var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceCamera; cv.worldCamera = cam; cv.planeDistance = 10; var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var ui = UChild(go.transform, "UI_Overall"); Full(ui);

        // ---- cảnh
        var clip = UChild(ui, "Khung_Canh"); Full(clip); Ensure<RectMask2D>(clip.gameObject); var world = UChild(clip, "Canh"); Full(world); var bg = UChild(world, "Nen"); Place(bg, .5f, .5f, .5f, .5f, 0, 0, 1997, 1124); StPic(bg, "Begin_BG"); Ref(Ensure<UICover>(bg.gameObject), "_Rect", bg, "_Aspect", 1672f / 941f, "_Extra", 1.05f);
        Sprite puff = Spr2("Assets/_Data/Sprites/4.Village_Asset_04/Objects/Puff.png"); var sun = UChild(bg, "Anh_Nang"); Place(sun, .205f, .56f, .5f, .5f, 0, 0, 900, 900); var si = Ensure<Image>(sun.gameObject); si.sprite = puff; si.color = new Color(1, .93f, .62f, .55f); si.raycastTarget = false; Ref(Ensure<UIFloat>(sun.gameObject), "_Rect", sun, "_Scale", .07f, "_ScaleSpeed", .8f);
        string[] cl = { "cloud_0", "cloud_1", "cloud_2", "cloud_3" }; float[] cx = { .30f, .62f, .12f, .52f }, cy = { .86f, .80f, .74f, .93f }, cw = { 520, 400, 240, 460 }, cs = { 9, 13, 16, 7 };
        for (int i = 0; i < 4; i++) { var s = StSpr(cl[i]); if (s == null) continue; var c = UChild(bg, "May_" + i); Place(c, cx[i], cy[i], .5f, .5f, 0, 0, cw[i], cw[i] * s.rect.height / s.rect.width); StPic(c, cl[i]).color = new Color(1, 1, 1, .85f); Ref(Ensure<UIFloat>(c.gameObject), "_Rect", c, "_Move", new Vector2(0, 5), "_MoveSpeed", new Vector2(1, .4f), "_DriftSpeed", cs[i], "_DriftRange", 1300f, "_Phase", i * 2f); }
        // dừa, tre, cổng làng cắt riêng từ hình nền, đứng trước mây để mây trôi phía sau chứ không đè lên ngọn cây
        var ft = UChild(bg, "Nen_Truoc"); ft.anchorMin = new Vector2(868f / 1672f, 1 - 480f / 941f); ft.anchorMax = Vector2.one; ft.offsetMin = ft.offsetMax = Vector2.zero; StPic(ft, "Begin_BG_Front");

        var kite = UChild(bg, "Con_Dieu"); Place(kite, .705f, .782f, .5f, .5f, 0, 0, 122, 162); var line = UChild(kite, "Day"); Place(line, .5f, .5f, .5f, 1, 0, 0, 3, 330); UFlat(line, new Color(.45f, .32f, .2f, .38f), false); line.localRotation = Quaternion.Euler(0, 0, -9); var ki = StIcon(kite, "Hinh", "it_kite", 0, 0, 128, 170); ki.preserveAspect = true; Ref(Ensure<UIFloat>(kite.gameObject), "_Rect", kite, "_Move", new Vector2(26, 16), "_MoveSpeed", new Vector2(.55f, .8f), "_Rotate", 7f, "_RotateSpeed", .9f);
        // tên làng trên tấm biển ở cổng: chữ đã uốn sẵn theo khung biển cong (ArtSource/Story/gate_sign.py), đặt đúng ô 1250..1498 x 384..470 của hình nền
        var pl = UChild(bg, "Ten_Lang"); pl.anchorMin = new Vector2(1250f / 1672f, 1 - 470f / 941f); pl.anchorMax = new Vector2(1498f / 1672f, 1 - 384f / 941f); pl.pivot = new Vector2(.5f, .5f); pl.offsetMin = pl.offsetMax = Vector2.zero; StPic(pl, "Begin_Gate_Sign");
        var egret = SheetSprites("Assets/_Data/Sprites/4.Village_Asset_04/Characters/Egret_Fly.png"); for (int i = 0; i < 3 && egret.Length > 0; i++) { var e = UChild(bg, "Co_Bay_" + i); Place(e, .36f + i * .045f, .605f + (i % 2) * .03f, .5f, .5f, 0, 0, 84 - i * 14, 84 - i * 14); var ei = Ensure<Image>(e.gameObject); ei.preserveAspect = true; ei.raycastTarget = false; StLoop(e, egret, .11f + i * .012f); Ref(Ensure<UIFloat>(e.gameObject), "_Rect", e, "_Move", new Vector2(0, 14), "_MoveSpeed", new Vector2(1, .9f), "_DriftSpeed", 34f - i * 2, "_DriftRange", 1250f, "_Phase", i * 1.3f); }

        // ---- bờ đê và cậu bé
        var fg = UChild(world, "Bo_De"); fg.anchorMin = new Vector2(0, 0); fg.anchorMax = new Vector2(1, 0); fg.pivot = new Vector2(.5f, 0); fg.offsetMin = new Vector2(-40, 0); fg.offsetMax = new Vector2(40, 400); fg.anchoredPosition = new Vector2(0, -118); StPic(fg, "Begin_FG"); var ar = Ensure<AspectRatioFitter>(fg.gameObject); ar.aspectMode = AspectRatioFitter.AspectMode.WidthControlsHeight; ar.aspectRatio = StSpr("Begin_FG").rect.width / StSpr("Begin_FG").rect.height;
        var hs = new Sprite[6]; for (int i = 0; i < 6; i++) hs[i] = StSpr("Begin_Hero_" + i); float hh = 430; var hero = UChild(fg, "Be_Ti"); Place(hero, .262f, .355f, .5f, 0, 0, 0, hh * hs[0].rect.width / hs[0].rect.height, hh); var hi = Ensure<Image>(hero.gameObject); hi.raycastTarget = false; hi.preserveAspect = true;
        StLoop(hero, new[] { hs[0], hs[2], hs[3], hs[2], hs[0], hs[4], hs[0], hs[4], hs[0], hs[2], hs[3], hs[2], hs[0], hs[5] }, 2.2f, .05f, .11f, .05f, 1.6f, .22f, .2f, .22f, 1.9f, .05f, .11f, .05f, 1.2f, 1.5f);        // khung 1 khăn bay ngang, đổi qua lại bị giật nên không dùng
        var rnd = new System.Random(4); for (int i = 0; i < 12; i++) { var m = UChild(world, "Hat_Sang_" + i); float z = 9 + (float)rnd.NextDouble() * 13; Place(m, (float)rnd.NextDouble(), .16f + (float)rnd.NextDouble() * .5f, .5f, .5f, 0, 0, z, z); var mi = Ensure<Image>(m.gameObject); mi.sprite = puff; mi.color = new Color(1, .97f, .72f, .75f); mi.raycastTarget = false; Ref(Ensure<UIFloat>(m.gameObject), "_Rect", m, "_Move", new Vector2(60 + i * 5, 34), "_MoveSpeed", new Vector2(.25f + i * .02f, .5f), "_Scale", .5f, "_ScaleSpeed", 1.6f + i * .1f, "_Phase", i * 1.7f); }

        // ---- logo, nút
        var safe = UChild(ui, "Vung_An_Toan"); Full(safe); Ref(Ensure<UISafeArea>(safe.gameObject), "_Rect", safe); var lg = UChild(safe, "Logo"); float lw = 880; Place(lg, .44f, 1, .5f, 1, 0, -26, lw, lw * StSpr("Logo").rect.height / StSpr("Logo").rect.width); var lgg = Ensure<CanvasGroup>(lg.gameObject); lgg.blocksRaycasts = false; var li = UChild(lg, "Hinh"); Full(li); StLogo(li); Ref(Ensure<UIFloat>(li.gameObject), "_Rect", li, "_Move", new Vector2(0, 6), "_MoveSpeed", new Vector2(1, 1.1f), "_Rotate", .7f, "_RotateSpeed", .7f);
        var sb = UChild(lg, "Phu_De"); Place(sb, .5f, 0, .5f, .5f, 0, -8, 600, 80); Pill(sb, "pill_cream"); var st = Txt(sb, "Chu", "Bảy con chó nhà ông Bảy", 38, Hex("8A3E12"), 0, 1, 540, 60, TextAlignmentOptions.Capline, null, "begin.sub"); st.enableAutoSizing = true; st.fontSizeMax = 38; st.fontSizeMin = 22;
        var bt = UChild(safe, "Nut"); Place(bt, .60f, 0, .5f, 0, 0, 56, 480, 320); var bg2 = Ensure<CanvasGroup>(bt.gameObject); var lay = Ensure<VerticalLayoutGroup>(bt.gameObject); lay.childAlignment = TextAnchor.LowerCenter; lay.spacing = 22; lay.childControlWidth = lay.childControlHeight = false; lay.childForceExpandWidth = lay.childForceExpandHeight = false;
        Button Main(string n, string sprite, string text, string key) { var b = Big(bt, n, 0, sprite, null, text, key); var r = (RectTransform)b.transform; r.sizeDelta = new Vector2(440, 128); b.GetComponent<Image>().pixelsPerUnitMultiplier = UI(sprite).rect.height / 128f; var t = r.Find("Chu").GetComponent<TMP_Text>(); t.fontSizeMax = 58; t.rectTransform.sizeDelta = new Vector2(380, 96); return b; }
        var con = Main("Nut_Choi_Tiep", "btn_green", "Chơi tiếp", "begin.continue"); var nw = Main("Nut_Choi_Moi", "btn_orange", "Chơi mới", null); var top = UChild(safe, "UI_Top_Manager"); Full(top); var gear = UChild(top, "Nut_Cai_Dat"); Place(gear, 1, 1, .5f, .5f, -92, -82, 112, 112); Btn(gear, "sq_cream"); Icon(gear, "Hinh", "ic_gear", 0, 1, 80, 80);
        var ver = Txt(safe, "Phien_Ban", "v" + PlayerSettings.bundleVersion, 24, new Color(1, 1, 1, .85f), 0, 0, 160, 40, TextAlignmentOptions.CaplineRight, _matButton); Place(ver.rectTransform, 1, 0, 1, 0, -26, 14, 160, 40);

        // ---- bảng Cài đặt giống trong game, bỏ hai nút chỉ dùng khi đang chơi
        var center = UChild(ui, "UI_Center_Manager"); Full(center); Settings(center, top); var pn = center.Find("UI_Setting/Bang_Cai_Dat"); pn.Find("Nut_Trang_Chu").gameObject.SetActive(false); pn.Find("Nut_Choi_Lai").gameObject.SetActive(false); ((RectTransform)pn.Find("Nut_Tiep_Tuc")).anchoredPosition = new Vector2(0, -340);
        var cover = UChild(ui, "Man_Che"); Full(cover); UFlat(cover, Hex("FFF6DF"), false); var cog = Ensure<CanvasGroup>(cover.gameObject); cog.blocksRaycasts = false; cog.alpha = 0;       // lúc chạy BeginSceneManager tự bật lên rồi cho tan dần

        var mg = new GameObject("Begin_Scene_Manager").AddComponent<BeginSceneManager>(); Ref(mg, "_World", world, "_GatePoint", new Vector2(.825f, .33f), "_Cover", cog, "_Logo", lg, "_LogoGroup", lgg, "_Buttons", bg2, "_ButtonContinue", con, "_ButtonNew", nw, "_TextNew", nw.transform.Find("Chu").GetComponent<TMP_Text>());
        EditorSceneManager.SaveScene(scene, ST_BEGIN); StBuildList(); AssetDatabase.SaveAssets(); Debug.Log("[Begin] Da dung xong Scene_Begin.");
    }
    private static Sprite Spr2(string path) => AssetDatabase.LoadAssetAtPath<Sprite>(path);

    // ================================================================= chụp hình kiểm tra
    /// Chụp một góc làng, không có giao diện.
    public static void Shot(string file, float x, float y, float half, int w, int h)
    {
        var go = new GameObject("TMP_SHOT") { hideFlags = HideFlags.HideAndDontSave }; var cam = go.AddComponent<Camera>(); var main = Camera.main; if (main != null) cam.CopyFrom(main); cam.orthographic = true; cam.transform.position = new Vector3(x, y, -10); cam.orthographicSize = half; cam.transparencySortMode = TransparencySortMode.CustomAxis; cam.transparencySortAxis = new Vector3(0, 1, 1); cam.cullingMask &= ~(1 << 5); StGrab(cam, file, w, h); Object.DestroyImmediate(go);
    }

    /// Chụp đúng những gì người chơi thấy, có cả giao diện (kể cả lớp phủ loading), ở độ phân giải tuỳ chọn.
    public static void ShotGame(string file, int w, int h)
    {
        var cam = Camera.main; var over = new List<Canvas>(); foreach (var c in Object.FindObjectsOfType<Canvas>()) if (c.isRootCanvas && c.renderMode == RenderMode.ScreenSpaceOverlay) { over.Add(c); c.renderMode = RenderMode.ScreenSpaceCamera; c.worldCamera = cam; c.planeDistance = cam.nearClipPlane + .5f; c.sortingLayerName = UPRIGHT_LAYER; }
        StGrab(cam, file, w, h); foreach (var c in over) c.renderMode = RenderMode.ScreenSpaceOverlay; Canvas.ForceUpdateCanvases();
    }

    private static void StGrab(Camera cam, string file, int w, int h)
    {
        var rt = RenderTexture.GetTemporary(w, h, 24, RenderTextureFormat.ARGB32, RenderTextureReadWrite.sRGB); var back = cam.targetTexture; cam.targetTexture = rt; for (int i = 0; i < 3; i++) { Canvas.ForceUpdateCanvases(); foreach (var c in Object.FindObjectsOfType<UICover>()) c.Apply(); } cam.Render(); var old = RenderTexture.active; RenderTexture.active = rt;
        var t = new Texture2D(w, h, TextureFormat.RGB24, false); t.ReadPixels(new Rect(0, 0, w, h), 0, 0); t.Apply(); Directory.CreateDirectory("Temp/Shots"); File.WriteAllBytes("Temp/Shots/" + file + ".jpg", t.EncodeToJPG(90)); RenderTexture.active = old; cam.targetTexture = back; RenderTexture.ReleaseTemporary(rt); Object.DestroyImmediate(t);
    }
}
#endif
