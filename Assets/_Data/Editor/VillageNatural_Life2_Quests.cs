// Đời sống trong làng, phần nhiệm vụ: chương 2 "Chờ bố về" (10), chuyện bảy con chó (7), việc nghịch - việc giúp - thi thố - lễ hội (13), bưng bê ở quán.
// Muốn sửa số hay thêm việc: chỉnh thẳng các QuestSO trong Resources/SO/Quest, không cần đụng tới file này.
// Toạ độ là TÂM của Tí. Hàm LfPt tự kéo điểm vào chỗ đi được gần nhất trên lưới đường đi nên phải mở Scene_AI_9 hoặc Scene_AI_10 khi chạy menu 28.
#if UNITY_EDITOR
using System;
using System.Collections.Generic;
using UnityEditor;
using UnityEngine;

public static partial class VillageNatural
{
    // ================================================================= lưới đường đi
    private const float RUN = 8f, CARRY = 6.9f;      // Tí chạy tay không, chạy lúc ôm đồ (unit mỗi giây)
    private static bool[,] _lfWalk; private static float[,] _lfRoom; private static Vector2 _lfOrigin; private static string _lfGridScene;

    private static bool LfGrid()
    {
        string scene = UnityEngine.SceneManagement.SceneManager.GetActiveScene().path; if (_lfWalk != null && _lfGridScene == scene) return true;
        var a = UnityEngine.Object.FindObjectOfType<AstarPath>(); if (a == null) { Debug.LogError("[Life] Canh dang mo khong co luoi duong di, hay mo Scene_AI_10."); return false; }
        AstarPath.active = a; if (a.data.gridGraph == null) { a.data.Awake(); a.data.DeserializeGraphs(); } if (a.data.gridGraph == null) { Debug.LogError("[Life] chua co luoi duong di, chay menu 10 (Setup A* Grid) truoc."); return false; } if (a.data.gridGraph.nodes == null || a.data.gridGraph.nodes.Length == 0) a.Scan();
        var g = a.data.gridGraph; int w = g.width, h = g.depth; var count = new Dictionary<uint, int>(); foreach (var n in g.nodes) if (n.Walkable) { count.TryGetValue(n.Area, out int c); count[n.Area] = c + 1; } uint main = 0; int most = 0; foreach (var kv in count) if (kv.Value > most) { most = kv.Value; main = kv.Key; }
        _lfWalk = new bool[w, h]; _lfRoom = new float[w, h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { var n = g.nodes[y * w + x]; _lfWalk[x, y] = n.Walkable && n.Area == main; }
        _lfOrigin = (Vector3)g.nodes[0].position; _lfGridScene = scene;
        // chỗ thoáng: cách vật cản gần nhất bao nhiêu ô (tối đa 4)
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { if (!_lfWalk[x, y]) continue; float best = 4f; for (int j = -4; j <= 4; j++) for (int i = -4; i <= 4; i++) { int u = x + i, v = y + j; if (u >= 0 && v >= 0 && u < w && v < h && _lfWalk[u, v]) continue; best = Mathf.Min(best, Mathf.Sqrt(i * i + j * j)); } _lfRoom[x, y] = best; }
        return true;
    }

    private static Vector2Int LfCell(Vector2 p, float room)
    {
        int w = _lfWalk.GetLength(0), h = _lfWalk.GetLength(1); var c = new Vector2Int(-1, -1); float best = float.MaxValue;
        for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) { if (_lfRoom[x, y] < room) continue; float d = (_lfOrigin + new Vector2(x, y) - p).sqrMagnitude; if (d >= best) continue; best = d; c = new Vector2Int(x, y); }
        return c;
    }

    private static Vector2 LfPt(float x, float y, float room = 1.4f)
    {
        var p = new Vector2(x, y); if (!LfGrid()) return p; var c = LfCell(p, room); if (c.x >= 0 && _lfRoom[Mathf.RoundToInt(c.x), c.y] >= room) { var q = _lfOrigin + c; if ((q - p).sqrMagnitude < .8f) return p; if ((q - p).magnitude > 3f) Debug.LogWarning("[Life] diem " + p + " bi keo xa " + (q - p).magnitude.ToString("0.0") + " toi " + q); return q; }
        return p;
    }

    /// Đường đi ngắn nhất giữa hai điểm, đã bỏ bớt các chỗ thẳng hàng.
    private static List<Vector2> LfRoute(float ax, float ay, float bx, float by) => LfRoute(new Vector2(ax, ay), new Vector2(bx, by));
    private static List<Vector2> LfRoute(Vector2 a, Vector2 b)
    {
        var line = new List<Vector2> { a, b }; if (!LfGrid()) return line; Vector2Int s = LfCell(a, 1f), t = LfCell(b, 1f); int w = _lfWalk.GetLength(0), h = _lfWalk.GetLength(1);
        var cost = new float[w, h]; var from = new Vector2Int[w, h]; for (int y = 0; y < h; y++) for (int x = 0; x < w; x++) cost[x, y] = float.MaxValue; var open = new SortedSet<(float f, int x, int y)>(); cost[s.x, s.y] = 0; open.Add((0, s.x, s.y));
        while (open.Count > 0)
        {
            var c = open.Min; open.Remove(c); if (c.x == t.x && c.y == t.y) break;
            for (int j = -1; j <= 1; j++) for (int i = -1; i <= 1; i++)
                {
                    if (i == 0 && j == 0) continue; int u = c.x + i, v = c.y + j; if (u < 0 || v < 0 || u >= w || v >= h || !_lfWalk[u, v] || i != 0 && j != 0 && (!_lfWalk[c.x, v] || !_lfWalk[u, c.y])) continue;
                    float n = cost[c.x, c.y] + (i != 0 && j != 0 ? 1.414f : 1f) * (_lfRoom[u, v] < 1.5f ? 1.25f : 1f); if (n >= cost[u, v]) continue; if (cost[u, v] < float.MaxValue) open.Remove((cost[u, v] + Vector2.Distance(new Vector2(u, v), t), u, v)); cost[u, v] = n; from[u, v] = new Vector2Int(c.x, c.y); open.Add((n + Vector2.Distance(new Vector2(u, v), t), u, v));
                }
        }
        if (cost[t.x, t.y] == float.MaxValue) { Debug.LogError("[Life] khong co duong tu " + a + " toi " + b); return line; }
        var path = new List<Vector2Int>(); for (var c = t; ; c = from[c.x, c.y]) { path.Add(c); if (c == s) break; } path.Reverse();
        bool See(Vector2Int p, Vector2Int q) { int n = Mathf.CeilToInt(Vector2Int.Distance(p, q) * 2f); for (int i = 0; i <= n; i++) { var m = Vector2.Lerp(p, q, i / (float)Mathf.Max(1, n)); if (!_lfWalk[Mathf.RoundToInt(m.x), Mathf.RoundToInt(m.y)]) return false; } return true; }
        var o = new List<Vector2> { _lfOrigin + path[0] }; int k = 0; while (k < path.Count - 1) { int far = k + 1; for (int i = path.Count - 1; i > k; i--) if (See(path[k], path[i])) { far = i; break; } o.Add(_lfOrigin + path[far]); k = far; }
        return o;
    }
    private static float LfLen(params Vector2[] stops) { float d = 0; for (int i = 0; i + 1 < stops.Length; i++) { var r = LfRoute(stops[i], stops[i + 1]); for (int k = 0; k + 1 < r.Count; k++) d += Vector2.Distance(r[k], r[k + 1]); } return d; }
    /// Thời gian cho phép: chạy đúng đường mất bao lâu, nhân hệ số, cộng thêm vài giây.
    private static float LfTime(float speed, float factor, float extra, params Vector2[] stops) => Mathf.Round(LfLen(stops) / speed * factor + extra);

    // ================================================================= ghép nhiệm vụ
    private static QuestSO _lq; private static int _lqText;
    private static string Qt(string vi, string en) => LfKey("q." + _lq.Id + "." + ++_lqText, vi, en);
    private static MissionLine Say(string who, string vi, string en, string por = null) => new MissionLine { SpeakerKey = "npc." + who, Portrait = por != null ? LfPorSprite(por) : LfPor(who), IsPlayer = who == "ti", TextKey = Qt(vi, en) };
    private static Vector2 At(string who) => new Vector2(LF_PEOPLE[who].x, LF_PEOPLE[who].y);
    private static Vector2 LfFoot(Vector2 p) => p + Vector2.down * WorldProp.PLAYER_FEET;

    // Mốc giây để được sao thứ ba, đo bằng máy chơi thử rồi nhân chừng 1,7 lần cho người chơi thật
    private static readonly Dictionary<string, float> LF_STAR = new Dictionary<string, float>
    {
        { "ch1", 80 }, { "ch2", 80 }, { "ch5", 60 }, { "ch7", 80 }, { "ch9", 80 }, { "dog_leader", 60 }, { "dog_listener", 80 }, { "dog_patrol", 90 }, { "dog_clever", 75 },
        { "dog_tracker", 90 }, { "job_school", 60 }, { "job_shuttle", 65 }, { "fest_market", 110 }, { "eat_serve", 125 }, { "fest_movie", 45 }, { "job_tyre", 48 }, { "job_cricket", 70 }, { "job_candy", 60 }, { "job_worm", 55 }, { "job_calf", 75 }, { "job_birds", 100 },
    };
    private static void Q(QuestGroup g, int order, string id, string icon, string giver, string vi, string en, string noteVi, string noteEn, int money, float star, Action steps, string letterVi = null, string letterEn = null, int bait = 0, int slipper = 2, int banana = 1, string season = "", bool memory = true)
    {
        Lf<QuestSO>("Quest/" + g + "_" + order.ToString("00") + "_" + id, q =>
        {
            _lq = q; _lqText = 0; q.Id = id; q.Group = g; q.Order = order; q.TitleKey = LfKey("q." + id + ".title", vi, en); q.NoteKey = LfKey("q." + id + ".note", noteVi, noteEn); q.Icon = LfSpr(icon); q.GiverKey = "npc." + giver; q.GiverPortrait = LfPor(giver); q.IsRepeatable = g >= QuestGroup.Mischief; q.RewardMoney = money; q.StarTime = LF_STAR.TryGetValue(id, out var measured) ? measured : star; q.RewardSlipper = slipper; q.RewardBanana = banana; q.RewardBait = bait;
            q.Season = season; q.MemoryId = !memory ? "" : id == "eat_serve" ? "mem_serve" : "mem_" + id; q.LetterKey = letterVi != null ? LfKey("letter." + id, letterVi, letterEn) : ""; q.Steps = new List<QuestStep>(); steps();
        });
    }

    private static QuestStep St(QuestStepType t, string vi, string en, Vector2 at, float r, params MissionLine[] lines) { var s = new QuestStep { Type = t, TextKey = Qt(vi, en), Position = at, Radius = r, Lines = new List<MissionLine>(lines) }; _lq.Steps.Add(s); return s; }
    private static QuestStep Talk(string who, string vi, string en, params MissionLine[] lines) => St(QuestStepType.Talk, vi, en, At(who), LF_PEOPLE[who].r, lines);
    private static QuestStep Bring(string who, string icon, float h, string vi, string en, int retry, params MissionLine[] lines) { var s = St(QuestStepType.Deliver, vi, en, At(who), LF_PEOPLE[who].r, lines); s.Sprite = LfSpr(icon); s.Height = h; s.RetryFrom = retry; return s; }
    private static QuestStep Pick(string icon, float h, string vi, string en, float x, float y) { var s = St(QuestStepType.Pick, vi, en, LfPt(x, y), 1.3f); s.Sprite = LfSpr(icon); s.Height = h; return s; }
    private static List<Vector2> Pts(params float[] v) { var l = new List<Vector2>(); for (int i = 0; i + 1 < v.Length; i += 2) l.Add(LfPt(v[i], v[i + 1])); return l; }
    private static void Guard(QuestStep s, string who, int count, float x, float y, float r) => s.Guards.Add(new QuestGuard { Chaser = who, Count = count, Position = LfPt(x, y), Radius = r });
    private static void Show(QuestStep s, string actor, float x, float y, bool flip = false, bool stay = false, int pose = -1) => s.Props.Add(new QuestProp { Actor = actor, Foot = new Vector2(x, y), IsFlip = flip, IsStay = stay, Pose = pose });
    private static void ShowThing(QuestStep s, string sprite, float h, float x, float y, bool stay = true) => s.Props.Add(new QuestProp { Sprite = LfSpr(sprite), Height = h, Foot = new Vector2(x, y), IsStay = stay });

    private static void LfQuests()
    {
        if (!LfGrid()) return; LfChapter(); LfDogTales(); LfJobs(); LfSeasonJobs(); LfHolidayJobs();
        Q(QuestGroup.Order, 1, "eat_serve", "mon_com_rang", "me", "Phụ bưng bê", "Waiting tables", "90 giây giờ cơm", "90 seconds of lunch rush", 40, 100, () => { var s = St(QuestStepType.Serve, "Bưng đúng món cho khách", "Serve the right dishes", LfPt(18.5f, 68.5f, 1f), 5f); s.Count = 6; }, slipper: 0, banana: 0);
    }

    // ================================================================= CHƯƠNG 2: CHỜ BỐ VỀ
    private static void LfChapter()
    {
        const QuestGroup C = QuestGroup.Chapter;

        Q(C, 1, "ch1", "ic_thu", "me", "Lá thư đầu tiên", "The first letter", "Con chó đeo túi tha mất lá thư của bố", "The tracker dog ran off with Dad's letter", 200, 105, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Tí ơi! Bác đưa thư vừa ghé, có thư của bố con đấy!", "Tí! The postman came by. There's a letter from Dad!"), Say("ti", "Thư của bố ạ? Đâu hả mẹ?", "From Dad? Where is it, Mom?"), Say("me", "Mẹ vừa để lên bàn thì con chó đeo túi của ông Bảy tha đi mất. Con lần theo dấu chân nó xem!", "I put it on the table and Mr. Bảy's dog with the saddlebag ran off with it. Follow its paw prints!", "lf:por_me_lo"));
            var end = LfPt(-36.5f, 41.5f); var way = LfRoute(LfPt(14f, 66.5f), end); var t = St(QuestStepType.Trail, "Lần theo dấu chân chó", "Follow the paw prints", end, 2.4f); t.Points = way.GetRange(0, way.Count - 1);
            var p = Pick("ic_thu", .85f, "Lấy lại lá thư", "Get the letter back", end.x, end.y); Show(p, "cho_Tracker", end.x - 2f, end.y - .7f);
            Bring("me", "ic_thu", .85f, "Đem thư về cho mẹ", "Bring the letter to Mom", 2, Say("ti", "Thư đây mẹ! Hơi ướt nước miếng một tí...", "Here it is! A little drooly, though..."), Say("me", "Không sao, chữ bố vẫn rõ. Hai mẹ con mình đọc nhé.", "Never mind, Dad's writing is still clear. Let's read it."));
        }, "Gửi hai mẹ con,\n\nBố tới nơi bình an rồi. Công trường đông vui, cơm bếp tập thể mặn hơn cơm mẹ nấu nhiều.\n\nTí ở nhà nhớ đỡ đần mẹ, đừng sút bóng vào sân ông Bảy nữa nhé.\n\nBố", "Dear both of you,\n\nI arrived safely. The building site is lively, and the canteen food is far saltier than Mom's.\n\nTí, help your mother, and please don't kick your ball into Mr. Bảy's yard again.\n\nDad");

        Q(C, 2, "ch2", "kn_bi_ve", "me", "Trốn ngủ trưa", "Skipping nap time", "Rón rén ra bãi bóng rồi về trước khi mẹ dậy", "Sneak out to play and be back before Mom wakes up", 220, 120, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Trưa nắng thế này, con nằm nghỉ một lát đi. Cấm trốn đi chơi đấy nhé!", "It's so hot, lie down for a while. And no sneaking out to play!"), Say("ti", "Dạ... Mà thằng Tèo hẹn mình ra bãi bóng rồi. Đợi mẹ gà gật đã.", "Yes, Mom... But Tèo is waiting at the pitch. I'll wait till she nods off."));
            var s = St(QuestStepType.Sneak, "Rón rén ra khỏi quán, đừng để mẹ dậy", "Tiptoe out without waking Mom", LfPt(7f, 64f), 2.6f); s.Points = new List<Vector2> { At("me") }; s.Sprite = LfSpr("ui_noi");
            var g = St(QuestStepType.MiniGame, "Ra bãi đá bóng với Tèo", "Play football with Tèo", At("teo"), LF_PEOPLE["teo"].r, Say("teo", "Đá hay lắm! Ủa mà trễ rồi kìa, mẹ cậu dậy bây giờ!", "Nice shots! Hey, it's late, your mom will wake up!")); g.Actor = "da_bong"; g.Count = 1; g.Sprite = LfSpr("ic_bong_da");
            var back = LfPt(6.5f, 64f); var r = St(QuestStepType.Reach, "Chạy về trước khi mẹ dậy", "Run back before Mom wakes up", back, 2.8f); r.Time = LfTime(RUN, 1.55f, 6, At("teo"), back); r.Sprite = LfSpr("ui_dong_ho");
            var h = St(QuestStepType.Sneak, "Rón rén về chỗ nằm", "Tiptoe back to bed", LfPt(24f, 67.5f), 1.9f, Say("me", "Ngủ ngoan quá ta... Ơ, sao áo con ướt đẫm mồ hôi thế kia?", "What a good boy, fast asleep... Wait, why is your shirt soaked?"), Say("ti", "Dạ... con nằm mơ thấy đá bóng ạ!", "Um... I dreamed I was playing football!", "por_ti_so")); h.Points = new List<Vector2> { At("me") }; h.Sprite = LfSpr("ui_noi");
        }, "Gửi Tí,\n\nHồi bằng tuổi con, trưa nào bố cũng trốn ngủ ra bãi. Đừng nói với mẹ là bố kể nhé.\n\nChiều về nhớ rửa chân rồi hãy lên giường.\n\nBố", "Dear Tí,\n\nWhen I was your age I skipped my nap every single day. Don't tell your mother I said so.\n\nAnd wash your feet before you get into bed.\n\nDad");

        Q(C, 3, "ch3", "ic_hanh", "me", "Mẹ hết hành", "Out of onions", "Khách đang chờ, chạy ra chợ mua gấp", "Customers are waiting, race to the market", 240, 75, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Khách đang ngồi chờ mà hết sạch hành rồi! Con chạy ra chợ mua giúp mẹ một bó, nhanh lên nhé!", "Customers are waiting and I'm out of onions! Run to the market for a bunch, quickly!", "lf:por_me_lo"), Say("ti", "Để con! Con chạy cái vèo là về liền.", "Leave it to me! I'll be back in a flash."));
            var m = LfPt(-59.5f, -33.5f); var r = St(QuestStepType.Reach, "Ra chợ mua hành", "Get onions at the market", m, 3f); r.Time = LfTime(RUN, 1.6f, 6, At("me"), m); r.Sprite = LfSpr("ic_hanh");
            var b = Bring("me", "ic_hanh", .95f, "Đem hành về quán, khách đang chờ", "Bring the onions back, they're waiting", 1, Say("me", "Kịp rồi! Có hành mới ra tô phở chứ.", "Just in time! Phở isn't phở without onions."), Say("me", "Con ngồi thở chút đi, mẹ múc cho một tô.", "Sit and catch your breath, I'll fix you a bowl.")); b.Time = LfTime(CARRY, 1.6f, 6, m, At("me"));
        }, "Gửi Tí,\n\nMẹ viết là con chạy ra chợ mua hành nhanh như gió. Bố đọc cho cả lán nghe, ai cũng cười.\n\nMỗi tối bố để dành một viên kẹo cho con. Đầy hộp là bố về.\n\nBố", "Dear Tí,\n\nYour mother wrote that you ran to the market like the wind. I read it aloud and everyone laughed.\n\nEvery night I save one candy for you. When the box is full, I'll come home.\n\nDad");

        Q(C, 4, "ch4", "mon_chao_ca", "me", "Tô cháo cho bác trưởng ga", "Porridge for the station master", "Giao trước khi tàu tới, coi chừng chó ngửi thấy", "Deliver before the train comes, mind the dogs", 280, 62, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Bác trưởng ga trực cả đêm chưa ăn gì. Con đem tô cháo cá này ra ga giúp mẹ, trước khi tàu tới nhé.", "The station master worked all night without eating. Take him this fish porridge before the train comes."), Say("me", "Cháo thơm lắm, mấy con chó nhà ông Bảy ngửi thấy là chạy theo xin đấy!", "It smells so good that Mr. Bảy's dogs will come begging!"));
            var b = Bring("ga", "mon_chao_ca", .9f, "Đem cháo ra ga trước khi nguội", "Get the porridge to the station while it's hot", 0, Say("ga", "Ôi, cháo cá còn nóng hổi! Mẹ cháu chu đáo quá.", "Oh, it's still steaming! Your mother is so kind."), Say("ga", "Bố cháu hay đi chuyến năm giờ đấy. Bao giờ bố về, bác kéo còi báo cho cả làng biết!", "Your dad always takes the five o'clock. When he comes, I'll blow the whistle for the whole village!")); b.IsHot = b.IsSmell = true; b.Time = LfTime(CARRY, 1.75f, 10, At("me"), LfPt(-106f, 6f));
        }, "Gửi Tí,\n\nĐêm qua tàu chở vật liệu dừng ở một ga nhỏ, bố cứ tưởng là ga làng mình.\n\nBác trưởng ga còn đội cái mũ đỏ không con? Hộp kẹo đầy được một nửa rồi.\n\nBố", "Dear Tí,\n\nLast night the supply train stopped at a little station and for a moment I thought it was ours.\n\nDoes the station master still wear his red cap? The candy box is half full now.\n\nDad");

        Q(C, 5, "ch5", "ic_bai_kiem_tra", "co_giao", "Bài kiểm tra điểm kém", "The bad test", "Giấu cô giáo hay nói thật với mẹ?", "Hide it, or tell Mom the truth?", 260, 100, () =>
        {
            Talk("co_giao", "Tới trường gặp cô giáo", "See the teacher at school", Say("co_giao", "Bài của em đây, Tí. Ba điểm. Tối nay nhớ đưa mẹ ký cho cô nhé.", "Here is your test, Tí. Three out of ten. Have your mother sign it tonight.", "lf:por_co_giao_nghiem"), Say("ti", "Ba điểm... Mẹ mà biết thì chết! Hay là giấu vào đống rơm?", "Three... Mom will be so upset! Maybe I'll hide it in the haystack?", "por_ti_so"));
            var a = St(QuestStepType.Avoid, "Giấu bài vào đống rơm, đừng để cô thấy", "Hide it in the haystack, don't get seen", LfPt(-69.5f, 69f, 1f), 2.1f, Say("ti", "Giấu xong rồi... mà sao trong bụng cứ thấy khó chịu.", "It's hidden... so why do I feel so bad?", "por_ti_so"), Say("ti", "Thôi, đem về nói thật với mẹ vậy.", "No. I'll take it home and tell Mom the truth.")); a.Actor = "co_giao"; a.Points = Pts(-54.5f, 67.5f, -62.5f, 66f, -65.5f, 63f, -57.5f, 62.5f); a.Sprite = LfSpr("ic_bai_kiem_tra");
            Bring("me", "ic_bai_kiem_tra", .95f, "Đem bài về thú thật với mẹ", "Take the test home and tell Mom", 1, Say("ti", "Mẹ ơi... con bị ba điểm.", "Mom... I got three out of ten.", "por_ti_so"), Say("me", "Con dám nói thật là mẹ vui rồi. Tối nay hai mẹ con mình học lại nhé.", "You told me the truth, and that makes me happy. We'll study together tonight."));
        }, "Gửi Tí,\n\nMẹ kể chuyện ba điểm rồi. Bố không giận, bố mừng vì con nói thật.\n\nHồi trước bố từng được hai điểm mà không dám khai. Tới giờ vẫn còn nhớ.\n\nBố", "Dear Tí,\n\nMom told me about the three. I'm not angry, I'm glad you told the truth.\n\nI once got a two and never dared to say so. I still remember it.\n\nDad");

        Q(C, 6, "ch6", "ic_den_dau", "me", "Cúp điện", "The blackout", "Đem đèn dầu tới bảy nhà trước khi tối hẳn", "Bring oil lamps to seven homes before dark", 300, 85, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Cúp điện cả làng rồi! Mẹ có mấy cây đèn dầu, con đem tới cho các nhà xóm bắc giúp mẹ.", "The power is out! I have some oil lamps, take them to the houses on the north side."), Say("ti", "Bảy nhà lận! Con đi liền kẻo tối.", "Seven houses! I'm off before it gets dark."));
            var p = St(QuestStepType.Place, "Đặt đèn trước cửa bảy nhà", "Leave a lamp at seven homes", LfPt(5.5f, 69.5f), 2.6f); p.Points = Pts(5.5f, 69.5f, -8.5f, 69.5f, -29.5f, 69.5f, -65.5f, 69.5f, -55.5f, 42.5f, -35.5f, 42.5f, -27.5f, 42.5f); p.Sprite = LfSpr("ic_den_dau"); p.Height = 1.15f; p.Hour = 18.3f; var tour = new List<Vector2> { At("me") }; tour.AddRange(p.Points); p.Time = LfTime(RUN, 1.6f, 14, tour.ToArray());
            Talk("me", "Về quán với mẹ", "Go back to Mom", Say("me", "Nhìn kìa, cả xóm sáng trưng! Ai cũng ra hiên ngồi kể chuyện.", "Look, the whole lane is glowing! Everyone is out telling stories."), Say("ti", "Cúp điện mà vui ghê mẹ ha!", "Blackouts are fun, aren't they, Mom?"));
        }, "Gửi hai mẹ con,\n\nChỗ bố cũng hay cúp điện. Mấy chú ngồi quanh ngọn đèn kể chuyện quê mình.\n\nBố kể chuyện Tí đi thắp đèn cho cả xóm, chú nào cũng đòi về thăm làng.\n\nBố", "Dear both of you,\n\nThe power goes out here too. We sit around the lamp and talk about home.\n\nI told them how Tí lit up the whole lane. Now they all want to visit.\n\nDad");

        Q(C, 7, "ch7", "ic_dai", "me", "Cái đài hết pin", "The silent radio", "Tìm ba cục pin quanh làng", "Find three batteries around the village", 260, 95, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Cái đài của bố hết pin rồi. Mẹ muốn nghe tin thời tiết xem tàu có chạy đúng giờ không.", "Dad's radio is dead. I want the weather news, to know if the trains are on time."), Say("ti", "Để con đi tìm pin. Thế nào quanh làng cũng có!", "I'll find some batteries. There must be some around!"));
            var c = St(QuestStepType.Collect, "Tìm ba cục pin quanh làng", "Find three batteries", LfPt(-10.5f, -8.5f), 2.6f); c.Points = Pts(-54.5f, -.5f, 33.5f, 48.5f, 21f, -4f, -34.5f, 19.5f, -44.5f, 67f, -13.5f, 20.5f, -27.5f, 42.5f); c.Sprite = LfSpr("ic_pin"); c.Height = .9f; c.Count = 3;
            Talk("me", "Đem pin về cho mẹ", "Take the batteries to Mom", Say("me", "Rè rè... Nói rồi, nói rồi! Tàu vẫn chạy đúng giờ con ạ.", "Crackle... It works! The trains are running on time."), Say("ti", "Biết đâu bố cũng đang nghe đài đó mẹ.", "Maybe Dad is listening right now too."));
        }, "Gửi Tí,\n\nCái đài đó vỗ hai cái bên hông là nghe được. Đừng vỗ ba cái, nó giận đấy.\n\nBảy giờ tối bố cũng mở đài, vậy là cả nhà mình nghe chung một bản tin.\n\nBố", "Dear Tí,\n\nTap that radio twice on the side and it works. Never three times, it gets offended.\n\nI listen at seven every night, so we all hear the same news together.\n\nDad");

        Q(C, 8, "ch8", "ca_chep", "me", "Con cá cho bữa cơm", "A fish for dinner", "Câu cho được một con cá to", "Catch one big fish", 300, 240, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Bố con thích nhất cá kho. Con câu cho mẹ một con thật to, mẹ kho sẵn để dành.", "Your dad loves braised fish. Catch me a really big one and I'll cook it for him."), Say("ti", "Cá to thì phải giằng co mới lên. Con làm được!", "Big ones put up a fight. I can do it!"));
            var g = St(QuestStepType.Give, "Câu một con cá to đem về cho mẹ", "Catch a big fish for Mom", At("me"), 3f, Say("me", "Con cá to bằng bắp chân! Khúc giữa để phần bố, không ai được đụng vào nhé.", "It's as big as your leg! The middle piece is Dad's, nobody touches it."), Say("ti", "Con cũng không được hả mẹ?", "Not even me, Mom?")); g.Item = ItemType.BigFish; g.Count = 1; g.Sprite = LfSpr("ca_chep"); g.Points = new List<Vector2> { new Vector2(75.35f, -31.2f) };
        }, "Gửi hai mẹ con,\n\nBố nằm mơ thấy nồi cá kho của mẹ, tỉnh dậy đói cả ngày.\n\nCông trình sắp xong rồi. Hộp kẹo chỉ còn thiếu vài viên nữa thôi.\n\nBố", "Dear both of you,\n\nI dreamed about Mom's braised fish and woke up hungry all day.\n\nThe work is almost done. The candy box needs only a few more.\n\nDad");

        Q(C, 9, "ch9", "ic_mam_co", "tam", "Đám giỗ nhà bà Tám", "Granny Tám's feast", "Bưng tám mâm cỗ qua sân có chó đang hóng", "Carry eight trays past the waiting dogs", 360, 95, () =>
        {
            Talk("tam", "Tới sân đình phụ bà Tám", "Help Granny Tám at the communal house", Say("tam", "Nhà bà có giỗ, cả xóm tới ăn mà thiếu người bưng. Cháu phụ bà đem tám mâm lên nhé!", "We have a family feast today and nobody to serve. Help me carry eight trays!"), Say("tam", "Coi chừng ba con chó đang ngồi hóng kia kìa. Nhanh tay lẹ chân vào!", "Mind those three dogs waiting over there. Be quick!"));
            var s = St(QuestStepType.Shuttle, "Bưng mâm cỗ từ bếp lên bàn", "Carry the trays from the kitchen", LfPt(-8.5f, 24f), 2f); s.Points = Pts(-8.5f, 24f, -11.5f, 40.5f, -8.5f, 41.5f, -2.5f, 41.5f, .5f, 40.5f, -9.5f, 37.5f, -2.5f, 37.5f, -7f, 35.5f, -4f, 35f); s.Sprite = LfSpr("ic_mam_co"); s.Height = 1.05f; s.Count = 8; s.IsSmell = true; s.Time = 130;
            Talk("tam", "Báo cho bà Tám", "Tell Granny Tám", Say("tam", "Đủ tám mâm! Bố cháu mà thấy chắc nở mũi.", "All eight! Your dad would be so proud."), Say("tam", "Hôm nào bố về, nhớ dắt sang thắp hương cho ông nhà bà nghe.", "When he comes home, bring him over to pay respects."));
        }, "Gửi hai mẹ con,\n\nBố xong việc rồi! Chiều mai bố về, chuyến tàu năm giờ.\n\nĐừng nấu gì nhiều, chỉ cần nồi cá kho và cả nhà mình.\n\nBố", "Dear both of you,\n\nI'm done here! I'll be home tomorrow on the five o'clock train.\n\nDon't cook too much. Braised fish and the three of us is all I need.\n\nDad");

        Q(C, 10, "ch10", "kn_anh_tau", "me", "Chuyến tàu năm giờ", "The five o'clock train", "Bố về rồi! Chạy ra ga thôi", "Dad is coming home! Run to the station", 500, 55, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Năm giờ tới nơi rồi! Con chạy ra ga đón bố trước đi, mẹ dọn quán rồi theo sau!", "It's almost five! Run ahead and meet Dad, I'll close up and follow!"), Say("ti", "Cả làng ơi! Bố cháu về rồi!", "Everybody! My dad is coming home!"));
            var end = LfPt(-105.5f, 10.5f); var c = St(QuestStepType.Crowd, "Chạy ra ga đón bố", "Run to the station to meet Dad", end, 2.8f, Say("bo", "Tí! Lớn quá rồi, bố suýt không nhận ra!", "Tí! You've grown so much I hardly knew you!"), Say("ti", "Bố ơi! Con nhớ bố lắm!", "Dad! I missed you so much!"), Say("bo", "Đây, hộp kẹo đầy rồi. Ủa, bảy con chó này ở đâu ra vậy? Thôi, cả nhà mình về!", "Here, the box is full. And where did these seven dogs come from? Come on, let's all go home!")); c.Actor = "cho_Leader,teo,cho_Clever,na,cho_Alarm,cho_Tracker,bom,cho_Patrol,cho_Listener,cho_Sleeper"; c.Time = LfTime(RUN, 1.7f, 10, At("me"), end); c.Hour = 16.6f; c.Sprite = LfSpr("kn_anh_tau"); Show(c, "bo", end.x - 2.3f, end.y - .5f);
        });
    }

    // ================================================================= CHUYỆN BẢY CON CHÓ
    private static void LfDogTales()
    {
        const QuestGroup D = QuestGroup.Dog;

        Q(D, 1, "dog_leader", "ic_vong_gai", "bay", "Chiếc vòng gai", "The spiked collar", "Con đầu đàn làm rơi chiếc vòng dưới ao sen", "The leader lost its collar by the lotus pond", 250, 75, () =>
        {
            Talk("bay", "Hỏi ông Bảy về con đầu đàn", "Ask Mr. Bảy about the leader", Say("bay", "Con đầu đàn ủ rũ mấy hôm nay. Nó làm rơi mất cái vòng gai, vòng của chủ cũ để lại cho nó.", "The leader has been so gloomy. It lost its spiked collar, the one its first owner left behind."), Say("ti", "Để cháu đi tìm cho nó! Rơi ở đâu hả ông?", "I'll find it! Where did it fall?"), Say("bay", "Chiều đó nó xuống ao sen uống nước. Coi chừng đàn ngỗng bên đó, dữ hơn cả chó!", "It went to drink at the lotus pond. Mind the geese there, they're fiercer than dogs!"));
            var p = Pick("ic_vong_gai", .85f, "Tìm chiếc vòng gai bên ao sen", "Find the collar by the lotus pond", -28.5f, -8.5f); Guard(p, "ngong", 4, -25.5f, -8.5f, 3f);
            Bring("bay", "ic_vong_gai", .85f, "Đem vòng về cho con đầu đàn", "Take the collar back to the leader", 1, Say("bay", "Đúng cái vòng này rồi! Nhìn nó vẫy đuôi kìa.", "That's the one! Look at that tail go."), Say("bay", "Từ nay cháu đi đâu, gọi một tiếng là nó theo.", "From now on, just call and it will follow you."));
        });

        Q(D, 2, "dog_listener", "cho_con_1", "bay", "Tiếng kêu trong đêm", "A cry in the night", "Con tai to nghe thấy tiếng chó con đi lạc", "The big-eared dog hears lost puppies", 280, 120, () =>
        {
            Talk("bay", "Hỏi ông Bảy về con tai to", "Ask Mr. Bảy about the big-eared one", Say("bay", "Đêm nào con tai to cũng vểnh tai lên rồi rên ư ử. Ông thì già, có nghe thấy gì đâu.", "Every night the big-eared one listens and whimpers. I'm old, I can't hear a thing."), Say("ti", "Suỵt... Hình như có tiếng chó con khóc!", "Shh... I think I hear puppies crying!"));
            var l = St(QuestStepType.Listen, "Nghe tiếng kêu, tìm ba con chó con", "Listen and find three puppies", LfPt(-10.5f, -8.5f), 2.6f); l.Actor = "cho_con"; l.Count = 3; l.Points = Pts(39.5f, -30.5f, -13.5f, 20.5f, 47.5f, -2.5f, 33.5f, 48.5f, -24.5f, -25.5f, 6.5f, -44f); l.Hour = 19f; l.Sound = SoundId.PUPPY; l.Sprite = LfSpr("cho_con_1");
            Bring("bay", "cho_con_0", .85f, "Ôm bầy chó con về cho ông Bảy", "Carry the puppies to Mr. Bảy", 2, Say("bay", "Ôi trời, ba đứa bé xíu! Lạnh run hết cả rồi.", "Oh my, three tiny ones! They're shivering."), Say("bay", "Con tai to nằm ủ cho chúng nó ngủ kìa. Nó cũng từng bị bỏ lại trong thùng giấy như vậy.", "Look, it's keeping them warm. It was once left in a paper box just like them."));
        });

        Q(D, 3, "dog_tracker", "kn_dep_cu", "bay", "Ngôi nhà cũ", "The old house", "Đi theo con đeo túi về nơi nó từng ở", "Follow the tracker to its first home", 260, 100, () =>
        {
            Talk("bay", "Hỏi ông Bảy về con đeo túi", "Ask Mr. Bảy about the tracker", Say("bay", "Cứ vài hôm con đeo túi lại bỏ đi nửa ngày. Ông theo không kịp.", "Every few days the tracker disappears for half a day. I can't keep up."), Say("ti", "Để cháu đi theo xem nó đi đâu.", "I'll follow it and see."));
            var end = LfPt(-43.5f, -43.5f); var f = St(QuestStepType.Follow, "Đi theo con đeo túi", "Follow the tracker", end, 3f); f.Actor = "cho_Tracker"; f.Points = new List<Vector2> { LfPt(17f, 27.6f), LfPt(-10.5f, -8.5f), LfPt(-24.5f, -26f), end }; f.Sprite = LfSpr("ic_dau_chan");
            var t = Pick("kn_dep_cu", .95f, "Xem trước hiên nhà cũ có gì", "Look at the porch of the old house", -43.5f, -43.5f); t.Lines = new List<MissionLine> { Say("ti", "Nhà khoá cửa lâu rồi. Chỉ còn đôi dép với cái móc treo túi đưa thư.", "The house has been locked for years. Only a pair of shoes and a hook for a mail bag."), Say("ti", "Thì ra mày về đây đợi chủ hả?", "So this is where you come to wait for your owner?") };
            Bring("bay", "kn_dep_cu", .95f, "Đem đôi dép về cho ông Bảy", "Take the shoes to Mr. Bảy", 2, Say("bay", "Dép của bác đưa thư già. Bác theo con cháu lên phố, căn hộ không cho nuôi chó.", "The old postman's shoes. He moved to the city, where they don't allow dogs."), Say("bay", "Nó đeo cái túi là để nhớ bác ấy đó. Để đôi dép cạnh ổ, chắc nó ngủ ngon hơn.", "It wears that bag to remember him. We'll put his shoes by its bed."));
        });

        Q(D, 4, "dog_alarm", "chon_3", "bay", "Kẻ trộm chuồng gà", "The hen thief", "Canh chuồng gà một đêm cùng con đeo chuông", "Guard the hen house with the bell dog", 280, 80, () =>
        {
            Talk("bay", "Hỏi ông Bảy về con đeo chuông", "Ask Mr. Bảy about the bell dog", Say("bay", "Người ta trách con đeo chuông đêm nào cũng sủa ầm lên. Mà gà trong xóm thì cứ mất dần.", "People complain that the bell dog barks all night. Meanwhile the hens keep vanishing."), Say("ti", "Hay là nó sủa vì có trộm? Tối nay cháu canh chuồng gà với nó!", "Maybe it barks because of a thief? I'll keep watch tonight!"));
            var c = LfPt(21.5f, 47.5f); var g = St(QuestStepType.Guard, "Canh chuồng gà, đuổi kẻ trộm đi", "Guard the hens, chase the thief away", c, 4.6f); g.Actor = "chon"; g.Count = 2; g.Time = 40; g.Hour = 20f; g.GiveSlippers = 4; g.Sprite = LfSpr("chon_3"); ShowThing(g, "san_chuong_ga", 2.3f, c.x, c.y + 1.2f); Show(g, "ga_mai", c.x - 1.6f, c.y - .4f, false, true); Show(g, "ga_mai", c.x + 1.5f, c.y - .6f, true, true); Show(g, "cho_Alarm", c.x + 3.2f, c.y - .2f, true);
            Talk("bay", "Kể cho ông Bảy nghe", "Tell Mr. Bảy", Say("ti", "Là con chồn ông ơi! Con đeo chuông sủa là để báo trộm đó!", "It was a weasel! The bell dog was barking to warn us!"), Say("bay", "Vậy mà cả xóm la nó oan bấy lâu nay. Lại đây, thưởng cho mày khúc xương!", "And everyone blamed it all this time. Come here, you've earned a bone!"));
        });

        Q(D, 5, "dog_sleeper", "kn_trang", "bay", "Đêm nó đi đâu", "Where it goes at night", "Lặng lẽ đi theo con mê ngủ", "Quietly follow the sleepy one", 280, 110, () =>
        {
            Talk("bay", "Hỏi ông Bảy về con mê ngủ", "Ask Mr. Bảy about the sleepy one", Say("bay", "Con này ngủ từ sáng tới chiều, gọi cũng không dậy. Mà đêm nào ổ của nó cũng trống trơn!", "It sleeps from morning till evening. Yet every night its bed is empty!"), Say("ti", "Lạ ghê. Tối nay cháu bám theo nó, đi thật khẽ.", "How strange. I'll follow it tonight, very quietly."));
            var end = LfPt(-101.5f, 2.5f); var f = St(QuestStepType.Follow, "Bám theo con mê ngủ, đừng lại sát quá", "Follow the sleepy one, not too close", end, 3f); f.Actor = "cho_Sleeper"; f.IsSpill = true; f.Points = new List<Vector2> { LfPt(17f, 27.6f), LfPt(-28.5f, 9.5f), LfPt(-54.5f, -1.5f), end }; f.Hour = 21f; f.Sprite = LfSpr("kn_trang");
            var t = Talk("ga", "Hỏi bác trưởng ga", "Ask the station master", Say("ga", "Suỵt... Đêm nào nó cũng ra đây nằm canh thanh chắn.", "Shh... Every night it lies here guarding the crossing."), Say("ga", "Hễ có người đi khuya mà tàu sắp tới là nó sủa. Ba năm nay chưa ai bị sao, nhờ nó cả đấy.", "If someone comes along when a train is due, it barks. Three years without an accident, thanks to it.")); Show(t, "cho_Sleeper", end.x, end.y - .9f);
            Talk("bay", "Về kể cho ông Bảy", "Go back and tell Mr. Bảy", Say("bay", "Thì ra vậy! Ông cứ mắng nó lười...", "So that's it! And I kept calling it lazy..."), Say("bay", "Từ mai ban ngày không ai được đánh thức nó hết!", "From tomorrow, nobody wakes it up in the daytime!"));
        });

        Q(D, 6, "dog_patrol", "ic_den_long", "bay", "Một vòng quanh làng", "Round the village", "Đi tuần cùng ông Bảy và con đi tuần", "Go on patrol with Mr. Bảy", 240, 110, () =>
        {
            Talk("bay", "Hỏi ông Bảy về con đi tuần", "Ask Mr. Bảy about the patrol dog", Say("bay", "Con này sáng ba vòng, tối ba vòng, không bỏ bữa nào. Đi với ông một vòng cho biết không?", "Three rounds in the morning, three at night, never misses one. Care to walk a round with us?"), Say("ti", "Đi chứ ông! Cháu cầm đèn cho.", "Of course! Let's go."));
            var end = LfPt(17f, 27.6f); var f = St(QuestStepType.Follow, "Đi tuần cùng ông Bảy", "Walk with Mr. Bảy", end, 3f); f.Actor = "ong_bay,cho_Patrol"; f.Points = new List<Vector2> { LfPt(18f, 27.6f), LfPt(-6.5f, 32.5f), LfPt(-28.5f, 9.5f), LfPt(-10.5f, -8.5f), LfPt(14f, 14f), end }; f.Hour = 18.6f; f.Sprite = LfSpr("ic_den_long");
            Talk("bay", "Nói chuyện với ông Bảy", "Talk to Mr. Bảy", Say("bay", "Hồi còn gác ghi, tối nào ông cũng xách đèn đi như vầy. Lúc đó có mỗi mình ông.", "When I worked the railway I walked like this every night. I was all alone then."), Say("bay", "Giờ có nó, có cháu, vui hơn nhiều.", "Now I have it, and you. Much better."));
        });

        Q(D, 7, "dog_clever", "ic_bay", "me", "Cái bẫy ở quán mẹ", "The trap at Mom's", "Ai ăn vụng bánh ba hôm nay?", "Who has been stealing cakes?", 300, 110, () =>
        {
            Talk("me", "Hỏi mẹ chuyện mất bánh", "Ask Mom about the missing cakes", Say("me", "Ba hôm nay bánh trên kệ cứ mất. Sáng nào mẹ cũng thấy con đeo tai nghe ngồi ngay cạnh đó!", "Cakes have vanished three days in a row. And every morning the dog with headphones is sitting right there!", "lf:por_me_lo"), Say("ti", "Con khôn nhất bầy mà lại đi ăn vụng? Con đặt bẫy là biết liền.", "The smartest dog, a thief? A trap will tell us."));
            var p = St(QuestStepType.Place, "Đặt ba cái bẫy quanh quán", "Set three traps around the eatery", LfPt(20.5f, 66.5f), 2.6f); p.Points = Pts(12.5f, 66.5f, 20.5f, 65f, 29f, 67.5f); p.Sprite = LfSpr("bay_mo"); p.Height = 1.35f;
            var w = St(QuestStepType.Wait, "Nấp im bên gốc cây chờ kẻ trộm", "Hide and wait for the thief", LfPt(6.5f, 64f), 2.4f); w.Time = 5; w.Hour = 19.5f; w.Sprite = LfSpr("ui_dong_ho");
            var c = St(QuestStepType.Catch, "Nó kìa! Bắt lấy!", "There it is! Catch it!", LfPt(20.5f, 66f), 9f); c.Actor = "nghe"; c.Count = 1; c.Sprite = LfSpr("nghe_1"); Show(c, "cho_Clever", 24.5f, 66f, true);
            Talk("me", "Dắt thủ phạm về gặp mẹ", "Bring the culprit to Mom", Say("me", "Thì ra là con nghé nhà Bờm! Vậy mà mẹ nghi oan cho con chó.", "So it was Bờm's calf! And I blamed the poor dog."), Say("ti", "Nó ngồi canh bánh giúp mình suốt ba đêm đó mẹ!", "It guarded our cakes three nights in a row, Mom!"));
        });
    }

    // ================================================================= VIỆC NGHỊCH, VIỆC GIÚP, THI THỐ, LỄ HỘI
    private static void LfJobs()
    {
        const QuestGroup M = QuestGroup.Mischief, H = QuestGroup.Help, T = QuestGroup.Contest, F = QuestGroup.Festival;

        Q(M, 1, "job_tyre", "ic_lop_xe", "teo", "Đua lốp xe", "Tyre race", "Lăn lốp quanh xóm nam, né ổ gà", "Roll a tyre round the south side, mind the potholes", 200, 60, () =>
        {
            Talk("teo", "Tới gặp Tèo ở bãi bóng", "See Tèo at the pitch", Say("teo", "Tớ với Bờm mới kiếm được ba cái lốp cũ. Đua một vòng không?", "Bờm and I found three old tyres. Race you?"), Say("teo", "Đường lắm ổ gà lắm nha, sụp là chậm liền đó!", "The road is full of potholes, step in one and you slow down!"));
            var s = LfPt(11.5f, -25.5f); var r = St(QuestStepType.Race, "Lăn lốp về đích trước Tèo và Bờm", "Beat Tèo and Bờm to the finish", s, 2.6f, Say("teo", "Trời, cậu lăn lốp nhanh dữ vậy!", "Wow, you really can roll that thing!")); r.Actor = "teo,bom"; r.Count = 2; r.Sprite = LfSpr("lop_lan"); r.Height = 1.15f; r.Sprites = new List<Sprite> { LfSpr("o_ga") }; r.Points = Pts(-14.5f, -28.5f, -24.5f, -33f, -10.5f, -44f, 7.5f, -45.5f, 24f, -44.5f, 32.5f, -33.5f, 12f, -26.5f); ShowThing(r, "co_dich", 2.6f, s.x, s.y + .8f, false);
        });

        Q(M, 2, "job_cricket", "ic_de", "bom", "Chọi dế", "Cricket fight", "Chập tối rón rén bắt dế, đem chọi với dế của Bờm", "Catch crickets at dusk, then challenge Bờm", 200, 95, () =>
        {
            Talk("bom", "Tới chuồng trâu gặp Bờm", "See Bờm at the buffalo stable", Say("bom", "Dế của tớ vô địch xóm này. Cậu kiếm được con nào ra hồn thì đem lại đây chọi!", "My cricket is the champion. Bring me a worthy opponent, if you can find one!"), Say("bom", "Bắt dế phải đi rón rén, chạy là nó im re rồi chuồn mất.", "Tiptoe when you hunt crickets. Run and they vanish."));
            var c = St(QuestStepType.Catch, "Rón rén bắt ba con dế", "Tiptoe and catch three crickets", LfPt(37.5f, -11f), 7f); c.Actor = "de"; c.Count = 3; c.IsSpill = true; c.Hour = 18.7f; c.Sprite = LfSpr("ic_de");
            var d = St(QuestStepType.Duel, "Chọi dế với Bờm: khều thật nhanh!", "Cricket duel: poke fast!", LfPt(30.5f, -1.5f), 3f, Say("bom", "Thua rồi... Dế của cậu lì thật! Tặng cậu cái bao diêm để nuôi nè.", "I lost... Your cricket is tough! Here, keep it in this matchbox.")); d.Sprite = LfSpr("ic_de");
        });

        Q(M, 3, "job_candy", "ic_keo_keo", "na", "Kẹo kéo", "Pulled candy", "Nhặt lon, lông vịt quanh làng đổi lấy kẹo", "Trade cans and feathers for candy", 190, 95, () =>
        {
            Talk("na", "Tới gặp bé Na", "See little Na", Say("na", "Anh Tí ơi, bác bán đồ chơi có kẹo kéo kìa! Mà em hết tiền rồi...", "Tí, the toy seller has pulled candy! But I'm out of money..."), Say("ti", "Bác ấy đổi kẹo lấy lon với lông vịt mà. Để anh đi nhặt!", "He trades it for cans and feathers. I'll go and find some!"));
            var c = St(QuestStepType.Collect, "Nhặt lon và lông vịt", "Collect cans and feathers", LfPt(-10.5f, -8.5f), 2.6f); c.Points = Pts(3f, -13f, -3.5f, -17f, -10.5f, -11.5f, -18.5f, -15.5f, -24.5f, -11.5f, -28.5f, -8.5f, -13.5f, .5f, 9f, -6.5f, 16.5f, -11f, 1f, 1.5f, -21f, -26f, 12f, 3f); c.Sprite = LfSpr("ic_lon_long_vit"); c.Height = .85f; c.Count = 8; c.Time = 75;
            Talk("do_choi", "Đổi lấy kẹo kéo", "Trade for candy", Say("do_choi", "Nhiều lon dữ ta! Đây, bác kéo cho một cây thật dài.", "What a haul! Here, an extra long one for you."));
            Bring("na", "ic_keo_keo", .9f, "Đem kẹo cho bé Na", "Take the candy to Na", 3, Say("na", "Ngọt dính cả răng luôn! Anh Tí ăn một nửa nha.", "So sweet it sticks to my teeth! You have half, Tí."));
        });

        Q(M, 4, "job_shuttle", "ic_qua_cau", "teo", "Quả cầu trên mái đình", "Shuttlecocks on the roof", "Ném dép cho cầu rơi xuống", "Knock them down with your slippers", 190, 80, () =>
        {
            Talk("teo", "Tới gặp Tèo ở bãi bóng", "See Tèo at the pitch", Say("teo", "Đá cầu ở sân đình, ba quả mắc hết trên mái rồi! Cậu ném dép giỏi, lấy xuống giúp tớ với.", "We were playing at the communal house and all three shuttlecocks are on the roof! You're good with slippers, help me out."));
            var h = St(QuestStepType.Hit, "Ném dép vào ba quả cầu trên mái đình", "Hit the three shuttlecocks on the roof", LfPt(-5.5f, 43.5f, 1f), 3.6f); h.Points = new List<Vector2> { new Vector2(-9.2f, 49.4f), new Vector2(-5.4f, 51.2f), new Vector2(-1.8f, 49.2f) }; h.Count = 3; h.Sprite = LfSpr("ic_qua_cau"); h.Height = 1f; h.GiveSlippers = 6;
            Bring("teo", "ic_qua_cau", .85f, "Đem cầu về cho Tèo", "Take them back to Tèo", 2, Say("teo", "Đủ ba quả luôn! Mái đình chắc còn giữ cả chục đôi dép nữa.", "All three! There must be a dozen slippers up there too."));
        });

        Q(M, 5, "job_worm", "ic_giun", "tu", "Đào giun", "Digging for worms", "Đào chỗ đất ẩm, được một gói mồi câu", "Dig the damp spots and earn a bait pack", 150, 60, () =>
        {
            Talk("tu", "Ra bến gặp chú Tư", "See Uncle Tư at the dock", Say("tu", "Hết mồi rồi cháu ơi! Cháu đào giúp chú ít giun, chỗ đất nào ẩm là có.", "I'm out of bait! Dig me some worms, look for the damp soil."), Say("tu", "Đứng yên một chỗ mà đào nha, chạy lăng xăng là nó chui mất.", "Stand still while you dig or they'll burrow away."));
            var d = St(QuestStepType.Dig, "Đứng yên ở chỗ đất ẩm để đào giun", "Stand still on damp soil to dig", LfPt(53.5f, -35.5f), 2.6f); d.Points = Pts(53.5f, -31f, 53.5f, -35.5f, 53.5f, -39.5f, 52f, -44.5f, 47.5f, -48.5f); d.Sprite = LfSpr("ic_giun");
            Talk("tu", "Đem giun về cho chú Tư", "Take the worms to Uncle Tư", Say("tu", "Cả lon đầy! Chia cho cháu một gói mồi ngon nè.", "A whole can! Here, take a pack of good bait."));
        }, bait: 1);

        Q(H, 1, "job_water", "ic_xo_nuoc", "tam", "Gánh nước giếng", "Water from the well", "Đem nước về cho bà Tám, chạy là sánh hết", "Bring Granny water, run and it spills", 220, 85, () =>
        {
            Talk("tam", "Tới gặp bà Tám ở sân đình", "See Granny Tám", Say("tam", "Lưng bà đau quá, cháu gánh giúp bà hai chuyến nước giếng làng nhé.", "My back hurts. Would you carry two loads of water from the village well?"), Say("tam", "Đi từ từ thôi, chạy nhanh là sánh hết ra đường.", "Take it slow. If you run, it all splashes out."));
            for (int i = 0; i < 2; i++) { Pick("ic_xo_nuoc", 1.15f, i == 0 ? "Ra giếng làng gánh nước" : "Gánh thêm một chuyến nữa", i == 0 ? "Fetch water at the well" : "One more load", -17f, -4.6f); var b = Bring("tam", "ic_xo_nuoc", 1.15f, "Gánh nước về cho bà Tám, đi chậm thôi", "Carry it to Granny, slowly", 1 + i * 2, i == 0 ? new[] { Say("tam", "Đầy ắp luôn! Còn một chuyến nữa nha cháu.", "Full to the brim! One more, dear.") } : new[] { Say("tam", "Cảm ơn cháu! Lu nước đầy, bà nấu được cả tuần.", "Thank you! That will last me all week.") }); b.IsSpill = true; }
        });

        Q(H, 2, "job_calf", "ic_mo_trau", "bom", "Con nghé lạc", "The lost calf", "Nghe tiếng mõ mà tìm", "Follow the sound of its bell", 220, 100, () =>
        {
            Talk("bom", "Tới chuồng trâu gặp Bờm", "See Bờm at the buffalo stable", Say("bom", "Con nghé nhà tớ đi đâu mất rồi! Cổ nó có đeo mõ, cậu nghe tiếng lốc cốc mà tìm giúp tớ.", "My calf has wandered off! It wears a wooden bell. Listen for the clonk."));
            var l = St(QuestStepType.Listen, "Nghe tiếng mõ, tìm con nghé", "Listen for the bell and find the calf", LfPt(-10.5f, -8.5f), 2.6f); l.Actor = "nghe"; l.Count = 1; l.Points = Pts(37.5f, -47.5f, -10.5f, 20f, 7.5f, 64f, -36.5f, -46.5f, 33.5f, 48.5f, -28.5f, 9.5f); l.Sound = SoundId.CALF; l.Sprite = LfSpr("nghe_1");
            var e = St(QuestStepType.Escort, "Dắt con nghé về chuồng", "Lead the calf home", LfPt(31.5f, -2f), 3.4f); e.Actor = "nghe"; e.Sprite = LfSpr("nghe_0");
            Talk("bom", "Trả nghé cho Bờm", "Return the calf to Bờm", Say("bom", "Nghé ơi là nghé! Cảm ơn cậu, để tớ thổi sáo tặng một bài.", "There you are! Thank you, let me play you a tune."));
        });

        Q(H, 3, "job_school", "ic_cap_sach", "na", "Dắt bé Na đi học", "Walk Na to school", "Đi chậm chờ em, che cho em khỏi sợ", "Wait for her and keep her safe", 240, 80, () =>
        {
            Talk("na", "Tới gặp bé Na", "See little Na", Say("na", "Anh Tí dắt em đi học với! Đường qua ao có đàn ngỗng, em sợ lắm.", "Will you walk me to school? There are geese on the way and I'm scared."), Say("ti", "Có anh đây. Em đi sát phía sau anh nha.", "I'm here. Stay right behind me."));
            var end = LfPt(-49.5f, 67.5f); var e = St(QuestStepType.Escort, "Dắt bé Na tới trường", "Take Na to school", end, 3.2f); e.Actor = "na"; e.Points = new List<Vector2> { At("na") }; e.Sprite = LfSpr("ic_cap_sach"); var way = LfRoute(At("na"), end); var beside = LfBeside(way, .45f, 7.6f); Guard(e, "ngong", 2, beside.x, beside.y, 1.4f);
            Talk("co_giao", "Chào cô giáo", "Greet the teacher", Say("co_giao", "Na tới đúng giờ quá! Cảm ơn anh Tí nhé.", "Na, right on time! Thank you, Tí."), Say("co_giao", "Còn em thì sao, bài tập làm xong chưa?", "And how about your homework?", "lf:por_co_giao_nghiem"));
        });

        Q(H, 4, "job_birds", "kn_bu_nhin", "nam", "Đuổi chim sẻ", "Shoo the sparrows", "Giữ sân thóc trong 60 giây", "Guard the drying rice for 60 seconds", 230, 105, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Thóc nhà ông phơi ngoài sân xóm nam, chim sẻ sà xuống ăn như giặc. Cháu ra giữ giúp ông một lát!", "My rice is drying on the south side and the sparrows are robbing me. Guard it for a while!"));
            var c = LfPt(25.5f, -47.5f); var g = St(QuestStepType.Guard, "Đuổi chim sẻ khỏi sân thóc", "Keep the sparrows off the rice", c, 4.6f); g.Actor = "se"; g.Count = 5; g.Time = 60; g.GiveSlippers = 4; g.Sprite = LfSpr("kn_bu_nhin"); ShowThing(g, "kn_thoc", 1.5f, c.x, c.y - .4f); ShowThing(g, "kn_thoc", 1.2f, c.x - 2.8f, c.y - 1.4f); ShowThing(g, "kn_thoc", 1.2f, c.x + 2.8f, c.y - 1.2f);
            Talk("nam", "Báo cho ông Năm", "Tell Old Năm", Say("nam", "Còn nguyên sân thóc! Cháu canh còn giỏi hơn con bù nhìn của ông.", "Not a grain missing! You're better than my scarecrow."));
        });

        Q(T, 1, "job_race", "ic_cup", "teo", "Chạy thi quanh làng", "Race round the village", "Đua với cả bọn, tự chọn đường tắt", "Race the gang, find your own shortcuts", 260, 62, () =>
        {
            Talk("teo", "Tới gặp Tèo ở bãi bóng", "See Tèo at the pitch", Say("teo", "Cả bọn tụ tập đủ rồi! Chạy một vòng quanh làng, ai về trước được cúp.", "Everyone's here! One lap round the village, first one back gets the cup."), Say("teo", "Muốn chạy đường tắt cũng được, miễn qua đủ các mốc.", "Shortcuts are fine as long as you pass every mark."));
            var s = LfPt(9.5f, -25.5f); var r = St(QuestStepType.Race, "Về đích trước cả bọn", "Finish first", s, 2.6f, Say("teo", "Nhất làng luôn! Cúp hộp sữa là của cậu.", "Fastest in the village! The milk-tin cup is yours.")); r.Actor = "teo,bom,na"; r.Count = 3; r.Points = Pts(-14.5f, -28f, -51f, -13f, -54.5f, .5f, -34.5f, 18.5f, -6.5f, 32.5f, 14f, 13f, 20f, -11f, 9.5f, -24.5f); ShowThing(r, "co_dich", 2.6f, s.x, s.y + .8f, false);
        });

        Q(T, 2, "job_fish", "ic_moi", "tu", "Thi câu với chú Tư", "Fishing contest", "Ba phút, ai câu được nhiều hơn", "Three minutes, most fish wins", 280, 235, () =>
        {
            Talk("tu", "Ra bến gặp chú Tư", "See Uncle Tư at the dock", Say("tu", "Thi câu không cháu? Ba phút, ai nhiều cá hơn thì thắng!", "Fancy a contest? Three minutes, most fish wins!"), Say("tu", "Ngồi xuống thả câu là chú bấm giờ liền.", "The clock starts when you cast."));
            var f = St(QuestStepType.Fish, "Câu nhiều cá hơn chú Tư", "Out-fish Uncle Tư", new Vector2(75.35f, -31.2f), 3f, Say("tu", "Thua tâm phục khẩu phục! Mai mốt chú phải gọi cháu bằng thầy.", "Fair and square! I should be calling you master.")); f.Count = 1; f.Time = 180; f.Sprite = LfSpr("ca_ro");
        }, bait: 1);

        Q(F, 1, "fest_market", "ic_banh_chung", "me", "Phiên chợ Tết", "The New Year market", "Bán hết gánh rau của mẹ trước trưa", "Sell all of Mom's greens before noon", 300, 120, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Chợ Tết đông lắm! Con gánh rau ra bán giúp mẹ, hết trước trưa nhé.", "The New Year market is packed! Take my greens and sell them all before noon."));
            var m = LfPt(-59.5f, -33.5f); var b = St(QuestStepType.Deliver, "Gánh rau ra chợ", "Carry the greens to market", m, 2.6f); b.Sprite = LfSpr("ic_gio_rau"); b.Height = 1.15f; b.IsHeavy = true; b.RetryFrom = 1;
            var s = St(QuestStepType.Shuttle, "Đem rau tới từng người mua", "Bring greens to each customer", m, 2f); s.Points = Pts(-59.5f, -33.5f, -54.5f, -31.5f, -56.5f, -38.5f, -62.5f, -29.5f, -63.5f, -39f, -54f, -36.5f, -58.5f, -27.5f); s.Sprite = LfSpr("bo_rau"); s.Height = .95f; s.Count = 6; s.Time = 62; for (int i = 1; i < s.Points.Count; i++) ShowThing(s, "khach_" + (i - 1) + "_0", 1.85f, s.Points[i].x + (i % 2 == 0 ? 1.1f : -1.1f), s.Points[i].y - .7f, false);
            Talk("me", "Về báo cho mẹ", "Go and tell Mom", Say("me", "Hết sạch rồi hả? Giỏi quá! Đây, thưởng cho con cái bánh chưng.", "All sold? Well done! Here, a rice cake just for you."));
        }, season: "tet_truoc");

        Q(F, 2, "fest_movie", "kn_phim_bai", "nam", "Phim bãi", "The outdoor movie", "Đặt dép giữ chỗ trước khi người ta tới", "Save seats with slippers before the crowd", 240, 70, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Tối nay đoàn chiếu bóng về làng! Cháu chạy ra sân đình giữ giúp năm chỗ, để dép lên chiếu là được.", "The travelling cinema is here tonight! Run to the communal yard and save five seats, a slipper on the mat will do."), Say("ti", "Năm chỗ! Cho mẹ, Tèo, Na, Bờm với ông luôn.", "Five seats! For Mom, Tèo, Na, Bờm and you."));
            var p = St(QuestStepType.Place, "Đặt dép giữ năm chỗ ngồi", "Save five seats with slippers", LfPt(-6.5f, 31f), 2.6f); p.Points = Pts(-9.5f, 31.5f, -6.5f, 31.5f, -3.5f, 31.5f, -8f, 28.5f, -5f, 28.5f); p.Sprite = LfSpr("dep_to_ong"); p.Height = .5f; p.Hour = 18.5f; p.Time = LfTime(RUN, 1.6f, 10, At("nam"), p.Points[3], p.Points[4], p.Points[2], p.Points[1], p.Points[0]); ShowThing(p, "man_chieu", 3.8f, -6.5f, 34.6f); foreach (var v in p.Points) ShowThing(p, "chieu", .85f, v.x, v.y - .95f);
            var w = St(QuestStepType.Wait, "Ngồi xuống xem phim", "Sit down and watch", LfPt(-6.5f, 30f), 3f, Say("nam", "Suỵt... phim bắt đầu rồi!", "Shh... it's starting!"), Say("ti", "Cả làng ngồi chung một tấm chiếu, vui quá trời!", "The whole village on one big mat, this is great!")); w.Time = 3; w.Sprite = LfSpr("kn_phim_bai");
        });
    }

    /// Điểm nằm ở phần t (0..1) dọc theo một đường đi.
    // Chỗ đứng cách lối đi chừng gap unit, quanh quãng t của đường: con vật nằm ngoài lối, đi lạc sang mới bị rượt
    private static Vector2 LfBeside(List<Vector2> way, float t, float gap)
    {
        var mid = LfAlong(way, t); var best = mid; float score = 1e9f; float Off(Vector2 p) { float d = 1e9f; for (int i = 0; i + 1 < way.Count; i++) { Vector2 a = way[i], b = way[i + 1], ab = b - a; float k = Mathf.Clamp01(Vector2.Dot(p - a, ab) / Mathf.Max(.01f, ab.sqrMagnitude)); d = Mathf.Min(d, Vector2.Distance(p, a + ab * k)); } return d; }
        for (int i = 0; i < 24; i++) for (float r = gap; r <= gap + 4f; r += 1f) { var want = mid + (Vector2)(Quaternion.Euler(0, 0, i * 15) * Vector2.right) * r; var p = LfPt(want.x, want.y, 1f); if (Vector2.Distance(p, want) > 1.5f) continue; float off = Off(p); if (off < gap - .6f) continue; float s = Mathf.Abs(off - gap) + Vector2.Distance(p, mid) * .2f; if (s < score) { score = s; best = p; } }
        if (score > 1e8f) Debug.LogWarning("[Life] khong co cho ben duong quanh " + mid); return best;
    }
    private static Vector2 LfAlong(List<Vector2> way, float t) { float all = 0; for (int i = 0; i + 1 < way.Count; i++) all += Vector2.Distance(way[i], way[i + 1]); float want = all * t; for (int i = 0; i + 1 < way.Count; i++) { float d = Vector2.Distance(way[i], way[i + 1]); if (want <= d) return Vector2.Lerp(way[i], way[i + 1], want / Mathf.Max(.01f, d)); want -= d; } return way[way.Count - 1]; }
}
#endif
