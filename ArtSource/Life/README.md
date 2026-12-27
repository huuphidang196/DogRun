# Hình của phần đời sống trong làng (Scene_AI_10)

Toàn bộ hình trong `Assets/_Data/Sprites/9.Life` do ChatGPT vẽ.

- `goc/`: hình gốc ChatGPT trả về, chưa tách nền.
- `loi_dat_hang/`: câu đặt hàng đã gửi cho ChatGPT, tên trùng với hình trong `goc/`. Muốn vẽ lại món nào thì sửa câu đó rồi gửi lại kèm một hình mẫu của game.
- `cat_hinh/`: mã Python tách nền, cắt từng hình và xếp thành tờ (`goi1.py` tới `goi4.py`).
- `layout.json`: vị trí từng hình trên tờ. Menu `Tools/Village Natural/28` đọc file này để cắt sprite.

## Vài chỗ nên biết

- Nón câu cá là nón lá tô lại màu, không phải hình vẽ mới.
- Áo của Tí đổi màu bằng shader `Outfit.shader` trên chính hoạt ảnh cũ, nên mọi động tác vẫn giữ nguyên.
- Bàn ô ăn quan phải có đúng 5 ô mỗi bên. Bản đầu ChatGPT vẽ thiếu nên đã vẽ lại (`lf_o_quan`).
