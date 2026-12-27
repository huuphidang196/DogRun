# Khung sáng ô ruộng và bảng "Đang chờ cá cắn câu" (Scene_AI_9)

Hình do ChatGPT vẽ. `prompts/`: đề bài. `sheets/`: tờ gốc. Hình đã xử lý: `Assets/_Data/Sprites/8.Farm_Fish_UI`.

Dựng vào cảnh: menu `Tools/Village Natural/27`, mã ở `Assets/_Data/Editor/VillageNatural_FarmFishUi.cs`.

- Đổi chữ trên bảng câu cá: các khoá `fish.wait1`, `fish.wait2`, `fish.wait3`, `fish.bite` trong `VietnameseSO` và `EnglishSO`.
- Đổi màu quầng sáng, nhịp của khung: component `PlotFrameFx` trên `Plot_HighLight_Plant/Frame_UI/Khung_Vang`.
- Muốn quay lại khung đỏ cũ: tắt `Khung_Vang`, bật bốn object `Stick_01` và SpriteRenderer của `BG_HightLight`.
