# Nhạc nền – nguồn và giấy phép

Ghi lại để chứng minh nhạc dùng hợp lệ (bài kiểm tra giữa kỳ phần âm thanh).

| Dùng ở đâu | Tên bài | Tác giả | Giấy phép | Nguồn |
|---|---|---|---|---|
| Menu, bản đồ, nghỉ, cửa hàng, sự kiện, kết thúc (file `menu`) | Lotus Pond | BiteMe Games | CC0 1.0 (Creative Commons Zero, công cộng) | https://bitemegames.itch.io/chinese-game-music |
| Mọi trận đánh (file `fight`) | Dragon Dance | BiteMe Games | CC0 1.0 | https://bitemegames.itch.io/chinese-game-music |

- Gói gốc: "Chinese Game Music v1.0" (2 bài, có bản lặp và bản không lặp; phát hành 28/02/2024 theo file about.txt trong gói). Game dùng BẢN LẶP.
- Đã đổi định dạng, không sửa nội dung: `Lotus Pond - Loop.wav` (64 s) → `menu.ogg`; `Dragon Dance - Loop.wav` (68,6 s) → `fight.ogg` (Vorbis chất lượng cao, giữ nguyên độ dài để lặp liền mạch).
- Theo trang tải: dùng được cho dự án thương mại, không bắt buộc ghi nguồn, không được bán lại bản chỉnh sửa của gói nhạc.
- Ngày lấy: 2026-12-01. Giấy phép có thể đổi theo thời gian, nên lưu ảnh chụp trang tải kèm file này nếu cần nộp.

## Cách game dùng nhạc
- File nằm ở `Assets/Resources/Music/menu.ogg` và `fight.ogg` (Unity nén Vorbis, phát dạng streaming nhờ `Assets/Editor/MusicImporter.cs`).
- Mã phát nhạc: `Assets/Scripts/UI/Music.cs`. Hàm `Music.TrackFor(screen)` chọn bài theo màn hình.
- Âm lượng: thanh "Nhạc nền" trong Cài đặt (mặc định 40%), nút "Âm thanh" tắt/bật cả nhạc lẫn tiếng hiệu ứng.
