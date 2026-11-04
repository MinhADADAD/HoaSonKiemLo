# Ghi chú UI/UX — 04/11/2026

Hình mới vẽ bằng ChatGPT (đợt 1–5, vật phẩm 23–66) và các chỉnh UX sau khi rà 23 ảnh QA. Hình và code cũ nằm trong Git (commit `48c225c` trở về trước).

## Hình đã thay

| Đợt | Nội dung | Ghi chú |
| --- | --- | --- |
| 1 | 5 nút, 3 khung, thanh máu, ô balo, thanh trên cùng, cuộn giấy ngang | Ruột thanh máu đổi sang trắng xám để game tô màu được |
| 2 | 4 khung thẻ + mặt sau | Ô tranh lớn hơn → dời tên, dòng loại, ô chữ trong `GameUI.CardView` |
| 3 | 11 biểu tượng, 3 vòng tròn, 2 hạt Kiếm Ý, 4 bình thuốc | |
| 4 | 11 Ý Đồ, 9 trạng thái, 3 khung ấn, dấu tích, mũi tên | Giữ `st_hidden` cũ (mắt nhắm bị thủng khi xóa nền) |
| 5 | 8 huy hiệu bản đồ, nhát chém, vụ nổ, cuộn giấy dọc | Nhát chém đổi sang trắng xám để game tô màu |
| 7–8 | Vật phẩm 23–66 | Mỗi hình 128 px × số ô (1×3 → 128×384) |
| 6 | Vật phẩm 1–22 | **Chưa có**, chờ ChatGPT vẽ lại trên nền hồng tím |

## Chỉnh UX

| Chỗ | Trước | Sau | Vì sao |
| --- | --- | --- | --- |
| Ý Đồ trên đầu địch | Ấn 32 px nằm trong ấn đỏ 44 px, số 19 px; boss 4 đòn thì chữ "Nhịp" chồng nhau | Ấn 60 px, số 26 px, cách nhau 76 px | Đây là thông tin quyết định mỗi lượt, phải đọc được trong một liếc |
| Ý Đồ trên khung nhịp | Ấn 32 px trong ấn đỏ tô màu | Ấn 42 px trên vòng màu kết quả (xanh = đỡ/né, cam = đổi đòn, đỏ = trúng), số 22 px | Ấn mới đã là ấn tròn, chồng thêm ấn đỏ thành hai vòng rối mắt |
| Dòng "Dự kiến" | 17 px một màu | 21 px, số gây màu vàng, số nhận màu đỏ, tự co khi dài | Người chơi so hai số này trước khi bấm Xuất Chiêu |
| Thanh trên cùng | Hình 256 px kéo giãn 1920 px | Cắt 9 mảnh, hoa hai đầu giữ nguyên dáng | Hình mới có hoa mai ở hai đầu |
| Chú giải bản đồ | Dòng "×N = còn trên đường đi được" đè lên dòng Thủ lĩnh | Giãn dòng 54 → 50 px | Chữ chồng chữ |
| Danh sách dài (Người hướng dẫn, Bộ bài, Kiếm Phổ) | Hàng cuối bị cắt ngang, không có dấu hiệu cuộn | Dòng "▼ Cuộn chuột để xem thêm" dưới khung, tự ẩn khi cuộn tới đáy | Người chơi tưởng chỉ có 6 kiếm pháp |
| Giá kiếm pháp ở Người hướng dẫn | Số vàng nhạt viền trắng trên giấy, khó đọc | Số màu mực trên giấy, đỏ khi thiếu Bạc | Tương phản |
| Sự kiện có vật phẩm | Dòng tím 18 px lạc giữa khoảng trống | Khung riêng có hình vật phẩm, chữ 21 px | Vật phẩm nhận được là điều cần biết nhất để chọn |

## File đã đổi
`GameUI.cs`, `BeatScreen.cs`, `CombatScreen.cs`, `MapScreen.cs`, `Screens.cs`, `Overlays.cs`, và hình trong `Assets/Resources/Art/UI`.
