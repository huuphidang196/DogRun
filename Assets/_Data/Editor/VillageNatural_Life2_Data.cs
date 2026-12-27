// Đời sống trong làng, phần dữ liệu: nhập hình, tạo các SO (nhân vật, cá, thú rượt, món ăn, kỷ niệm, cửa hàng, sổ mùa, giá chợ, quảng cáo, mua hàng).
// Menu 28 chỉ tạo SO còn thiếu, số bạn đã chỉnh tay được giữ nguyên. Menu 39 ghi lại toàn bộ theo các bảng trong file này.
#if UNITY_EDITOR
#pragma warning disable 618
using System;
using System.Collections.Generic;
using System.IO;
using UnityEditor;
using UnityEngine;

public static partial class VillageNatural
{
    private const string LF_ART = "Assets/_Data/Sprites/9.Life/", LF_LAYOUT = "ArtSource/Life/layout.json", LF_SO = "Assets/_Data/Resources/SO/";
    private const string LF_MARKET = "Market/ItemExchange_Scene_AI_10/", LF_CROP = "Tilemap_Scene_AI_10/";
    private static bool _lfRewrite;

    [MenuItem("Tools/Village Natural/28. Doi song lang: hinh, chu, du lieu (chi them phan con thieu)")]
    public static void BuildLifeAssets() => LfBuildAssets(false);

    [MenuItem("Tools/Village Natural/39. Doi song lang: ghi lai toan bo so lieu (mat so da chinh tay)")]
    public static void ResetLifeAssets() { if (EditorUtility.DisplayDialog("Ghi lại số liệu", "Mọi SO của đời sống trong làng (nhiệm vụ, giá, cá, thú rượt...) sẽ về số gốc. Số bạn đã chỉnh tay sẽ mất.", "Ghi lại", "Thôi")) LfBuildAssets(true); }

    public static void LfBuildAssets(bool rewrite)
    {
        if (EditorApplication.isPlayingOrWillChangePlaymode) { Debug.LogWarning("[Life] Dang Play, khong dung."); return; }
        _lfRewrite = rewrite; _lfText.Clear();
        LfImportSprites(); LfActors(); LfArtBook(); LfChasers(); LfFishes(); LfItems(); LfMarket(); LfDishes(); LfShop(); LfMemories(); LfSeasonPass(); LfPlaces(); LfServices(); LfHolidays(); LfQuests(); LfLanguages(rewrite);
        AssetDatabase.SaveAssets(); Debug.Log("[Life] Xong phan du lieu.");
    }

    // ================================================================= hình
    private static Dictionary<string, Sprite> _lfSprites;
    public static void LfImportSprites()
    {
        var layout = JsonUtility.FromJson<StLayout>(File.ReadAllText(LF_LAYOUT)); AssetDatabase.Refresh();
        foreach (var s in layout.sheets)
        {
            // Tờ hình không đổi từ lần trước thì khỏi nhập lại cho nhanh
            string stamp = JsonUtility.ToJson(s) + new FileInfo(s.path).Length; string key = "LfSheet_" + Path.GetFileName(s.path); if (SessionState.GetString(key, "") == stamp) continue;
            SpriteMetaData[] meta = null;
            if (s.sprites.Count > 0) { meta = new SpriteMetaData[s.sprites.Count]; for (int i = 0; i < meta.Length; i++) { var q = s.sprites[i]; meta[i] = new SpriteMetaData { name = q.name, rect = new Rect(q.x, q.y, q.w, q.h), alignment = (int)SpriteAlignment.Custom, pivot = new Vector2(q.px, q.py) }; } }
            bool isBig = s.path.Contains("/Nen_") || s.path.Contains("Panel_"); ImportArtSprite(s.path, s.ppu, meta, true, 2048, isBig ? TextureImporterFormat.ASTC_6x6 : TextureImporterFormat.ASTC_5x5); if (meta != null) FixSpriteIds(s.path);
            SessionState.SetString(key, stamp);
        }
        _lfSprites = null; Debug.Log("[Life] Da nhap " + layout.sheets.Count + " to hinh.");
    }

    private static Sprite LfSpr(string name)
    {
        if (_lfSprites == null || _lfSprites.Count == 0 || _lfSprites.TryGetValue(name, out var s) && s == null)
        {
            _lfSprites = new Dictionary<string, Sprite>();
            foreach (var f in Directory.GetFiles(LF_ART, "*.png")) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/'))) if (o is Sprite q) _lfSprites[q.name] = q;
        }
        if (_lfSprites.TryGetValue(name, out var found) && found != null) return found;
        Debug.LogError("[Life] khong co hinh " + name); return null;
    }

    private static T Lf<T>(string path, Action<T> fill, bool always = false) where T : ScriptableObject
    {
        string p = LF_SO + path + ".asset"; StFolder(Path.GetDirectoryName(p).Replace('\\', '/')); var a = AssetDatabase.LoadAssetAtPath<T>(p); bool isNew = a == null;
        if (!isNew && !_lfRewrite && !always) return a; if (isNew) a = ScriptableObject.CreateInstance<T>(); a.name = Path.GetFileName(path); fill(a);
        if (isNew) AssetDatabase.CreateAsset(a, p); else EditorUtility.SetDirty(a); return a;
    }

    // ================================================================= người và con vật chạy theo khung hình
    private static void LfActors()
    {
        Sprite[] F(string n, string idx) { var l = new List<Sprite>(); foreach (var k in idx.Split(' ')) if (k != "") l.Add(LfSpr(n + "_" + k)); return l.ToArray(); }
        void A(string id, string idle, float idleRate, string move, float moveRate, float moveSpeed, string special, float specialRate, float shadow) => Lf<ActorSO>("Life/Actor/" + id, a =>
        {
            a.Id = id; a.Idle = F(id, idle); a.IdleRate = idleRate; a.Move = F(id, move); a.MoveRate = moveRate; a.MoveSpeed = moveSpeed; a.Special = F(id, special); a.SpecialRate = specialRate; a.Height = (a.Idle.Length > 0 ? a.Idle : a.Move)[0].bounds.size.y; a.Shadow = new Vector2(shadow, shadow * .3f); a.Animator = null;
        });

        A("ngong", "4", 1, "0 1 2 3 4 5", 14, 6.6f, "6 7", 5, 1.35f); A("ga_choi", "4", 1, "0 1 2 3 4 5", 15, 7.5f, "6 7", 5, 1.35f); A("trau", "0", 1, "1 2 3 4 5", 12, 9f, "6 7", 4, 2.9f);
        A("ga_mai", "1", 1, "0 1 2 3", 13, 5f, "", 5, .8f); A("vit", "2", 1, "0 1 2 3", 9, 3f, "", 5, .75f); A("nghe", "0 0 0 1", 1.4f, "2 0 3 0", 8, 3.6f, "1", 3, 1.5f);
        A("chon", "3", 1, "0 1 2", 11, 5f, "3", 3, 1.2f); A("cho_con", "1", 1, "2 3", 8, 3f, "0", 3, .75f); A("se", "0", 1, "2 3", 11, 5f, "1 0", 7, .5f);
        A("me", "0 1 0 1 2 0 3 3 0 1", 1.5f, "", 6, 2f, "5", 2, 1.25f); A("bo", "2 2 0 3 3 0 3 0", 1.8f, "", 6, 2f, "4", 2, 1.5f); A("co_giao", "0 1 0 1 2 0", 1.6f, "4 5 6 7", 7, 2.2f, "3", 2, 1.15f);
        A("lan", "0 0 0 6 6 0", 1.6f, "0 1 2 3 4 5", 11, 7f, "6 7", 3, 3.1f);
        A("xe_kem", "0", 1, "0 1 2 3 4 5", 11, 5.6f, "", 5, 2.3f); A("do_choi", "0 0 1 0 2 2 0 3 3", 1.5f, "", 6, 2f, "3", 2, 2.6f); A("ong_bay", "0 1 0 1 2 1 0 3", 1.5f, "4 5 6 7", 7.5f, 3.6f, "2", 2, 1.4f);
        foreach (var k in new[] { "teo", "na", "bom" }) A(k, "dung_0 dung_0 dung_0 dung_0 dung_0 dung_1 dung_1", 2.2f, "0 1 2 3", 11, 6.5f, "dung_2 dung_3", 3, 1.15f);     // riêng: 0 reo mừng, 1 ngồi ăn bánh

        // hai con dế: đứng, nhảy, xông tới, mệt lử
        foreach (var k in new[] { "de", "de_dich" }) A(k, "0", 1, "1 0", 6, 4f, "2 3", 3, .7f);
        // bảy con chó: dùng hoạt ảnh đang có
        foreach (DogType kind in Enum.GetValues(typeof(DogType)))
        {
            var c = AssetDatabase.LoadAssetAtPath<RuntimeAnimatorController>(DG_ANIM + "Dog_" + kind + "/Model_" + kind + ".controller"); if (c == null) continue; var first = StDogSprites(kind.ToString())["Idle_" + kind + "_00"];
            Lf<ActorSO>("Life/Actor/cho_" + kind, a => { a.Id = "cho_" + kind; a.Idle = new[] { first }; a.Move = a.Special = new Sprite[0]; a.MoveSpeed = 7.5f; a.Height = first.bounds.size.y; a.Shadow = new Vector2(1.5f, .5f); a.Animator = c; });
        }
    }

    // ================================================================= kho hình dùng lúc chạy
    // Hình to để làm nền trò chơi và khung giao diện thì cảnh giữ sẵn, không nằm trong kho này
    private static void LfArtBook() => Lf<LifeArtSO>("Life/LifeArt", a =>
    {
        a.Material = AssetDatabase.LoadAssetAtPath<Material>("Packages/com.unity.render-pipelines.universal/Runtime/Materials/Sprite-Unlit-Default.mat"); a.Shadow = Load<Sprite>("Objects/Shadow.png"); a.Glow = Load<Sprite>("Nature/Puff.png"); if (a.Glow == null) a.Glow = LfFindSprite("Puff"); a.Ring = StSpr("mark_ring"); a.Arrow = StSpr("mark_arrow");
        a.Sprites.Clear(); foreach (var f in Directory.GetFiles(LF_ART, "Life_*.png")) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(f.Replace('\\', '/'))) if (o is Sprite s && !s.name.StartsWith("nhay_") && !s.name.StartsWith("thu_mon") && !s.name.StartsWith("por_") && !s.name.StartsWith("bia_")) a.Sprites.Add(s);
        a.Actors.Clear(); foreach (var g in AssetDatabase.FindAssets("t:ActorSO", new[] { LF_SO + "Life/Actor" })) a.Actors.Add(AssetDatabase.LoadAssetAtPath<ActorSO>(AssetDatabase.GUIDToAssetPath(g)));
    }, true);

    private static Sprite LfFindSprite(string name) { foreach (var g in AssetDatabase.FindAssets(name + " t:Sprite", new[] { A4.TrimEnd('/') })) foreach (var o in AssetDatabase.LoadAllAssetsAtPath(AssetDatabase.GUIDToAssetPath(g))) if (o is Sprite s && s.name == name) return s; Debug.LogError("[Life] khong thay sprite " + name); return null; }

    // ================================================================= kẻ rượt mới
    private static void LfChasers()
    {
        ActorSO Act(string id) => AssetDatabase.LoadAssetAtPath<ActorSO>(LF_SO + "Life/Actor/" + id + ".asset");
        Lf<ChaserSO>("Life/Chaser/ngong", c => { c.Id = "ngong"; c.Kind = ChaserKind.Goose; c.Actor = Act("ngong"); c.WalkSpeed = 1.2f; c.RunSpeed = 6.5f; c.SightRange = 5.5f; c.CatchRange = 1f; c.GiveUpRange = 27f; c.IsSlipperWorks = false; c.CatchKey = "quest.fail.ngong"; c.LoseMoney = 10; c.SlowFactor = .6f; c.SlowTime = 1.2f; c.Voice = SoundId.GOOSE; });
        Lf<ChaserSO>("Life/Chaser/ga_choi", c => { c.Id = "ga_choi"; c.Kind = ChaserKind.Cock; c.Actor = Act("ga_choi"); c.WalkSpeed = 1.3f; c.RunSpeed = 8.4f; c.SightRange = 6f; c.CatchRange = 1.05f; c.GiveUpRange = 24f; c.BurstTime = 2.1f; c.RestTime = 1.8f; c.IsSlipperWorks = true; c.StunTime = 2.5f; c.CatchKey = "quest.fail.ga_choi"; c.LoseMoney = 10; c.SlowFactor = .55f; c.SlowTime = 1.2f; c.Voice = SoundId.COCK; });
        Lf<ChaserSO>("Life/Chaser/trau", c => { c.Id = "trau"; c.Kind = ChaserKind.Buffalo; c.Actor = Act("trau"); c.WalkSpeed = .9f; c.RunSpeed = 4.2f; c.SightRange = 7.5f; c.CatchRange = 1.35f; c.GiveUpRange = 28f; c.ChargeWindup = .85f; c.ChargeSpeed = 12.5f; c.ChargeDistance = 15f; c.DizzyTime = 2.8f; c.IsSlipperWorks = false; c.CatchKey = "quest.fail.trau"; c.LoseMoney = 15; c.SlowFactor = .5f; c.SlowTime = 1.6f; c.Voice = SoundId.BUFFALO; });
        Lf<ChaserSO>("Life/Chaser/ong", c => { c.Id = "ong"; c.Kind = ChaserKind.Bee; c.Actor = null; c.WalkSpeed = 1f; c.RunSpeed = 7f; c.SightRange = 4.5f; c.CatchRange = .85f; c.GiveUpRange = 80f; c.IsSlipperWorks = false; c.CatchKey = "quest.fail.ong"; c.LoseMoney = 5; c.SlowFactor = .62f; c.SlowTime = 1.4f; c.Voice = SoundId.BEE; });
    }

    // ================================================================= mười loài cá
    private static void LfFishes()
    {
        var all = new List<FishSO>();
        void F(string id, string icon, FishGroup g, int min, int max, float weight, float from, float to, float strength) => all.Add(Lf<FishSO>("Life/Fish/" + id, f => { f.Id = id; f.NameKey = "fish." + id; f.Icon = LfSpr(icon); f.Group = g; f.Count = new Vector2Int(min, max); f.Weight = weight; f.Hours = new Vector2(from, to); f.Strength = strength; f.MemoryId = "mem_fish_" + id; }));
        F("ro", "ca_ro", FishGroup.Small, 1, 5, 1.2f, 0, 0, 1); F("diec", "ca_diec", FishGroup.Small, 1, 4, 1f, 0, 0, 1); F("longtong", "ca_long_tong", FishGroup.Small, 2, 5, 1f, 5, 18, 1); F("chach", "ca_chach", FishGroup.Small, 1, 3, .8f, 0, 0, 1);
        F("chep", "ca_chep", FishGroup.Big, 1, 1, 1.2f, 0, 0, 1f); F("loc", "ca_loc", FishGroup.Big, 1, 1, .9f, 0, 0, 1.15f); F("tre", "ca_tre", FishGroup.Big, 1, 1, .9f, 16, 8, 1.05f);
        F("chepvang", "ca_chep_vang", FishGroup.Rare, 1, 1, 1f, 0, 0, 1.2f); F("co", "ca_co", FishGroup.Rare, 1, 1, 1f, 5, 18, .8f); F("luon", "luon", FishGroup.Rare, 1, 1, 2f, 18, 5, 1.1f);
        Lf<FishingGameSO>("Life/FishingGame", g => { g.Fishes = all; });
    }

    // ================================================================= món đồ mới trong túi, giá chợ mới
    private static readonly Dictionary<ItemType, string> LF_ICONS = new Dictionary<ItemType, string> { { ItemType.SuperFishingBait, "ic_bait" }, { ItemType.AdvancedFishingRod, "ic_superrod" }, { ItemType.BigFish, "ca_chep" }, { ItemType.Bone, "ic_xuong" }, { ItemType.RattleDrum, "ic_trong_boi" } };
    private static ItemDefinition LfItem(ItemType t) { foreach (var g in AssetDatabase.FindAssets("t:ItemDefinition", new[] { LF_SO + "Item" })) { var d = AssetDatabase.LoadAssetAtPath<ItemDefinition>(AssetDatabase.GUIDToAssetPath(g)); if (d != null && d.ItemType == t) return d; } return null; }
    private static Sprite LfItemIcon(ItemType t) => LF_ICONS.TryGetValue(t, out var n) ? n == "ic_bait" || n == "ic_superrod" ? UI(n) : LfSpr(n) : AssetDatabase.LoadAssetAtPath<ItemIconSetSO>(LF_SO + "UI/ItemIconSet_Landscape.asset").Get(t, null);

    private static void LfItems()
    {
        int n = 11; foreach (var t in new[] { ItemType.SuperFishingBait, ItemType.AdvancedFishingRod, ItemType.BigFish, ItemType.Bone, ItemType.RattleDrum })
        {
            string p = "Item/" + n++ + "." + t; if (LfItem(t) == null || _lfRewrite) Lf<ItemDefinition>(p, d => { d.ItemType = t; d.Icon = LfItemIcon(t); d.Throwable = t == ItemType.Bone || t == ItemType.RattleDrum; });
        }
        // bộ hình của giao diện màn ngang cũng cần biết các món mới
        var set = IconSet(); foreach (var t in LF_ICONS.Keys) { set.Icons.RemoveAll(x => x.Type == t); set.Icons.Add(new ItemIconSetSO.ItemIcon { Type = t, Icon = LfItemIcon(t) }); } EditorUtility.SetDirty(set);
    }

    // Bản sao riêng của cảnh mới: Scene_AI_9 trở về trước vẫn dùng giá cũ
    private static void LfMarket()
    {
        void X(int no, string name, ItemType t, string vi, string en, int buy, int sell, string note, int max = 0) => Lf<ItemExchangeDataSO>(LF_MARKET + no + "." + name, x => Ref(x, "_ItemType", (int)t, "_Icon", LfItemIcon(t), "_ItemName_Vie", vi, "_ItemName_Eng", en, "_BuyPrice", buy, "_SellPrice", sell, "_CanBuy", buy > 0, "_CanSell", sell > 0, "_MaxOwn", max, "_NoteKey", note));
        X(1, "Rice", ItemType.HarvestedRice, "Lúa", "Rice", 0, 12, "note.crop"); X(2, "Cabbage", ItemType.HarvestedCabbage, "Bắp cải", "Cabbage", 0, 20, "note.crop"); X(3, "Pumpkin", ItemType.HarvestedPumpkin, "Bí ngô", "Pumpkin", 0, 18, "note.crop"); X(4, "Fish", ItemType.Fish, "Cá nhỏ", "Small fish", 0, 8, "note.crop"); X(5, "BigFish", ItemType.BigFish, "Cá to", "Big fish", 0, 60, "note.crop");
        X(6, "Slipper", ItemType.Slipper, "Dép", "Slipper", 40, 0, "note.slipper"); X(7, "Banana", ItemType.Banana, "Chuối", "Banana", 30, 0, "note.banana"); X(8, "Bone", ItemType.Bone, "Khúc xương", "Bone", 35, 0, "note.bone"); X(9, "RattleDrum", ItemType.RattleDrum, "Trống bỏi", "Rattle drum", 45, 0, "note.drum");
        X(10, "RiceSeed", ItemType.RiceSeeds, "Hạt lúa", "Rice Seeds", 10, 0, "note.seed"); X(11, "CabbageSeed", ItemType.CabbageSeeds, "Hạt bắp cải", "Cabbage Seeds", 15, 0, "note.seed"); X(12, "PumpkinSeed", ItemType.PumpkinSeeds, "Hạt bí ngô", "Pumpkin Seeds", 20, 0, "note.seed"); X(13, "Water", ItemType.WaterBottle, "Bình tưới nước", "Watering Can", 5, 0, "note.water");
        X(14, "Bait", ItemType.SuperFishingBait, "Mồi câu siêu đỉnh", "Super Bait", 40, 0, "note.bait"); X(15, "Rod", ItemType.AdvancedFishingRod, "Cần câu siêu cấp", "Super Rod", 3000, 0, "note.rod", 1);

        // Cây lớn chậm lại: GrowTime là thời gian của mỗi giai đoạn, từ lúc tưới tới lúc chín có hai giai đoạn
        void C(string file, float grow, int min, int max) => Lf<CropDefinitionSO>(LF_CROP + file, c => { var old = AssetDatabase.LoadAssetAtPath<CropDefinitionSO>(LF_SO + "Tilemap/" + file + ".asset"); EditorUtility.CopySerialized(old, c); c.name = file; c.GrowTime = grow; c.MinHarvestAmount = min; c.MaxHarvestAmount = max; });
        C("Rice_PlantSo", 150f, 6, 9); C("Cabbage_PlantSo", 100f, 3, 4); C("Pumpkin_PlantSo", 120f, 4, 6);
    }

    // ================================================================= món mẹ nấu
    private static void LfDishes()
    {
        void D(int order, string id, string icon, ItemType need, int count, int price, string require) => Lf<DishSO>("Life/Dish/" + id, d => { d.Id = id; d.Order = order; d.NameKey = "dish." + id; d.Icon = LfSpr(icon); d.Ingredient = need; d.IngredientCount = count; d.Price = price; d.RequireId = require; });
        D(1, "chao_ca", "mon_chao_ca", ItemType.Fish, 1, 20, ""); D(2, "com_rang", "mon_com_rang", ItemType.HarvestedCabbage, 1, 24, ""); D(3, "canh_bi", "mon_canh_bi", ItemType.HarvestedPumpkin, 1, 26, "eat_pot"); D(4, "che_bi", "mon_che_bi", ItemType.HarvestedPumpkin, 1, 28, "eat_pot");
    }

    // ================================================================= cửa hàng của bác bán đồ chơi
    private const string LF_ONLY_GIFT = "so_mua";      // không bao giờ là mùa nào cả: chỉ hiện khi đã được tặng
    private static void LfShop()
    {
        void I(ShopTab tab, int order, string id, Sprite icon, string vi, string en, string noteVi, string noteEn, int coin, int vnd, string require = "", string season = "", params string[] includes) => Lf<ShopItemSO>("Shop/" + tab + "_" + order.ToString("00") + "_" + id, s =>
        {
            s.Id = id; s.Tab = tab; s.Order = order; s.Icon = icon; s.TitleKey = LfKey("item." + id, vi, en); s.NoteKey = LfKey("item." + id + ".note", noteVi, noteEn); s.CoinPrice = coin; s.VndPrice = vnd; s.ProductId = vnd > 0 ? id : ""; s.RequireId = require; s.Season = season; s.Includes = includes;
        });
        var boy = LfBoy();

        I(ShopTab.Book, 1, "book2", LfSpr("bia_trung_thu"), "Quyển Trung thu", "Moon festival book", "Dán thêm 16 kỷ niệm", "Room for 16 more memories", 12000, 19000); I(ShopTab.Book, 2, "book3", LfSpr("bia_tet"), "Quyển Tết", "New Year book", "Dán thêm 16 kỷ niệm", "Room for 16 more memories", 12000, 19000, "book2"); I(ShopTab.Book, 3, "book4", LfSpr("bia_cho"), "Quyển bảy con chó", "Seven dogs book", "Dán thêm 16 kỷ niệm", "Room for 16 more memories", 12000, 19000, "book3");

        I(ShopTab.Eatery, 1, "eat_bundle", LfSpr("quan_tu"), "Cả bộ nâng cấp", "Full upgrade set", "Hai bàn, nồi to, quạt, tủ kính, tivi", "Two tables, big pot, fan, glass case, TV", 0, 29000, "", "", "eat_table3", "eat_table4", "eat_pot", "eat_fan", "eat_cabinet", "eat_tv");
        I(ShopTab.Eatery, 2, "eat_table3", LfSpr("quan_ban"), "Bàn thứ ba", "Third table", "Thêm hai chỗ ngồi", "Two more seats", 2500, 0); I(ShopTab.Eatery, 3, "eat_table4", LfSpr("quan_ban"), "Bàn thứ tư", "Fourth table", "Thêm hai chỗ ngồi", "Two more seats", 3000, 0, "eat_table3"); I(ShopTab.Eatery, 4, "eat_pot", LfSpr("quan_noi"), "Nồi to", "Big pot", "Nấu thêm canh bí và chè bí đỏ", "Adds pumpkin soup and sweet soup", 4000, 0); I(ShopTab.Eatery, 5, "eat_fan", LfSpr("quan_quat"), "Quạt máy", "Electric fan", "Khách mát nên chờ lâu hơn", "Cool customers wait longer", 2500, 0); I(ShopTab.Eatery, 6, "eat_cabinet", LfSpr("quan_tu"), "Tủ kính", "Glass case", "Khách trả thêm một phần mười", "Customers pay 10% more", 2500, 0); I(ShopTab.Eatery, 7, "eat_tv", LfSpr("quan_tivi"), "Tivi", "Television", "Khách trả thêm 15 phần trăm", "Customers pay 15% more", 3500, 0);

        void Y(int o, string id, string vi, string en, string nv, string ne, int coin, int vnd) => I(ShopTab.Yard, o, id, LfSpr(id), vi, en, nv, ne, coin, vnd);
        Y(1, "san_xich_du", "Xích đu", "Swing", "Treo ngay góc sân nhà", "Right in the corner of the yard", 24000, 39000); Y(2, "san_be_ca", "Bể cá", "Fish pond", "Nuôi mấy con cá câu được", "A home for the fish you catch", 18000, 29000); Y(3, "san_chuong_ga", "Chuồng gà", "Hen house", "Sáng nào cũng có trứng", "Fresh eggs every morning", 18000, 29000); Y(4, "san_gian_bau", "Giàn bầu", "Gourd trellis", "Mát rượi cả buổi trưa", "Cool shade all noon", 18000, 29000);
        Y(5, "san_nha_cho", "Nhà cho chó", "Dog house", "Để dành cho con đi cùng", "For your dog companion", 12000, 19000); Y(6, "san_ghe_tre", "Chõng tre", "Bamboo bench", "Nằm ngắm sao thì nhất", "Best spot for stargazing", 12000, 19000); Y(7, "san_bap_benh", "Bập bênh", "Seesaw", "Chơi với bé Na", "Play with little Na", 12000, 19000); Y(8, "san_den_sao", "Cây đèn ông sao", "Star lantern pole", "Tối nào cũng sáng", "Glows every evening", 12000, 19000); Y(9, "san_chuong_gio", "Chuông gió", "Wind chimes", "Gió qua là leng keng", "Tinkles in the breeze", 12000, 19000); I(ShopTab.Yard, 10, "san_cot_den", LfSpr("quan_den"), "Cột đèn lồng", "Lantern post", "Quà riêng của Sổ mùa", "Season book exclusive", 0, 0, "", LF_ONLY_GIFT);

        void O(int o, string id, string vi, string en, string nv, string ne, int coin, int vnd, string season = "") => I(ShopTab.Outfit, o, id, boy, vi, en, nv, ne, coin, vnd, "", season);
        O(1, "ao_xanh", "Áo xanh trời", "Sky blue shirt", "Mát như buổi sáng", "Fresh as morning", 12000, 19000); O(2, "ao_tim", "Áo tím hoa sim", "Violet shirt", "Màu đồi sim ngày hè", "The colour of summer hills", 12000, 19000); O(3, "ao_ba_ba", "Áo bà ba nâu", "Brown ba ba", "Y như ông Bảy hồi trẻ", "Just like young Mr. Bảy", 15000, 24000); O(4, "ao_cham", "Áo chấm bi vàng", "Yellow dots", "Nhìn từ xa đã thấy", "Seen from far away", 15000, 24000); O(5, "ao_doi", "Áo đội bóng làng", "Village team kit", "Áo trắng quần đỏ ra sân", "White shirt, red shorts", 18000, 29000); O(6, "ao_mua", "Áo mùa vàng", "Golden harvest", "Quà riêng của Sổ mùa", "Season book exclusive", 0, 0, LF_ONLY_GIFT); O(7, "ao_tet", "Áo Tết mẹ may", "Mom's Tết shirt", "Mẹ thức cả đêm khâu từng nút", "Mom sewed every button by night", 0, 0, LF_ONLY_GIFT);

        void S(int o, string id, string vi, string en, string nv, string ne, int coin, int vnd, string season = "") => I(ShopTab.Slipper, o, id, LfSpr(id), vi, en, nv, ne, coin, vnd, "", season);
        S(1, "dep_to_ong", "Dép tổ ong", "Honeycomb slipper", "Nhà nào cũng có một đôi", "Every home has a pair", 12000, 19000); S(2, "dep_lao", "Dép lào", "Flip-flop", "Ném bay vèo vèo", "Flies like the wind", 12000, 19000); S(3, "dep_nhua", "Dép nhựa", "Jelly sandal", "Đi học mưa cũng chẳng lo", "Made for rainy school days", 12000, 19000); S(4, "guoc_moc", "Guốc mộc", "Wooden clog", "Lóc cóc cả xóm nghe", "Clip-clop down the lane", 15000, 24000); S(5, "dep_rau", "Dép râu", "Tyre sandal", "Đi mãi không mòn", "Never wears out", 15000, 24000); S(6, "dep_ech", "Dép ếch xanh", "Froggy slipper", "Kêu ộp một cái khi trúng", "Ribbit!", 18000, 29000); S(7, "dep_sao", "Dép đèn sao", "Star slipper", "Quà riêng của Sổ mùa", "Season book exclusive", 0, 0, LF_ONLY_GIFT); S(8, "dep_tet", "Dép gấm Tết", "Brocade slipper", "Nằm trong Bộ đồ Tết", "Part of the New Year set", 0, 0, LF_ONLY_GIFT);

        I(ShopTab.Fishing, 1, "fish_pack", LfSpr("ic_xo_ca"), "Gói câu cá", "Fishing pack", "Cần câu siêu cấp, nón câu, xô cá", "Super rod, angler hat, fish bucket", 0, 12000, "", "", "super_rod", "fish_set"); I(ShopTab.Fishing, 2, "fish_set", boy, "Nón câu và xô cá", "Angler hat and bucket", "Nón xanh rêu, xô cá để cạnh bến", "Olive hat, bucket by the dock", 4500, 0);

        I(ShopTab.Festival, 1, "tet_set", LfSpr("tet_dao"), "Bộ đồ Tết", "New Year set", "Áo gấm, dép gấm, sân nhà đầy hoa đào", "Brocade outfit, slippers and a yard full of blossom", 0, 29000, "", "tet", "dep_tet"); I(ShopTab.Festival, 2, "trungthu_set", LfSpr("tt_trang"), "Bộ đồ Trung thu", "Moon festival set", "Áo đêm rằm, cổng đèn sao ở sân nhà", "Full moon outfit and a star lantern gate", 0, 29000, "", "trungthu");

        I(ShopTab.Special, 1, "season_pass", LfSpr("the_sao"), "Sổ mùa", "Season book", "Thêm một dãy quà, dùng trọn ba tháng", "An extra row of gifts for three months", 0, 59000); I(ShopTab.Special, 2, "no_ads", LfSpr("ic_tat_qc"), "Tắt quảng cáo tự hiện", "No pop-up ads", "Quảng cáo đổi quà vẫn còn, muốn thì mới xem", "Reward ads stay, only if you want them", 0, 49000);
    }

    // Hình Tí đứng để thử áo trong cửa hàng
    private static Sprite LfBoy() => SheetSprites("Assets/_Data/Sprites/4.Village_Asset_04/Player04/Player_04_Idle.png")[0];

    // ================================================================= kỷ niệm
    private static int _lfMemory;
    private static void LfMem(string id, Sprite icon, string vi, string en, string textVi, string textEn, string hintVi, string hintEn)
    {
        int order = ++_lfMemory; Lf<MemorySO>("Life/Memory/" + order.ToString("00") + "_" + id, m => { m.Id = id; m.Order = order; m.Icon = icon; m.TitleKey = LfKey(id, vi, en); m.TextKey = LfKey(id + ".text", textVi, textEn); m.HintKey = LfKey(id + ".hint", hintVi, hintEn); });
    }

    private static void LfMemories()
    {
        _lfMemory = 0; Sprite L(string n) => LfSpr(n);
        const string SV = "Làm tiếp chuyện trả đồ cho làng", SE = "Keep returning the village's things", CV = "Làm tiếp chuyện Chờ bố về, bắt đầu từ quán của mẹ", CE = "Continue Waiting for Dad, start at Mom's eatery", DV = "Hết truyện, vào sân ông Bảy nghe chuyện từng con", DE = "After the story, hear each dog's tale in Mr. Bảy's yard", BV = "Có việc này trên bảng tin dưới gốc đa", BE = "Look for this job on the board under the banyan", FV = "Câu ở bến phía đông", FE = "Fish at the east dock", EV = "Dạo trong làng, thế nào cũng gặp", EE = "Wander the village and it will happen";

        LfMem("mem_ball", StSpr("it_ball"), "Quả bóng của Tèo", "Tèo's ball", "Lần đầu chui vào sân bảy con chó, tim đập to hơn cả tiếng sủa.", "My first time in the yard. My heart beat louder than the barking.", SV, SE); LfMem("mem_kite", StSpr("it_kite"), "Con diều của bé Na", "Na's kite", "Rách một góc, dán lại bằng hồ nấu từ cơm nguội.", "Torn at the corner, glued with leftover rice.", SV, SE); LfMem("mem_flute", StSpr("it_flute"), "Cây sáo của Bờm", "Bờm's flute", "Thổi lên một tiếng, cả đàn trâu quay đầu lại.", "One note and the whole herd turns around.", SV, SE); LfMem("mem_rod", StSpr("it_rod"), "Cần câu của chú Tư", "Uncle Tư's rod", "Cần cong mà tay người câu thì vững.", "The rod bends, the hand stays steady.", SV, SE);
        LfMem("mem_flag", StSpr("it_flag"), "Lá cờ hiệu", "The signal flag", "Phất một cái, đoàn tàu dài ngoằng chịu dừng.", "One wave and the long train stops.", SV, SE); LfMem("mem_king", StSpr("it_king"), "Quân cờ Vua", "The chess king", "Ông Bảy lau bóng đến soi được mặt.", "Polished until you could see your face in it.", SV, SE); LfMem("mem_drum", StSpr("it_drum"), "Dùi trống đình", "The drumsticks", "Tùng! Cả làng biết là hội mở rồi.", "Boom! Everyone knew the festival had begun.", SV, SE);

        LfMem("mem_ch1", L("ic_thu"), "Lá thư đầu tiên", "The first letter", "Dính một dấu chân chó, đọc vẫn rõ từng chữ.", "One paw print on it, every word still clear.", CV, CE); LfMem("mem_ch2", L("kn_bi_ve"), "Trưa trốn ngủ", "The skipped nap", "Trong túi lúc nào cũng có ba viên bi và một lời nói dối nho nhỏ.", "Three marbles in my pocket and one small fib.", CV, CE); LfMem("mem_ch3", L("ic_hanh"), "Bó hành chạy đua", "The racing onions", "Về tới nơi, hành còn tươi mà người thì héo.", "The onions were fresh. I wasn't.", CV, CE); LfMem("mem_ch4", L("mon_chao_ca"), "Tô cháo ra ga", "Porridge to the station", "Hai tay bưng cháo, hai chân chạy chó.", "Porridge in my hands, dogs at my heels.", CV, CE); LfMem("mem_ch5", L("ic_bai_kiem_tra"), "Ba điểm", "Three out of ten", "Nói thật với mẹ xong, tự nhiên nhẹ cả người.", "Once I told Mom the truth, I felt so light.", CV, CE);
        LfMem("mem_ch6", L("ic_den_dau"), "Đêm cúp điện", "The blackout", "Bảy ngọn đèn dầu, cả xóm lại ra ngồi kể chuyện.", "Seven oil lamps and everyone came out to tell stories.", CV, CE); LfMem("mem_ch7", L("ic_dai"), "Cái đài của bố", "Dad's radio", "Vỗ hai cái vào hông là nó lại nói.", "Two taps on the side and it talks again.", CV, CE); LfMem("mem_ch8", L("ca_chep"), "Con cá để phần bố", "A fish for Dad", "Khúc giữa mẹ cất riêng, không ai được đụng vào.", "Mom kept the best piece. Nobody touches it.", CV, CE); LfMem("mem_ch9", L("ic_mam_co"), "Đám giỗ nhà bà Tám", "The feast at Granny Tám's", "Tám mâm cỗ, ba con chó, một đứa ướt đẫm mồ hôi.", "Eight trays, three dogs, one very sweaty boy.", CV, CE); LfMem("mem_ch10", L("kn_anh_gia_dinh"), "Cả nhà mình", "Our family", "Tấm ảnh chụp ngay tối bố về.", "Taken the very night Dad came home.", CV, CE);

        LfMem("mem_dog_leader", L("ic_vong_gai"), "Chiếc vòng gai", "The spiked collar", "Con đầu đàn đeo lại vòng, đi thẳng lưng hẳn.", "With its collar back, the leader walks tall.", DV, DE); LfMem("mem_dog_listener", L("cho_con_0"), "Bầy chó con", "The lost puppies", "Nó nghe thấy tiếng khóc mà cả làng không ai nghe.", "It heard a cry no one else could hear.", DV, DE); LfMem("mem_dog_tracker", L("kn_dep_cu"), "Đôi dép trước hiên", "Shoes on the porch", "Nhà cũ không còn ai, đôi dép vẫn đợi.", "The old house is empty, the shoes still wait.", DV, DE); LfMem("mem_dog_alarm", L("chon_3"), "Kẻ trộm gà", "The hen thief", "Đứng thẳng lưng, mặt tỉnh bơ, mồm còn dính lông.", "Standing tall, innocent face, feathers on its lips.", DV, DE); LfMem("mem_dog_sleeper", L("kn_trang"), "Đêm nào cũng thức", "Awake every night", "Ngủ ngày là vì đêm phải canh thanh chắn tàu.", "It sleeps by day because it guards the crossing by night.", DV, DE); LfMem("mem_dog_patrol", L("ic_den_long"), "Một vòng quanh làng", "Round the village", "Ngọn đèn của ông Bảy đi tới đâu, chó im tới đó.", "Where Mr. Bảy's lamp goes, the dogs fall quiet.", DV, DE); LfMem("mem_dog_clever", L("ic_bay"), "Cái bẫy ở quán mẹ", "The trap at Mom's", "Bánh mất ba hôm, thủ phạm có đuôi.", "Three days of missing cakes. The culprit has a tail.", DV, DE);

        LfMem("mem_job_tyre", L("lop_lan"), "Chiếc lốp xe", "The old tyre", "Không cần xe, chỉ cần lốp với cái que.", "Who needs a bike when you have a tyre?", BV, BE); LfMem("mem_job_cricket", L("ic_de"), "Con dế trong bao diêm", "Cricket in a matchbox", "Đêm nằm nghe nó gáy, nhớ mãi.", "I still remember its song at night.", BV, BE); LfMem("mem_job_candy", L("ic_keo_keo"), "Kẹo kéo", "Pulled candy", "Đổi bằng lon với lông vịt, ngọt dính răng.", "Paid for with cans and feathers.", BV, BE); LfMem("mem_job_shuttle", L("ic_qua_cau"), "Quả cầu trên mái đình", "Shuttlecock on the roof", "Mái đình giữ nhiều đồ chơi hơn cả cửa hàng.", "That roof holds more toys than a shop.", BV, BE); LfMem("mem_job_worm", L("ic_giun"), "Lon giun", "A can of worms", "Đào chỗ đất ẩm, càng mềm càng nhiều.", "The softer the soil, the better.", BV, BE); LfMem("mem_job_water", L("ic_xo_nuoc"), "Gánh nước giếng", "Water from the well", "Đi chậm mà đầy còn hơn chạy nhanh mà vơi.", "Slow and full beats fast and empty.", BV, BE); LfMem("mem_job_calf", L("ic_mo_trau"), "Cái mõ của con nghé", "The calf's bell", "Lốc cốc một tiếng là biết nó ở đâu.", "One clonk tells you where it is.", BV, BE);
        LfMem("mem_job_school", L("ic_cap_sach"), "Dắt em đi học", "Walk to school", "Đi chậm lại một chút, con đường dài thêm một chút.", "Walk a little slower and the road lasts longer.", BV, BE); LfMem("mem_job_birds", L("kn_bu_nhin"), "Người rơm", "The scarecrow", "Đứng giữa nắng cả ngày mà vẫn cười.", "All day in the sun and still smiling.", BV, BE); LfMem("mem_job_race", L("ic_cup"), "Nhất làng", "First in the village", "Cúp làm từ hộp sữa mà quý hơn vàng.", "Made from a milk tin, worth more than gold.", BV, BE); LfMem("mem_job_fish", L("ic_moi"), "Thi câu với chú Tư", "Fishing contest", "Chú Tư thua mà cười to nhất bến.", "Uncle Tư lost and laughed the loudest.", BV, BE); LfMem("mem_fest_market", L("ic_banh_chung"), "Phiên chợ Tết", "The New Year market", "Bán hết gánh rau, mẹ mua cho cái bánh chưng.", "We sold everything and Mom bought a rice cake.", "Có việc này trên bảng tin mấy ngày sắm Tết", "On the board in the days before Tết"); LfMem("mem_fest_movie", L("kn_phim_bai"), "Phim bãi", "The outdoor movie", "Chiếc dép giữ chỗ, cả xóm ngồi chung một tấm màn.", "A slipper saves your seat, one screen for everyone.", BV, BE);

        void Fish(string id, string icon, string vi, string en, string tv, string te, string hv = FV, string he = FE) => LfMem("mem_fish_" + id, L(icon), vi, en, tv, te, hv, he);
        Fish("ro", "ca_ro", "Cá rô", "Climbing perch", "Vây nhọn hoắt, bắt không khéo là chảy máu tay.", "Those fins will prick you."); Fish("diec", "ca_diec", "Cá diếc", "Crucian carp", "Kho với gừng, thơm tới đầu ngõ.", "Braised with ginger, you smell it from the lane."); Fish("longtong", "ca_long_tong", "Cá lòng tong", "Rasbora", "Bé tí mà nhanh như chớp.", "Tiny and quick as lightning."); Fish("chach", "ca_chach", "Cá chạch", "Loach", "Trơn tuột, nắm đằng nào cũng trượt.", "However you hold it, it slips."); Fish("chep", "ca_chep", "Cá chép", "Carp", "Nghe kể nó vượt vũ môn hoá rồng.", "They say it leaps the gate and becomes a dragon."); Fish("loc", "ca_loc", "Cá lóc", "Snakehead", "Nướng rơm là đúng vị nhất.", "Best grilled in burning straw."); Fish("tre", "ca_tre", "Cá trê", "Catfish", "Ria mép oai nhất sông.", "The finest whiskers in the river.");
        Fish("chepvang", "ca_chep_vang", "Cá chép vàng", "Golden carp", "Ngắm một lúc rồi thả, ước một điều.", "Look, let go and make a wish.", "Cá hiếm, dùng mồi siêu đỉnh dễ gặp hơn", "Rare, super bait helps"); Fish("co", "ca_co", "Cá cờ", "Paradise fish", "Xoè vây như lá cờ hội.", "Fins like festival flags.", "Cá hiếm, chỉ ra ban ngày", "Rare, daytime only"); Fish("luon", "luon", "Lươn đêm", "Night eel", "Tối mịt mới chịu ló đầu ra.", "Only peeks out after dark.", "Cá hiếm, chỉ ra buổi tối", "Rare, evenings only");

        const string GV = "Được từ hai sao ở trò này", GE = "Get two stars in this game"; LfMem("mem_tat_lon", L("kn_tat_lon"), "Chồng lon đổ", "Falling cans", "Loảng xoảng một cái, cả sân đình reo.", "One clatter and the whole yard cheers.", GV, GE); LfMem("mem_o_an_quan", L("kn_o_an_quan"), "Ô ăn quan", "Mandarin squares", "Vạch bằng gạch non, quân bằng sỏi suối.", "Drawn with brick, played with pebbles.", GV, GE); LfMem("mem_tha_dieu", L("kn_cuon_day"), "Cuộn dây diều", "Kite string", "Thả hết dây rồi vẫn còn muốn cao nữa.", "All the string let out and still wanting more.", GV, GE); LfMem("mem_nhay_day", L("kn_nhay_day"), "Sợi dây nhảy", "The jump rope", "Bện bằng dây chuối khô, chắc ra phết.", "Braided from banana fibre, tougher than it looks.", GV, GE); LfMem("mem_da_bong", L("kn_da_bong"), "Quả bóng vàng xóm Đình", "Golden ball", "Huy chương là nắp chai bia đập dẹt.", "The medal is a flattened bottle cap.", GV, GE);
        LfMem("mem_kem", L("ic_kem"), "Que kem năm trăm", "Five hundred ice cream", "Mút thật chậm cho lâu hết.", "Eaten as slowly as possible.", EV, EE); LfMem("mem_ga", L("kn_long_ga"), "Chiếc lông gà", "A hen's feather", "Bắt được bốn con, dính đầy lông.", "Four hens caught, feathers everywhere.", EV, EE); LfMem("mem_mua", L("kn_thoc"), "Chạy thóc", "Saving the rice", "Hạt mưa đầu tiên rơi là cả xóm ùa ra sân.", "First raindrop and everyone runs out.", EV, EE); LfMem("mem_dieu", L("dieu_to"), "Con diều đứt dây", "The runaway kite", "Không biết của ai, nhưng bay đẹp lắm.", "Nobody knows whose it was, but how it flew.", EV, EE); LfMem("mem_tau", L("kn_anh_tau"), "Vẫy tàu", "Waving at the train", "Người lạ vẫy lại mà vui cả ngày.", "A stranger waved back and made my day.", EV, EE);
        LfMem("mem_deliver", L("ic_cap_long"), "Cặp lồng cơm", "The lunch box", "Chạy từ bếp mẹ tới cuối làng mà canh chưa nguội.", "From Mom's kitchen to the far end, still hot.", "Giao một đơn hàng cho quán của mẹ", "Deliver one order for Mom's eatery"); LfMem("mem_serve", L("kn_hu_xu"), "Hũ tiền lẻ", "The coin jar", "Để dành mua quà cho bố.", "Saving up for Dad's present.", "Phụ mẹ bưng bê một buổi", "Wait tables for one round"); LfMem("mem_secret", L("kn_anh_leader"), "Bảy ngày trong tuần", "Seven days a week", "Bảy con chó, ngày nào cũng có đứa ra cổng đón.", "Seven dogs, one waiting at the gate each day.", "Thân với bà con rồi nghe đủ sáu mẩu chuyện", "Befriend the villagers and hear all six tales");
        // việc theo mùa. Đủ 64 kỷ niệm là vừa bốn quyển sổ
        LfMem("mem_tet_visit", L("kn_li_xi"), "Phong bao lì xì", "Lucky money", "Mẹ bảo để mẹ giữ cho. Tới giờ mẹ vẫn giữ.", "Mom said she would keep it for me. She still does.", "Có việc này trên bảng tin mùng 1 tới mùng 3", "On the board on the first three days of Tết"); LfMem("mem_moon_parade", L("ic_den_sao"), "Đèn ông sao", "Star lantern", "Giấy bóng kính đỏ, một ngọn nến, cả con đường sáng lên.", "Red cellophane, one candle and the whole road lit up.", "Có việc này trên bảng tin dịp Trung thu", "On the board around the Moon Festival"); LfMem("mem_summer_lotus", L("kn_hoa_sen"), "Bông sen sớm mai", "Morning lotus", "Cầm về tới nhà, tay vẫn còn thơm.", "Home again, and my hands still smelled of it.", "Có việc này trên bảng tin mùa hè", "On the board in summer"); LfMem("mem_rain_boat", L("kn_thuyen_giay"), "Thuyền giấy", "Paper boat", "Xé một tờ vở cũ là có cả một hạm đội.", "One old notebook page makes a whole fleet.", "Có việc này trên bảng tin mùa mưa", "On the board in the rainy season");
    }

    // ================================================================= sổ mùa
    private static void LfSeasonPass() => Lf<SeasonPassSO>("Life/SeasonPass", p =>
    {
        SeasonPassSO.Gift G(string icon, string key, int money = 0, ItemType item = ItemType.None, int amount = 0, string shop = "") => new SeasonPassSO.Gift { Icon = icon == null ? null : LfAnySpr(icon), TextKey = key, Money = money, Item = item, Amount = amount, ShopItemId = shop };
        SeasonPassSO.Gift M(int n) => G("ic_dong_xu", "gift.money", n); SeasonPassSO.Gift D(int n) => G("ui:ic_slippers", "gift.slipper", 0, ItemType.Slipper, n); SeasonPassSO.Gift C(int n) => G("ui:ic_banana", "gift.banana", 0, ItemType.Banana, n); SeasonPassSO.Gift X(int n) => G("ic_xuong", "gift.bone", 0, ItemType.Bone, n); SeasonPassSO.Gift T(int n) => G("ic_trong_boi", "gift.drum", 0, ItemType.RattleDrum, n); SeasonPassSO.Gift B(int n) => G("ui:ic_bait", "gift.bait", 0, ItemType.SuperFishingBait, n); SeasonPassSO.Gift S(string icon, string id) => G(icon, "gift.item", 0, ItemType.None, 0, id);
        // Hàng của người mua Sổ mùa không có xu và không có mồi câu: không bán hai thứ đó bằng tiền thật
        var free = new[] { M(60), D(2), B(1), M(100), X(2), C(3), M(150), B(2), T(2), M(400) }; var paid = new[] { D(4), C(4), X(3), S("dep_sao", "dep_sao"), T(3), D(6), S("quan_den", "san_cot_den"), C(6), X(5), S("ti", "ao_mua") };
        p.PointsPerTier = 24; p.Tiers.Clear(); for (int i = 0; i < free.Length; i++) p.Tiers.Add(new SeasonPassSO.Tier { Free = free[i], Paid = paid[i] });
    });
    private static Sprite LfAnySpr(string n) => n == "ti" ? LfBoy() : n.StartsWith("ui:") ? UI(n.Substring(3)) : LfSpr(n);

    // ================================================================= người, chỗ, món đồ cho việc sinh tự động
    private static readonly Dictionary<string, (string por, float x, float y, float r)> LF_PEOPLE = new Dictionary<string, (string, float, float, float)>
    {
        { "teo", ("por_teo", 11f, -20.4f, 4.2f) }, { "na", ("por_na", 11.6f, -15.4f, 3.4f) }, { "bom", ("por_bom", 27.6f, -1.6f, 3.4f) }, { "tu", ("por_tu", 74.7f, -27.9f, 3.4f) }, { "ga", ("por_truongga", -111.2f, 5.6f, 6.4f) }, { "nam", ("por_nam", .8f, -9.8f, 3.4f) }, { "tam", ("por_tam", -.6f, 36.1f, 3.4f) }, { "yta", ("por_yta", 17.3f, -2.4f, 3.4f) },
        { "co_giao", ("lf:por_co_giao", -51f, 69.2f, 3.4f) }, { "me", ("lf:por_me", 17.9f, 70.6f, 3f) }, { "bay", ("por_bay", 28.4f, 29.8f, 3.4f) }, { "do_choi", ("lf:por_do_choi", 1.2f, -5f, 3.2f) }, { "ti", ("por_ti", 0, 0, 0) }, { "bo", ("lf:por_bo", 0, 0, 0) },
    };
    private static Sprite LfPor(string who) => LfPorSprite(LF_PEOPLE[who].por);
    private static Sprite LfPorSprite(string n) => n.StartsWith("lf:") ? LfSpr(n.Substring(3)) : StSpr(n);

    private static void LfPlaces() => Lf<QuestPlacesSO>("Life/QuestPlaces", p =>
    {
        p.People.Clear(); foreach (var id in new[] { "teo", "na", "bom", "tu", "ga", "nam", "tam", "yta", "co_giao" }) { var q = LF_PEOPLE[id]; p.People.Add(new QuestPlacesSO.Person { NameKey = "npc." + id, Portrait = LfPor(id), Position = new Vector2(q.x, q.y), TalkRadius = q.r }); }
        p.Things.Clear(); void T(string key, string icon, float h) => p.Things.Add(new QuestPlacesSO.Thing { NameKey = "thing." + key, Icon = LfSpr(icon), Height = h });
        T("gio", "ic_gio_rau", 1.1f); T("cap", "ic_cap_long", 1.1f); T("dai", "ic_dai", 1f); T("sach", "ic_cap_sach", 1f); T("trong", "ic_trong_boi", 1f); T("den", "ic_den_dau", 1.1f); T("banh", "ic_hop_banh", .9f); T("thu", "ic_thu", .85f); T("ghe", "ic_ghe_go", 1f); T("choi", "ic_choi", 1.15f); T("xo", "ic_xo_nuoc", 1.1f);
        p.GuardPlaces.Clear(); void G(string who, int count, float x, float y, float gx, float gy, float r) => p.GuardPlaces.Add(new QuestPlacesSO.GuardPlace { Chaser = who, Count = count, Position = LfPt(x, y), GuardPosition = LfPt(gx, gy), Radius = r });
        G("ngong", 3, -28.5f, -8.5f, -25.5f, -8.5f, 3f); G("ngong", 4, -17.5f, 65.5f, -14.5f, 65.5f, 3f); G("ngong", 3, -10.5f, 19.5f, -7.5f, 19.5f, 3f); G("ga_choi", 1, -57.5f, -1.5f, -55.5f, -1.5f, 2.5f); G("ga_choi", 1, 39.5f, -30.5f, 37.5f, -30.5f, 2.5f); G("ga_choi", 2, -41.5f, 36.5f, -39.5f, 36.5f, 2.5f); G("trau", 1, 37.5f, -48.5f, 33.5f, -48.5f, 3f); G("trau", 1, -36.5f, -47.5f, -40.5f, -47.5f, 3f); G("ong", 1, -5.5f, 24.5f, -2.8f, 25.5f, 1.2f); G("ong", 1, 15f, 65f, 17.6f, 64f, 1.2f);
        p.Trails.Clear(); void R(float ax, float ay, float bx, float by) => p.Trails.Add(new QuestPlacesSO.Trail { Points = LfRoute(ax, ay, bx, by) });
        R(-10.5f, -8.5f, -46.5f, 12.5f); R(-1.5f, 34f, -28.5f, 9.5f); R(12f, -24f, 37.5f, -47.5f); R(-49.5f, 66f, -27.5f, 42.5f); R(-54.5f, -1.5f, -56.5f, -24.5f); R(8f, 63.5f, 33.5f, 48.5f);
        p.Yards.Clear(); void Y(float x, float y, float r) => p.Yards.Add(new QuestPlacesSO.Yard { Position = LfPt(x, y), Radius = r }); Y(-6.5f, 32.5f, 7f); Y(11.5f, -21.5f, 7f); Y(-2.5f, 65.5f, 6f); Y(-37.5f, -47.5f, 6.5f); Y(25.5f, -46.5f, 6.5f); Y(-27.5f, 42.5f, 5.5f); Y(-105.5f, 11.5f, 4.5f);
        p.HidePoints.Clear(); foreach (var v in new[] { -73f, 1f, 31.5f, -45f, 20f, -45f, 42.5f, 23f, -69f, 69.5f, -40.5f, 46.5f, -56.5f, -24.5f, 33.5f, 48.5f, -29.5f, 69.5f, 47.5f, -2.5f, -35f, 18.5f, 6f, -43.5f, -13.5f, .5f, 21.5f, 47.5f }) _lfPair.Add(v); for (int i = 0; i + 1 < _lfPair.Count; i += 2) p.HidePoints.Add(LfPt(_lfPair[i], _lfPair[i + 1])); _lfPair.Clear();
        p.FruitTrees.Clear(); foreach (var r in LfTrees("Tree_Mango")) { var b = r.bounds; var stand = LfPt(b.center.x, b.min.y - .4f, 1f); if (Vector2.Distance(stand, new Vector2(b.center.x, b.min.y)) > 3.4f) continue; p.FruitTrees.Add(new QuestPlacesSO.FruitTree { Position = stand, Fruits = new List<Vector2> { new Vector2(b.center.x - b.extents.x * .5f, b.center.y + b.extents.y * .12f), new Vector2(b.center.x + b.extents.x * .48f, b.center.y + b.extents.y * .2f), new Vector2(b.center.x + b.extents.x * .02f, b.center.y + b.extents.y * .48f) } }); }
        p.HerdPen = LfPt(-29.5f, 9.5f); p.HerdStarts = new List<Vector2> { LfPt(-15.5f, 18.5f), LfPt(-41f, 17.5f), LfPt(-28.5f, -8.5f) }; p.Games.Clear(); void M(string id, string icon, float x, float y) => p.Games.Add(new QuestPlacesSO.GameSpot { Id = id, Icon = LfSpr(icon), Position = LfPt(x, y, 1f) }); M("tat_lon", "lon_dep", -9.2f, 36.4f); M("tha_dieu", "kn_cuon_day", 15.6f, -16.2f); M("o_an_quan", "kn_o_an_quan", 4.7f, -8.2f); M("nhay_day", "kn_nhay_day", -23.6f, -4.6f); M("da_bong", "ic_bong_da", 2.6f, -20f);
        p.HideKids = new List<Sprite> { LfSpr("teo_1"), LfSpr("na_1"), LfSpr("bom_1"), LfSpr("teo_3"), LfSpr("bom_3") }; p.CropIcons = new List<Sprite> { UI("ic_rice"), UI("ic_cabbage"), UI("ic_pumpkin") }; p.FarmPoint = LfPt(-84f, 50f); p.FishPoint = new Vector2(75.35f, -31.2f);
    });
    private static readonly List<float> _lfPair = new List<float>();
    private static List<SpriteRenderer> LfTrees(string name) { var o = new List<SpriteRenderer>(); var g = GameObject.Find(ROOT + "/Trees"); if (g != null) foreach (var r in g.GetComponentsInChildren<SpriteRenderer>()) if (r.sprite != null && !r.name.StartsWith("Shadow") && (r.name.StartsWith(name) || r.transform.parent.name.StartsWith(name))) o.Add(r); return o; }

    // ================================================================= quảng cáo và mua hàng: đang để chế độ thử
    private static void LfServices()
    {
        LfKey("set.privacy", "Quyền riêng tư", "Privacy policy"); LfKey("set.adchoices", "Chọn quảng cáo", "Ad choices"); LfKey("set.adchoices.fail", "Chưa mở được, thử lại khi có mạng nhé!", "Could not open. Try again when online!");
        Lf<AdsConfigSO>("Service/AdsConfig", a => { a.IsEnabled = true; a.IsTestMode = true; a.Limits = new List<AdsConfigSO.Limit>(); void L(AdPlace p, int n) => a.Limits.Add(new AdsConfigSO.Limit { Place = p, PerDay = n }); L(AdPlace.Revive, 8); L(AdPlace.DoubleReward, 10); L(AdPlace.NewJobs, 2); L(AdPlace.TeaTv, 5); L(AdPlace.FastGrow, 4); L(AdPlace.FreeBait, 3); });
        Lf<IapConfigSO>("Service/IapConfig", c => { c.IsTestMode = true; c.IsStoreBuild = false; });
    }
}
#endif
