// BỐ CỤC LÀNG - sửa số ở đây rồi chạy lại menu Tools/Village Natural.
// Toạ độ thiết kế: gốc (0,0) là gốc cây đa, 1 unit = 1 unit trong scene, trục y hướng lên.
// Khi dựng, cả làng được dời theo ORIGIN để sân chó nằm trùng Patrol_Area có sẵn trong scene.
//
// Cỡ tham chiếu: Player cao 2.04 (collider 0.72), chó dài 2.56 (collider 0.9).
//   Khoảng trống: đường chính 8-9, ngõ 6-7.5, hẻm tắt >= 4.5, cổng sân >= 4.2 -> player và chó chạy song song được.
//   Phần đất nhìn thấy hẹp hơn khoảng trống này; dải cỏ ven đường vẫn chạy được.
#if UNITY_EDITOR
using UnityEngine;

public static partial class VillageNatural
{
    public static readonly Vector2 ORIGIN = new Vector2(-10f, 0f);

    // Tim đường tàu (dọc theo trục y, bên trái làng)
    public const float TRACK_X = -106f;

    // KHU TRỒNG TRỌT CỦA PLAYER: 4 lô 3x3, cách nhau đúng 3 ô. Mỗi giá trị là ô góc dưới trái của lô (toạ độ thiết kế, số nguyên để khớp Grid).
    public static readonly Vector2Int[] FarmPlots = { new Vector2Int(-80, 52), new Vector2Int(-74, 52), new Vector2Int(-80, 58), new Vector2Int(-74, 58) };
    private static readonly Rect FarmYard = Rect.MinMaxRect(-87, 45.4f, -64, 68.2f);          // trong hàng rào

    // Hai cầu gỗ bắc qua kênh phía tây: (giữa cầu, tim lối đi)
    private static readonly Vector2[] Bridges = { new Vector2(-84.8f, 14f), new Vector2(-83.2f, -36.2f) };

    // Đường khép kín giữa lòng kênh: bên trong là làng, bên ngoài là ruộng
    private static readonly float[] CanalRing = {
        104,87, 62,86.5f, 30,88, 0,86.5f, -30,88, -60,87, -82,84.5f, -92,75, -92.8f,56, -92,40, -86,28, -84,0, -82.5f,-25, -83.5f,-45, -78,-55.5f,
        -60,-58.5f, -30,-57, 0,-58, 30,-57.2f, 55,-58.5f, 104,-57.5f };

    // Mép sông bên phải (x, y) từ trên xuống; đoạn y -12..-46 lõm vào thành vũng bến thuyền
    private static readonly float[] RiverBank = {
        83,102, 80,88, 81,76, 77,63, 74,50, 77,38, 74.5f,25, 76.5f,12, 75,2, 79,-6, 86,-11.5f, 81,-15, 76.5f,-18.5f, 73,-24, 72,-30, 73,-36, 77,-40.5f,
        82,-44.5f, 86,-47, 84,-52, 80,-58, 80,-78 };

    private static void R(float w, bool rut, params float[] p) => _roads.Add(new Road { w = w, vis = w < 5 ? 3.5f : w * .86f, rut = rut, line = Curve(p, 1.2f) });
    private static void D(float x, float y, float rx, float ry, float rot = 0, bool box = false) => _dirt.Add(new Blob { x = x, y = y, rx = rx, ry = ry, rot = rot, box = box });
    private static void BrickYard(float x, float y, float rx, float ry, float rot, bool box = true) => _brick.Add(new Blob { x = x, y = y, rx = rx, ry = ry, rot = rot, box = box });
    private static void Soil(float x, float y, float rx, float ry, float rot) => _soil.Add(new Blob { x = x, y = y, rx = rx, ry = ry, rot = rot, box = true });

    // Vùng ngoài kênh không cấy lúa (quanh ga, dọc bờ)
    private static void Meadow(float x, float y, float rx, float ry) => _meadow.Add(new Blob { x = x, y = y, rx = rx, ry = ry, box = true });

    private static void DefineGround()
    {
        // ---- nước
        _waterLines.Add(new Road { w = 5.5f, line = Curve(CanalRing, 2f) });
        _ponds.Add(new Blob { x = -26, y = 2.4f, rx = 8.6f, ry = 5.7f, rot = 8 });

        // ---- đường làng (bề rộng, có vệt xe, các điểm uốn)
        R(9, true, 0, -51, 0, -42, -2.5f, -33, 1.5f, -21, 0, -10);                                           // cổng làng -> cây đa
        R(9, true, 1.5f, 19, 2.2f, 26, 4.5f, 33);                                                            // cây đa -> đình
        R(7.5f, true, -9, -6, -22, -9, -36, -7, -52, -9.5f, -62, -6.5f, -67, -3, -69, 4, -66, 11);           // phía tây: ao, tạp hoá, cối nước
        R(7, true, -66, 11, -62, 14, -48, 16.5f, -33, 13.5f, -20, 15.5f, -10, 18.8f, 1, 19.8f, 11, 18.5f, 18, 14.5f);
        R(6.5f, false, 2.5f, 26, -9, 31, -24, 37, -40, 35, -55, 38, -64, 33.5f, -69.5f, 24, -66, 11);        // ngõ xóm trên
        R(8, true, 18, 14.5f, 30, 15.5f, 46, 13.5f, 60, 16, 69, 12);                                         // trước sân chó
        R(7.5f, true, 9, -6, 22, -9.5f, 38, -8, 54, -11, 66, -8, 70, 0, 69, 12);                             // trạm xá, chuồng trâu, biệt thự
        R(6.5f, false, 17, 14, 19.6f, 22, 19.3f, 34, 22, 42, 34, 46, 50, 45, 64, 46.5f, 69, 38, 67.5f, 25, 69, 12); // vòng quanh sân chó
        R(7, true, 0, -27, 14, -29.5f, 28, -28.5f, 44, -31, 57, -29, 68, -31);                               // ra bến thuyền
        R(7, true, -1.5f, -29.5f, -14, -28, -27, -30, -36, -28.5f, -46, -30);                                // ra chợ
        R(7, false, -36, -28.5f, -34.8f, -18, -36, -8);
        R(7, false, -52, -10, -54, -18, -55, -27);                                                           // cổng chợ phía bắc
        R(7.8f, false, -1, -38.5f, -6, -43.5f, -14, -48.5f, -28, -49.5f, -38, -47, -41.5f, -40, -38, -30);      // đường bờ mương trái
        R(7.8f, false, 1, -38.5f, 6, -44, 12, -49, 24, -51, 40, -51.3f, 54, -49.5f, 61.5f, -44, 62, -36, 61, -30);
        R(6, false, -9, -3, -14, 3, -15, 10, -16, 15);                                                       // hai lối vòng quanh cây đa
        R(6, false, 9, -3, 13.4f, 4, 14.2f, 10, 16.5f, 14.5f);
        R(6, true, 0, -61, 1.2f, -66, 0, -72);                                                               // đường ra đồng
        // ---- khu mở rộng phía bắc, khu trồng trọt, ga tàu
        R(6.5f, false, -64, 33.5f, -70.5f, 37, -75.2f, 42, -75.6f, 48);                                      // vào cổng khu trồng trọt
        R(6.5f, false, -58.5f, 37, -57.4f, 45, -58.2f, 54, -55, 60.5f, -46, 63.5f);
        R(5.5f, false, -69.6f, 56.6f, -66, 56.7f, -62, 56.2f, -57.8f, 55);                                                  // cổng phụ phía đông của khu trồng trọt
        R(7, true, -46, 63.5f, -32, 63.5f, -16, 64.5f, 0, 66, 15, 65, 30, 64.5f, 45, 65, 60, 63.5f, 67.5f, 58.5f, 69.6f, 51, 64.5f, 46.5f);
        R(4.8f, false, -37, 36, -35.8f, 44, -35.6f, 53, -36.5f, 63);
        R(5.5f, false, 21.6f, 42, 22.3f, 50, 21.2f, 58, 21.5f, 65);
        R(6, true, -66, 11, -74, 13.2f, -80, 14, -89, 14, -95, 13.4f);                                       // qua cầu ra ga
        R(6, false, -70, -37, -76, -36.2f, -83.2f, -36.2f, -89.5f, -35.4f, -91.8f, -27, -90.6f, -12, -91.5f, 0, -95, 13.4f);
        R(5, false, -91, -18.4f, -98, -18, -106, -18, -113, -18.6f, -117, -23);                              // lối băng qua đường tàu ra ruộng
        // hẻm tắt nối các đường, để cắt đuôi
        R(4.8f, false, -54, 15, -51.4f, 21, -52.2f, 29, -46, 36.5f);
        R(4.8f, false, -38, 14.4f, -34.2f, 19.5f, -34.8f, 28, -28, 36.4f);
        R(4.8f, false, -39, -8, -36.2f, -2, -36.2f, 5, -41.5f, 15);
        R(4.8f, false, 36, 14.4f, 32.6f, 6, 32.7f, -1, 28.4f, -8.8f);
        R(4.6f, false, 46, 13.5f, 50.2f, 6.5f, 50.5f, -1.5f, 54, -10.8f);
        R(4.8f, false, 37.5f, -8, 33.4f, -14, 32.9f, -21, 38, -30);
        R(4.6f, false, 56, -11, 52.5f, -16, 52.3f, -23, 48.6f, -30);
        R(4.8f, false, 30.5f, -28.8f, 26, -35, 26.2f, -42, 21, -50.8f);
        R(4.8f, false, 41.5f, -30.8f, 45.6f, -36.6f, 45.5f, -43, 49.6f, -50);
        R(4.8f, false, -20.5f, -29, -25.2f, -35, -25.9f, -42, -30, -49.4f);

        // ---- sân đất nện: chỉ là chỗ đất bị giẫm mòn, mép cỏ tự lấn vào
        D(0, 2.5f, 14.2f, 13);                          // quanh sân cây đa
        D(4.5f, 31.5f, 12, 4);                          // trước đình
        D(-60.5f, 21, 8, 4.2f, -6); D(-43, 19.6f, 6.6f, 3.6f, 5); D(-24, 18.6f, 9, 4);
        D(-44, -1, 7.2f, 3.6f, 4); D(-60, -.8f, 6.8f, 3.4f, -5); D(-36.2f, 1.5f, 2, 5); D(-70, 2, 5, 6.4f);
        D(-25.4f, -19, 5.8f, 4.8f, 12); D(-15, -24.4f, 7, 2.2f); D(-46, -21, 7.5f, 4.6f, 6);
        D(-60, -35, 17.5f, 13.2f, 4); D(-70, -42, 6, 5); D(-50, -45, 7, 5.5f);                                // chợ
        D(-16.5f, -44.6f, 8.6f, 4, 2); D(-33, -43.6f, 6.2f, 3.6f, -4);
        D(24.5f, -2.6f, 7.5f, 3.4f); D(42, -.8f, 8.4f, 3.6f, 3); D(58.5f, -2.4f, 7.6f, 3.6f);
        D(20, -19.6f, 12.6f, 7.6f, -2);                                                                        // bãi bóng
        D(45.5f, -25.5f, 6, 2.6f); D(59, -24.6f, 6, 2.6f); D(35.5f, -21.4f, 4.4f, 3.6f);
        D(18, -44, 6.6f, 3.2f, 5); D(36, -45.6f, 9.6f, 4.6f, -2); D(53, -43.6f, 6.6f, 3.6f, -6);
        D(47, 49.2f, 20, 3.4f, 1); D(48, 51, 9, 3); D(66, -30.5f, 4.5f, 3.2f);
        D(-45, 41.6f, 8.6f, 4, -2); D(-26, 42.8f, 6.8f, 3.6f, 7); D(-14.5f, 43.6f, 4.8f, 3.4f);
        D(39, 28.6f, 10, 4.8f, 8); D(40, 22, 4.6f, 3.4f); D(22.5f, 28.3f, 3.6f, 2.6f); D(59, 28.8f, 5, 2.6f);  // sân chó và ba lối vào

        D(-38, 69.2f, 9, 3.4f, 2); D(-19.5f, 69.4f, 6.4f, 2.8f, -4); D(-1, 71, 9.4f, 4.4f); D(15, 69.6f, 6, 2.8f, 5); D(30.5f, 69.4f, 7.4f, 3.2f, -3);
        D(69, 67, 5.6f, 2.8f, 8); D(-55, 69.8f, 6.2f, 2.8f, -5); D(52, 68.4f, 5, 1.8f);                        // sân các nhà phía bắc
        D(-95, 12.4f, 6.6f, 5.4f); D(-97, -13.6f, 4.6f, 2.2f, 6); D(-97, -32.6f, 4.6f, 2.2f, -6);              // sân ga, hai nhà cạnh đường tàu
        _dirt.Add(new Blob { x = -75.5f, y = 56.5f, rx = 6.6f, ry = 6.6f, box = true, crisp = true });                              // nền đất quanh bốn lô
        Meadow(-95, -5, 8.4f, 50); Meadow(-97, 60, 6.5f, 44);

        // ---- lối đất nối cổng từng sân ra đường: cỏ là vật cản nên sân nào cũng phải có lối vào để cắt đuôi
        R(5.4f, false, -15, 43.5f, -16.5f, 39, -18, 34.5f); R(5.4f, false, -55, 69.5f, -54.6f, 64.5f, -52.6f, 61);              // nhà tranh nhỏ, nhà đầu xóm
        R(5.4f, false, 68.5f, 67.2f, 66.8f, 61); R(5.4f, false, -78, -7, -72, -6.4f, -66, -4.5f);                                  // nhà sàn ven sông, trước cối nước
        R(5.6f, false, 24.6f, -2, 24.4f, -8.6f); R(5.6f, false, 41.8f, -1, 41.8f, -8.6f); R(5.6f, false, 58.4f, -2, 58.4f, -9.6f);  // trạm xá, chuồng trâu, biệt thự
        R(5.6f, false, -25.6f, -20, -25.2f, -28.6f);                                                                                  // sân giếng nhà chữ L
        R(5.4f, false, -46.5f, -23, -55, -23.6f); R(5.4f, false, -16.8f, -44, -17, -49); R(5.4f, false, -32.6f, -43.4f, -32.8f, -48.6f); R(5.4f, false, 16.8f, -43.6f, 16.8f, -50);   // quán nước, ba nhà bờ mương
        R(6, false, 18.5f, 28.4f, 26, 28.4f); R(6, false, 40, 23, 40, 15); R(6, false, 54, 28.9f, 67, 28.9f);                       // ba cổng sân chó
        foreach (var b in Bridges) { D(b.x - 8.4f, b.y + .2f, 3.6f, 3.2f); D(b.x + 8.4f, b.y, 3.6f, 3.2f); }                         // miệng hai cây cầu

        // ---- sân gạch: mép gạch vỡ, cỏ rêu mọc xen
        BrickYard(4.5f, 38.4f, 11, 7.2f, 0);            // sân đình
        BrickYard(-24, 19.4f, 7.8f, 3.7f, 1);              // uỷ ban xã
        BrickYard(-45, 42, 7.8f, 3.9f, -2);
        BrickYard(-16.5f, -44.3f, 7.8f, 3.6f, 2);
        BrickYard(24.5f, -2, 6.8f, 3.1f, -1.5f);        // trạm xá
        BrickYard(58.5f, -1.8f, 6.8f, 3.3f, 2);
        BrickYard(36, -45.3f, 8.8f, 4.3f, -2);             // sân phơi thóc
        BrickYard(-60.5f, -37.5f, 12, 8.2f, 12, false);                // giữa chợ

        // ---- đất trồng
        BrickYard(-1, 71.4f, 8, 3.6f, 0);                // sân chùa
        BrickYard(-38, 69.6f, 7.4f, 2.6f, 1);             // sân trường
                foreach (var p in FarmPlots) _soil.Add(new Blob { x = p.x + 1.5f, y = p.y + 1.5f, rx = 1.72f, ry = 1.72f, box = true, crisp = true });
        Soil(51.5f, 75.6f, 10, 6.6f, -2);               // vườn rau cảnh, dời từ góc trên trái sang đây
        Soil(-8.5f, 25.2f, 4.4f, 2.1f, 8);
        Soil(61.4f, 35.2f, 2.5f, 3.6f, -6);              // luống rau sau tường sân chó
    }

    // Loại ruộng: 0 lúa chín, 1 lúa xanh, 2 ruộng cấy, 3 rạ
    private static int PaddyType(float x, float y, float h)
    {
        if (x < -108 && y > -34 && y < -8) return 1;
        if (y < -58 && x > 36 && x < 62) return 2;       // nơi đặt thợ cấy
        if (y < -58 && x > -52 && x < -34) return 3;     // nơi trâu cày
        return h < .42f ? 0 : h < .84f ? 1 : h < .92f ? 2 : 3;
    }

    // Dời cả cụm nhà + rào + đồ trong sân một lượt, để các nhà không thẳng hàng nhau
    private static Vector2 _shift;
    private static void Shift(float x = 0, float y = 0) => _shift = new Vector2(x, y);

    private static void PlaceObjects()
    {
        Shift();
        // ======================= ĐIỂM NHẤN =======================
        BuildBanyan(0, -7.4f, 23);
        BuildGate(0, -61.4f, 17);
        BuildDock(76, -46.6f, 22);

        // Đình làng
        Put("Buildings", "06_House_B_02", 4.5f, 44.6f, 16.5f, 'H', name: "Dinh_Lang");
        Put("Props", "Incense_Urn", 4.5f, 39.2f, 2.1f, 'S');
        Put("Props", "Flag_Festival", -3.2f, 41.5f, 1.8f, 'P'); Put("Props", "Flag_Festival", 12.2f, 41.5f, 1.8f, 'P', true);
        Put("Props", "Flag_Vietnam", -1.6f, 33.4f, 2, 'P'); Put("Props", "Flag_Vietnam", 10.6f, 33.4f, 2, 'P', true);
        Put("Props", "Lantern_String", -3.1f, 36.2f, 3.6f); Put("Props", "Lantern_String", 12.2f, 36.6f, 3.6f);
        Fence("TileRoofWall", -5.9f, 33.2f, -6.2f, 46.5f); Fence("TileRoofWall", 14.9f, 33.4f, 15.2f, 46.3f);
        Fence("TileRoofWall", -5.9f, 33.2f, -2.4f, 33.0f); Fence("TileRoofWall", 11.6f, 33.1f, 14.9f, 33.4f);
        Put("Trees", "09_Tree_B_06", -8.6f, 41.5f, 6.4f, 'T'); Put("Trees", "09_Tree_B_05", -8.2f, 48.5f, 6.6f, 'T');
        Put("Trees", "09_Tree_B_06", 17.4f, 48.4f, 6.6f, 'T', true);

        // ======================= XÓM TRÊN (bắc) =======================
        Put("Buildings", "05_House_A_01", -45, 45, 13, 'H', name: "Nha_Ba_Gian");
        Fence("Brick", -52.2f, 39.6f, -48.2f, 39.3f); Fence("Brick", -42.4f, 39.2f, -38.4f, 39.5f, -38.2f, 45);
        Put("Props", "Clay_Jars", -50.2f, 43.4f, 2.3f, 'S'); Put("Props", "Potted_Plants", -39.8f, 43.6f, 2.2f, 'S');
        Put("Buildings", "05_House_A_02", -26, 46, 12, 'H', name: "Nha_Bep_Phu");
        Fence("Bamboo", -33, 41.5f, -29.6f, 41.2f); Fence("Bamboo", -23, 41, -19.8f, 41.4f);
        Put("Props", "Laundry_Line", -21.8f, 43.4f, 3.4f); Put("Props", "Firewood", -31, 44.4f, 2.2f, 'S');
        Put("Buildings", "07_House_C_03", -14.5f, 47.2f, 9, 'H', name: "Nha_Tranh_Nho");
        Put("Props", "Haystack", -18.6f, 44.6f, 3, 'S');
        Shift(-.5f, 1.8f);
        Put("Buildings", "05_House_A_03", -60, 22.4f, 12, 'H', name: "Nha_Tranh_Lon");
        Fence("Thatch", -67.2f, 24.5f, -67, 19.4f, -62.6f, 18.8f); Fence("Thatch", -57.4f, 18.7f, -54, 19);
        Put("Props", "10_Props_01", -64.8f, 20.2f, 3.4f, 'S'); Put("Props", "10_Props_03", -55.6f, 20.6f, 2.6f, 'S');
        Shift();
        Put("Buildings", "07_House_C_01", -43, 22.6f, 11, 'H', name: "Nha_Cua_Xanh");
        Fence("Picket", -48.8f, 23.5f, -48.9f, 19, -45.4f, 18.8f); Fence("Picket", -40.8f, 18.7f, -37.4f, 19.1f, -37.3f, 23.4f);
        Put("Props", "Bicycle", -47.2f, 20.6f, 2.5f, 'S');
        Put("Buildings", "13_Public_Buildings_04", -24, 22, 12.6f, 'H', name: "Uy_Ban_Xa");
        Fence("StoneWall", -31, 17.9f, -27, 17.6f); Fence("StoneWall", -21.4f, 17.5f, -17, 17.8f, -16.8f, 21.5f);
        Put("Props", "Flag_Vietnam", -29.8f, 19, 2.1f, 'P'); Put("Props", "Bench", -18.6f, 19.6f, 2.6f, 'B');
        for (int c = 0; c < 3; c++) Put("Crops", c == 1 ? "16_Crop_Stages_07" : "16_Crop_Stages_08", -11.1f + c * 2.6f, 24.2f + c * .4f, 2.4f);

        // ======================= XÓM GIỮA (tây): cối nước, tạp hoá, ao sen =======================
        BuildMill(-77.6f, -4.8f);
        Put("Buildings", "07_House_C_03", -60, 1.6f, 10, 'H', true, "Nha_Vach_Dat");
        Fence("Woven", -65.8f, 2.5f, -65.6f, -2.2f); Fence("Woven", -57.4f, -3, -54.2f, -2.7f);
        Put("Props", "Haystack", -64, -1.4f, 3.2f, 'S'); Put("Props", "10_Props_09", -55.6f, -.4f, 3.2f, 'B');
        Shift(0, 1.4f);
        Put("Buildings", "06_House_B_03", -44, .6f, 11, 'H', name: "Tap_Hoa");
        Put("Props", "12_Market_Pieces_12", -50.4f, -1.2f, 2.6f, 'S'); Put("Props", "Bench", -38.6f, -1.6f, 2.6f, 'B');
        Shift();
        Put("Props", "10_Props_04", -23, -5, 3, 'B');
        Deco("LilyPads_Lotus", -29.5f, 4.2f, 2.6f); Deco("LilyPads_Lotus", -23.2f, 1.2f, 2.3f); Deco("LilyPads_Small", -26.5f, 1, 1.6f); Deco("LilyPads_Small", -21.5f, 4, 1.5f);
        Deco("LilyPads_Lotus", -25.4f, 5.4f, 2); Deco("LilyPads_Small", -30.6f, .8f, 1.7f);
        Put("Trees", "08_Tree_A_04", -33.2f, 8.8f, 5.4f, 'T'); Put("Trees", "08_Tree_A_03", -19.6f, 9.2f, 4.4f, 'T'); Put("Trees", "Reed_Clump", -33, 6.4f, 1.9f); Put("Trees", "Reed_Clump", -17.4f, -.6f, 1.7f);

        // ======================= TÂY NAM: nhà chữ L, quán nước, chợ =======================
        Put("Buildings", "05_House_A_04", -14.6f, -22.6f, 12, 'H', name: "Nha_Chu_L");
        Fence("Hedge", -31, -24.4f, -31.2f, -19); Fence("Hedge", -31, -24.5f, -27.8f, -24.7f);
        Put("Props", "10_Props_05", -27.6f, -18, 2.8f, 'S', name: "Gieng_Nuoc"); Put("Props", "Laundry_Line", -23.6f, -16.2f, 3.6f); Put("Props", "10_Props_03", -22, -20.8f, 2.4f, 'S');
        Put("Buildings", "06_House_B_04", -46.3f, -20.4f, 10, 'H', name: "Quan_Nuoc");
        Put("Trees", "08_Tree_A_07", -40.6f, -19.6f, 7, 'T', name: "Cay_Bang"); Put("Props", "10_Props_04", -41.2f, -22.2f, 2.8f, 'B');
        // chợ quê: hàng quán tụ tự nhiên quanh khoảng sân, không xếp hàng thẳng lối
        Put("Market", "12_Market_Pieces_10", -53.8f, -18.6f, 7.8f, 'G', name: "Cong_Cho");
        Put("Market", "12_Market_Pieces_01", -67, -26.4f, 12.5f, 'H', name: "Lan_Cho_Mai_Ton");
        Put("Market", "18_Stall_With_OldMan", -60.4f, -37, 6.6f, 'B');
        Put("Market", "12_Market_Pieces_02", -72.8f, -33.8f, 4.8f, 'B'); Put("Market", "12_Market_Pieces_03", -74, -40.4f, 4.6f, 'B'); Put("Market", "12_Market_Pieces_08", -70.6f, -47.6f, 4.7f, 'B');
        Put("Market", "12_Market_Pieces_04", -63.6f, -49.4f, 4.8f, 'B'); Put("Market", "12_Market_Pieces_05", -56.2f, -48, 5.2f, 'B', true); Put("Market", "12_Market_Pieces_07", -48.6f, -47.2f, 5.4f, 'B');
        Put("Market", "12_Market_Pieces_06", -48.4f, -37.4f, 5, 'B', true);
        Put("Market", "12_Market_Pieces_11", -66.4f, -32.4f, 2.8f); Put("Market", "12_Market_Pieces_12", -54.4f, -32.2f, 2.6f, 'S'); Put("Market", "10_Props_11", -65.4f, -41.2f, 1.3f); Put("Market", "10_Props_11", -55, -41.4f, 1.2f);
        Put("Market", "Hand_Cart", -43.2f, -33.8f, 2.9f, 'B'); Put("Market", "12_Market_Pieces_11", -59.6f, -44.6f, 2.5f);

        // ======================= NAM =======================
        Put("Buildings", "05_House_A_01", -16.5f, -42.2f, 13, 'H', true, "Nha_Nam_Gian");
        Fence("TileRoofWall", -10, -42.5f, -9.8f, -46); Fence("TileRoofWall", -23.2f, -46.3f, -19.6f, -46.5f); Fence("TileRoofWall", -14, -46.6f, -10, -46.2f);
        Put("Props", "Potted_Plants", -21.6f, -43.6f, 2.2f, 'S'); Put("Props", "Bicycle", -11.6f, -43.8f, 2.4f, 'S');
        Shift(0, 1.5f);
        Put("Buildings", "05_House_A_03", -33, -42.6f, 9.6f, 'H', true, "Nha_Tranh_Bo_Muong");
        Fence("Bamboo", -38.8f, -45.7f, -35.4f, -46); Put("Props", "Firewood", -36.8f, -44.6f, 2.2f, 'S'); Put("Props", "10_Props_08", -29.2f, -44.4f, 2.4f, 'S');
        Shift(0, .9f);
        Put("Buildings", "07_House_C_01", 18, -42.6f, 11, 'H', true, "Nha_Vuon");
        Fence("Hedge", 12.2f, -41.8f, 12, -45.6f); Fence("Hedge", 20.6f, -46.2f, 23.6f, -46.4f, 23.8f, -42); Put("Props", "10_Props_07", 14.2f, -45.6f, 2.7f);
        Shift();
        Put("Buildings", "05_House_A_01", 35.5f, -42.2f, 13, 'H', name: "Nha_San_Phoi");
        Fence("Brick", 28.4f, -41.8f, 28.2f, -46.6f); Fence("Brick", 43.4f, -42, 43.6f, -46.8f);
        Put("Props", "Haystack", 41.6f, -44, 3.2f, 'S'); Put("Props", "Haystack", 30, -44, 2.6f, 'S');
        Shift(0, 1.5f);
        Put("Buildings", "07_House_C_03", 53, -42.6f, 10, 'H', name: "Nha_Kho_Cui");
        Fence("LogRail", 47.9f, -42.2f, 47.8f, -46.2f); Fence("LogRail", 55.8f, -46.8f, 58.2f, -46.4f); Put("Props", "Clay_Jars", 57, -44, 2.2f, 'S');

        Shift();
        // ======================= ĐÔNG =======================
        Put("Buildings", "13_Public_Buildings_05", 24.6f, .2f, 11.4f, 'H', name: "Tram_Xa");
        Fence("StoneWall", 18.4f, -.6f, 18.3f, -4.2f, 21.6f, -4.5f); Fence("StoneWall", 27.6f, -4.5f, 30.2f, -4.2f); Put("Props", "Bench", 28.6f, -1.6f, 2.5f, 'B');
        Shift(0, 1.3f);
        Put("Buildings", "07_House_C_04", 42, .8f, 13, 'H', name: "Chuong_Trau");
        Fence("LogRail", 35, .4f, 35.2f, -3.8f, 39, -4.2f); Fence("LogRail", 44.6f, -4.2f, 48, -3.9f); Put("Props", "10_Props_01", 37, -1.6f, 3.2f, 'S'); Put("Props", "Hand_Cart", 46.6f, -1.6f, 2.8f, 'B');
        Shift();
        Put("Buildings", "07_House_C_02", 58.5f, .8f, 12, 'H', name: "Biet_Thu_Mai_Xanh");
        Fence("CementWall", 52.8f, -.2f, 52.7f, -4.4f, 56, -4.7f); Fence("CementWall", 60.8f, -4.7f, 64.4f, -4.4f, 64.6f, .6f); Put("Props", "Potted_Plants", 54.4f, -1.4f, 2.2f, 'S');
        // bãi bóng: gôn là hai chồng gạch
        foreach (float gx in new[] { 11.4f, 28.6f }) { Put("Props", "14_Production_Infra_02", gx, -18.6f, 1.2f, 'S', name: "Gon_Chong_Gach"); Put("Props", "14_Production_Infra_02", gx - .2f, -21.8f, 1.2f, 'S', name: "Gon_Chong_Gach"); }
        Fence("Bamboo", 8.4f, -13.8f, 16.5f, -13.4f); Fence("Bamboo", 22, -13.3f, 30.4f, -13.7f);
        Put("Trees", "08_Tree_A_06", 36.4f, -20.4f, 8, 'T', name: "Cay_Gao_Hoa_Do"); Put("Props", "Bench", 35, -22.6f, 2.6f, 'B');
        Put("Buildings", "06_House_B_01", 45.6f, -23.6f, 9.8f, 'H', name: "Nha_Hai_Tang"); Put("Props", "Potted_Plants", 49.6f, -25.2f, 2, 'S');
        Put("Buildings", "05_House_A_02", 59, -22.6f, 10, 'H', true, "Nha_Ven_Song"); Put("Props", "Laundry_Line", 62.4f, -24.6f, 3.2f);

        // ======================= SÂN CHÓ (trùng Patrol_Area) =======================
        Put("Buildings", "07_House_C_01", 31, 31.2f, 10.4f, 'H', true, "Nha_Chu_Cho");
        Fence("CementWall", 24, 20.9f, 30, 20.5f, 36.4f, 20.6f); Fence("CementWall", 43.6f, 20.5f, 50, 20.7f, 56.4f, 21);
        Fence("CementWall", 24, 20.9f, 23.8f, 25.4f); Fence("CementWall", 23.7f, 31.4f, 24.1f, 39);
        Fence("CementWall", 24.1f, 39, 32, 39.4f, 40, 39.1f, 48, 39.5f, 56.4f, 38.9f);
        Fence("CementWall", 56.4f, 21, 56.7f, 26); Fence("CementWall", 56.8f, 31.8f, 56.4f, 38.9f);
        BuildDogHouse(52.6f, 34.6f, 4.4f);
        Put("Props", "10_Props_01", 52.4f, 23.6f, 3.4f, 'S', name: "Dong_Rom_Nap"); Put("Props", "10_Props_03", 25.8f, 22.8f, 2.4f, 'S');
        Put("Trees", "09_Tree_B_03", 51.2f, 29.6f, 6, 'T');

        // ======================= BẮC: lò gạch, xay xát =======================
        Put("Buildings", "07_House_C_03", 32, 51.8f, 9.6f, 'H', true, "Kho_Thoc"); Put("Props", "10_Props_08", 26, 50.8f, 2.6f, 'S');
        BuildKiln(44.6f, 51); Put("Props", "14_Production_Infra_02", 54.4f, 52.6f, 4, 'B');
        Put("Buildings", "14_Production_Infra_04", 61.6f, 52, 8.4f, 'H', name: "May_Xay_Xat");

        // ======================= RẢI DỌC ĐƯỜNG =======================
        float[] poles = { -6.2f,-36, -6,-22, -19.6f,-12.6f, -42,-12.4f, -59.8f,-12.4f, -40.6f,10.8f, -57.4f,12.4f, 13.2f,24.6f, 24.6f,10.4f, 54.2f,9.6f, 63.4f,19.6f, 28.4f,-13.2f, 57,-14.6f, 10.6f,-34, 39.4f,-35.4f, -12.4f,-33 };
        for (int i = 0; i < poles.Length; i += 2) Put("Props", "14_Production_Infra_06", poles[i], poles[i + 1], 2.9f, 'P', name: "Cot_Dien");
        Put("Props", "Hand_Cart", 24, -33, 2.8f, 'B'); Put("Props", "10_Props_09", -28.6f, 9.4f, 2.9f, 'B');

        PlaceNorth(); PlaceFarm(); PlaceStation(); PlaceCharacters(); PlaceEffects();
    }

    // ======================= XÓM MỚI PHÍA BẮC: trường, chùa, quán phở, sửa xe, nhà sàn, vườn rau =======================
    private static void PlaceNorth()
    {
        Shift();
        Put("Buildings", "05_House_A_02", -55, 72, 11, 'H', true, "Nha_Dau_Xom"); Fence("Bamboo", -61.2f, 73.4f, -61, 68.6f, -57.6f, 68.2f); Fence("Bamboo", -52.2f, 68.3f, -48.8f, 68.7f, -48.6f, 73);
        Put("Props", "Haystack", -59, 70.6f, 2.8f, 'S');
        Put("Buildings", "School", -38, 72, 15.5f, 'H', name: "Truong_Lang"); Put("Props", "Flag_Vietnam", -43.6f, 69.8f, 2.2f, 'P');
        Fence("Picket", -46.4f, 72.6f, -46.2f, 67.4f, -41.4f, 67.1f); Fence("Picket", -34.4f, 67.1f, -30, 67.4f, -29.8f, 72.6f); Put("Props", "Swing", -31.9f, 69.4f, 3, 'N');
        Put("Buildings", "Bougainvillea_House", -19.4f, 71.6f, 12, 'H', name: "Nha_Hoa_Giay"); Fence("Hedge", -26.2f, 72.4f, -26, 68.2f, -22.8f, 68); Fence("Hedge", -15.8f, 68, -12.8f, 68.2f, -12.6f, 72.4f);
        Put("Props", "Bicycle", -24, 70, 2.4f, 'S');
        Put("Buildings", "Pagoda", -1, 74.2f, 14, 'H', name: "Chua_Lang"); Put("Props", "Incense_Urn", -1, 68.7f, 2, 'S'); Put("Props", "Stone_Table", -7.2f, 70.8f, 2.7f, 'S'); Put("Props", "Shrine_Post", 6.5f, 71.8f, 1.4f, 'S');
        Fence("StoneWall", -9.6f, 75, -9.8f, 69); Fence("StoneWall", 7.6f, 75, 7.8f, 69);
        Put("Buildings", "Bike_Repair", 15.4f, 72, 11, 'H', name: "Sua_Xe"); Put("Props", "Bicycle", 20, 69.8f, 2.4f, 'S', true); Put("Props", "Bench", 11.4f, 70, 2.5f, 'B');
        Put("Buildings", "Pho_House", 30.6f, 71.8f, 11.5f, 'H', name: "Quan_Pho"); Put("Props", "Lantern_String", 25.6f, 68.8f, 3.4f); Put("Props", "Potted_Plants", 36.2f, 70.4f, 2, 'S');
        Put("Buildings", "Stilt_House", 69, 69.6f, 11.5f, 'H', name: "Nha_San_Ven_Song"); Put("Props", "Firewood", 63.8f, 70, 2.2f, 'S');

        // vườn rau cảnh (trước đây nằm ở góc trên trái)
        string[] rows = { "16_Crop_Stages_04", "16_Crop_Stages_08", "16_Crop_Stages_16", "16_Crop_Stages_07", "16_Crop_Stages_12" };
        for (int r = 0; r < 4; r++)
            for (int c = 0; c < 6; c++)
            {
                if (r == 0 && c == 5 || r == 2 && c == 2) continue;         // chừa vài ô trống cho đỡ đều
                Put("Crops", rows[(r * 2 + (c > 3 ? 1 : 0)) % 5], 43.9f + c * 2.9f + (r % 2) * .5f + J(r, c) * .35f, 70.8f + r * 2.9f + J(c, r) * .35f, 2.5f);
            }
        Fence("LogRail", 40.4f, 81.6f, 40.2f, 69.4f, 47.8f, 69); Fence("LogRail", 54.6f, 69, 62, 69.4f, 62.2f, 76);
        Put("Props", "Scarecrow", 57.6f, 76.6f, 2.2f, 'N'); Put("Props", "Veggie_Crate", 60, 70.4f, 1.7f, 'S'); Put("Props", "Wheelbarrow", 43, 69.9f, 2.4f, 'N');
        float[] poles = { -49.6f,60, -27.6f,60.4f, -8.6f,62, 10.6f,61.4f, 37.4f,61, 55.6f,60.2f, -61.8f,47.4f, -78.6f,4.6f, -91.8f,-46.5f };
        for (int i = 0; i < poles.Length; i += 2) Put("Props", "14_Production_Infra_06", poles[i], poles[i + 1], 2.9f, 'P', name: "Cot_Dien");
    }

    // ======================= KHU TRỒNG TRỌT CỦA PLAYER =======================
    private static void PlaceFarm()
    {
        Shift(); var f = FarmYard;
        Fence("Picket", f.xMin, f.yMax, f.xMin + .2f, f.yMin); Fence("Picket", f.xMin, f.yMax, f.xMax, f.yMax + .2f);
        Fence("Picket", f.xMin + .2f, f.yMin, -78.4f, f.yMin - .2f); Fence("Picket", -72.8f, f.yMin - .2f, f.xMax, f.yMin);     // cổng chính 5.6
        Fence("Picket", f.xMax, f.yMax + .2f, f.xMax + .1f, 59.4f); Fence("Picket", f.xMax + .1f, 54, f.xMax, f.yMin);             // cổng phụ 5.4
        Put("Props", "Tool_Shed", -67.6f, 64.6f, 4.8f, 'H', name: "Choi_Dung_Cu"); Put("Props", "10_Props_05", -84.2f, 64.6f, 2.8f, 'S', name: "Gieng_Tuoi");
        Put("Props", "Scarecrow", -75.5f, 64.4f, 2.3f, 'S', name: "Bu_Nhin"); Put("Props", "Farm_Sign", -70.8f, 44, 1.9f, 'S', name: "Bien_Vuon");
        Put("Props", "Watering_Can", -66.8f, 61.4f, 1.6f, 'N'); Put("Props", "Veggie_Crate", -66.6f, 48, 1.8f, 'S'); Put("Props", "Wheelbarrow", -84, 48.6f, 2.5f, 'S');
        Put("Bushes", "Bush_Marigold", -79.6f, 44.2f, 2, 'N'); Put("Bushes", "Bush_Rose", -62.4f, 60.8f, 2, 'N');
    }

    // ======================= GA LÀNG VÀ ĐƯỜNG TÀU (bên trái) =======================
    private static void PlaceStation()
    {
        Shift();
        BuildRailway(); BuildPlatform(-101.1f, -4, 20);
        Put("Buildings", "Station", -94.8f, 19.8f, 12.6f, 'H', name: "Ga_Lang");
        Put("Props", "Rail_Clock", -98.4f, 16.4f, 1.6f, 'P'); Put("Props", "Rail_Lamp", -100.2f, -2.4f, 1.1f, 'P'); Put("Props", "Rail_Lamp", -100.2f, 18.6f, 1.1f, 'P'); Put("Props", "Rail_Bench", -100.1f, 9.4f, 2.7f, 'B'); Put("Props", "Rail_Crates", -100.2f, 2.4f, 2.5f, 'B');
        Put("Props", "Rail_Barrier", -101, -21.8f, 2.8f, 'P'); Put("Props", "Rail_Barrier", -111.2f, -14.8f, 2.8f, 'P', true); Put("Props", "Rail_Signal", -101.6f, -14.4f, 1.1f, 'P'); Put("Props", "Rail_Signal", -101.8f, 32, 1.1f, 'P');
        Put("Buildings", "07_House_C_01", -98, -11.6f, 8, 'H', true, "Nha_Gac_Ghi"); Put("Buildings", "05_House_A_03", -98, -30.6f, 8, 'H', name: "Nha_Canh_Duong_Tau");
        Put("Props", "Haystack", -102, -32.6f, 2.4f, 'S'); Put("Buildings", "14_Production_Infra_05", -96.6f, 36, 4.6f, 'S', name: "Cot_Phat_Song");
        foreach (var b in Bridges) BuildBridge(b.x, b.y);
        BuildTrain(-1.5f);
    }

    // ======================= NHÂN VẬT PHỤ (có hoạt ảnh): ai làm gì, ở đâu =======================
    private static void PlaceCharacters()
    {
        Npc("NPC_OldWoman_Broom", 9.4f, 36.2f, "quet san dinh"); Npc("NPC_Girl_JumpRope", -13.6f, -4.4f, "nhay day canh cay da"); Npc("NPC_Chess_OldMen", 10.8f, -9.6f, "danh co duoi goc da");
        Walk("NPC_Woman_Basket", "di cho mua rau", 1.1f, false, -65, -36, -58, -42.4f, -51, -41); Npc("NPC_OldWoman_Broom", -50.4f, -24.2f, "quet quan nuoc", true);
        Npc("NPC_Boy_Football", 17.6f, -19.6f, "da bong"); Npc("NPC_Boy_Football", 24.2f, -21.4f, "da bong", true); Npc("NPC_Girl_JumpRope", 33.4f, -24.2f, "choi duoi goc cay gao");
        Npc("NPC_Farmer_RakeRice", 35.6f, -47.2f, "cao thoc tren san phoi"); Npc("NPC_Farmer_RakeRice", 49.6f, 47.6f, "phoi thoc canh lo gach", true);
        Npc("NPC_Fisherman", -16.86f, 2.47f, "cau ca ben ao sen", true); Npc("NPC_Fisherman", 81.68f, -27.43f, "cau ca dau ben thuyen");
        Npc("NPC_Farmer_Hoe", 61.6f, 38, "vun luong rau sau san cho", true); Npc("NPC_Farmer_Hoe", 46, 73.4f, "cuoc vuon rau"); Npc("NPC_Farmer_Transplant", 46, -67.4f, "cay lua"); Npc("NPC_Farmer_Transplant", 53, -69, "cay lua", true);
        for (int c = 0; c < 3; c++) Put("Crops", c == 1 ? "16_Crop_Stages_16" : "16_Crop_Stages_04", 61.3f + J(c, 2) * .4f, 32.4f + c * 1.9f, 2.4f);
        Npc("NPC_School_Kids", -37.4f, 68.4f, "hoc tro mua hat"); Npc("NPC_Kite_Girl", 21.6f, -15.4f, "tha dieu"); Npc("NPC_Station_Master", -101.2f, 5.4f, "truong ga phat co"); Npc("NPC_Passenger", -97.6f, 11, "cho tau");
        Npc("NPC_Buffalo_Boy", -118f, -12.8f, "chan trau thoi sao"); Npc("NPC_Buffalo_Boy", 24, -70, "chan trau thoi sao", true);
        Npc("Hen_Chicks", -62.4f, 20.8f, "ga me dan con"); Npc("Hen_Chicks", -27.4f, 43.8f, "ga me dan con", true); Npc("Hen_Chicks", 39.6f, -3.4f, "ga me dan con"); Npc("Hen_Chicks", -15.8f, 70.6f, "ga me dan con", true);

        // có đường đi: chạy bằng AnimationClip, không cần script
        Walk("NPC_Woman_QuangGanh", "ganh hang ra cho", 1.5f, false, -4, -28.4f, -14, -27.6f, -27, -29.4f, -44, -29.2f);
        Walk("NPC_Woman_QuangGanh", "ganh hang truoc san cho", 1.4f, false, 22, 14.6f, 34, 15, 46, 13, 60, 15.4f);
        Walk("NPC_OldMan_BaGac", "cho hang", 2.6f, false, -12, -7, -22, -9.6f, -36, -7.6f, -51, -9.8f);
        Walk("NPC_Woman_Basket", "di choi xom bac", 1.6f, false, -44, 63, -30, 62.8f, -14, 64, 2, 65.4f, 16, 64.2f);
        Walk("NPC_Brick_Worker", "ganh gach", 1.5f, false, 41, 48.2f, 48, 47.4f, 57, 48.4f);
        Walk("NPC_Buffalo_Plow", "cay ruong", .8f, false, -35, -69.4f, -50, -69.4f, nativeLeft: true);
        Walk("NPC_Rower_Boat", "cheo do tren song", 1.3f, true, 88, 46, 88.6f, 24, 93, 2, 97, 22, 96, 46, 92, 56);
        Walk("NPC_Rower_Boat", "cheo do gan ben", 1.1f, true, 91, -18, 93.6f, -30, 98, -40, 99, -22, 95, -12);
        Walk("Duck_Family", "boi trong ao sen", .55f, true, -30.6f, 2, -26, -.6f, -21, 1.8f, -23.4f, 5, -28.6f, 5.2f);
        Walk("Duck_Family", "boi tren kenh", .7f, false, -46, 87.4f, -30, 87.9f, -12, 87.2f);
    }

    private static float J(int a, int b) => Hash(a * 13 + 5, b * 7 + 3) - .5f;
}
#endif
