# Ghi chú — Học Kiếm (phần chơi hướng dẫn) — 07/11/2026

## Là gì
Một trận luyện tập có hướng dẫn từng bước với Hắc Y Võ Giả (100 máu), khoảng 5 phút. Mở từ nút **HỌC KIẾM** cạnh nút Hạ Sơn ở màn hình chính. Khi chưa học lần nào, nút có màu vàng, nhấp nháy và có dòng "Mới chơi? Bắt đầu ở đây".

## Nội dung 4 lượt có kịch bản

Lượt 1–4 có tay bài và đòn địch cố định. Từ lượt 5 trận chạy như thường cho tới khi hạ đối thủ.

| Lượt | Bài học | Người chơi phải làm | Đòn địch |
| --- | --- | --- | --- |
| 1 | Khung 5 Nhịp, đọc đòn địch, thủ đúng nhịp, đánh ở nhịp trống, dòng Dự kiến | Gạt Kiếm vào Nhịp 2; đặt ít nhất 2 lá kiếm | 7 ở Nhịp 2 |
| 2 | Kiếm pháp | Tấn Bộ → Trực Thứ (Thanh Phong Nhập Cốc); né ở Nhịp 4 | 9 ở Nhịp 4 |
| 3 | Kiếm Ý | Thủ cả hai đòn để nhận +2 Kiếm Ý | 8 ở Nhịp 1, 7 ở Nhịp 4 |
| 4 | Nội Lực | Đặt cả 2 lá Kiếm Khí | 9 ở Nhịp 5 |
| 5+ | Tự đánh | Hạ đối thủ | Ngẫu nhiên như trận thật |

## Cách hướng dẫn hiển thị
- Khung giấy ở giữa phía trên: tiêu đề, lời dặn, số bước (ví dụ 3/16).
- Chỗ cần nhìn được viền vàng, có quầng sáng nhấp nháy và mũi tên ▼ nhún.
- Bước giải thích có nút **Tiếp ▶**. Bước thao tác tự chuyển khi làm đúng. Nếu người chơi làm trước khi đọc tới thì bước đó tự bỏ qua.
- **XUẤT CHIÊU bị khóa** cho tới bước yêu cầu bấm. Bấm sớm thì hiện chữ "Làm theo khung hướng dẫn trước" và khung hướng dẫn rung nhẹ.
- Nút **Bỏ qua Học Kiếm** luôn có, đưa về màn hình chính.
- Hạ đối thủ thì sang màn **HỌC KIẾM VIÊN MÃN**: tóm tắt 5 điều đã học, kèm 2 nút "Về Hoa Sơn Kiếm Các" và "HẠ SƠN".

## An toàn
- Không đụng bản lưu hành trình: trận luyện tập dùng một hành trình tạm, không bao giờ lưu.
- Luôn chạy Khung 5 Nhịp, kể cả khi người chơi tắt chế độ này trong Cài đặt. Cài đặt của người chơi không bị đổi.
- Trong Học Kiếm không thể thua: Sinh lực về 0 thì được hồi 30.
- Hoàn thành một lần thì lưu vào `kiem-cac.json` (`meta.tutorial = 1`). Nút đổi sang màu ngọc, vẫn chơi lại được.

## File đã đổi
| File | Nội dung |
| --- | --- |
| `Core/BeatEngine.cs` | Hai móc `ScriptHand`, `ScriptHits`: trận có kịch bản đặt sẵn tay bài và đòn địch theo lượt |
| `Core/Journey.cs` | `StartTutorial`, `QuitTutorial`, xử lý thắng trận luyện tập, `Meta.tutorial`, lớp `Tutorial` (kịch bản và các bước) |
| `UI/BeatScreen.cs` | Khung hướng dẫn, vùng tô sáng, khóa Xuất Chiêu, màn hoàn thành |
| `UI/Screens.cs` | Nút HỌC KIẾM ở màn hình chính |
| `UI/GameUI.cs`, `UI/Overlays.cs` | Màn `tutorial_end`; "Về màn hình chính" thoát Học Kiếm; 4 ảnh QA mới (`01b`–`01e`) |
| `Editor/CardTests.cs` | 16 phép kiểm mới |

## Kiểm thử
- **77 phép kiểm hệ 5 Nhịp đạt** (61 cũ + 16 mới).
- 16 phép mới:
  - Chạy đủ kịch bản theo đúng lời hướng dẫn.
  - Tay bài và đòn địch từng lượt đúng kịch bản.
  - Xuất Chiêu bị khóa đúng lúc.
  - Lượt 3 được +2 Kiếm Ý.
  - Trận kết thúc trong 7 lượt và sang màn hoàn thành.
  - Không ghi đè bản lưu.
  - Luôn chạy 5 Nhịp.
  - Thoát thì dọn sạch.
- 76 test hệ cũ và 19 sự kiện đạt.
