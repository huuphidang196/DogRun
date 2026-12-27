# Nguồn âm thanh của Dog Run

Tất cả âm thanh trong `Assets/_Data/Audio` đều dùng được cho game thương mại, không bắt buộc ghi nguồn.
Nên giữ file này để sau này có ai hỏi bản quyền thì có sẵn câu trả lời.

## Nhạc nền (`Audio/Music`)

- Giai điệu tự viết riêng cho game: `music_begin`, `music_village`, `music_fishing`, `music_market`, `music_farm`, `music_yard`, `music_chase`,
  `music_evening` (tối trong làng), `music_game` (lúc chơi trò chơi).
- Tiếng nhạc cụ lấy từ bộ **GeneralUser GS v2.0.3** của S. Christian Collins (https://schristiancollins.com/generaluser).
  Giấy phép cho dùng miễn phí, kể cả nhạc thương mại.

## Âm thanh thu thật (`Audio/Sfx`, `Audio/Ambience`)

Lấy từ **BigSoundBank.com** của Joseph SARDIN, giấy phép **CC0 1.0** (dùng tự do, không cần ghi nguồn).
Đã cắt, chỉnh độ to, lọc ồn và nối vòng cho hợp với game. Mã số các bản thu đã dùng:

0097, 0103, 0112, 0137, 0170, 0193, 0283, 0306, 0369, 0373, 0597, 1064, 1302, 1305, 1435,
1444, 1519, 1529, 1544, 1547, 1779, 1796, 1801, 1845, 2278, 2352, 2728, 3341, 3379

Phần đời sống trong làng (quán, trò chơi, mưa, đêm, con vật):

0137, 0164, 0237, 0276, 0292, 0362, 0425, 0453, 0595, 0667, 1000, 1017, 1020, 1040, 1044, 1067, 1102,
1114, 1289, 1436, 1529, 1660, 2383, 2397, 2718

Tệp gốc: `https://bigsoundbank.com/UPLOAD/mp3/<mã số>.mp3`. Trang giấy phép: https://bigsoundbank.com/licenses.html

## Âm thanh tự tạo bằng máy

Tiếng gầm, rên, đánh hơi của chó, còi tàu, chuông chắn tàu, các tiếng của nút bấm và bảng,
đoạn nhạc ngắn khi xong nhiệm vụ, khi bị cắn, khi nhặt được đồ, khi có trang kỷ niệm, khi đọc thư;
tiếng nhặt đồ, đặt đồ, sao, trống bỏi, pháo hoa phía xa, trống múa lân, dây nhảy, viên sỏi, que chuyền, chồn, chó con, mõ trâu.

Tiếng ngỗng là tiếng vịt hạ thấp giọng, tiếng gà chọi là tiếng gà mái hạ thấp giọng (kho CC0 không có ngỗng).

## Muốn đổi một tiếng

1. Thả file mới vào `Assets/_Data/Audio/Sfx` (nhiều bản của cùng một tiếng thì đặt tên `ten_1`, `ten_2`...).
2. Mở `Assets/_Data/Resources/SO/Audio/AudioLibrary.asset`, tìm đúng Id rồi thay clip, chỉnh Volume, Pitch.
   Hoặc chạy menu `Tools/Village Natural/19` để tự gom file theo tên. Số Volume, Pitch bạn đã chỉnh vẫn giữ nguyên.
