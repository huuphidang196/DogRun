using System;
using System.Collections.Generic;
using UnityEngine;
using Random = System.Random;

/// <summary>
/// Sinh việc mới không bao giờ hết: ai nhờ x cần gì x ở đâu x trở ngại.
/// Mỗi việc nằm gọn trong một mã số ("gen_123456"), lưu mã là đủ để dựng lại đúng việc đó khi vào lại game.
/// Số liệu (người, chỗ, món đồ) nằm trong QuestPlacesSO.
/// </summary>
public static class QuestGenerator
{
    private const string PREFIX = "gen_";
    private const string PLACES_PATH = "SO/Life/QuestPlaces";

    private static QuestPlacesSO _Places;
    private static QuestPlacesSO Places => _Places != null ? _Places : _Places = Resources.Load<QuestPlacesSO>(PLACES_PATH);

    public static bool IsGenerated(string id) => !string.IsNullOrEmpty(id) && id.StartsWith(PREFIX);

    /// <summary>Sinh một việc khác kiểu với các việc đang có trên bảng.</summary>
    public static QuestSO CreateNew(List<QuestSO> others)
    {
        for (int i = 0; i < 12; i++)
        {
            int seed = ++Life.Data.BoardSeed * 7919 % 1000003 + UnityEngine.Random.Range(0, 97) * 1000003 % 900001;
            QuestSO quest = Create(PREFIX + seed);
            if (quest != null && !others.Exists(x => x.TitleKey == quest.TitleKey || x.GiverKey == quest.GiverKey)) return quest;
        }

        return Create(PREFIX + UnityEngine.Random.Range(1, 900000));
    }

    public static QuestSO Create(string id)
    {
        if (Places == null || !int.TryParse(id.Substring(PREFIX.Length), out int seed)) return null;

        Random random = new Random(seed);
        QuestPlacesSO.Person giver = Pick(random, Places.People);
        QuestSO quest = ScriptableObject.CreateInstance<QuestSO>();

        quest.name = quest.Id = id;
        quest.Group = QuestGroup.Random;
        quest.IsRepeatable = true;
        quest.GiverKey = giver.NameKey;
        quest.GiverPortrait = giver.Portrait;

        switch (random.Next(11))
        {
            case 0: MakeFetch(quest, random, giver); break;
            case 1: MakeDelivery(quest, random, giver); break;
            case 2: MakeLost(quest, random, giver); break;
            case 3: MakeCatch(quest, random, giver); break;
            case 4: MakeFish(quest, random, giver); break;
            case 5: MakeCrop(quest, random, giver); break;
            case 6: MakeCollect(quest, random, giver); break;
            case 7: MakeHide(quest, random, giver); break;
            case 8: MakeHerd(quest, random, giver); break;
            case 9: MakeFruit(quest, random, giver); break;
            default: MakeGame(quest, random, giver); break;
        }

        return quest;
    }

    // =========================================================
    // CÁC MẪU VIỆC
    // =========================================================

    // Lấy món đồ có con vật canh
    private static void MakeFetch(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.GuardPlace place = Pick(random, Places.GuardPlaces);
        QuestPlacesSO.Thing thing = Pick(random, Places.Things);

        Fill(quest, "gen.fetch", thing.Icon, 180, Star(Distance(giver.Position, place.Position) * 2f, 10f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.fetch.say", thing.NameKey, "chaser." + place.Chaser)));
        quest.Steps.Add(new QuestStep
        {
            Type = QuestStepType.Pick, TextKey = Text("gen.pick", thing.NameKey), Position = place.Position, Sprite = thing.Icon, Height = thing.Height,
            Guards = new List<QuestGuard> { new QuestGuard { Chaser = place.Chaser, Count = place.Count, Position = place.GuardPosition, Radius = place.Radius } }
        });
        quest.Steps.Add(Back(giver, thing, 1));
    }

    // Đem đồ từ người này tới người kia cho kịp giờ
    private static void MakeDelivery(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.Person receiver = PickOther(random, Places.People, giver);
        QuestPlacesSO.Thing thing = Pick(random, Places.Things);
        float distance = Distance(giver.Position, receiver.Position);
        bool isHeavy = random.Next(4) == 0;
        float time = distance / (isHeavy ? 3.4f : 4.6f) + 14f;

        Fill(quest, "gen.deliver", thing.Icon, 130 + Mathf.RoundToInt(distance * .8f), Star(distance, 4f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.deliver.say", thing.NameKey, receiver.NameKey)));
        quest.Steps.Add(new QuestStep
        {
            Type = QuestStepType.Deliver, TextKey = Text("gen.bring", thing.NameKey, receiver.NameKey), Position = receiver.Position, Radius = receiver.TalkRadius,
            Sprite = thing.Icon, Height = thing.Height, Time = time, IsHeavy = isHeavy, RetryFrom = 0, Lines = Say(receiver, "gen.thanks." + (random.Next(3) + 1))
        });
    }

    // Món bị mất, lần theo dấu chân
    private static void MakeLost(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.Trail trail = Pick(random, Places.Trails);
        QuestPlacesSO.Thing thing = Pick(random, Places.Things);
        Vector2 end = trail.Points[trail.Points.Count - 1];

        Fill(quest, "gen.lost", thing.Icon, 170, Star(Distance(giver.Position, end) * 2f, 16f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.lost.say", thing.NameKey)));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Trail, TextKey = "gen.trail", Position = end, Radius = 2.2f, Points = trail.Points.GetRange(0, trail.Points.Count - 1) });
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Pick, TextKey = Text("gen.pick", thing.NameKey), Position = end, Sprite = thing.Icon, Height = thing.Height });
        quest.Steps.Add(Back(giver, thing, 2));
    }

    private static void MakeCatch(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.Yard yard = Pick(random, Places.Yards);
        int count = 3 + random.Next(3);

        Fill(quest, "gen.catch", LifeArt.Sprite("kn_long_ga"), 130 + count * 15, Star(Distance(giver.Position, yard.Position) * 2f, count * 8f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.catch.say", count.ToString())));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Catch, TextKey = "gen.catch.do", Actor = "ga_mai", Position = yard.Position, Radius = yard.Radius, Count = count });
        quest.Steps.Add(Talk(giver, "gen.back", Say(giver, "gen.thanks." + (random.Next(3) + 1))));
    }

    private static void MakeFish(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        bool isBig = random.Next(3) == 0;
        int count = isBig ? 1 : 3 + random.Next(4);
        ItemType item = isBig ? ItemType.BigFish : ItemType.Fish;

        Fill(quest, "gen.fish", LifeArt.Sprite(isBig ? "ca_chep" : "ca_ro"), isBig ? 260 : 120 + count * 20, 260f);
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, isBig ? "gen.bigfish.say" : "gen.fish.say", count.ToString())));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Give, TextKey = Text("gen.give", count.ToString(), "bag." + item), Position = giver.Position, Radius = giver.TalkRadius, Points = new List<Vector2> { Places.FishPoint }, Item = item, Count = count, Sprite = quest.Icon, Lines = Say(giver, "gen.thanks." + (random.Next(3) + 1)) });
    }

    private static void MakeCrop(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        ItemType[] items = { ItemType.HarvestedRice, ItemType.HarvestedCabbage, ItemType.HarvestedPumpkin };
        int[] price = { 14, 26, 21 };
        int kind = random.Next(3);
        int count = kind == 0 ? 6 + random.Next(4) : 3 + random.Next(3);

        Fill(quest, "gen.crop", Places.CropIcons[kind], 90 + price[kind] * count, 420f);
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.crop.say", count.ToString(), "bag." + items[kind])));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Give, TextKey = Text("gen.give", count.ToString(), "bag." + items[kind]), Position = giver.Position, Radius = giver.TalkRadius, Points = new List<Vector2> { Places.FarmPoint }, Item = items[kind], Count = count, Sprite = Places.CropIcons[kind], Lines = Say(giver, "gen.thanks." + (random.Next(3) + 1)) });
    }

    // Đồ rơi vãi quanh một sân, gom cho đủ
    private static void MakeCollect(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.Yard yard = Pick(random, Places.Yards);
        QuestPlacesSO.Thing thing = Pick(random, Places.Things);
        int count = 5 + random.Next(3);
        List<Vector2> points = new List<Vector2>();

        for (int i = 0; i < count; i++)
        {
            float angle = (i + (float)random.NextDouble() * .6f) * Mathf.PI * 2f / count;
            float radius = yard.Radius * (.45f + .55f * (float)random.NextDouble());
            Vector2 want = yard.Position + new Vector2(Mathf.Cos(angle), Mathf.Sin(angle) * .7f) * radius;
            points.Add(PathWalker.TryGetWalkable(want, 5f, out Vector2 point) ? point : yard.Position);
        }

        Fill(quest, "gen.collect", thing.Icon, 140, Star(Distance(giver.Position, yard.Position) * 2f + yard.Radius * 6f, count * 1.5f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.collect.say", count.ToString(), thing.NameKey)));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Collect, TextKey = Text("gen.collect.do", thing.NameKey), Points = points, Position = yard.Position, Sprite = thing.Icon, Height = thing.Height * .8f, Count = count, Time = 32f + count * 5f });
        quest.Steps.Add(Talk(giver, "gen.back", Say(giver, "gen.thanks." + (random.Next(3) + 1))));
    }

    // Trốn tìm: mấy đứa bạn nấp quanh làng
    private static void MakeHide(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        List<Vector2> spots = new List<Vector2>(Places.HidePoints);
        while (spots.Count > 7) spots.RemoveAt(random.Next(spots.Count));

        Fill(quest, "gen.hide", LifeArt.Sprite("kn_trang"), 200, 130f);
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Collect, TextKey = "gen.hide.do", Actor = "tre", Points = spots, Position = spots[0], Sprites = Places.HideKids, Sprite = Places.HideKids.Count > 0 ? Places.HideKids[0] : null, Height = 2f, Count = 5, Time = 150f });
    }

    // Lùa đàn vịt về chuồng cạnh ao sen
    private static void MakeHerd(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        int count = 4 + random.Next(3);
        Vector2 start = Pick(random, Places.HerdStarts);

        Fill(quest, "gen.herd", LifeArt.Sprite("vit_0"), 170 + count * 10, Star(Distance(giver.Position, start) + Distance(start, Places.HerdPen) * 3f + Distance(giver.Position, Places.HerdPen), 14f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.herd.say", count.ToString())));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Herd, TextKey = "gen.herd.do", Actor = "vit", Points = new List<Vector2> { start }, Position = Places.HerdPen, Radius = 2.8f, Count = count, Sprite = quest.Icon });
        quest.Steps.Add(Talk(giver, "gen.back", Say(giver, "gen.thanks." + (random.Next(3) + 1))));
    }

    // Ném dép cho xoài rụng
    private static void MakeFruit(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.FruitTree tree = Pick(random, Places.FruitTrees);
        Sprite fruit = LifeArt.Sprite("ic_xoai");
        int count = Mathf.Min(3, tree.Fruits.Count);

        Fill(quest, "gen.fruit", fruit, 170, Star(Distance(giver.Position, tree.Position) * 2f, 14f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.fruit.say", count.ToString())));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Hit, TextKey = "gen.fruit.do", Position = tree.Position, Radius = 3.4f, Points = new List<Vector2>(tree.Fruits), Count = count, Sprite = fruit, Height = .75f, GiveSlippers = 5 });
        quest.Steps.Add(new QuestStep { Type = QuestStepType.Deliver, TextKey = Text("gen.return", "gen.fruit.name", giver.NameKey), Position = giver.Position, Radius = giver.TalkRadius, Sprite = fruit, Height = .8f, RetryFrom = 1, Lines = Say(giver, "gen.thanks." + (random.Next(3) + 1)) });
    }

    // Thách đấu một trò, được hai sao thì thắng
    private static void MakeGame(QuestSO quest, Random random, QuestPlacesSO.Person giver)
    {
        QuestPlacesSO.GameSpot game = Pick(random, Places.Games);

        Fill(quest, "gen.game", game.Icon, 160, Star(Distance(giver.Position, game.Position) * 2f, 8f));
        quest.Steps.Add(Talk(giver, "gen.talk", Say(giver, "gen.game.say", "act." + game.Id)));
        quest.Steps.Add(new QuestStep { Type = QuestStepType.MiniGame, TextKey = Text("gen.game.do", "act." + game.Id), Actor = game.Id, Position = game.Position, Radius = 2.8f, Count = 2, Sprite = game.Icon });
        quest.Steps.Add(Talk(giver, "gen.back", Say(giver, "gen.game.win")));
    }

    // =========================================================
    // ĐỒ NGHỀ
    // =========================================================

    private static void Fill(QuestSO quest, string key, Sprite icon, int money, float starTime)
    {
        quest.TitleKey = key + ".title";
        quest.NoteKey = key + ".note";
        quest.Icon = icon;
        quest.RewardMoney = Mathf.RoundToInt(money / 5f) * 5;
        quest.RewardSlipper = 1;
        quest.StarTime = starTime;
    }

    private static QuestStep Talk(QuestPlacesSO.Person person, string key, List<MissionLine> lines) =>
        new QuestStep { Type = QuestStepType.Talk, TextKey = Text(key, person.NameKey), Position = person.Position, Radius = person.TalkRadius, Lines = lines };

    private static QuestStep Back(QuestPlacesSO.Person person, QuestPlacesSO.Thing thing, int thanks) =>
        new QuestStep { Type = QuestStepType.Deliver, TextKey = Text("gen.return", thing.NameKey, person.NameKey), Position = person.Position, Radius = person.TalkRadius, Sprite = thing.Icon, Height = thing.Height, RetryFrom = 1, Lines = Say(person, "gen.thanks." + thanks) };

    private static List<MissionLine> Say(QuestPlacesSO.Person person, string key, params string[] args) =>
        new List<MissionLine> { new MissionLine { SpeakerKey = person.NameKey, Portrait = person.Portrait, TextKey = Text(key, args) } };

    // Ghép chữ sẵn theo ngôn ngữ đang dùng. LanguageManager.Get gặp chữ không phải key thì trả về nguyên văn
    private static string Text(string key, params string[] args)
    {
        if (args.Length == 0) return LanguageManager.Get(key);

        object[] words = new object[args.Length];
        for (int i = 0; i < args.Length; i++) words[i] = LanguageManager.Get(args[i]);
        return string.Format(LanguageManager.Get(key), words);
    }

    private static T Pick<T>(Random random, List<T> list) => list[random.Next(list.Count)];

    private static QuestPlacesSO.Person PickOther(Random random, List<QuestPlacesSO.Person> list, QuestPlacesSO.Person not)
    {
        for (int i = 0; i < 20; i++)
        {
            QuestPlacesSO.Person person = Pick(random, list);
            if (person != not && Distance(person.Position, not.Position) > 18f) return person;
        }

        return list[0] != not ? list[0] : list[1];
    }

    // Mốc sao thứ ba: đường chim bay của cả việc, cộng quãng từ bảng tin tới người nhờ, tính cho người chạy không vội
    private static float Star(float route, float extra) => 12f + (50f + route) * .24f + extra;

    private static float Distance(Vector2 a, Vector2 b) => Vector2.Distance(a, b);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics() => _Places = null;
}
