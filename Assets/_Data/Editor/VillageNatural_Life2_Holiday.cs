// Đời sống trong làng, phần ngày lễ: các ngày lễ trong năm (SO/Life/Holiday), việc của từng ngày, cuốn lịch bloc, pháo hoa, cánh đào.
// Ngày tính theo lịch thật ngoài đời. Muốn xem thử một ngày: object Life/Troi, ô Force Season, gõ ngày (6/2/2027) hoặc Id ngày lễ.
#if UNITY_EDITOR
using System.Collections.Generic;
using TMPro;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;

public static partial class VillageNatural
{
    // ================================================================= các ngày lễ
    private static void LfHolidays()
    {
        int order = 0;
        void H(string id, string icon, string vi, string en, string noteVi, string noteEn, bool lunar, int day, int month, int before, int after) =>
            Lf<HolidaySO>("Life/Holiday/" + (++order).ToString("00") + "_" + id, h => { h.Id = id; h.NameKey = LfKey("holiday." + id, vi, en); h.NoteKey = LfKey("holiday." + id + ".note", noteVi, noteEn); h.Icon = LfSpr(icon); h.IsLunar = lunar; h.Day = day; h.Month = month; h.Before = before; h.After = after; h.IsListed = true; });

        H("tet_tay", "ic_lich", "Tết Tây", "New Year's Day", "Tết Tây!\nTreo lịch mới, viết thiệp tặng cô giáo.", "Happy New Year!\nHang a new calendar and write some cards.", false, 1, 1, 1, 2);
        H("ong_tao", "ca_chep_vang", "Tiễn ông Táo", "Kitchen God's Day", "Tiễn ông Táo về trời.\nThả cá chép cho ông cưỡi nào!", "The Kitchen God rides to heaven.\nSet the carps free!", true, 23, 12, 1, 0);
        H("tet_truoc", "ic_banh_chung", "Sắm Tết", "Getting ready for Tết", "Sắm Tết thôi!\nChợ Tết, cây nêu, bánh chưng, áo mới.", "Tết is coming!\nMarket, new-year pole, rice cakes, new clothes.", true, 1, 1, 6, -2);
        H("giao_thua", "ic_phao_hoa", "Giao thừa", "New Year's Eve", "Đêm nay giao thừa!\nRa gốc đa xem tivi, đón pháo hoa.", "Tonight is New Year's Eve!\nCome and watch TV and the fireworks.", true, 1, 1, 1, -1);
        H("mung", "kn_li_xi", "Mùng 1 Tết", "Tết", "Chúc mừng năm mới!\nChào ai người đó lì xì.", "Happy Lunar New Year!\nGreet people and get lucky money.", true, 1, 1, 0, 2);
        H("hoi_lang", "tet_lan", "Hội làng", "Village festival", "Hội làng mở rồi!\nMúa lân, thi tài ở sân đình.", "The village festival is on!\nLion dance and games.", true, 1, 1, -3, 10);
        H("ram_gieng", "ic_troi_nuoc", "Rằm tháng Giêng", "First full moon", "Rằm tháng Giêng.\nBà Tám nấu chè trôi nước.", "First full moon of the year.\nGranny is making sweet rice balls.", true, 15, 1, 1, 0);
        H("gio_to", "ic_banh_giay", "Giỗ Tổ Hùng Vương", "Hung Kings' Day", "Giỗ Tổ Hùng Vương.\nDâng bánh chưng, bánh giầy lên đình.", "Hung Kings' Day.\nBring rice cakes to the communal house.", true, 10, 3, 1, 0);
        H("thieu_nhi", "ic_kem", "Tết Thiếu nhi", "Children's Day", "Ngày của các em nhỏ!\nHôm nay cô giáo đãi kem.", "It's Children's Day!\nThe teacher is treating everyone to ice cream.", false, 1, 6, 0, 1);
        H("doan_ngo", "ic_com_ruou", "Tết Đoan Ngọ", "Mid-year festival", "Tết Đoan Ngọ.\nHái lá thuốc, ăn cơm rượu giết sâu bọ.", "Mid-year festival.\nPick herbs and eat sweet rice wine.", true, 5, 5, 0, 1);
        H("vu_lan", "ic_hong_do", "Vu Lan", "Mothers' festival", "Mùa Vu Lan.\nCài một bông hồng lên áo mẹ.", "The festival of mothers.\nPin a rose on Mom's blouse.", true, 15, 7, 1, 1);
        H("quoc_khanh", "ic_co_sao", "Quốc khánh", "National Day", "Quốc khánh 2/9.\nTreo cờ đỏ khắp xóm!", "National Day.\nHang red flags all over the village!", false, 2, 9, 1, 0);
        H("ram_trung_thu", "ic_den_sao", "Trung thu", "Moon Festival", "Rằm tháng Tám!\nRước đèn rồi phá cỗ dưới gốc đa.", "The full moon of autumn!\nLantern parade and a feast under the banyan.", true, 15, 8, 2, 1);
        H("nha_giao", "ic_bo_hoa", "Ngày Nhà giáo", "Teachers' Day", "Ngày Nhà giáo Việt Nam.\nHái hoa tặng cô thôi!", "Teachers' Day.\nLet's pick flowers for our teacher!", false, 20, 11, 1, 0);

        // tờ lịch: tháng, thứ, ngày âm
        string[] enMonth = { "JANUARY", "FEBRUARY", "MARCH", "APRIL", "MAY", "JUNE", "JULY", "AUGUST", "SEPTEMBER", "OCTOBER", "NOVEMBER", "DECEMBER" }, lunar = { "Giêng", "Hai", "Ba", "Tư", "Năm", "Sáu", "Bảy", "Tám", "Chín", "Mười", "Mười Một", "Chạp" };
        for (int i = 0; i < 12; i++) { LfKey("cal.m" + (i + 1), "THÁNG " + (i + 1), enMonth[i]); LfKey("cal.lm" + (i + 1), "tháng " + lunar[i], "lunar month " + (i + 1)); }
        string[] vw = { "CHỦ NHẬT", "THỨ HAI", "THỨ BA", "THỨ TƯ", "THỨ NĂM", "THỨ SÁU", "THỨ BẢY" }, ew = { "SUNDAY", "MONDAY", "TUESDAY", "WEDNESDAY", "THURSDAY", "FRIDAY", "SATURDAY" }; for (int i = 0; i < 7; i++) LfKey("cal.w" + i, vw[i], ew[i]);
        LfKey("cal.title", "CUỐN LỊCH", "CALENDAR"); LfKey("cal.next", "Những ngày vui sắp tới", "Happy days ahead"); LfKey("cal.short", "Th {0}", "M {0}"); LfKey("cal.lunar", "{0} {1}", "Day {0}, {1}"); LfKey("cal.lunar.first", "Mùng {0}", "{0}"); LfKey("cal.lunar.day", "{0}", "{0}"); LfKey("cal.leap", "(nhuận)", "(leap)");
        LfKey("cal.today", "Hôm nay!", "Today!"); LfKey("cal.now", "Đang vui!", "On now!"); LfKey("cal.tomorrow", "{0}/{1}, ngày mai", "{1}/{0}, tomorrow"); LfKey("cal.left", "{0}/{1}, còn {2} ngày", "{1}/{0}, in {2} days");

        // lì xì mùng 1 tới mùng 3
        LfKey("lixi.1", "Hay ăn chóng lớn nghe cháu! Tờ năm trăm mới cứng nè.", "Grow big and strong! Here, a crisp new note."); LfKey("lixi.5", "Tờ một nghìn mới tinh, để dành mua vở nghe cháu!", "A brand-new big note. Save it for your notebooks!"); LfKey("lixi.2", "Năm mới học giỏi, bớt chọc chó nha!", "Study hard this year, and tease fewer dogs!"); LfKey("lixi.3", "Chúc cháu năm mới vui như tết quanh năm!", "May every day be as happy as Tết!"); LfKey("lixi.4", "Của cháu đây, cất kỹ kẻo mẹ giữ hộ đó!", "Here you go. Hide it before Mom keeps it for you!"); LfKey("lixi.got", "Lì xì: +{0} xu", "Lucky money: +{0} coins");
        LfKey("say.lion1", "Tùng tùng xèng! Lân tới rồi!", "Boom boom crash! The lion is here!"); LfKey("say.lion2", "Né ra cho lân múa!", "Make way for the lion!"); LfKey("say.lion3", "Lân ơi, lì xì nè!", "Here's lucky money, lion!");

        void News(string id, params string[] s) { for (int i = 0; i + 1 < s.Length; i += 2) LfKey("news." + id + (i / 2 + 1), s[i], s[i + 1]); }
        News("tet_tay", "Tết Tây rồi, nhà cháu thay lịch mới chưa?", "New year! Has your family hung a new calendar?", "Mấy bữa nữa tới Tết ta mới vui.", "Wait until Tết, that's the real fun.");
        News("ong_tao", "Nhớ thả cá cho ông Táo kịp về trời nghe.", "Let the carps go so the Kitchen God isn't late.", "Ông Táo sắp kể tội mấy đứa nghịch đó!", "The Kitchen God will report all your mischief!");
        News("tet_truoc", "Chợ Tết đông nghẹt, chen muốn rớt dép.", "The Tết market is so packed I nearly lost my slippers.", "Nhà nào cũng thơm mùi bánh chưng.", "Every house smells of rice cakes.", "Dọn nhà mệt quá, mà vui.", "Cleaning the house is tiring, but fun.");
        News("giao_thua", "Tối nay ra gốc đa coi tivi chung nghe!", "Come and watch TV at the banyan tonight!", "Đêm giao thừa đừng ngủ quên nha cháu.", "Don't fall asleep on New Year's Eve!");
        News("mung", "Chúc mừng năm mới!", "Happy New Year!", "Mùng một nhớ nói lời hay nghe cháu.", "Only kind words today, dear.", "Vô nhà ăn miếng mứt dừa đã!", "Come in for some candied coconut!");
        News("hoi_lang", "Hội làng mở rồi, ra sân đình coi múa lân!", "The festival is on, go and see the lion dance!", "Tiếng trống lân nghe là chân muốn chạy.", "One beat of the lion drum and my feet start moving.");
        News("ram_gieng", "Cúng cả năm không bằng rằm tháng Giêng.", "No full moon matters more than the first one.", "Chè trôi nước bà Tám nấu là số một.", "Nobody makes sweet rice balls like Granny Tám.");
        News("gio_to", "Dù đi đâu cũng nhớ ngày Giỗ Tổ nghe cháu.", "Wherever you go, remember the Hung Kings' Day.", "Bánh giầy năm nay dẻo lắm.", "The rice cakes are so soft this year.");
        News("thieu_nhi", "Hôm nay con nít là nhất!", "Today the children come first!", "Nghe nói cô giáo đãi kem cả lớp.", "I hear the teacher is buying ice cream.");
        News("doan_ngo", "Ăn cơm rượu chưa? Cho sâu bọ say hết!", "Had your sweet rice wine yet? It makes the bugs dizzy!", "Đúng trưa hái lá thuốc mới tốt.", "Herbs are best picked at noon.");
        News("vu_lan", "Còn mẹ là còn tất cả, nhớ nghe cháu.", "While you have your mother, you have everything.", "Bữa nay về phụ mẹ sớm đi cháu.", "Go home early and help your mother today.");
        News("quoc_khanh", "Cờ đỏ khắp xóm, nhìn là thấy vui.", "Red flags everywhere, what a sight!", "Tivi sáng nay chiếu lễ lớn lắm.", "The big ceremony is on TV this morning.");
        News("ram_trung_thu", "Trăng rằm tròn vành vạnh kìa!", "Look how round the moon is!", "Rằm này nhớ ra gốc đa phá cỗ nha!", "Come to the banyan tree for the feast!");
        News("nha_giao", "Đi thăm cô giáo chưa cháu?", "Have you visited your teacher yet?", "Hồi đó bác cũng hái hoa dại tặng thầy.", "I used to pick wild flowers for my teacher too.");
    }

    // ================================================================= việc của từng ngày lễ
    private static QuestStep Go(string icon, string vi, string en, float x, float y, float r, params MissionLine[] lines) { var s = St(QuestStepType.Reach, vi, en, LfPt(x, y), r, lines); s.Sprite = LfSpr(icon); return s; }
    private static QuestStep Take(string icon, float h, string vi, string en, float x, float y, int retry, params MissionLine[] lines) { var s = St(QuestStepType.Deliver, vi, en, LfPt(x, y), 2.4f, lines); s.Sprite = LfSpr(icon); s.Height = h; s.RetryFrom = retry; return s; }

    private static void LfHolidayJobs()
    {
        const QuestGroup F = QuestGroup.Festival; const float MX = -59.5f, MY = -33.5f;      // chợ

        // ----------------------------------------------------------------- Tết Tây
        Q(F, 11, "newyear_card", "ic_thiep", "na", "Thiệp đầu năm", "New Year cards", "Treo lịch mới, tặng thiệp cho cô giáo và bạn bè", "A new calendar for Mom, cards for the teacher and friends", 300, 130, () =>
        {
            Talk("na", "Tới gặp bé Na", "See little Na", Say("na", "Tết Tây rồi anh Tí! Em vẽ mấy tấm thiệp nè, anh đi tặng giúp em nha!", "Happy New Year, Tí! I painted some cards. Will you hand them out for me?"), Say("ti", "Ừ! Sẵn anh xuống chợ mua cuốn lịch mới cho mẹ luôn.", "Sure! I'll get a new calendar for Mom at the market too."));
            Pick("ic_lich", 1.05f, "Ra chợ lấy cuốn lịch bloc mới", "Get a new calendar at the market", MX, MY);
            Bring("me", "ic_lich", 1.05f, "Đem lịch về treo trong quán", "Hang the calendar at Mom's", 2, Say("me", "Lịch mới dày cộp! Mỗi sáng con xé một tờ nhé.", "So thick and new! You may tear off one page every morning."), Say("ti", "Con xé luôn cả tháng cho mau tới Tết ta được không mẹ?", "Can I tear off a whole month so Tết comes faster?"));
            Bring("co_giao", "ic_thiep", 1f, "Tặng thiệp cho cô giáo", "Give a card to the teacher", 3, Say("co_giao", "Hai con én đẹp quá! Cô sẽ dán ở góc lớp cho cả năm vui.", "What lovely swallows! It will hang in our classroom all year."));
            Bring("teo", "ic_thiep", 1f, "Tặng thiệp cho Tèo", "Give a card to Tèo", 4, Say("teo", "Ủa, tặng tớ hả? Để tớ cất chung với bi ve!", "For me? I'll keep it with my marbles!"));
        }, season: "tet_tay", memory: false);

        // ----------------------------------------------------------------- 23 tháng Chạp
        Q(F, 12, "ong_tao", "ca_chep_vang", "me", "Tiễn ông Táo", "Farewell, Kitchen God", "Thả ba con cá chép cho ông Táo về trời", "Free three carps for the Kitchen God to ride", 320, 95, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Tới ngày tiễn ông Táo về trời rồi. Con ra chợ mua ba con cá chép, thả xuống nước cho ông cưỡi nhé!", "It's time to see the Kitchen God off. Buy three carps at the market and set them free for him to ride!"), Say("ti", "Ông Táo có kể tội con với Ngọc Hoàng không mẹ?", "Will he tell the Jade Emperor about my mischief?"), Say("me", "Thì từ giờ tới tối ráng ngoan vào!", "Then behave yourself until tonight!"));
            Go("ca_chep_vang", "Ra chợ mua ba con cá chép", "Buy three carps at the market", MX, MY, 2.8f);
            var p = St(QuestStepType.Place, "Đứng trên cầu thả ba con cá", "Set the carps free from the bridge", new Vector2(-92.6f, -36.1f), 2.6f); p.Points = new List<Vector2> { new Vector2(-91.3f, -36.1f), new Vector2(-92.6f, -36.1f), new Vector2(-93.9f, -36.1f) }; p.ItemFeet = new List<Vector2> { new Vector2(-92f, -40.1f), new Vector2(-92.9f, -40.6f), new Vector2(-93.8f, -39.9f) }; p.Drift = new Vector2(.12f, -1.25f); p.Sprite = LfSpr("ca_tren_0"); p.Sprites = new List<Sprite> { LfSpr("ca_tren_0"), LfSpr("ca_tren_1"), LfSpr("ca_tren_2") }; p.Height = 1.5f;
            var w = St(QuestStepType.Wait, "Nhìn cá bơi xa dần", "Watch them swim away", new Vector2(-92.6f, -36.1f), 3f, Say("ti", "Ông Táo ơi, nhớ nói tốt cho con nghe ông!", "Dear Kitchen God, please put in a good word for me!"), Say("ti", "Còn vụ chọc chó nhà ông Bảy thì... ông bỏ qua nha.", "And about teasing Mr. Bảy's dogs... let's not mention that.")); w.Time = 4f; w.Sprite = LfSpr("ca_chep_vang");
        }, season: "ong_tao", memory: false);

        // ----------------------------------------------------------------- sắm Tết (cùng với Phiên chợ Tết và Nồi bánh chưng)
        Q(F, 13, "tet_pole", "ic_tre", "nam", "Dựng cây nêu", "The new-year pole", "Vác tre về gốc đa dựng nêu đón Tết", "Haul bamboo to the banyan and raise the pole", 300, 90, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Cây nêu năm nay ông giao cho cháu! Bụi tre trên đường ra bến có cây thẳng lắm, cháu vác về đây nhé.", "This year the new-year pole is your job! There's fine straight bamboo on the way to the dock. Haul it here!"));
            Pick("ic_tre", 1.5f, "Ra bụi tre lấy tre", "Get the bamboo", 53f, -20f);
            var s = Take("ic_tre", 1.5f, "Vác tre về gốc đa", "Haul the bamboo to the banyan", -15.9f, -8.6f, 2); s.IsHeavy = true;
            var d = St(QuestStepType.Dig, "Đứng yên đào lỗ chôn nêu", "Stand still and dig a hole", LfPt(-15.9f, -8.6f), 2.4f); d.Points = new List<Vector2> { LfPt(-15.9f, -8.6f) }; d.Sprite = LfSpr("ic_tre");
            var w = St(QuestStepType.Wait, "Đứng ngắm cây nêu", "Admire the pole", LfPt(-15.9f, -9.4f), 3.2f, Say("nam", "Cao vút! Có cây nêu lên là thấy Tết liền.", "So tall! The moment the pole goes up, it feels like Tết."), Say("ti", "Ma quỷ nhìn thấy là chạy dài hả ông?", "And ghosts run away when they see it?")); w.Time = 2.5f; w.Sprite = LfSpr("tet_neu"); ShowThing(w, "tet_neu", 5.2f, -15.9f, -6.6f);
        }, season: "tet_truoc", memory: false);

        Q(F, 14, "tet_shirt", "ic_ao_moi", "me", "Áo mới", "New clothes", "Đem áo Tết tới cho ba đứa bạn", "Deliver new shirts to your three friends", 280, 80, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Mẹ may xong áo Tết cho con với ba đứa bạn rồi. Con đem tới cho tụi nó kịp mặc nhé!", "I've finished new shirts for you and your three friends. Take them over in time for Tết!"));
            Bring("na", "ic_ao_moi", .95f, "Đem áo cho bé Na", "Take a shirt to Na", 1, Say("na", "Đỏ rực luôn! Mồng một em mặc đi khoe cả xóm.", "Bright red! I'll show it to everyone on New Year's Day."));
            Bring("teo", "ic_ao_moi", .95f, "Đem áo cho Tèo", "Take a shirt to Tèo", 2, Say("teo", "Mặc áo này đá bóng được không ta?", "Can I play football in this?"), Say("ti", "Đừng! Mẹ tớ khâu cả đêm đó.", "Don't! Mom sewed all night."));
            Bring("bom", "ic_ao_moi", .95f, "Đem áo cho Bờm", "Take a shirt to Bờm", 3, Say("bom", "Vừa in! Tớ sẽ cất kỹ, không cho con trâu liếm đâu.", "It fits! I'll keep it safe from the buffalo."));
            Talk("me", "Về quán với mẹ", "Go back to Mom", Say("me", "Còn cái này của con. Mồng một mới được mặc đó nha!", "And this one is yours. Not before New Year's Day!"), Say("ti", "Dạ... con chỉ mặc thử một tí thôi mà!", "Yes, Mom... I'll just try it on for a second!")); _lq.RewardItemId = "ao_tet";
        }, season: "tet_truoc", memory: false);

        // ----------------------------------------------------------------- giao thừa
        Q(F, 15, "tet_eve", "ic_phao_hoa", "me", "Đêm giao thừa", "New Year's Eve", "Mời cả xóm ra gốc đa xem tivi, đón pháo hoa", "Gather everyone for TV and fireworks", 400, 120, () =>
        {
            Talk("me", "Ghé quán gặp mẹ", "See Mom at the eatery", Say("me", "Đêm nay giao thừa! Con đi mời bà con ra gốc đa xem tivi chung cho vui nhé.", "Tonight is New Year's Eve! Go and invite everyone to watch TV under the banyan."));
            Talk("tam", "Mời bà Tám", "Invite Granny Tám", Say("tam", "Bà ra liền! Để bà đem theo đĩa mứt gừng.", "Coming! Let me bring some candied ginger."));
            Talk("yta", "Mời cô y tá", "Invite the nurse", Say("yta", "Cô trực xong là ra. Giữ chỗ cho cô nhé!", "I'll come after my shift. Save me a seat!"));
            Talk("teo", "Rủ Tèo", "Fetch Tèo", Say("teo", "Đi chứ! Năm ngoái tớ ngủ quên, năm nay thề thức luôn.", "Of course! I fell asleep last year. Not this time!"));
            var t = LfPt(-2.2f, -6.2f, 1f); var a = St(QuestStepType.Wait, "Ngồi xem tivi với cả xóm", "Watch TV with everyone", t, 2.8f, Say("tam", "Sắp tới giờ rồi! Đếm ngược đi mấy đứa!", "It's nearly time! Count down, children!"), Say("ti", "Năm... bốn... ba... hai... một!", "Five... four... three... two... one!")); a.Time = 4f; a.Hour = 23f; a.Sprite = LfSpr("quan_tivi"); Show(a, "na", -4.2f, -7.4f); Show(a, "teo", -.3f, -6.3f, true); Show(a, "bom", -2.4f, -9.1f);
            var b = St(QuestStepType.Wait, "Đón pháo hoa", "Welcome the new year", t, 4f, Say("na", "Chúc mừng năm mới!", "Happy New Year!"), Say("ti", "Năm mới ai cũng khoẻ, chó cũng hiền!", "Good health to all, and gentle dogs too!")); b.Time = 7f; b.IsFireworks = true; b.Sprite = LfSpr("ic_phao_hoa"); Show(b, "na", -4.2f, -7.4f, pose: 0); Show(b, "teo", -.3f, -6.3f, true, pose: 0); Show(b, "bom", -2.4f, -9.1f, pose: 0);
            _lq.Picture = LfSpr("Tranh_Giao_Thua"); _lq.PictureTitleKey = LfKey("pic.giao_thua", "GIAO THỪA", "NEW YEAR'S EVE"); _lq.PictureTextKey = LfKey("pic.giao_thua.text", "Một chiếc tivi nhỏ, một tấm chiếu rộng, cả xóm ngồi sát vào nhau. Ngoài kia pháo hoa của tỉnh nở li ti, trong này ai cũng cười. Chúc bạn năm mới bình an!", "One small TV, one wide mat, the whole neighbourhood side by side. Far away the town's fireworks bloom, and here everyone is smiling. Happy New Year to you!");
        }, season: "giao_thua", memory: false);

        // ----------------------------------------------------------------- mùng 1 tới mùng 3 (cùng với Chúc Tết từng nhà)
        Q(F, 16, "tet_first", "kn_li_xi", "tam", "Xông đất", "First footing", "Tới trước khách để đem may mắn vào nhà", "Be the first guest and bring good luck", 320, 85, () =>
        {
            Talk("tam", "Tới gặp bà Tám ở sân đình", "See Granny Tám", Say("tam", "Cháu ngoan, vía lành, đi xông đất cho mấy nhà giúp bà! Phải tới trước khi khách khác ghé đó.", "You're a good lad and bring good luck. Be the first guest at a few houses, before anyone else gets there!"));
            var p1 = Go("kn_li_xi", "Chạy tới trạm xá trước khi có khách", "Reach the clinic first", 15.5f, -4.2f, 3f, Say("yta", "Tí xông đất hả? Năm nay trạm xá chắc vắng người bệnh lắm đây!", "Tí is our first guest? Then nobody will be ill this year!")); p1.Time = LfTime(RUN, 1.7f, 6, At("tam"), p1.Position);
            var p2 = Go("kn_li_xi", "Chạy tới chuồng trâu nhà Bờm", "Reach Bờm's buffalo stable", 30.5f, -2.4f, 3f, Say("bom", "Tí tới đầu tiên! Con trâu nhà tớ năm nay đẻ nghé chắc luôn.", "Tí is first! Our buffalo will surely have a calf this year.")); p2.Time = LfTime(RUN, 1.7f, 5, p1.Position, p2.Position);
            var p3 = Go("kn_li_xi", "Chạy ra ga xông đất cho bác trưởng ga", "Reach the station first", -107f, 9.5f, 3.2f, Say("ga", "Ga có người xông đất! Năm nay tàu nào cũng đúng giờ cho coi.", "Our first guest! Every train will be on time this year."), Say("ti", "Cháu chúc bác năm mới thổi còi khoẻ!", "May your whistle blow strong this year!")); p3.Time = LfTime(RUN, 1.6f, 8, p2.Position, p3.Position);
        }, season: "mung", memory: false);

        // ----------------------------------------------------------------- hội làng
        Q(F, 17, "lion_dance", "tet_lan", "teo", "Múa lân", "The lion dance", "Cầm cờ dẫn đội lân đi khắp làng", "Lead the lion through the village with a flag", 340, 65, () =>
        {
            Talk("teo", "Tới gặp Tèo ở bãi bóng", "See Tèo at the pitch", Say("teo", "Đội lân xóm mình thiếu người cầm cờ! Cậu đi trước dẫn đường, tớ với thằng Sửu múa theo sau.", "Our lion team needs a flag bearer! You lead the way, Sửu and I will dance behind you."), Say("ti", "Để tớ! Đi hết một vòng làng luôn.", "I'm in! Once around the whole village."));
            var p = St(QuestStepType.Parade, "Dẫn đội lân đi quanh làng", "Lead the lion round the village", LfPt(-6.5f, 31.5f), 2.6f, Say("tam", "Múa đẹp quá! Lân vô sân đình là cả làng gặp hên.", "Beautiful! A lion in the yard brings luck to the whole village."), Say("teo", "Phù... Bên trong nóng như cái lò bánh chưng!", "Phew... It's as hot as a rice cake pot in there!")); p.Actor = "lan,na,bom"; p.Sprite = LfSpr("ic_co_sao"); p.Sprites = new List<Sprite> { LfSpr("ic_trong_boi") }; p.Height = 1.45f; p.Sound = SoundId.LION_DRUM; p.Points = Pts(30.5f, -2.4f, 15.5f, -4.2f, -1.5f, -8f, -22.5f, -10.5f, -34.5f, 18.5f, -6.5f, 31.5f);
        }, season: "hoi_lang", memory: false);

        Q(F, 18, "village_fair", "ic_cup", "nam", "Thi tài hội làng", "Festival games", "Thắng ba trò để nhận giải của làng", "Win three games for the village prize", 450, 180, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Hội làng năm nay có ba trò: tạt lon, đá bóng, nhảy dây. Cháu thắng cả ba thì giải nhất là của cháu!", "Three games at the festival this year: tin cans, football and rope skipping. Win them all and first prize is yours!"));
            void Game(string id, string icon, string vi, string en) { var g = LF_GAME_SPOTS(id); var s = St(QuestStepType.MiniGame, vi, en, g, 2.8f); s.Actor = id; s.Count = 1; s.Sprite = LfSpr(icon); }
            Game("tat_lon", "kn_tat_lon", "Thi tạt lon ở sân đình", "Tin cans at the communal yard"); Game("nhay_day", "kn_nhay_day", "Thi nhảy dây dưới gốc đa", "Rope skipping at the banyan"); Game("da_bong", "ic_bong_da", "Thi sút bóng với Tèo", "Football with Tèo");
            Talk("nam", "Nhận giải của làng", "Collect the prize", Say("nam", "Nhất cả ba trò! Làng thưởng cho cháu đây, nhớ chia kẹo cho mấy đứa nhỏ.", "First in all three! Here's the prize, and share the sweets with the little ones."));
        }, season: "hoi_lang", memory: false);

        // ----------------------------------------------------------------- rằm tháng Giêng
        Q(F, 19, "first_moon", "ic_troi_nuoc", "tam", "Chè trôi nước", "Sweet rice balls", "Bưng chè mời bà con, đi khéo kẻo sánh", "Carry the bowls carefully to the neighbours", 300, 100, () =>
        {
            Talk("tam", "Tới gặp bà Tám ở sân đình", "See Granny Tám", Say("tam", "Rằm tháng Giêng bà nấu chè trôi nước. Cháu bưng mời bà con giúp bà, đi từ từ kẻo sánh hết đường!", "It's the first full moon, so I made sweet rice balls. Take a bowl to the neighbours, slowly, or the syrup will spill!"));
            Bring("nam", "ic_troi_nuoc", .95f, "Bưng chè mời ông Năm", "Take a bowl to Old Năm", 1, Say("nam", "Ngọt mà thơm mùi gừng. Ăn chè này là cả năm trôi chảy!", "Sweet with a touch of ginger. Eat this and the whole year runs smoothly!")).IsSpill = true;
            Talk("tam", "Quay lại lấy thêm một bát", "Fetch another bowl", Say("tam", "Còn một bát nữa cho cô y tá, bưng cho khéo nha.", "One more for the nurse. Steady hands now."));
            Bring("yta", "ic_troi_nuoc", .95f, "Bưng chè mời cô y tá", "Take a bowl to the nurse", 3, Say("yta", "Cô trực cả ngày chưa ăn gì, cảm ơn cháu với bà nhiều lắm!", "I've been on duty all day without a bite. Thank you both so much!")).IsSpill = true;
        }, season: "ram_gieng", memory: false);

        // ----------------------------------------------------------------- Giỗ Tổ
        Q(F, 20, "hung_king", "ic_banh_giay", "nam", "Bánh chưng, bánh giầy", "Two kinds of rice cake", "Đem bánh vuông, bánh tròn dâng lên đình", "Bring the square and round cakes to the communal house", 320, 110, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Ngày xưa hoàng tử Lang Liêu nghèo lắm, chỉ có gạo nếp. Chàng làm bánh vuông tượng đất, bánh tròn tượng trời, vậy mà được vua truyền ngôi.", "Long ago Prince Lang Liêu was poor and had only rice. He made a square cake for the earth and a round one for the sky, and the king gave him the throne."), Say("nam", "Mẹ cháu làm sẵn cả hai thứ rồi, cháu đem dâng lên đình giúp ông.", "Your mother has made both. Bring them to the communal house for me."));
            Talk("me", "Về quán lấy bánh", "Get the cakes from Mom", Say("me", "Bánh chưng trước nhé. Chó đánh hơi thấy là chạy theo đó!", "The square one first. The dogs will smell it, so hurry!"));
            Take("ic_banh_chung", .95f, "Đem bánh chưng lên đình", "Bring the square cake to the communal house", -5.5f, 42.5f, 2).IsSmell = true;
            Pick("ic_banh_giay", .95f, "Về quán lấy bánh giầy", "Fetch the round cakes", 18.5f, 66.5f);
            Take("ic_banh_giay", .95f, "Đem bánh giầy lên đình", "Bring the round cakes to the communal house", -5.5f, 42.5f, 4, Say("ti", "Cháu kính các vua Hùng ạ!", "In honour of the Hung Kings!"), Say("tam", "Trời tròn đất vuông đủ cả. Các vua Hùng chắc vui lắm.", "Round sky, square earth, all complete. The kings must be pleased.")).IsSmell = true;
        }, season: "gio_to", memory: false);

        // ----------------------------------------------------------------- 1/6
        Q(F, 21, "children_day", "ic_kem", "co_giao", "Kem ngày 1/6", "Children's Day treat", "Đem kem tới cho ba đứa bạn kẻo chảy hết", "Bring ice cream to your friends before it melts", 300, 95, () =>
        {
            Talk("co_giao", "Tới trường gặp cô giáo", "See the teacher at school", Say("co_giao", "Hôm nay là ngày của các em! Cô mua kem cho cả bọn đây, em đem tới cho các bạn nhanh kẻo chảy nhé.", "Today is your day! I bought ice cream for all of you. Take it to your friends before it melts!"), Say("ti", "Cô ơi, có phần em không cô?", "Is there one for me too, miss?"));
            var a = Bring("na", "ic_kem", .9f, "Đem kem cho bé Na kẻo chảy", "Ice cream for Na, quickly", 1, Say("na", "Còn nguyên cây luôn! Em ăn vị dừa nha.", "It hasn't melted at all! I'll have the coconut one.")); a.Time = LfTime(CARRY, 1.45f, 8, At("co_giao"), At("na"));
            var b = Bring("teo", "ic_kem", .9f, "Đem kem cho Tèo", "Ice cream for Tèo", 2, Say("teo", "Mát rượi! Ngày nào cũng 1/6 thì sướng ha.", "So cold! I wish every day were Children's Day.")); b.Time = LfTime(CARRY, 1.5f, 6, At("na"), At("teo"));
            var c = Bring("bom", "ic_kem", .9f, "Đem kem cho Bờm", "Ice cream for Bờm", 3, Say("bom", "Cậu chạy cả làng mà kem chưa chảy, tài ghê!", "All that way and it's still frozen, amazing!"), Say("ti", "Còn cây cuối là của tớ... Ơ, chảy hết rồi!", "And the last one is mine... Oh no, it melted!")); c.Time = LfTime(CARRY, 1.5f, 6, At("teo"), At("bom"));
        }, season: "thieu_nhi", memory: false);

        // ----------------------------------------------------------------- Đoan Ngọ
        Q(F, 22, "doan_ngo", "ic_com_ruou", "tam", "Giết sâu bọ", "The bug-chasing feast", "Đúng trưa hái lá thuốc, đem cơm rượu về cho mẹ", "Pick herbs at noon, then take sweet rice wine to Mom", 300, 110, () =>
        {
            Talk("tam", "Tới gặp bà Tám ở sân đình", "See Granny Tám", Say("tam", "Mùng năm tháng năm, lá hái đúng trưa làm thuốc tốt nhất. Cháu hái giúp bà sáu nắm nhé!", "On the fifth of the fifth month, herbs picked at noon make the best medicine. Six bunches, please!"));
            var c = St(QuestStepType.Collect, "Hái sáu nắm lá thuốc quanh đình", "Pick six bunches of herbs", LfPt(-6.5f, 28f), 2.6f); c.Points = Pts(-18.5f, 28.5f, -12.5f, 24.5f, 3.5f, 27.5f, 9.5f, 31.5f, -23.5f, 34.5f, -15.5f, 18.5f, 6f, 22.5f, -2f, 24.5f); c.Sprite = LfSpr("ic_la_thuoc"); c.Hour = 11.5f; c.Height = .95f; c.Count = 6; c.Hour = 12f;
            Bring("tam", "ic_la_thuoc", .95f, "Đem lá về cho bà Tám", "Take the herbs to Granny", 2, Say("tam", "Thơm mùi lá mùng năm! Đây, cơm rượu với mận, cháu đem về cho mẹ.", "The smell of midsummer! Here, sweet rice wine and plums for your mother."));
            Bring("me", "ic_com_ruou", .95f, "Đem cơm rượu về cho mẹ", "Take the sweet rice wine to Mom", 3, Say("me", "Ăn một chén cho sâu bọ trong bụng say lử đừ!", "One bowl and all the bugs in your tummy will be tipsy!"), Say("ti", "Ủa mẹ, sao con cũng thấy... lâng lâng.", "Mom, why do I feel a bit... wobbly too?"));
        }, season: "doan_ngo", memory: false);

        // ----------------------------------------------------------------- Vu Lan
        Q(F, 23, "vu_lan", "ic_hong_do", "tam", "Bông hồng cài áo", "A rose for Mom", "Hái hồng, cài lên áo người mình thương", "Pick roses for the people you love", 300, 100, () =>
        {
            Talk("tam", "Tới gặp bà Tám ở sân đình", "See Granny Tám", Say("tam", "Vu Lan, ai còn mẹ thì cài hoa đỏ, ai mẹ mất rồi thì cài hoa trắng. Cháu hái giúp bà mấy bông nhé.", "On this day, those whose mother is alive wear a red rose, the others a white one. Pick me a few, dear."));
            var c = St(QuestStepType.Collect, "Hái năm bông hồng trong làng", "Pick five roses in the village", LfPt(-3f, -14.5f), 2.6f); c.Points = Pts(7f, -7.5f, -18f, -9.5f, -24.5f, -10.5f, -5.5f, -18f, 30f, -8.5f, -13.5f, -10.5f, 14f, -8.5f); c.Sprite = LfSpr("ic_hong_do"); c.Height = 1f; c.Count = 5;
            Bring("nam", "ic_hong_trang", 1f, "Tặng ông Năm bông hồng trắng", "Give Old Năm a white rose", 2, Say("nam", "Mẹ ông mất lâu rồi... Cảm ơn cháu đã nhớ.", "My mother has been gone for many years... Thank you for remembering."), Say("nam", "Cháu còn mẹ, về với mẹ đi. Bông đỏ đó là quý nhất.", "You still have yours. Go to her. That red rose is the most precious of all."));
            Bring("me", "ic_hong_do", 1f, "Cài bông hồng đỏ cho mẹ", "Pin the red rose on Mom", 3, Say("ti", "Con cài hoa cho mẹ nha. Con... con thương mẹ!", "Let me pin this on for you. I... I love you, Mom!"), Say("me", "Cái thằng này... khói bếp cay mắt mẹ quá.", "Oh, you... This kitchen smoke is stinging my eyes."));
        }, season: "vu_lan", memory: false);

        // ----------------------------------------------------------------- 2/9
        Q(F, 24, "national_day", "ic_co_sao", "nam", "Treo cờ", "Flags for everyone", "Treo cờ đỏ trước cửa bảy nhà", "Hang a flag at seven homes", 300, 85, () =>
        {
            Talk("nam", "Tới gặp ông Năm ở gốc đa", "See Old Năm at the banyan", Say("nam", "Mai mốt Quốc khánh, nhà nào cũng phải có cờ. Mấy nhà xóm bắc toàn người già, cháu treo giúp ông nhé!", "National Day is here and every house needs a flag. The folks on the north side are old, please hang theirs!"));
            var p = St(QuestStepType.Place, "Treo cờ trước cửa bảy nhà xóm bắc", "Hang flags at seven homes in the north", LfPt(5.5f, 69.5f), 2.6f); p.Points = Pts(5.5f, 69.5f, -8.5f, 69.5f, -29.5f, 69.5f, -65.5f, 69.5f, -55.5f, 42.5f, -35.5f, 42.5f, -27.5f, 42.5f); p.Sprite = LfSpr("ic_co_sao"); p.Height = 2.1f;
            Talk("nam", "Báo cho ông Năm", "Tell Old Năm", Say("nam", "Đỏ rực cả xóm! Nhìn lá cờ bay là thấy thương quê mình.", "The whole lane is red! Seeing the flag fly makes me love this place."));
        }, season: "quoc_khanh", memory: false);

        // ----------------------------------------------------------------- 20/11
        Q(F, 25, "teacher_day", "ic_bo_hoa", "na", "Hoa tặng cô", "Flowers for the teacher", "Hái hoa bó lại tặng cô giáo", "Pick flowers and give the teacher a bouquet", 300, 95, () =>
        {
            Talk("na", "Tới gặp bé Na", "See little Na", Say("na", "Anh Tí, hôm nay ngày Nhà giáo đó! Mình hái hoa tặng cô đi anh.", "Tí, it's Teachers' Day! Let's pick flowers for our teacher."), Say("ti", "Để anh hái. Lần này nhất định không ngắt nhầm hoa nhà ông Bảy.", "I'll do it. And this time not from Mr. Bảy's garden."));
            var c = St(QuestStepType.Collect, "Hái năm bông hoa trong làng", "Pick five flowers in the village", LfPt(-3f, -14.5f), 2.6f); c.Points = Pts(7f, -7.5f, -18f, -9.5f, -24.5f, -10.5f, -5.5f, -18f, 30f, -8.5f, -13.5f, -10.5f, 14f, -8.5f); c.Sprite = LfSpr("ic_hong_trang"); c.Sprites = new List<Sprite> { LfSpr("ic_hong_trang"), LfSpr("ic_hong_do") }; c.Height = 1f; c.Count = 5;
            Bring("co_giao", "ic_bo_hoa", 1.15f, "Đem bó hoa tặng cô giáo", "Take the bouquet to the teacher", 2, Say("ti", "Tụi em chúc cô luôn vui, luôn khoẻ, và... bớt giao bài tập ạ!", "We wish you joy, good health, and... a little less homework to give!"), Say("co_giao", "Cảm ơn em! Bó hoa đẹp nhất cô từng nhận. Còn bài tập thì... mai nộp nhé.", "Thank you! The loveliest bouquet I've ever had. As for the homework... it's due tomorrow."));
        }, season: "nha_giao", memory: false);
    }

    private static Vector2 LF_GAME_SPOTS(string id) { var p = AssetDatabase.LoadAssetAtPath<QuestPlacesSO>(LF_SO + "Life/QuestPlaces.asset"); foreach (var g in p.Games) if (g.Id == id) return g.Position; Debug.LogError("[Life] khong co tro " + id); return Vector2.zero; }

    // ================================================================= bày trong cảnh: cờ, cánh đào, pháo hoa
    private static void LfHolidayScene()
    {
        var g = LfGroup("Ngay_Le"); var white = AssetDatabase.LoadAssetAtPath<Material>(LF_ART + "Materials/M_Anh_Den.mat");

        // cánh hoa đào bay trong khung hình mấy ngày Tết
        var petals = Particles("Canh_Dao", g, Vector3.zero, "Puff", UPRIGHT_LAYER, 398, 5f, 9f, Color.white, .2f, .34f, 0, new Vector3(44, 24, 0)); var m = petals.main; m.playOnAwake = false; m.prewarm = false; m.startSpeed = 0; m.maxParticles = 60; m.startRotation = new ParticleSystem.MinMaxCurve(0, Mathf.PI * 2f);
        var v = petals.velocityOverLifetime; v.enabled = true; v.space = ParticleSystemSimulationSpace.World; v.x = new ParticleSystem.MinMaxCurve(-1.1f, -.3f); v.y = new ParticleSystem.MinMaxCurve(-1.3f, -.6f); v.z = new ParticleSystem.MinMaxCurve(0, 0); var rot = petals.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-1.6f, 1.6f);
        var fade = petals.colorOverLifetime; fade.enabled = true; var gr = new Gradient(); gr.SetKeys(new[] { new GradientColorKey(Color.white, 0), new GradientColorKey(Color.white, 1) }, new[] { new GradientAlphaKey(0, 0), new GradientAlphaKey(1, .12f), new GradientAlphaKey(1, .85f), new GradientAlphaKey(0, 1) }); fade.color = gr;
        var sheet = petals.textureSheetAnimation; sheet.enabled = true; sheet.mode = ParticleSystemAnimationMode.Sprites; while (sheet.spriteCount > 0) sheet.RemoveSprite(0); foreach (var n in new[] { "canh_dao_0", "canh_dao_1", "canh_dao_2" }) sheet.AddSprite(LfSpr(n)); sheet.startFrame = new ParticleSystem.MinMaxCurve(0, .999f); sheet.frameOverTime = new ParticleSystem.MinMaxCurve(0);
        var pr = petals.GetComponent<ParticleSystemRenderer>(); pr.sharedMaterial = LfPetalMaterial(); petals.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear); Ref(petals.gameObject.AddComponent<SeasonParticles>(), "_Particles", petals, "_Season", SeasonCalendar.TET);

        // pháo hoa của tỉnh, phía xa
        var f = new GameObject("Phao_Hoa").AddComponent<FireworkView>(); f.transform.SetParent(g, false); Ref(f, "_Sprites", new List<Object> { LfSpr("phao_vang"), LfSpr("phao_do"), LfSpr("phao_xanh") }, "_Material", white);
        var qm = Object.FindObjectOfType<QuestManager>(true); Ref(qm, "_PicturePanel", Object.FindObjectOfType<UIStoryPicture>(true));
    }

    private static Material LfPetalMaterial()
    {
        string p = LF_ART + "Materials/M_Canh_Dao.mat"; var m = AssetDatabase.LoadAssetAtPath<Material>(p); if (m == null) { m = new Material(Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default")); AssetDatabase.CreateAsset(m, p); } m.mainTexture = LfSpr("canh_dao_0").texture; EditorUtility.SetDirty(m); return m;
    }

    // cờ đỏ sao vàng trước các nhà: Quốc khánh và mấy ngày Tết
    private static void LfHolidayDecor(System.Action<string, string, string, float, float, float> put)
    {
        // Quốc khánh: xóm nam có cờ sẵn, xóm bắc chờ Tí treo xong (việc national_day) mới có
        const string DAYS = "giao_thua,mung,hoi_lang";
        foreach (var p in new[] { new Vector2(9.2f, 71.8f), new Vector2(-25.6f, 71.4f), new Vector2(-61.3f, 71.4f), new Vector2(-50.9f, 44.9f), new Vector2(11.4f, -41.8f), new Vector2(29.4f, -42.4f), new Vector2(-22.8f, -42.4f), new Vector2(-20.8f, -22.6f), new Vector2(39.6f, -23.6f), new Vector2(24.9f, 70.9f) }) put(p.y > 0f ? DAYS : DAYS + ",quoc_khanh", p.y > 0f ? "national_day" : "", "ic_co_sao", p.x, p.y, .5f);
    }

    // ================================================================= cuốn lịch bloc
    private static UICalendarPanel LfCalendarUi(RectTransform root)
    {
        var r = UChild(root, "Cuon_Lich"); Full(r); var p = UChild(r, "Bang"); Full(p); var dim = LfBox(p, "Nen_Toi", 0, 0, 6000, 4000); UFlat(dim, DIM, true); var k = LfBox(p, "Khung", 0, -6, 0, 0); Ensure<UIPopIn>(k.gameObject);

        // tờ hôm nay
        var c = LfBox(k, "Lich_Bloc", -590, 0, 668, 1002); LfPic(c, LfSpr("Lich_Bloc"), true, true); var red = Hex("D8322A");
        var mo = LfTxt(c, "Thang", "", 46, 28, red, 0, -4, 540, 58); var dy = LfTxt(c, "Ngay", "", 250, 120, red, 0, -142, 560, 250); dy.fontStyle = FontStyles.Bold; var wk = LfTxt(c, "Thu", "", 50, 28, red, 0, -276, 540, 62); var lu = LfTxt(c, "Am_Lich", "", 34, 20, BROWN, 0, -326, 540, 46); var no = LfTxt(c, "Ghi_Chu", "", 30, 18, LF_TITLE, -34, -396, 452, 88);

        // các ngày vui
        var b = LfBox(k, "Bang_Ngay_Vui", 330, 0, 1130, 960); Sliced(b, "board", 1.7f, true); LfTxt(b, "Tieu_De", "Những ngày vui sắp tới", 48, 30, LF_TITLE, 0, 396, 900, 64, TextAlignmentOptions.Center, "cal.next"); var rows = new List<UICalendarPanel.Row>();
        for (int i = 0; i < 14; i++)
        {
            var w = LfPaper(b, "Dong_" + i, i < 7 ? -262 : 262, 306 - i % 7 * 108, 506, 98, Hex("FFF8E6")); var t = w.rectTransform; var ic = LfIcon(t, "Hinh", "ic_lich", -200, 0, 78, 78); var nm = LfTxt(t, "Ten", "", 32, 18, LF_TITLE, 38, 19, 380, 44, TextAlignmentOptions.Left); var dt = LfTxt(t, "Con_Lai", "", 26, 16, BROWN, 38, -20, 380, 38, TextAlignmentOptions.Left); var st = LfIcon(t, "Dau_Do", "dau_do", 200, 0, 92, 92); st.rectTransform.localRotation = Quaternion.Euler(0, 0, -14); st.gameObject.SetActive(false);
            rows.Add(new UICalendarPanel.Row { Root = t.gameObject, Plate = w, Icon = ic, Name = nm, Date = dt, Stamp = st.gameObject });
        }

        var u = r.gameObject.AddComponent<UICalendarPanel>(); Ref(u, "_Panel", p.gameObject, "_ButtonClose", LfClose(k, 868, 440), "_TextMonth", mo, "_TextDay", dy, "_TextWeek", wk, "_TextLunar", lu, "_TextNote", no); StSet(u, "_Rows", rows); StSet(u, "_RowColor", Hex("FFF8E6")); StSet(u, "_TodayColor", Hex("FFE08A")); StSet(u, "_Red", red); StSet(u, "_Ink", Hex("2C6B3F")); p.gameObject.SetActive(false); return u;
    }

    // tờ lịch nhỏ cạnh đồng hồ
    private static void LfCalendarLeaf(RectTransform hud, UICalendarPanel panel)
    {
        var t = UChild(hud, "To_Lich"); Place(t, 0, 1, .5f, .5f, 652, -80, 104, 104); Btn(t, "sq_cream"); var top = LfBox(t, "Dai_Do", 0, 30, 82, 30); var ti = Ensure<Image>(top.gameObject); ti.sprite = _round; ti.type = Image.Type.Sliced; ti.pixelsPerUnitMultiplier = 4f; ti.color = Hex("D8322A"); ti.raycastTarget = false;
        var m = LfTxt(top, "Thang", "", 22, 12, Color.white, 0, 0, 76, 28); var d = LfTxt(t, "Ngay", "", 52, 28, BROWN, 0, -14, 84, 58); var k = UChild(t, "Co_Moi"); Place(k, 1, 1, .5f, .5f, -10, -10, 38, 38); LfPic(k, LfSpr("ui_sao")); k.gameObject.SetActive(false);
        Ref(t.gameObject.AddComponent<UICalendarLeaf>(), "_Button", t.GetComponent<Button>(), "_TextMonth", m, "_TextDay", d, "_Mark", k.gameObject, "_Panel", panel);
    }
}
#endif
