// Bản hoàn chỉnh (Scene_AI_9 + Scene_Begin), phần 1: nhập hình và âm thanh, tạo hoạt ảnh riêng cho chó,
// bộ thông số chó của bản mới, bảy nhiệm vụ, lời thoại Việt - Anh, màn loading.
// Chạy lại được nhiều lần. Thông số chó và nhiệm vụ đã có sẵn thì KHÔNG ghi đè, để giữ những gì bạn đã chỉnh tay.
#if UNITY_EDITOR
#pragma warning disable 618
using System;
using System.Collections.Generic;
using System.IO;
using System.Text.RegularExpressions;
using TMPro;
using UnityEditor;
using UnityEditor.Animations;
using UnityEngine;
using UnityEngine.UI;

public static partial class VillageNatural
{
    private const string ST_ART = "Assets/_Data/Sprites/5.Story/", ST_AUDIO = "Assets/_Data/Audio/", ST_LAYOUT = "ArtSource/Story/layout.json";
    private const string ST_DOG_OLD = "Assets/_Data/Resources/SO/Character/1.Dog/", ST_DOG_NEW = "Assets/_Data/Resources/SO/Character/2.Dog_Scene_AI_9/", ST_MISSION = "Assets/_Data/Resources/SO/Mission/";
    private const string ST_LIBRARY = "Assets/_Data/Resources/SO/Audio/AudioLibrary.asset", ST_LOADING = "Assets/_Data/Resources/Prefab/UI_Loading.prefab";

    [Serializable] private class StSprite { public string name; public float x, y, w, h, px, py; }
    [Serializable] private class StSheet { public string path; public float ppu; public List<StSprite> sprites; }
    [Serializable] private class StLayout { public List<StSheet> sheets; }

    [MenuItem("Tools/Village Natural/19. Story assets (hinh, am thanh, nhiem vu, loi thoai)")]
    public static void BuildStoryAssets()
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Story] Dang Play, khong dung."); return; }
        StImportSprites(); StImportAudio(); StAudioLibrary(); StDogSpecials(); BuildDogAnimations(); StDogConfigs(); StLanguages(); StFonts(); StMissions(); StLoadingPrefab(); StIcons();
        AssetDatabase.SaveAssets(); Debug.Log("[Story] Xong phan tai nguyen.");
    }

    // ================================================================= hình
    private static Dictionary<string, Sprite> _stSprites;
    public static void StImportSprites()
    {
        var layout = JsonUtility.FromJson<StLayout>(File.ReadAllText(ST_LAYOUT)); AssetDatabase.Refresh();
        foreach (var s in layout.sheets)
        {
            SpriteMetaData[] meta = null;
            if (s.sprites.Count > 0) { meta = new SpriteMetaData[s.sprites.Count]; for (int i = 0; i < meta.Length; i++) { var q = s.sprites[i]; meta[i] = new SpriteMetaData { name = q.name, rect = new Rect(q.x, q.y, q.w, q.h), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(q.px, q.py) }; } }
            bool isDog = s.path.Contains("/Dog/"), isBig = s.path.Contains("Begin_") || s.path.Contains("Panel_") || s.path.Contains("Guide") || s.path.Contains("Door");
            ImportArtSprite(s.path, s.ppu, meta, true, 2048, isDog ? TextureImporterFormat.ASTC_5x5 : isBig ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5);
            if (meta != null) FixSpriteIds(s.path);
        }
        _stSprites = null; Debug.Log("[Story] Da nhap " + layout.sheets.Count + " to hinh.");
    }

    private static Sprite StSpr(string name)
    {
        if (_stSprites == null || _stSprites.Count == 0)
        {
            _stSprites = new Dictionary<string, Sprite>();
            foreach (var f in Directory.GetFiles(ST_ART, "*.png")) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/'))) if (o is Sprite s) _stSprites[s.name] = s;
        }
        if (!_stSprites.TryGetValue(name, out var found) || found == null) { Debug.LogError("[Story] khong co hinh " + name); return null; }
        return found;
    }

    // ================================================================= âm thanh
    public static void StImportAudio()
    {
        AssetDatabase.Refresh();
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ST_AUDIO.TrimEnd('/') }))
        {
            string p = AssetDatabase.GUIDToAssetPath(guid); var im = (AudioImporter)AssetImporter.GetAtPath(p); bool isMusic = p.Contains("/Music/"), isLoop = p.Contains("/Ambience/"); var s = im.defaultSampleSettings;
            s.compressionFormat = isMusic || isLoop ? AudioCompressionFormat.Vorbis : AudioCompressionFormat.ADPCM; s.quality = isMusic ? .55f : .42f;
            s.loadType = isMusic ? AudioClipLoadType.Streaming : isLoop ? AudioClipLoadType.CompressedInMemory : AudioClipLoadType.DecompressOnLoad;
            s.sampleRateSetting = isMusic ? AudioSampleRateSetting.PreserveSampleRate : AudioSampleRateSetting.OptimizeSampleRate; s.preloadAudioData = !isMusic;
            im.forceToMono = !isMusic && !isLoop; im.loadInBackground = isMusic || isLoop; im.defaultSampleSettings = s; im.SaveAndReimport();
        }
    }

    // Id -> (âm lượng, cao độ thấp nhất, cao nhất). File "dog_bark_3" thuộc Id "dog_bark"
    private static readonly Dictionary<string, Vector3> ST_MIX = new Dictionary<string, Vector3>
    {
        { "music_begin", new Vector3(.75f, 1, 1) }, { "music_village", new Vector3(.55f, 1, 1) }, { "music_fishing", new Vector3(.62f, 1, 1) }, { "music_market", new Vector3(.55f, 1, 1) }, { "music_farm", new Vector3(.55f, 1, 1) }, { "music_yard", new Vector3(.6f, 1, 1) }, { "music_chase", new Vector3(.6f, 1, 1) },
        { "jingle_win", new Vector3(.8f, 1, 1) }, { "jingle_lose", new Vector3(.75f, 1, 1) }, { "jingle_pick", new Vector3(.7f, 1, 1) },
        { "amb_village", new Vector3(.42f, 1, 1) }, { "amb_water", new Vector3(.7f, 1, 1) }, { "amb_market", new Vector3(.6f, 1, 1) }, { "amb_farm", new Vector3(.55f, 1, 1) },
        { "dog_bark", new Vector3(.85f, .95f, 1.05f) }, { "dog_growl", new Vector3(.62f, .95f, 1.05f) }, { "dog_snap", new Vector3(.85f, .95f, 1.05f) }, { "dog_whine", new Vector3(.5f, .95f, 1.05f) }, { "dog_sniff", new Vector3(.45f, .92f, 1.08f) }, { "dog_snore", new Vector3(.7f, 1, 1) },
        { "train_run", new Vector3(.8f, 1, 1) }, { "train_idle", new Vector3(.5f, 1, 1) }, { "train_horn", new Vector3(.8f, 1, 1) }, { "crossing_bell", new Vector3(.4f, 1, 1) },
        { "step_dirt", new Vector3(.26f, .9f, 1.1f) }, { "step_wood", new Vector3(.34f, .92f, 1.08f) }, { "throw", new Vector3(.5f, .95f, 1.05f) }, { "hit_dog", new Vector3(.8f, .95f, 1.05f) }, { "slip", new Vector3(.75f, .96f, 1.06f) }, { "dig", new Vector3(.75f, .95f, 1.05f) }, { "water", new Vector3(.7f, 1, 1) }, { "harvest", new Vector3(.7f, .97f, 1.04f) },
        { "rod_cast", new Vector3(.7f, 1, 1) }, { "fish_bite", new Vector3(.75f, 1, 1) }, { "fish_catch", new Vector3(.8f, 1, 1) }, { "coin", new Vector3(.6f, .98f, 1.04f) }, { "bitten", new Vector3(.95f, 1, 1) },
        { "ui_click", new Vector3(.5f, .98f, 1.03f) }, { "ui_open", new Vector3(.5f, 1, 1) }, { "ui_card", new Vector3(.45f, 1, 1) }, { "ui_type", new Vector3(.3f, .94f, 1.08f) }, { "ui_error", new Vector3(.5f, 1, 1) }, { "door_close", new Vector3(.85f, 1, 1) }, { "door_open", new Vector3(.75f, 1, 1) }, { "rooster", new Vector3(.55f, 1, 1) },
        // Ngày lễ
        { "firework", new Vector3(.5f, .9f, 1.1f) }, { "lion_drum", new Vector3(.6f, .98f, 1.02f) },
        // Đời sống trong làng
        { "music_evening", new Vector3(.6f, 1, 1) }, { "music_game", new Vector3(.55f, 1, 1) }, { "jingle_memory", new Vector3(.65f, 1, 1) }, { "jingle_letter", new Vector3(.65f, 1, 1) }, { "amb_night", new Vector3(.45f, 1, 1) }, { "amb_noon", new Vector3(.32f, 1, 1) }, { "rain_loop", new Vector3(.5f, 1, 1) }, { "wind_loop", new Vector3(.4f, 1, 1) }, { "bee_loop", new Vector3(.55f, 1, 1) }, { "thunder", new Vector3(.55f, .94f, 1.04f) },
        { "pop", new Vector3(.5f, .96f, 1.06f) }, { "place", new Vector3(.6f, .95f, 1.05f) }, { "star", new Vector3(.55f, 1, 1) }, { "whistle", new Vector3(.4f, .98f, 1.02f) }, { "rustle", new Vector3(.55f, .94f, 1.06f) }, { "page", new Vector3(.6f, .96f, 1.05f) }, { "stick", new Vector3(.55f, .95f, 1.06f) }, { "cheer", new Vector3(.65f, 1, 1) }, { "ouch", new Vector3(.75f, .97f, 1.04f) }, { "dodge", new Vector3(.55f, .96f, 1.06f) },
        { "goose", new Vector3(.75f, .95f, 1.06f) }, { "cock", new Vector3(.7f, .96f, 1.06f) }, { "buffalo", new Vector3(.75f, .94f, 1.04f) }, { "duck", new Vector3(.6f, .94f, 1.08f) }, { "hen", new Vector3(.6f, .94f, 1.08f) }, { "bird", new Vector3(.55f, .95f, 1.08f) }, { "weasel", new Vector3(.5f, .95f, 1.08f) }, { "puppy", new Vector3(.6f, .95f, 1.08f) }, { "calf", new Vector3(.7f, .96f, 1.05f) }, { "eat", new Vector3(.55f, .94f, 1.06f) },
        { "nibble", new Vector3(.55f, .95f, 1.08f) }, { "splash", new Vector3(.65f, .94f, 1.06f) }, { "snap", new Vector3(.8f, 1, 1) }, { "reel", new Vector3(.4f, .96f, 1.06f) }, { "bell_bike", new Vector3(.6f, 1, 1) }, { "bell_order", new Vector3(.6f, 1, 1) }, { "can", new Vector3(.75f, .95f, 1.05f) }, { "stone", new Vector3(.75f, .94f, 1.08f) }, { "rope", new Vector3(.8f, .95f, 1.06f) }, { "kick", new Vector3(.8f, .95f, 1.06f) }, { "drum_toy", new Vector3(.7f, 1, 1) },
    };

    public static void StAudioLibrary()
    {
        StFolder("Assets/_Data/Resources/SO/Audio"); var lib = AssetDatabase.LoadAssetAtPath<AudioLibrarySO>(ST_LIBRARY); if (lib == null) { lib = ScriptableObject.CreateInstance<AudioLibrarySO>(); AssetDatabase.CreateAsset(lib, ST_LIBRARY); }
        var clips = new SortedDictionary<string, List<AudioClip>>(StringComparer.Ordinal);
        foreach (var guid in AssetDatabase.FindAssets("t:AudioClip", new[] { ST_AUDIO.TrimEnd('/') })) { var c = AssetDatabase.LoadAssetAtPath<AudioClip>(AssetDatabase.GUIDToAssetPath(guid)); string id = Regex.Replace(c.name, @"_\d+$", ""); if (!clips.TryGetValue(id, out var l)) clips[id] = l = new List<AudioClip>(); l.Add(c); }
        foreach (var kv in clips)
        {
            kv.Value.Sort((a, b) => string.CompareOrdinal(a.name, b.name)); var e = lib.Sounds.Find(x => x.Id == kv.Key);
            if (e == null) { var m = ST_MIX.TryGetValue(kv.Key, out var v) ? v : new Vector3(.7f, 1, 1); e = new AudioLibrarySO.SoundEntry { Id = kv.Key, Volume = m.x, Pitch = new Vector2(m.y, m.z) }; lib.Sounds.Add(e); }
            e.Clips = kv.Value;
        }
        EditorUtility.SetDirty(lib); foreach (var id in ST_MIX.Keys) if (!clips.ContainsKey(id)) Debug.LogError("[Story] thieu am thanh " + id);
    }

    // ================================================================= hoạt ảnh riêng của từng con chó
    private static readonly string[,] ST_DOGS = { { "1.Dog_Leader", "8.Special_Leader", "Leader", "Model" }, { "2.Dog_Listener", "7.Special_Listener", "Listener", "Model_Listener" }, { "3.Dog_Tracker", "7.Special_Tracker", "Tracker", "Model_Tracker" }, { "4.Dog_Alarm", "7.Special_Alarm", "Alarm", "Model_Alarm" }, { "5.Dog_Sleeper", "8.Special_Sleeper", "Sleeper", "Model_Sleeper" }, { "6.Dog_Patrol", "7.Special_Patrol", "Patrol", "Model_Patrol" }, { "7.Dog_Clever", "8.Special_Clever", "Clever", "Model_Clever" } };

    public static void StDogSpecials()
    {
        const float FRAME = .125f;
        for (int d = 0; d < ST_DOGS.GetLength(0); d++)
        {
            string dir = ST_DOGS[d, 0], name = "Special_" + ST_DOGS[d, 2]; var sp = SheetSprites("Assets/_Data/Sprites/Animation/Character/Dog/" + dir + "/" + ST_DOGS[d, 1] + ".png"); if (sp.Length == 0) { Debug.LogError("[Story] thieu hinh " + name); continue; }
            var clip = new AnimationClip { frameRate = 24, name = name }; var keys = new ObjectReferenceKeyframe[sp.Length + 1]; for (int i = 0; i <= sp.Length; i++) keys[i] = new ObjectReferenceKeyframe { time = i * FRAME, value = sp[Mathf.Min(i, sp.Length - 1)] };
            AnimationUtility.SetObjectReferenceCurve(clip, EditorCurveBinding.PPtrCurve("", typeof(SpriteRenderer), "m_Sprite"), keys); var st = AnimationUtility.GetAnimationClipSettings(clip); st.loopTime = false; AnimationUtility.SetAnimationClipSettings(clip, st);
            string folder = "Assets/_Data/Animation/2.Dog/" + dir + "/"; clip = SaveAsset(clip, folder + name + ".anim");

            var ctrl = AssetDatabase.LoadAssetAtPath<AnimatorController>(folder + ST_DOGS[d, 3] + ".controller"); var sm = ctrl.layers[0].stateMachine; AnimatorState state = null; foreach (var s in sm.states) if (s.state.name == name) state = s.state;
            if (state == null)
            {
                state = sm.AddState(name, new Vector3(520, 40 + 60 * sm.states.Length, 0));
                var any = sm.AddAnyStateTransition(state); any.hasExitTime = false; any.duration = 0; any.canTransitionToSelf = false; any.AddCondition(AnimatorConditionMode.Equals, (int)DogAnimationState.Special, "AnimState");
                var exit = state.AddExitTransition(); exit.hasExitTime = false; exit.duration = 0; exit.AddCondition(AnimatorConditionMode.NotEqual, (int)DogAnimationState.Special, "AnimState");
            }
            state.motion = clip; EditorUtility.SetDirty(ctrl);
        }
    }

    // ================================================================= thông số chó của bản mới
    // Mỗi con một tính cách. Cột theo thứ tự: tầm nhìn (góc, thấy lờ mờ, thấy rõ) | đi tuần, dò xét | nước rút, bao lâu, lúc mệt, hồi sức | gầm, chốt hướng, tốc độ vồ, nghỉ | khựng sủa, nhớ dấu | bán kính tìm, tìm bao lâu | lấy đà, hãm | vây xa, tốc độ vây | gầm lại sau
    private struct StDog { public string name; public float fov, inspect, chase, patrol, sniff, sprint, sprintTime, tired, tiredTime, growl, aim, lunge, rest, stun, spot, memory, searchRadius, searchTime, accel, brake, circle, circleSpeed, growlAgain, attack, sense, home; public DogSpecialMoment moment; public float special; }
    private static readonly StDog[] ST_DOG_TUNING =
    {
        // đầu đàn: khoẻ đều, nhanh, vồ gọn, ít nghỉ
        new StDog { name = "Leader", fov = 240, inspect = 13, chase = 8.5f, patrol = 1.2f, sniff = 2.8f, sprint = 8.8f, sprintTime = 3.2f, tired = 6.2f, tiredTime = 3.8f, growl = .52f, aim = .2f, lunge = 11.6f, rest = 1.1f, stun = 2.4f, spot = .75f, memory = 1.6f, searchRadius = 5, searchTime = 4, accel = 26, brake = 30, circle = 2.7f, circleSpeed = 2.6f, growlAgain = .35f, attack = 3.2f, sense = 4.5f, home = 5.2f, moment = DogSpecialMoment.OnSpot, special = .75f },
        // thính tai: mắt kém, tai rất thính, chân ngắn nên chạy không lâu
        new StDog { name = "Listener", fov = 200, inspect = 11, chase = 7f, patrol = 1.2f, sniff = 2.8f, sprint = 8.2f, sprintTime = 2.6f, tired = 5.8f, tiredTime = 4.2f, growl = .56f, aim = .22f, lunge = 11f, rest = 1.2f, stun = 3f, spot = .4f, memory = 1f, searchRadius = 4.5f, searchTime = 3.5f, accel = 28, brake = 30, circle = 2.5f, circleSpeed = 2.4f, growlAgain = .35f, attack = 2.8f, sense = 5f, home = 5f, moment = DogSpecialMoment.OnInspect, special = 1.3f },
        // đánh hơi: không nhanh nhưng dai sức, mất dấu vẫn lần ra, tìm lâu và rộng
        new StDog { name = "Tracker", fov = 230, inspect = 12, chase = 7.5f, patrol = 1.3f, sniff = 2.8f, sprint = 7.9f, sprintTime = 5.5f, tired = 6.5f, tiredTime = 2.8f, growl = .56f, aim = .22f, lunge = 11f, rest = 1.2f, stun = 3f, spot = .4f, memory = 2.6f, searchRadius = 6, searchTime = 6, accel = 22, brake = 26, circle = 2.6f, circleSpeed = 2.3f, growlAgain = .4f, attack = 2.9f, sense = 5.5f, home = 4.8f, moment = DogSpecialMoment.OnIdle, special = 1.6f },
        // báo động: nhìn xa, sủa lâu, lúc vây đứng xa hơn, vồ kém
        new StDog { name = "Alarm", fov = 270, inspect = 14, chase = 8, patrol = 1.3f, sniff = 2.8f, sprint = 8f, sprintTime = 2.4f, tired = 5.6f, tiredTime = 4.6f, growl = .58f, aim = .24f, lunge = 11f, rest = 1.3f, stun = 3f, spot = .95f, memory = 1.2f, searchRadius = 4.5f, searchTime = 3.5f, accel = 24, brake = 28, circle = 2.5f, circleSpeed = 2.2f, growlAgain = .45f, attack = 2.7f, sense = 4.5f, home = 5f, moment = DogSpecialMoment.OnSpot, special = .95f },
        // ham ngủ: nặng, lấy đà chậm, phanh không kịp, bứt tốc rất nhanh nhưng mau mệt, vồ mạnh rồi thở lâu
        new StDog { name = "Sleeper", fov = 200, inspect = 10, chase = 6.5f, patrol = .9f, sniff = 2.2f, sprint = 9.2f, sprintTime = 1.8f, tired = 4.8f, tiredTime = 5.2f, growl = .66f, aim = .28f, lunge = 12f, rest = 1.5f, stun = 3.6f, spot = .5f, memory = .9f, searchRadius = 3.5f, searchTime = 2.5f, accel = 16, brake = 18, circle = 2.8f, circleSpeed = 1.9f, growlAgain = .5f, attack = 3.4f, sense = 4f, home = 4.2f, moment = DogSpecialMoment.OnWake, special = 1.3f },
        // đi tuần: đi lại nhanh, nhìn gần hết vòng tròn, có báo động thì ra chặn cổng
        new StDog { name = "Patrol", fov = 320, inspect = 13, chase = 8, patrol = 1.9f, sniff = 3f, sprint = 8.4f, sprintTime = 3f, tired = 6f, tiredTime = 4f, growl = .56f, aim = .22f, lunge = 11f, rest = 1.2f, stun = 2.8f, spot = .45f, memory = 1.4f, searchRadius = 5.5f, searchTime = 4.5f, accel = 26, brake = 32, circle = 2.6f, circleSpeed = 2.5f, growlAgain = .35f, attack = 3f, sense = 4.5f, home = 5.4f, moment = DogSpecialMoment.OnIdle, special = 2f },
        // khôn: thấy xa nhất, phản ứng nhanh, bẻ hướng gắt, biết nhảy qua chuối
        new StDog { name = "Clever", fov = 270, inspect = 16, chase = 9, patrol = 1.1f, sniff = 2.8f, sprint = 8.5f, sprintTime = 3f, tired = 6.1f, tiredTime = 3.8f, growl = .48f, aim = .2f, lunge = 11.8f, rest = 1f, stun = 2.2f, spot = .35f, memory = 2f, searchRadius = 5.5f, searchTime = 4.5f, accel = 30, brake = 34, circle = 2.7f, circleSpeed = 2.8f, growlAgain = .3f, attack = 3.2f, sense = 5f, home = 5.2f, moment = DogSpecialMoment.OnInspect, special = 1.1f },
    };

    [MenuItem("Tools/Village Natural/24. Dat lai thong so tung loai cho (ghi de SO)")]
    public static void ResetDogTuning() { StDogConfigs(true); Debug.Log("[Dog] da ghi lai thong so bay con."); }

    /// rewrite = false: chỉ tạo SO còn thiếu, số bạn đã chỉnh tay giữ nguyên. rewrite = true: ghi lại theo bảng trên.
    public static void StDogConfigs(bool rewrite = false)
    {
        StFolder(ST_DOG_NEW.TrimEnd('/'));
        foreach (var d in ST_DOG_TUNING)
        {
            string p = ST_DOG_NEW + "Dog_" + d.name + "SO_Scene9.asset"; bool isNew = AssetDatabase.LoadAssetAtPath<DogConfigSO>(p) == null; if (!isNew && !rewrite) continue;
            if (isNew) AssetDatabase.CopyAsset(ST_DOG_OLD + "Dog_" + d.name + "SO.asset", p); var c = AssetDatabase.LoadAssetAtPath<DogConfigSO>(p);
            c.FOVAngle = d.fov; c.InspectionRange = d.inspect; c.ChaseRange = d.chase; c.AttackRange = d.attack; c.CloseSenseRange = d.sense; c.SpeedPatrol = d.patrol; c.SpeedInspection = d.sniff; c.SpeedReturnHome = d.home; c.SpeedAbility = 8f;
            c.SprintSpeed = d.sprint; c.SprintTime = d.sprintTime; c.TiredSpeed = d.tired; c.TiredTime = d.tiredTime;
            c.BiteWindup = d.growl; c.FirstWindupExtra = .3f; c.BiteAimTime = d.aim; c.BiteLungeSpeed = d.lunge; c.BiteLungeTime = .45f; c.BiteRadius = .95f; c.BiteRecover = d.rest; c.GrowlCooldown = d.growlAgain;
            c.Acceleration = d.accel; c.Deceleration = d.brake; c.CircleRadius = d.circle; c.CircleSpeed = d.circleSpeed; c.SeparateRadius = d.name == "Sleeper" ? 1.9f : 1.7f; c.SeparateSpeed = Mathf.Round(d.accel / 7f * 10f) / 10f; c.StunDuration = d.stun;
            c.UsePackTactic = true; c.HearAlarmAtHome = true; c.AlarmPlayerPosition = true; c.GuardGate = d.name == "Patrol"; c.SpotDelay = d.spot; c.ChaseMemory = d.memory; c.SearchSpeed = d.name == "Sleeper" ? 4f : 5f; c.LeashDistance = 30f; c.GiveUpTime = 5f;
            c.HearByNoise = d.name == "Listener"; c.HearRange = d.name == "Listener" ? 13f : 0f; c.AlarmReach = d.name == "Listener" ? 12f : 0f; c.CanAlertOthers = d.name == "Listener"; c.WakeUpRange = d.name == "Sleeper" ? 6f : 0f; c.SneakSightScale = d.name == "Clever" ? .7f : d.name == "Patrol" ? .6f : .5f;
            c.SyncAnimation = true; c.IdleAnimRate = 1f; c.WalkAnimSpeed = 1.5f; c.RunAnimSpeed = 7.5f; c.SpecialMoment = d.moment; c.SpecialTime = d.special;
            var so = new SerializedObject(c); so.FindProperty("_SearchRadius").floatValue = d.searchRadius; so.FindProperty("_SearchDuration").floatValue = d.searchTime; so.ApplyModifiedPropertiesWithoutUndo(); EditorUtility.SetDirty(c);
        }
        AssetDatabase.SaveAssets();
    }

    // ================================================================= bảy nhiệm vụ
    /// rewrite = true: ghi lại số gốc lên cả nhiệm vụ đã có (mất những gì đã chỉnh tay), file và liên kết giữ nguyên
    public static void StMissions(bool rewrite = false)
    {
        StFolder(ST_MISSION.TrimEnd('/'));
        MissionLine L(string who, string por, string key) => new MissionLine { SpeakerKey = who, Portrait = StSpr(por), IsPlayer = who == "npc.ti", TextKey = key };
        MissionLine Ti(string key, bool scared = false) => L("npc.ti", scared ? "por_ti_so" : "por_ti", key);
        MissionGuard G(DogType t, float x, float y, float r) => new MissionGuard { Type = t, Center = new Vector2(x, y), Radius = r };
        void M(string file, string id, string item, float h, Vector2 at, string owner, string por, Vector2 home, float talk, MissionLine[] intro, MissionLine[] outro, MissionGuard[] guards, int money, int slipper, int banana, float speed, float leash, float alert, int attackers, bool auto = false)
        {
            string p = ST_MISSION + file + ".asset"; var m = AssetDatabase.LoadAssetAtPath<MissionSO>(p); bool isNew = m == null; if (!isNew && !rewrite) return; if (isNew) m = ScriptableObject.CreateInstance<MissionSO>();
            m.Id = id; m.ItemNameKey = "item." + id; m.ItemSprite = StSpr(item); m.ItemHeight = h; m.ItemPosition = at; m.OwnerNameKey = owner; m.OwnerPortrait = StSpr(por); m.OwnerPosition = home; m.TalkRadius = talk; m.IsAutoIntro = auto;
            m.Intro = new List<MissionLine>(intro); m.Outro = new List<MissionLine>(outro); m.Guards = new List<MissionGuard>(guards); m.RewardMoney = money; m.RewardSlipper = slipper; m.RewardBanana = banana; m.DogSpeedScale = speed; m.LeashScale = leash; m.TheftAlertRange = alert; m.MaxAttackers = attackers; m.AttackInterval = new[] { 1.3f, 1.3f, 1.5f, 1.4f, 1.4f, 1.5f, 1.4f }[Mathf.Clamp(file[8] - '1', 0, 6)]; if (isNew) AssetDatabase.CreateAsset(m, p); else EditorUtility.SetDirty(m);
        }

        M("Mission_1_Ball", "ball", "it_ball", 1f, new Vector2(31f, 29.4f), "npc.teo", "por_teo", new Vector2(11f, -20.4f), 4.2f,
            new[] { L("npc.teo", "por_teo", "m1.in1"), Ti("m1.in2", true), L("npc.teo", "por_teo", "m1.in3") }, new[] { L("npc.teo", "por_teo", "m1.out1"), Ti("m1.out2"), L("npc.teo", "por_teo", "m1.out3") },
            new[] { G(DogType.Sleeper, 33.1f, 30.8f, 1.6f), G(DogType.Patrol, 20f, 27.6f, 3f), G(DogType.Listener, 40.6f, 27.6f, 2.4f) }, 150, 2, 1, .77f, .5f, 8f, 1, true);
        M("Mission_2_Kite", "kite", "it_kite", 1.35f, new Vector2(39.2f, 28f), "npc.na", "por_na", new Vector2(11.6f, -15.4f), 3.4f,
            new[] { L("npc.na", "por_na", "m2.in1"), Ti("m2.in2"), L("npc.na", "por_na", "m2.in3") }, new[] { L("npc.na", "por_na", "m2.out1"), L("npc.na", "por_na", "m2.out2") },
            new[] { G(DogType.Tracker, 32.6f, 35f, 1.8f), G(DogType.Sleeper, 41.8f, 28.1f, 1.2f), G(DogType.Patrol, 20f, 27.6f, 3f), G(DogType.Listener, 27f, 30.8f, 2f) }, 200, 2, 2, .77f, .6f, 9f, 1);
        M("Mission_3_Flute", "flute", "it_flute", 1f, new Vector2(37f, 30.2f), "npc.bom", "por_bom", new Vector2(27.6f, -1.6f), 3.4f,
            new[] { L("npc.bom", "por_bom", "m3.in1"), Ti("m3.in2"), L("npc.bom", "por_bom", "m3.in3") }, new[] { L("npc.bom", "por_bom", "m3.out1"), L("npc.bom", "por_bom", "m3.out2") },
            new[] { G(DogType.Listener, 38.8f, 33.6f, 2f), G(DogType.Patrol, 20.4f, 27.6f, 3.2f), G(DogType.Tracker, 27.4f, 31.4f, 1.8f), G(DogType.Sleeper, 43f, 27.6f, 1.2f) }, 250, 2, 2, .77f, .65f, 7f, 1);
        M("Mission_4_Rod", "rod", "it_rod", 1.35f, new Vector2(17.6f, 25.4f), "npc.tu", "por_tu", new Vector2(74.7f, -27.9f), 3.4f,
            new[] { L("npc.tu", "por_tu", "m4.in1"), L("npc.tu", "por_tu", "m4.in2"), Ti("m4.in3") }, new[] { L("npc.tu", "por_tu", "m4.out1"), L("npc.tu", "por_tu", "m4.out2") },
            new[] { G(DogType.Alarm, 20f, 27.4f, 2.4f), G(DogType.Patrol, 25.4f, 27.6f, 3.6f), G(DogType.Listener, 28.6f, 30f, 2.6f), G(DogType.Tracker, 31f, 25.8f, 3.2f), G(DogType.Sleeper, 38.4f, 31.6f, 1.6f) }, 300, 2, 2, .78f, .65f, 9f, 2);
        M("Mission_5_Flag", "flag", "it_flag", 1.25f, new Vector2(27.6f, 36.6f), "npc.ga", "por_truongga", new Vector2(-111.2f, 5.6f), 6.4f,
            new[] { L("npc.ga", "por_truongga", "m5.in1"), L("npc.ga", "por_truongga", "m5.in2") }, new[] { L("npc.ga", "por_truongga", "m5.out1"), L("npc.ga", "por_truongga", "m5.out2"), Ti("m5.out3") },
            new[] { G(DogType.Leader, 31.4f, 35f, 2.6f), G(DogType.Alarm, 33f, 30.4f, 2.6f), G(DogType.Patrol, 24.6f, 27.6f, 3.6f), G(DogType.Tracker, 38f, 28.4f, 3f), G(DogType.Listener, 30.6f, 26.6f, 2.8f) }, 350, 3, 2, .77f, .7f, 10f, 2);
        M("Mission_6_King", "king", "it_king", 1.2f, new Vector2(44f, 26.8f), "npc.nam", "por_nam", new Vector2(.8f, -9.8f), 3.4f,
            new[] { L("npc.nam", "por_nam", "m6.in1"), L("npc.nam", "por_nam", "m6.in2") }, new[] { L("npc.nam", "por_nam", "m6.out1"), L("npc.nam", "por_nam", "m6.out2") },
            new[] { G(DogType.Leader, 39.8f, 29.4f, 2.6f), G(DogType.Alarm, 36.8f, 29.6f, 2.4f), G(DogType.Patrol, 27.6f, 26.4f, 3f), G(DogType.Tracker, 32.6f, 31f, 2.6f), G(DogType.Listener, 25.4f, 27.8f, 3f), G(DogType.Sleeper, 43.6f, 30f, 1.4f) }, 400, 3, 3, .76f, .75f, 10f, 2);
        M("Mission_7_Drum", "drum", "it_drum", 1.25f, new Vector2(42.6f, 32.5f), "npc.tam", "por_tam", new Vector2(-.6f, 36.1f), 3.4f,
            new[] { L("npc.tam", "por_tam", "m7.in1"), L("npc.tam", "por_tam", "m7.in2"), Ti("m7.in3"), L("npc.tam", "por_tam", "m7.in4") }, new[] { L("npc.tam", "por_tam", "m7.out1"), L("npc.yta", "por_yta", "m7.out2") },
            new[] { G(DogType.Clever, 38.8f, 34f, 2.6f), G(DogType.Leader, 36.6f, 29.8f, 2.6f), G(DogType.Alarm, 32.4f, 31.4f, 2.4f), G(DogType.Patrol, 27.2f, 26.4f, 3f), G(DogType.Tracker, 32.6f, 35f, 1.8f), G(DogType.Listener, 26.6f, 29.4f, 2.8f), G(DogType.Sleeper, 43.6f, 29.4f, 1.4f) }, 500, 3, 3, .75f, .75f, 11f, 2);
    }

    private static List<MissionLine> StFinale() => new List<MissionLine>
    {
        new MissionLine { SpeakerKey = "npc.bay", Portrait = StSpr("por_bay"), TextKey = "end.l1" }, new MissionLine { SpeakerKey = "npc.ti", Portrait = StSpr("por_ti"), IsPlayer = true, TextKey = "end.l2" }, new MissionLine { SpeakerKey = "npc.bay", Portrait = StSpr("por_bay"), TextKey = "end.l3" },
        new MissionLine { SpeakerKey = "npc.yta", Portrait = StSpr("por_yta"), TextKey = "end.l4" }, new MissionLine { SpeakerKey = "npc.ti", Portrait = StSpr("por_ti"), IsPlayer = true, TextKey = "end.l5" }, new MissionLine { SpeakerKey = "npc.bay", Portrait = StSpr("por_bay"), TextKey = "end.l6" }
    };

    // ================================================================= lời thoại và chữ trên giao diện
    private static readonly string[,] ST_TEXT =
    {
        { "npc.ti", "Tí", "Tí" }, { "npc.teo", "Tèo", "Tèo" }, { "npc.na", "Bé Na", "Na" }, { "npc.bom", "Bờm", "Bờm" }, { "npc.tu", "Chú Tư", "Uncle Tư" }, { "npc.ga", "Bác trưởng ga", "Station master" }, { "npc.nam", "Ông Năm", "Old Năm" }, { "npc.tam", "Bà Tám", "Granny Tám" }, { "npc.bay", "Ông Bảy", "Mr. Bảy" }, { "npc.yta", "Cô y tá", "Nurse" },
        { "item.ball", "quả bóng", "the ball" }, { "item.kite", "con diều", "the kite" }, { "item.flute", "cây sáo", "the flute" }, { "item.rod", "cần câu", "the fishing rod" }, { "item.flag", "lá cờ hiệu", "the signal flag" }, { "item.king", "quân cờ Vua", "the chess king" }, { "item.drum", "dùi trống đình", "the drumsticks" },
        { "mission.talk", "Tới gặp {0}", "Go and see {0}" }, { "mission.steal", "Lấy {0}\ntrong sân ông Bảy", "Get {0}\nfrom Mr. Bảy's yard" }, { "mission.return", "Đem {0}\ntrả cho {1}", "Take {0}\nback to {1}" }, { "mission.finale", "Vào sân gặp ông Bảy", "Visit Mr. Bảy in his yard" }, { "mission.free", "Dạo chơi trong làng", "Enjoy the village" }, { "mission.run", "Lấy được rồi! Chạy đi, Cậu Vàng kìa!", "Got it! Run, the dogs are coming!" },

        { "m1.in1", "Tí ơi! Cậu sút mạnh quá, bóng bay tuốt vào sân nhà ông Bảy rồi!", "Tí! You kicked it so hard the ball flew right into Mr. Bảy's yard!" }, { "m1.in2", "Thôi chết... Sân đó có bầy chó dữ lắm!", "Oh no... That yard is full of fierce dogs!" }, { "m1.in3", "Cậu lẻn vào lấy ra đi. Có con đang ngủ cạnh quả bóng đó, nhớ đi nhẹ thôi. Bị cắn là phải đi tiêm phòng dại nha!", "Sneak in and get it. One of them is asleep right next to the ball, so tread softly. If you get bitten, it's a rabies shot for you!" },
        { "m1.out1", "Cậu lấy được thật hả? Giỏi quá trời!", "You really got it? That's amazing!" }, { "m1.out2", "Trong sân có nhiều đồ lắm: diều, sáo, cả dùi trống đình nữa. Toàn đồ làng mình bị mất!", "There's so much stuff in there: a kite, a flute, even the temple drumsticks. All the things our village lost!" }, { "m1.out3", "Diều hả? Bé Na đang khóc vì mất diều kìa. Cậu giúp em ấy đi!", "A kite? Little Na is crying over her lost kite. You should help her!" },
        { "m2.in1", "Anh Tí ơi, diều của em đứt dây, rơi vào sân ông Bảy rồi. Hu hu...", "Tí, my kite's string broke and it fell into Mr. Bảy's yard. Boo hoo..." }, { "m2.in2", "Nín đi Na, để anh lấy cho. Hình như ông Bảy mới thả thêm chó.", "Don't cry, Na, I'll get it. I think Mr. Bảy let out one more dog." }, { "m2.in3", "Anh coi chừng con đeo túi nha. Nó đánh hơi giỏi lắm, ra khỏi sân rồi nó vẫn lần theo mùi được đó!", "Watch out for the one with the saddlebag. It has a great nose and can follow your scent even outside the yard!" },
        { "m2.out1", "Diều của em! Em cảm ơn anh Tí!", "My kite! Thank you, Tí!" }, { "m2.out2", "Anh Bờm mất cây sáo mấy hôm nay, buồn thiu à. Anh qua chuồng trâu coi thử đi.", "Bờm lost his flute days ago and he's so sad. Go see him at the buffalo stable." },
        { "m3.in1", "Chó nhà ông Bảy tha mất cây sáo của tớ. Không có sáo, con trâu chẳng chịu đi đâu hết!", "Mr. Bảy's dogs took my flute. Without it, my buffalo won't go anywhere!" }, { "m3.in2", "Con nào canh cây sáo vậy?", "Which dog is guarding it?" }, { "m3.in3", "Con tai to đó. Nó thính lắm, chạy là nó nghe liền. Phải đẩy nhẹ cần mà đi rón rén!", "The one with the big ears. It hears you the moment you run. Push the stick gently and tiptoe!" },
        { "m3.out1", "Cây sáo đây rồi! Nghe nè, te tí te...", "My flute! Listen, toot-ti-toot..." }, { "m3.out2", "Lạ ghê, cây sáo nứt từ lâu mà có ai vá lại cẩn thận. Chẳng lẽ là ông Bảy? À, chú Tư ngoài bến cũng đang tìm cần câu đó.", "Strange, it was cracked and someone mended it carefully. Could it be Mr. Bảy? Oh, and Uncle Tư at the dock is looking for his rod." },
        { "m4.in1", "Cháu Tí hả? Cần câu với cái giỏ của chú bị chó tha vào sân ông Bảy rồi.", "Is that you, Tí? The dogs dragged my rod and basket into Mr. Bảy's yard." }, { "m4.in2", "Dạo này có con đeo chuông. Nó thấy cháu là ngửa cổ sủa, cả bầy chạy tới liền.", "There's one with a bell now. When it sees you it howls and the whole pack comes running." }, { "m4.in3", "Để cháu thử. Có dép với chuối là cháu không sợ!", "Let me try. With slippers and bananas I'm not afraid!" },
        { "m4.out1", "Cảm ơn cháu! Ủa, lưỡi câu được mài mới tinh luôn nè.", "Thank you! Hey, someone sharpened the hook like new." }, { "m4.out2", "Bác trưởng ga cũng mất cây cờ đó. Không có cờ thì tàu đâu dám chạy!", "The station master lost his flag too. Without it the train can't leave!" },
        { "m5.in1", "Không có cờ hiệu, bác phải vẫy tay mỏi rã rời đây cháu!", "Without my flag I have to wave my arms until they fall off!" }, { "m5.in2", "Coi chừng con đầu đàn đeo vòng gai. Nó nhảy qua được dép, ném dép không ăn thua đâu, phải dùng chuối.", "Beware of the pack leader with the spiked collar. It jumps over slippers, so use bananas instead." },
        { "m5.out1", "May quá, tàu chạy đúng giờ rồi!", "Thank goodness, the train will be on time!" }, { "m5.out2", "Cháu biết không, bảy con chó đó đều bị người ta bỏ lại ở sân ga này. Ông Bảy thương quá nên đem hết về nuôi.", "Did you know? All seven dogs were abandoned at this station. Mr. Bảy felt so sorry that he took them all in." }, { "m5.out3", "Vậy ra ông Bảy không phải người khó ưa như mọi người nói...", "So Mr. Bảy isn't the mean old man everyone says he is..." },
        { "m6.in1", "Thiếu quân Vua thì đánh đấm gì nữa! Chó nhà lão Bảy tha đi mất rồi.", "How can we play without the king? Old Bảy's dogs ran off with it." }, { "m6.in2", "Ngày xưa chiều nào lão cũng ra đây đánh cờ. Từ lúc con cháu đi xa, lão đóng cổng ở một mình.", "He used to play here every afternoon. Since his family moved away, he keeps his gate shut and lives alone." },
        { "m6.out1", "Quân Vua đây rồi! Lão Bảy còn lau bóng loáng nữa chứ.", "There's the king! Old Bảy even polished it." }, { "m6.out2", "Ta hiểu rồi. Chó tha đồ về, lão sửa sang lau chùi rồi ngồi đợi người ta tới nhận. Lão chỉ mong có người ghé nhà thôi.", "Now I see. The dogs bring things home, he repairs them and waits for the owners. He just wishes someone would visit." },
        { "m7.in1", "Mai hội làng rồi mà dùi trống đình mất tiêu. Không có trống sao khai hội được!", "The festival is tomorrow and the temple drumsticks are gone. No drum, no festival!" }, { "m7.in2", "Trưởng thôn nói, bầy chó mà chưa tiêm phòng thì sau hội phải đưa đi hết. Tội nghiệp ông Bảy...", "The village head says the dogs must go after the festival if they aren't vaccinated. Poor Mr. Bảy..." }, { "m7.in3", "Cháu sẽ lấy dùi trống về, rồi nhờ cô y tá tiêm cho cả bầy!", "I'll get the drumsticks, then ask the nurse to vaccinate them all!" }, { "m7.in4", "Coi chừng con đeo tai nghe, nó khôn nhất bầy. Chuối không lừa được nó đâu, ném dép ấy.", "Beware of the one with headphones, the smartest of them all. Bananas won't fool it, throw slippers." },
        { "m7.out1", "Dùi trống đây rồi! Cháu giỏi quá!", "The drumsticks! You're wonderful!" }, { "m7.out2", "Cô mang thuốc tới rồi đây. Bầy chó quen mùi cháu rồi, cháu dẫn cô vào sân ông Bảy nhé!", "I've brought the vaccine. The dogs know your scent now, so lead me into Mr. Bảy's yard!" },
        { "end.l1", "Cháu là đứa hay lẻn vào sân ông phải không?", "You're the one who keeps sneaking into my yard, aren't you?" }, { "end.l2", "Dạ... cháu xin lỗi ông. Cháu tới gửi lời cảm ơn của cả làng ạ.", "Yes... I'm sorry, sir. I came to thank you for the whole village." }, { "end.l3", "Lâu lắm rồi mới có người bước qua cánh cổng này...", "It's been so long since anyone walked through this gate..." }, { "end.l4", "Bảy con tiêm xong hết rồi bác Bảy ơi. Từ nay khỏi lo bệnh dại nữa!", "All seven are vaccinated, Mr. Bảy. No more worries about rabies!" }, { "end.l5", "Ông ơi, hội làng năm nay mở ở sân nhà ông luôn nha ông!", "Mr. Bảy, let's hold the festival right here in your yard!" }, { "end.l6", "Được, được chứ... Mấy đứa đâu, ra chào khách đi con!", "Yes, oh yes... Come here, you lot, say hello to our guests!" },

        { "guide.next", "Tiếp", "Next" }, { "guide.ok", "Đã hiểu", "Got it" }, { "guide.start.title", "CÁCH CHƠI", "HOW TO PLAY" }, { "guide.start.1", "Kéo cần tròn ở góc dưới để chạy.", "Drag the round stick in the corner to run." }, { "guide.start.2", "Đẩy nhẹ cần thì đi rón rén, chó khó nghe thấy.", "Push it gently to tiptoe, so dogs can't hear you." }, { "guide.start.3", "Đi theo mũi tên vàng để tới chỗ cần đến.", "Follow the golden arrow to your goal." },
        { "guide.goal.title", "TRẢ ĐỒ CHO LÀNG", "BRING IT BACK" }, { "guide.goal.1", "Đồ dân làng bị mất đều nằm trong sân nhà ông Bảy.", "Everything the village lost is in Mr. Bảy's yard." }, { "guide.goal.2", "Lẻn vào lấy, rồi đem trả cho chủ món đồ.", "Sneak in, grab it and take it to its owner." }, { "guide.goal.3", "Bị chó cắn là phải đi tiêm phòng dại, làm lại lượt đó.", "Get bitten and you need a rabies shot, then try again." },
        { "guide.market.title", "CHỢ QUÊ", "THE MARKET" }, { "guide.market.1", "Bước lên tấm chiếu trước quầy để mở cửa hàng.", "Step on the mat in front of the stall to open the shop." }, { "guide.market.2", "Bán lúa, bắp cải, bí ngô và cá để lấy tiền.", "Sell rice, cabbage, pumpkins and fish for money." }, { "guide.market.3", "Mua dép, chuối để chống chó, mua hạt giống để trồng.", "Buy slippers and bananas for the dogs, and seeds to plant." },
        { "guide.farm.title", "RUỘNG NHÀ TÍ", "YOUR FARM" }, { "guide.farm.1", "Đứng cạnh ô đất, chọn hạt giống rồi bấm cái cuốc.", "Stand by a plot, pick a seed and tap the hoe." }, { "guide.farm.2", "Gieo xong thì bấm bình tưới, cây mới lớn.", "Then tap the watering can so it grows." }, { "guide.farm.3", "Cây chín thì bấm liềm để gặt. Chó không vào ruộng.", "When it is ripe, tap the sickle. Dogs stay out of the farm." },
        { "guide.fish.title", "BẾN CÂU CÁ", "FISHING DOCK" }, { "guide.fish.1", "Đi ra cuối bến gỗ, đứng vào vòng vàng.", "Walk to the end of the dock, into the golden ring." }, { "guide.fish.2", "Bấm nút Câu cá rồi ngồi chờ cá cắn câu.", "Tap Fish and wait for a bite." }, { "guide.fish.3", "Bấm Thu cần khi muốn đi tiếp. Cá đem ra chợ bán.", "Tap Reel in to leave. Sell your fish at the market." },
        { "guide.dog.title", "COI CHỪNG CHÓ DỮ", "BEWARE OF DOGS" }, { "guide.dog.1", "Nấp sau đống rơm, gốc cây thì chó không nhìn thấy.", "Hide behind haystacks and trees and they can't see you." }, { "guide.dog.2", "Đẩy nhẹ cần để đi rón rén: chó khó thấy, khó nghe hơn hẳn.", "Push the stick gently to tiptoe: far harder to see and hear." }, { "guide.dog.3", "Nghe tiếng gầm là nó sắp vồ: né sang ngang ngay!", "A growl means it will pounce: dodge sideways!" },
        { "guide.throw.title", "DÉP VÀ CHUỐI", "SLIPPERS, BANANAS" }, { "guide.throw.1", "Ném dép trúng chó thì nó choáng một lúc.", "Hit a dog with a slipper to stun it." }, { "guide.throw.2", "Thả vỏ chuối trên đường chạy, chó giẫm phải là trượt.", "Drop banana peels on your way and dogs will slip." }, { "guide.throw.3", "Ôm đồ thì chạy chậm hơn, nhớ chừa dép cho đường về!", "You run slower while carrying, so save some for the way out!" },
        { "card.market", "Chợ quê: mua và bán", "Market: buy and sell" }, { "card.farm", "Ruộng nhà Tí: trồng cây", "Your farm: grow crops" }, { "fish.wait1", "Đang chờ cá cắn câu", "Waiting for a bite" }, { "fish.wait2", "Suỵt, khẽ thôi kẻo cá chạy", "Shh, don't scare the fish" }, { "fish.wait3", "Phao đang nhấp nhô", "The float is bobbing" }, { "fish.bite", "Cá cắn câu rồi!", "Got a bite!" }, { "card.fish", "Ra cuối bến để câu cá", "Fish at the end of the dock" }, { "card.dog", "Sân ông Bảy: chó dữ!", "Mr. Bảy's yard: fierce dogs!" }, { "card.clinic", "Trạm xá", "Clinic" },
        { "sign.farm", "Ruộng", "Farm" }, { "sign.dog", "Ông Bảy", "Mr. Bảy" }, { "sign.market", "Chợ", "Market" }, { "sign.fish", "Bến câu", "Dock" },

        { "over.title", "BỊ CHÓ CẮN RỒI!", "YOU GOT BITTEN!" }, { "over.body", "Phải đi tiêm phòng dại ngay thôi. Món đồ lại bị chó tha về sân.", "Off to the clinic for a rabies shot. The dogs took the item back." }, { "over.body.empty", "Phải đi tiêm phòng dại ngay thôi. Khoẻ lại rồi mình thử lần nữa!", "Off to the clinic for a rabies shot. Then let's try again!" }, { "over.supply", "Cô y tá cho thêm dép, chuối để phòng thân", "The nurse gave you a few supplies" }, { "over.fee", "Tiền tiêm: {0}", "Vaccine: {0}" }, { "over.free", "Cô y tá tiêm miễn phí", "Free of charge" }, { "over.continue", "Làm lại", "Try again" },
        { "over.tip1", "Nhớ nhé: bị chó cắn thật thì rửa vết thương bằng xà phòng dưới vòi nước 15 phút, rồi đến cơ sở y tế ngay.", "Remember: for a real dog bite, wash the wound with soap under running water for 15 minutes, then see a doctor right away." }, { "over.tip2", "Nghe tiếng gầm thì né sang ngang, đừng cắm đầu chạy thẳng.", "When a dog growls, dodge sideways instead of running straight." }, { "over.tip3", "Chó nước rút vài giây là mệt. Chạy vòng quanh đống rơm để câu giờ.", "Dogs tire after a few seconds. Circle a haystack to buy time." }, { "over.tip4", "Thả vỏ chuối ngay lối ra trước khi vào lấy đồ.", "Drop a banana peel by the exit before you grab the item." },
        { "win.title", "XONG NHIỆM VỤ!", "MISSION DONE!" }, { "win.item", "Đã trả {0}", "Returned {0}" }, { "win.reward", "Phần thưởng", "Reward" }, { "win.progress", "Đồ đã trả: {0}/{1}", "Items returned: {0}/{1}" }, { "win.next", "Tiếp tục", "Continue" },
        { "end.title", "HỘI LÀNG", "THE FESTIVAL" }, { "end.text", "Từ hôm đó, cánh cổng nhà ông Bảy không bao giờ đóng nữa. Bảy chú chó đã tiêm phòng, đeo vòng cổ đỏ và trở thành bạn của cả làng.", "From that day on, Mr. Bảy's gate never closed again. All seven dogs are vaccinated, wear red collars and are friends with the whole village." }, { "end.continue", "Dạo chơi tiếp", "Keep playing" },
        { "begin.continue", "Chơi tiếp", "Continue" }, { "begin.new", "Chơi mới", "New game" }, { "begin.play", "Chơi", "Play" }, { "begin.sure", "Xoá, làm lại?", "Erase save?" }, { "begin.sub", "Bảy con chó nhà ông Bảy", "The seven dogs of Mr. Bảy" },
        { "load.title", "Đang mở cổng làng...", "Opening the village gate..." }, { "load.tip1", "Đẩy nhẹ cần để đi rón rén, chó thính tai mấy cũng khó nghe.", "Push the stick gently to tiptoe. Even sharp ears will miss you." }, { "load.tip2", "Nghe tiếng gầm là chó sắp vồ. Né sang ngang ngay!", "A growl means a dog is about to pounce. Dodge sideways!" }, { "load.tip3", "Chạy vào chợ, bến câu hay ruộng thì chó không dám theo.", "Dogs won't follow you into the market, the dock or the farm." }, { "load.tip4", "Con đầu đàn nhảy qua được dép, con đeo tai nghe nhảy qua được chuối.", "The leader jumps over slippers, the one with headphones jumps over bananas." }, { "load.tip5", "Trồng lúa lời nhất, bán một vụ là đủ tiền mua dép.", "Rice pays best. One harvest buys you a new slipper." }, { "load.tip6", "Chó nước rút vài giây là mệt. Vòng quanh đống rơm mà câu giờ.", "Dogs tire after a short sprint. Circle a haystack to buy time." }, { "load.tip7", "Nuôi chó nhớ tiêm phòng dại mỗi năm một lần nhé!", "If you have a dog, get its rabies vaccine every year!" },
    };

    /// rewrite = true: ghi đè cả chữ của cốt truyện đã có trong hai file ngôn ngữ (mất những câu đã sửa tay)
    public static void StLanguages(bool rewrite = false)
    {
        if (rewrite) StDropTexts("VietnameseSO", "EnglishSO");
        int n = ST_TEXT.GetLength(0); var vi = new string[n * 2]; var en = new string[n * 2];
        for (int i = 0; i < n; i++) { vi[i * 2] = en[i * 2] = ST_TEXT[i, 0]; vi[i * 2 + 1] = ST_TEXT[i, 1]; en[i * 2 + 1] = ST_TEXT[i, 2]; }
        Language("VietnameseSO", GameLanguage.Vietnamese, vi); Language("EnglishSO", GameLanguage.English, en);
    }

    private static void StDropTexts(params string[] assets)
    {
        var mine = new HashSet<string>(); for (int i = 0; i < ST_TEXT.GetLength(0); i++) mine.Add(ST_TEXT[i, 0]);
        foreach (var n in assets) { var a = AssetDatabase.LoadAssetAtPath<LanguageConfigSO>(LANG + n + ".asset"); if (a == null) continue; var so = new SerializedObject(a); var l = so.FindProperty("_LanguageDatas"); for (int k = l.arraySize - 1; k >= 0; k--) if (mine.Contains(l.GetArrayElementAtIndex(k).FindPropertyRelative("Key").stringValue)) l.DeleteArrayElementAtIndex(k); so.ApplyModifiedPropertiesWithoutUndo(); }
    }

    // ================================================================= font tiêu đề đủ chữ tiếng Việt
    private const string ST_FONT = "Assets/_Data/Sprites/UI/Landscape/Baloo2_Story SDF.asset";
    private const string ST_CHARS = "_ !\"%&'()+,-./0123456789:;?ABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz…ÀÁẢÃẠĂẰẮẲẴẶÂẦẤẨẪẬÈÉẺẼẸÊỀẾỂỄỆÌÍỈĨỊÒÓỎÕỌÔỒỐỔỖỘƠỜỚỞỠỢÙÚỦŨỤƯỪỨỬỮỰỲÝỶỸỴĐàáảãạăằắẳẵặâầấẩẫậèéẻẽẹêềếểễệìíỉĩịòóỏõọôồốổỗộơờớởỡợùúủũụưừứửữựỳýỷỹỵđ";

    /// Trỏ các hàm dựng chữ (Txt, Sign, Big...) sang font đủ chữ của bản này. Font cũ và chữ trong các scene cũ giữ nguyên.
    private static void StFonts()
    {
        _uiFont = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>("Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold SDF.asset"); _round = AssetDatabase.LoadAssetAtPath<Sprite>("Assets/_Data/Sprites/UI/Canvas/Seeds/UI_RoundRect.png");
        var a = AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(ST_FONT);
        if (a == null)
        {
            var ttf = AssetDatabase.LoadAssetAtPath<Font>("Assets/Baloo2_ExtraBold_Unity_Package/Fonts/Baloo2-ExtraBold.ttf"); a = TMP_FontAsset.CreateFontAsset(ttf, 64, 13, UnityEngine.TextCore.LowLevel.GlyphRenderMode.SDFAA, 2048, 1024, AtlasPopulationMode.Dynamic, false); a.TryAddCharacters(ST_CHARS, out string miss); if (!string.IsNullOrEmpty(miss)) Debug.LogError("[Story] font thieu chu: " + miss);
            a.atlasPopulationMode = AtlasPopulationMode.Static; AssetDatabase.CreateAsset(a, ST_FONT); a.atlasTexture.name = "Baloo2_Story Atlas"; AssetDatabase.AddObjectToAsset(a.atlasTexture, a); a.material.name = "Baloo2_Story Material"; AssetDatabase.AddObjectToAsset(a.material, a); a.fallbackFontAssetTable = new List<TMP_FontAsset> { _uiFont }; EditorUtility.SetDirty(a); AssetDatabase.SaveAssets();
        }
        _titleFont = a; _matTitle = TextMat("Text_Title_Story", Hex("6B2408"), .44f, .50f, true); _matButton = TextMat("Text_Button_Story", Hex("5A2A0A"), .28f, .28f, false);
    }

    // ================================================================= hình đại diện của ứng dụng và màn hình khởi động
    /// Chỉ đặt khi chưa có, để không đè lên hình bạn tự chọn.
    public static void StIcons()
    {
        Texture2D Tex(string n) { string p = ST_ART + n + ".png"; var im = (TextureImporter)AssetImporter.GetAtPath(p); if (im.textureType != TextureImporterType.Default || im.mipmapEnabled || im.textureCompression != TextureImporterCompression.Uncompressed) { im.textureType = TextureImporterType.Default; im.mipmapEnabled = false; im.npotScale = TextureImporterNPOTScale.None; im.alphaIsTransparency = true; im.textureCompression = TextureImporterCompression.Uncompressed; im.maxTextureSize = 1024; im.SaveAndReimport(); } return AssetDatabase.LoadAssetAtPath<Texture2D>(p); }
        Texture2D icon = Tex("App_Icon"), round = Tex("App_Icon_Round"), back = Tex("App_Icon_Adaptive"), front = Tex("App_Icon_Trong");
        var old = PlayerSettings.GetIconsForTargetGroup(BuildTargetGroup.Unknown); if (old.Length == 0 || old[0] == null) PlayerSettings.SetIconsForTargetGroup(BuildTargetGroup.Unknown, new[] { icon });
        foreach (var kind in PlayerSettings.GetSupportedIconKindsForPlatform(BuildTargetGroup.Android))
        {
            var icons = PlayerSettings.GetPlatformIcons(BuildTargetGroup.Android, kind); if (icons.Length == 0 || icons[0].GetTexture(0) != null) continue; string k = kind.ToString();
            foreach (var i in icons) if (k.StartsWith("Adaptive")) i.SetTextures(back, front); else i.SetTexture(k.StartsWith("Round") ? round : icon); PlayerSettings.SetPlatformIcons(BuildTargetGroup.Android, kind, icons);
        }
        var sl = PlayerSettings.SplashScreen.logos; if (sl.Length == 0 || sl.Length == 1 && sl[0].logo == StSpr("Logo")) { PlayerSettings.SplashScreen.logos = new[] { PlayerSettings.SplashScreenLogo.Create(2f, StSpr("Logo_VI")) }; PlayerSettings.SplashScreen.backgroundColor = Hex("FFF1D0"); PlayerSettings.SplashScreen.unityLogoStyle = PlayerSettings.SplashScreen.UnityLogoStyle.DarkOnLight; PlayerSettings.SplashScreen.drawMode = PlayerSettings.SplashScreen.DrawMode.UnityLogoBelow; }
    }

    // ================================================================= đồ nghề
    private static void StFolder(string path) { if (AssetDatabase.IsValidFolder(path)) return; string parent = Path.GetDirectoryName(path).Replace('\\', '/'); StFolder(parent); AssetDatabase.CreateFolder(parent, Path.GetFileName(path)); }

    // Gán thẳng danh sách lớp tự tạo (GuideArea, SoundZone, MissionLine...) vào trường [SerializeField]
    private static void StSet(UnityEngine.Object target, string field, object value)
    {
        for (var t = target.GetType(); t != null; t = t.BaseType) { var f = t.GetField(field, System.Reflection.BindingFlags.Instance | System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Public | System.Reflection.BindingFlags.DeclaredOnly); if (f == null) continue; f.SetValue(target, value); EditorUtility.SetDirty(target); return; }
        Debug.LogError("[Story] " + target.GetType().Name + " khong co " + field);
    }

    private static Image StPic(RectTransform t, string sprite, bool ray = false) { var i = Ensure<Image>(t.gameObject); i.enabled = true; i.sprite = StSpr(sprite); i.type = Image.Type.Simple; i.preserveAspect = false; i.color = Color.white; i.raycastTarget = ray; return i; }
    private static Image StIcon(Transform p, string name, string sprite, float x, float y, float w, float h) { var t = UChild(p, name); Place(t, .5f, .5f, .5f, .5f, x, y, w, h); var i = StPic(t, sprite); i.preserveAspect = true; return i; }

    /// Logo đổi theo ngôn ngữ: tiếng Việt "Chạy đi, Cậu Vàng kìa!", tiếng Anh "Dog Run".
    private static void StLogo(RectTransform t) { var i = StPic(t, "Logo_VI"); i.preserveAspect = true; Ref(Ensure<LocalizedImage>(t.gameObject), "_Image", i, "_Vietnamese", StSpr("Logo_VI"), "_English", StSpr("Logo")); }

    // ================================================================= màn loading
    public static void StLoadingPrefab()
    {
        StFonts(); StFolder("Assets/_Data/Resources/Prefab"); var go = new GameObject("UI_Loading", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster)) { layer = 5 };
        var cv = go.GetComponent<Canvas>(); cv.renderMode = RenderMode.ScreenSpaceOverlay; cv.sortingOrder = 5000; var sc = go.GetComponent<CanvasScaler>(); sc.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize; sc.referenceResolution = new Vector2(1920, 1080); sc.screenMatchMode = CanvasScaler.ScreenMatchMode.Expand;
        var block = UChild(go.transform, "Chan_Cham"); Full(block); UFlat(block, new Color(0, 0, 0, 0), true);
        var doors = UChild(go.transform, "Cong"); Full(doors); var dl = UChild(doors, "Canh_Trai"); Place(dl, .5f, .5f, 1f, .5f, 0, 0, 966, 1088); StPic(dl, "Door_Leaf"); var dr = UChild(doors, "Canh_Phai"); Place(dr, .5f, .5f, 0f, .5f, 0, 0, 966, 1088);
        var drp = UChild(dr, "Hinh"); Full(drp); drp.localScale = new Vector3(-1, 1, 1); StPic(drp, "Door_Leaf");

        var c = UChild(go.transform, "Noi_Dung"); Full(c); var g = Ensure<CanvasGroup>(c.gameObject); g.blocksRaycasts = false; var lg = UChild(c, "Logo"); Place(lg, .5f, .5f, .5f, .5f, 0, 190, 760, 760 * StSpr("Logo").rect.height / StSpr("Logo").rect.width); StLogo(lg);
        var box = UChild(c, "Khung"); Place(box, .5f, 0, .5f, .5f, 0, 226, 1240, 320); Sliced(box, "board", 1.5f, false); Ribbon(box, "Tieu_De", "ribbon_orange", 0, 152, 640, "Đang mở cổng làng...", "load.title");
        var bar = UChild(box, "Thanh"); Place(bar, .5f, .5f, .5f, .5f, 0, -16, 924, 40); Pill(bar, "slider_groove"); var area = UChild(bar, "Vung"); Place(area, 0, .5f, 0, .5f, 12, 0, 900, 26); var fill = UChild(area, "Day"); Place(fill, 0, .5f, 0, .5f, 0, 0, 0, 26); Pill(fill, "slider_fill");
        var run = UChild(area, "Nguoi_Chay"); Place(run, 0, .5f, .5f, .5f, 0, 0, 10, 10); var boy = UChild(run, "Be_Ti"); Place(boy, .5f, 0, .5f, 0, 30, 6, 106, 106); var bi = Ensure<Image>(boy.gameObject); bi.preserveAspect = true; bi.raycastTarget = false; StLoop(boy, SheetSprites("Assets/_Data/Sprites/4.Village_Asset_04/Player04/Player_04_Run.png"), .075f);
        string[] ds = { "leader", "listener" }; for (int i = 0; i < 2; i++) { var d = UChild(run, "Cho_" + i); Place(d, .5f, 0, .5f, 0, -92 - i * 122, 0, 158, 109); var di = Ensure<Image>(d.gameObject); di.preserveAspect = true; di.raycastTarget = false; var rs = new Sprite[8]; for (int k = 0; k < 8; k++) rs[k] = StSpr("load_" + ds[i] + "_" + k); StLoop(d, rs, .055f); }
        var tip = Txt(box, "Meo", "", 34, BROWN, 0, -88, 1080, 84); tip.enableAutoSizing = true; tip.fontSizeMax = 34; tip.fontSizeMin = 22; tip.alignment = TextAlignmentOptions.Center;

        var ls = go.AddComponent<UILoadingScreen>(); Ref(ls, "_DoorLeft", dl, "_DoorRight", dr, "_Content", g, "_Fill", fill, "_Runner", run, "_BarWidth", 900f, "_TextTip", tip);
        PrefabUtility.SaveAsPrefabAsset(go, ST_LOADING); UnityEngine.Object.DestroyImmediate(go);
    }

    private static void StLoop(RectTransform t, Sprite[] sprites, params float[] times)
    {
        t.GetComponent<Image>().sprite = sprites[0]; var l = Ensure<UISpriteLoop>(t.gameObject); StSet(l, "_Image", t.GetComponent<Image>()); StSet(l, "_Sprites", new List<Sprite>(sprites)); StSet(l, "_Times", new List<float>(times));
    }
}
#endif
