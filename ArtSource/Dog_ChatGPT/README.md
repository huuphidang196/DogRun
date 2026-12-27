# Hoạt ảnh chó do ChatGPT vẽ (Scene_AI_9)

Mỗi tờ trong `sheets/` là một động tác của một con: 8 khung, 4 cột x 2 hàng, nền tím phẳng. ChatGPT vẽ trọn cả con chó ở từng khung, dựa trên tranh gốc của dự án. `prompts/` là đề bài đã dùng cho từng tờ.

Các con chó ở Scene_AI_8 trở về trước vẫn dùng hoạt ảnh cũ trong `Assets/_Data/Animation/2.Dog`.

## Đổi một động tác

1. Nhờ ChatGPT vẽ lại tờ đó, giữ bố cục 4 x 2 và nền tím #FF00FF, chép đè vào `sheets/` (tên `<động tác>_<con>.png`).
2. Chạy `python build.py <con>` (không ghi tên con thì làm cả bảy). Lệnh này tách nền, canh cho đầu cùng cỡ, chân cùng mặt đất, thân không giật, rồi ghép thành `out/Dog_<Con>.png` + `.json`. Xem trước ở `xem/bo_<con>.png`. Cần Python có numpy, scipy, pillow, opencv-python.
3. Trong Unity chạy menu **Tools > Village Natural > 23. Hoat anh cho (ban moi)**. Menu này chuyển ảnh vào dự án, nên sau đó `out` chỉ còn json.

## Để ChatGPT không vẽ ra con chó khác

Đưa hai ảnh: ảnh 1 là một tờ đã duyệt của **chính con đó** (thiết kế, nét vẽ), ảnh 2 là tờ cùng động tác của **con khác** (chỉ lấy dáng). Dặn: vẽ con ở ảnh 1 theo đúng tám dáng của ảnh 2. Chỉ tả bằng chữ thì con chó dễ bị đổi mặt, đổi túi, dài chân.

Xem lại từng khung trước khi dùng: bốn chân, một đuôi, không thiếu đồ đeo, đúng thứ tự bước.

## Thứ tự khung

| Động tác | Tám khung |
|---|---|
| run | duỗi bay, chân trước chạm đất, chống chân trước, bật chân trước, co người trên không, chân sau chạm đất, đạp chân sau, bật tới |
| attack | gầm, thu người, bật lên, bay, cắn, hạ xuống, tiếp đất, đứng dậy. `DogAttackState` cắt clip theo đúng thứ tự này nên đừng đổi |
| idle, walk, stun, search, sleep | vòng lặp |
| special, jump | diễn một lần |
