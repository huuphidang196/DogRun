# Bến câu mới (Scene_AI_9)

Hình do ChatGPT vẽ, mã chỉ tách nền tím, cắt, thu nhỏ và ghép vào cảnh.

- `prompts/`: đề bài đã gửi ChatGPT.
- `sheets/`: tờ gốc ChatGPT trả về.
  `chu_tu.png` là Chú Tư ngồi ở bến (vẽ theo ảnh chân dung trong hội thoại), `ong_cau.png` là anh câu trẻ ở ao sen.
- `xu_ly.py`: tách nền, cắt từng món, canh ông câu theo chân ghế. Đường dẫn trong file là của máy lúc làm, đổi lại `A` (tờ gốc) và `O` (nơi ghi ra) nếu chạy lại.
- Hình đã xử lý: `Assets/_Data/Sprites/6.Fishing_Dock`.
- Dựng vào cảnh: menu `Tools/Village Natural/25. Ben cau moi (Scene_AI_9)`, mã ở `Assets/_Data/Editor/VillageNatural_FishingDock.cs`.

Đổi chỗ ngồi câu hay chỗ ông câu cá: sửa `FD_SEAT`, `FD_UNCLE` ở đầu file mã rồi chạy lại menu 25.
Scene_AI_8 và các cảnh cũ vẫn dùng tấm bến cũ.
