# Hoa Sơn Kiếm Lộ — bản giao diện vẽ tay (kiểu Slay the Spire), 18/10/2026

## Chơi
Mở `HoaSonKiemLo.exe` trong thư mục này. Luật chơi, cân bằng và bản lưu giữ nguyên bản Readable.
Bản Readable cũ không bị thay đổi.

## Mới
- Toàn bộ giao diện viết lại bằng uGUI (Unity 2022.3.55f1), khung 1920×1080 co giãn mọi tỉ lệ màn hình.
- Tranh nhân vật vẽ tay: Thanh Phong + 12 địch/boss riêng; nền vẽ tay chương 1–2.
- 92 thành phần UI vẽ tay: khung thẻ 4 nhóm (Kiếm đỏ, Bộ ngọc, Thủ chàm, Khí vàng), ấn Ý Đồ,
  icon trạng thái, bản đồ cuộn giấy, vật phẩm, thuốc, nút, panel giấy/gỗ.
- Chiến đấu: ấn Ý Đồ trên đầu địch (sát thương + Nhịp còn lại), Thước Nhịp, cuộn ghép chiêu
  gợi ý lá nối tiếp, thẻ nối được phát sáng, tooltip mọi biểu tượng, hoạt ảnh lao chém,
  rung màn, số sát thương bay, âm thanh tổng hợp.
- Bản đồ cuộn giấy đi từ dưới lên, Hành Trang kéo–thả (R/chuột phải để xoay),
  phần thưởng dạng thẻ thật, cửa hàng bày thẻ có giá, Kiếm Phổ có chip công thức.
- Phím tắt: Enter xuất chiêu · Backspace trả lá · Esc trả hết · Q Biến Thế · W chờ ·
  1–4 thuốc · ←/→ đổi mục tiêu · Tab Kiếm Phổ.
- Sửa lỗi: bản lưu cũ lưu lại bằng JsonUtility không còn bị gán nhầm cấu hình độ khó mới.

## Còn thiếu (sẽ bổ sung)
- Tranh riêng cho 17 thẻ, nền chương 3–5 và menu, thương nhân, người hướng dẫn, trạm nghỉ:
  hết credit Figma AI hôm nay. Tạm dùng biểu tượng vẽ tay / nền chương 1–2.

## Build lại
Mở `outputs/HoaSon-StS` bằng Unity 2022.3.55f1 → menu **Hoa Son → Build Windows player**
(chạy kiểm thử logic trước khi build). **Hoa Son → Run QA capture** chụp 16 màn vào `QA/`.
Hoặc chạy `HoaSon-StS/Build-StS.cmd`.
Tranh: thả PNG nền trắng vào `HoaSon-StS/Tools/_raw` rồi chạy `python3 Tools/process_art.py`.
UI art: `python3 Tools/make_ui_art.py Assets/Resources/Art/UI`.
Font Be Vietnam Pro và Alegreya SC (SIL OFL) nằm trong `Assets/Resources/Fonts`.
