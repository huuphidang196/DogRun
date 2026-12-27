// Đời sống trong làng, phần việc theo mùa trên bảng tin: Tết (2), Trung thu (2), mùa hè, mùa gặt, mùa mưa.
// Mùa tính theo ngày thật trên máy, xem SeasonCalendar. Từng ngày lễ (mùng 1, rằm...) xem VillageNatural_Life2_Holiday. Muốn thử một mùa khác: object Life/Troi, ô Force Season (chỉ có tác dụng trong Unity).
#if UNITY_EDITOR
using System.Collections.Generic;
using UnityEngine;

public static partial class VillageNatural
{
    private static void LfSeasonJobs()
    {
        const QuestGroup F = QuestGroup.Festival;

        Q(F, 3, "tet_visit", "kn_li_xi", "me", "Chúc Tết từng nhà", "New Year visits", "Đi chúc Tết bà con, nhớ khoanh tay", "Visit the neighbours and mind your manners", 320, 95, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Tết rồi, con đi chúc Tết bà con nhé. Nhớ khoanh tay, nói cho rõ ràng!", "It's Tết! Go and wish our neighbours well. Fold your arms and speak up!"), Say("ti", "Dạ! Con thuộc hết câu chúc rồi.", "Yes, Mom! I know all the wishes by heart."));
            Talk("nam", "Chúc Tết ông Năm", "Visit Old Năm", Say("ti", "Cháu chúc ông sống lâu trăm tuổi ạ!", "May you live to be a hundred, sir!"), Say("nam", "Ha ha, ngoan quá! Lì xì cho cháu chóng lớn nè.", "Ha ha, good boy! Here's lucky money to help you grow."));
            Talk("yta", "Chúc Tết cô y tá", "Visit the nurse", Say("ti", "Cháu chúc cô năm mới khoẻ mạnh, không phải tiêm cho ai hết!", "Good health, miss, and nobody to give shots to!"), Say("yta", "Thế thì năm nay cháu đừng để chó cắn nữa nhé! Lì xì đây.", "Then don't get bitten this year! Here you go."));
            Talk("tam", "Chúc Tết bà Tám", "Visit Granny Tám", Say("ti", "Cháu chúc bà ăn ngon, ngủ ngon, lưng hết đau ạ!", "Good meals, good sleep and no more back pain, Granny!"), Say("tam", "Khéo miệng ghê! Cầm lấy, thêm miếng mứt dừa nữa nè.", "Such sweet words! Take this, and some candied coconut too."));
            Talk("co_giao", "Chúc Tết cô giáo", "Visit the teacher", Say("ti", "Em chúc cô năm mới vui vẻ, lớp mình ai cũng điểm mười ạ!", "Happy New Year, miss! May the whole class get full marks!"), Say("co_giao", "Cả em nữa đấy nhé! Đây, lì xì kèm một quyển vở.", "That includes you! Here's lucky money and a new notebook."));
            Talk("me", "Về khoe với mẹ", "Show Mom", Say("me", "Được nhiều phong bao thế? Đưa đây mẹ giữ cho, lớn mẹ trả.", "So many envelopes! Give them here, I'll keep them till you're grown."), Say("ti", "Năm nào mẹ cũng nói vậy hết á!", "You say that every single year!"));
        }, season: "mung");

        Q(F, 4, "tet_cake", "ic_banh_chung", "tam", "Nồi bánh chưng", "The rice cake pot", "Vác nếp cho bà Tám rồi thức canh lửa", "Haul the rice for Granny, then watch the fire", 300, 80, () =>
        {
            Talk("tam", "Tới gặp bà Tám ở sân đình", "See Granny Tám", Say("tam", "Tối nay bà nấu nồi bánh chưng cho cả xóm! Nếp bà gửi bên ông Năm, cháu vác về giúp bà nhé.", "I'm boiling rice cakes for everyone tonight! The rice is at Old Năm's. Would you haul it over?"));
            Talk("nam", "Ra gốc đa lấy bao nếp", "Get the rice from Old Năm", Say("nam", "Nếp thơm mới gặt đó. Nặng nha, ôm cho chắc!", "Fresh sticky rice. It's heavy, hold on tight!"));
            Bring("tam", "bao_thoc", 1.2f, "Vác bao nếp về cho bà Tám", "Haul the rice to Granny", 2, Say("tam", "Giỏi quá! Bánh gói xong hết rồi, giờ nhóm lửa thôi.", "Well done! The cakes are wrapped, let's light the fire.")).IsHeavy = true;
            var a = At("tam"); var w = St(QuestStepType.Wait, "Ngồi canh nồi bánh với bà Tám", "Watch the pot with Granny", LfPt(a.x - 1.6f, a.y - 1.4f, 1f), 2.8f, Say("tam", "Ngày xưa bố cháu cũng ngồi đây canh lửa, ngủ gật cháy cả ống quần.", "Your dad used to sit right here. Once he dozed off and singed his trousers."), Say("ti", "Thật hả bà? Cháu phải kể cho mẹ nghe mới được!", "Really? Wait till I tell Mom!")); w.Time = 5; w.Hour = 20f; w.Sprite = LfSpr("tet_noi"); ShowThing(w, "tet_noi", 1.7f, a.x - 3.4f, a.y - 1.9f, false);
            var b = Bring("me", "ic_banh_chung", .95f, "Đem bánh nóng về cho mẹ, coi chừng chó", "Take a hot cake to Mom, mind the dogs", 4, Say("me", "Bánh còn nóng hổi! Để dành một cái cúng ông bà đã, rồi mình ăn.", "Still steaming! First one for our ancestors, then we eat.")); b.IsSmell = true;
        }, season: "tet_truoc", memory: false);

        Q(F, 5, "moon_parade", "ic_den_sao", "na", "Rước đèn ông sao", "The lantern parade", "Dẫn cả bọn rước đèn quanh làng", "Lead the kids and their lanterns round the village", 300, 45, () =>
        {
            Talk("na", "Tới gặp bé Na", "See little Na", Say("na", "Anh Tí ơi, rằm rồi! Ai cũng có đèn ông sao hết, anh dẫn tụi em đi rước đèn đi!", "Tí, it's the full moon! We all have star lanterns. Lead us round the village!"), Say("ti", "Đi sát vào nha, đừng để gió thổi tắt nến!", "Stay close, and don't let the wind blow your candles out!"));
            var p = St(QuestStepType.Parade, "Dẫn cả bọn đi rước đèn", "Lead the lantern parade", LfPt(-6.5f, 31.5f), 2.6f, Say("teo", "Đèn của tớ sáng nhất xóm!", "Mine is the brightest!"), Say("na", "Của em mới sáng nhất! Mai mình đi nữa nha anh Tí.", "No, mine is! Let's do it again tomorrow, Tí.")); p.Actor = "na,teo,bom"; p.IsLamp = true; p.Sprite = LfSpr("ic_den_sao"); p.Height = 1.3f; p.Hour = 19f; p.Points = Pts(-1.5f, -8f, -22.5f, -10.5f, -34.5f, 18.5f, -6.5f, 31.5f);
        }, season: "ram_trung_thu");

        Q(F, 6, "moon_feast", "ic_banh_trung_thu", "nam", "Phá cỗ dưới trăng", "The moon feast", "Đem bánh về gốc đa, bày đèn rồi phá cỗ", "Fetch the cakes, set out lanterns, then feast", 300, 80, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Đêm nay cả xóm phá cỗ dưới gốc đa. Mẹ cháu làm bánh xong rồi, cháu chạy về lấy giúp ông!", "We're feasting under the banyan tonight. Your mom's cakes are ready, run and fetch them!"));
            Talk("me", "Về quán lấy bánh trung thu", "Get the mooncakes from Mom", Say("me", "Bánh mới ra lò đó! Đi cẩn thận, mấy con chó thính mũi lắm.", "Fresh from the oven! Careful, those dogs have sharp noses."));
            var b = Bring("nam", "ic_banh_trung_thu", .9f, "Đem bánh về gốc đa, đừng để chó ăn vụng", "Bring the cakes, don't let the dogs get them", 2, Say("nam", "Thơm nức mũi! Giờ cháu bày đèn quanh gốc đa cho sáng nhé.", "Smells wonderful! Now set the lanterns round the tree.")); b.IsSmell = true;
            var a = At("nam"); var l = St(QuestStepType.Place, "Bày năm chiếc đèn quanh gốc đa", "Set out five lanterns", LfPt(-9.5f, -7.5f), 2.6f); l.Points = Pts(-18f, -1.5f, -14f, -6.5f, -6.5f, -7.5f, 1.5f, -7.5f, 4.5f, 1.5f); l.Sprite = LfSpr("ic_den_sao"); l.Height = 1.35f; l.Hour = 19.2f;
            var t = LfPt(-9.6f, -1.9f, 1f); var w = St(QuestStepType.Wait, "Ngồi vào mâm cỗ với cả bọn", "Sit down with everyone", t, 2.8f, Say("teo", "Trăng to như cái mâm kìa!", "The moon is as big as a tray!"), Say("nam", "Ăn đi mấy đứa, nhớ để phần chú Cuội một miếng nhé.", "Eat up, kids, and save a piece for the man in the moon.")); w.Time = 4; w.Sprite = LfSpr("tt_ban"); ShowThing(w, "tt_ban", 1.4f, t.x, t.y - 2.5f, false); Show(w, "na", t.x - 1.6f, t.y - 3f, pose: 1); Show(w, "teo", t.x + 1.7f, t.y - 2.3f, true, pose: 1); Show(w, "bom", t.x + 1.35f, t.y - 3.7f, true, pose: 1);
        }, season: "ram_trung_thu", memory: false);

        Q(F, 7, "summer_lotus", "kn_hoa_sen", "nam", "Hái sen", "Picking lotus", "Hái sen về cho ông Năm ướp trà", "Pick lotus for Old Năm's tea", 260, 75, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Sen ngoài bến câu nở rộ rồi. Cháu hái giúp ông năm bông về ướp trà nhé!", "The lotus by the fishing dock is in full bloom. Pick me five flowers for my tea, would you?"));
            // chỗ đứng trên cầu bến, bông sen nằm dưới nước ngay cạnh
            var c = St(QuestStepType.Collect, "Ra bến câu hái năm bông sen", "Pick five lotuses by the dock", new Vector2(68f, -30f), 2.6f); c.Points = new List<Vector2> { new Vector2(65.3f, -29.2f), new Vector2(65.4f, -30f), new Vector2(68.1f, -30.9f), new Vector2(74.6f, -30.9f), new Vector2(75.6f, -30.1f) }; c.ItemFeet = new List<Vector2> { new Vector2(65.3f, -28.1f), new Vector2(65.5f, -32.8f), new Vector2(68.1f, -33.8f), new Vector2(74.6f, -33.9f), new Vector2(77.5f, -31.2f) }; c.Sprite = LfSpr("sen_hong"); c.Height = .85f; c.Count = 5;
            Bring("nam", "sen_hong", .85f, "Đem sen về cho ông Năm", "Take the lotus to Old Năm", 2, Say("nam", "Thơm cả gốc đa! Ngồi xuống đây, ông pha cho một chén trà sen.", "The whole square smells of it! Sit down, I'll pour you a cup."), Say("ti", "Đắng quá ông ơi... Ủa, mà đắng xong lại thấy ngọt!", "It's bitter... Oh, but then it turns sweet!"));
        }, season: SeasonCalendar.SUMMER);

        Q(F, 8, "harvest_run", "bao_thoc", "bom", "Vác thóc chạy mưa", "Beat the rain", "Mây đen kéo tới, vác thóc vào hiên", "Dark clouds are coming, get the rice under cover", 280, 55, () =>
        {
            Talk("bom", "Tới chuồng trâu gặp Bờm", "See Bờm at the buffalo stable", Say("bom", "Mây đen kéo tới rồi Tí ơi! Thóc nhà tớ còn phơi ngoài sân xóm nam, vác vào hiên giúp tớ với!", "Dark clouds, Tí! Our rice is still out in the south yard. Help me carry it under cover!"));
            var y = LfPt(25.5f, -47.5f); var s = St(QuestStepType.Shuttle, "Vác thóc từ sân vào hiên nhà", "Carry the sacks to the porch", y, 2f); s.Points = new List<Vector2> { y }; s.Points.AddRange(Pts(21f, -42f, 23f, -42f, 25.5f, -42.5f, 28f, -42f, 30f, -42f)); s.Sprite = LfSpr("bao_thoc"); s.Height = 1.1f; s.Count = 5; s.IsHeavy = true; s.IsRain = true; float len = 0; for (int i = 1; i < s.Points.Count; i++) len += LfLen(y, s.Points[i]) * 2f; s.Time = Mathf.Round(len / 6.4f * 1.7f + 14f); ShowThing(s, "kn_thoc", 1.5f, y.x - 2.4f, y.y - 1.6f, false); ShowThing(s, "kn_thoc", 1.3f, y.x + 2.6f, y.y - 1.4f, false);
            Talk("bom", "Báo cho Bờm", "Tell Bờm", Say("bom", "Kịp rồi! Ướt một hạt thôi là bố tớ la cả tuần.", "Just in time! One wet grain and Dad would scold me all week."));
        }, season: SeasonCalendar.HARVEST, memory: false);

        Q(F, 9, "rain_boat", "kn_thuyen_giay", "na", "Thuyền giấy", "Paper boats", "Trời mưa, thả thuyền giấy xuống suối", "It's raining, sail paper boats down the stream", 260, 65, () =>
        {
            Talk("na", "Tới gặp bé Na", "See little Na", Say("na", "Mưa rồi anh Tí ơi! Em gấp ba chiếc thuyền giấy nè. Em chạy ra cầu gỗ gần ga trước nha!", "It's raining, Tí! I folded three paper boats. I'll run ahead to the wooden bridge by the station!"));
            // đứng trên cầu gỗ thả xuống, thuyền trôi về phía nam theo dòng suối
            var p = St(QuestStepType.Place, "Đứng trên cầu thả ba chiếc thuyền", "Launch the boats from the bridge", new Vector2(-94.6f, 14.1f), 2.6f); p.Points = new List<Vector2> { new Vector2(-93.3f, 13.9f), new Vector2(-94.6f, 13.9f), new Vector2(-95.9f, 13.9f) }; p.ItemFeet = new List<Vector2> { new Vector2(-93.4f, 10.7f), new Vector2(-94.6f, 10.4f), new Vector2(-95.7f, 10.8f) }; p.Drift = new Vector2(.03f, -1.1f); p.Sprite = LfSpr("kn_thuyen_giay"); p.Height = .66f; p.IsRain = true; Show(p, "na", -91f, 13.2f, true, true);
            var w = St(QuestStepType.Wait, "Đứng xem thuyền trôi", "Watch them sail away", new Vector2(-94.6f, 14.1f), 3f, Say("na", "Chiếc của em trôi nhanh nhất kìa! Nó sẽ ra tới biển luôn á.", "Mine is the fastest! It will reach the sea!"), Say("ti", "Về thôi, ướt hết rồi! Mẹ mà thấy là mắng cho coi.", "Let's go home, we're soaked! Mom will have a word with us.")); w.Time = 4.5f; w.Sprite = LfSpr("kn_thuyen_giay");
        }, season: SeasonCalendar.RAINY);
    }
}
#endif
