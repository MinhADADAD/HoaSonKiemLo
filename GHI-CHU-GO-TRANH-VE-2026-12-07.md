# Ghi chú — Gỡ chế độ đồ họa "Tranh vẽ", chỉ còn Pixel (07/12/2026)

## Đã làm
- **Xóa** hình "Tranh vẽ" trong `Assets/Resources/Art`: 462 hình (Bg, Cards, Chars, Rim, UI) cùng các file `.meta`. Tổng cộng 928 file, khoảng 56 MB.
- **Giữ lại** `Assets/Resources/Art/UI/vignette.png` (480×270, 19 KB) và `.meta`. Đây là lớp tối viền màn hình mà cả chế độ Pixel dùng. Nó cần lọc mượt; đặt vào `ArtPixel` thì bị lọc điểm (Point) và hiện thành các ô vuông.
- `Art.cs`:
  - `Pix.On` luôn bằng `true` (bỏ qua giá trị `set_pixel` cũ trong PlayerPrefs của máy đã từng chọn Tranh vẽ).
  - `Art.Has()` kiểm tra `ArtPixel` trước, rồi mới đến `Art`.
  - `Art.Get()` vẫn tìm ở `Art` khi `ArtPixel` thiếu, nên `vignette` vẫn chạy như cũ.
- `Overlays.cs`: bỏ hàng "Đồ họa — Pixel / Tranh vẽ" trong Cài đặt.
- Bản gốc hai file code nằm ở `backup-code/truoc-go-tranh-ve-2026-12-07/`.

## Chưa làm / cần biết
- `Assets/Resources/Lang/en.txt` còn 3 dòng dịch của hàng đã gỡ ("Đồ họa", "Tranh vẽ", mô tả). Không gây lỗi.
- `Tools/pixel/make_pixel_art.py` lấy `Resources/Art` làm nguồn. Muốn tạo lại pixel từ hình gốc thì phải khôi phục Art từ git trước.
- Chưa build. Phần sửa `Art.cs` và `Overlays.cs` mới được kiểm cú pháp, chưa biên dịch trong Unity. Hãy chạy `Build-va-QA.cmd` và xem ảnh QA của Cài đặt, trận đấu, bản đồ.

## Khôi phục (nếu cần)
`git checkout 8d84eac -- Assets/Resources/Art` rồi chép lại hai file code từ `backup-code/truoc-go-tranh-ve-2026-12-07/`.
