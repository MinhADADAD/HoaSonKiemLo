# Ghi chú bản Pixel — 10/11/2026

Chuyển toàn bộ đồ họa sang pixel. Bản pixel nằm tách riêng; hình gốc và bản commit `8d84eac` không bị sửa.

## Nằm ở đâu (để sao lưu)
| Thứ | Đường dẫn |
| --- | --- |
| Hình pixel: 6 nền, 136 hình nhân vật (mọi tư thế), 136 viền, 26 tranh thẻ, 158 hình giao diện/vật phẩm | `Assets/Resources/ArtPixel/{Bg,Chars,Rim,Cards,UI}` |
| 29 hiệu ứng sprite sheet + hào quang Dạ Vô Cực | `Assets/Resources/ArtPixel/FX` |
| Công cụ tạo lại + hướng dẫn | `Tools/pixel/` (xem `README.md` trong đó) |

Bật/tắt: **Cài đặt → Đồ họa → Pixel / Tranh vẽ** (mặc định Pixel). Xóa thư mục `ArtPixel` là game tự dùng lại hình gốc.

## Đã đổi
| Phần | Cách làm |
| --- | --- |
| Nền 5 chương + menu | 320×180, phóng ×6. Chương 3/4/5 đổi tông (đỏ máu, xanh lạnh, tím đêm) vì trước đây dùng chung tranh chương 1/2 |
| Nhân vật | Mỗi ô = 6 px màn hình, viền mực 1 ô, mỗi nhân vật một bảng màu chung cho mọi tư thế. Luôn nằm trên lưới ô; di chuyển theo từng ô |
| Viền sáng phe ta / địch | Vòng 1 ô quanh nhân vật |
| Dạ Vô Cực | Tách quầng sáng vẽ dính trong hình; thêm **hào quang động** 16 khung (lửa khí tím bốc lên, đốm sáng bay) phía sau, chạy liên tục |
| Tranh thẻ | 64×40 ô |
| Giao diện, biểu tượng, vật phẩm | Làm thô theo ô 2–4 px, giữ nguyên kích thước nên bố cục không đổi |
| Hiệu ứng vẽ bằng code (đốm, vòng, cánh hoa, hoa mai, tia) | Tự làm thô theo ô khi bật Pixel |
| Chữ | Giữ phông hiện tại (phông pixel có đủ dấu tiếng Việt chưa chọn) |

## Động tác khớp hiệu ứng
Hiệu ứng pixel được phát đúng khoảnh khắc đòn chạm mà game vốn đã tính (`CardFx`, lúc nhân vật lao tới nơi và đổi sang tư thế ra đòn), gốc đặt ở bàn chân người đánh.

| Lá / sự kiện | Tư thế | Hiệu ứng |
| --- | --- | --- |
| Hoành Trảm, lá Kiếm khác | chém | `slash_red` |
| Trực Thứ / Điểm Kiếm | đâm | `thrust_gold` / `thrust_plum` |
| Liên Hoàn Trảm | chém | `double_red` |
| Mai Hoa Điểm | đâm | `flurry_plum` + hoa mai nở |
| Hạ Trảm / Phá Vân Trảm | nhảy bổ | `cleave_red` (+ `slam`, rung) |
| Hoành Tảo | chém | `spin_red` + `sweep_red`, địch bị hất |
| Thượng Khiêu | hất lên | `uppercut_red`, địch bị hất |
| Kiếm Tâm Nhất Kích | chém | `impact` (khung trắng đen toàn màn) → `slash_gold` → `crit_gold` |
| Kiếm Khí | đâm (tia bay) | `crit_gold` khi tới đích |
| Gạt Kiếm / đỡ trọn đòn | thủ | `parry` |
| Tá Lực / Tứ Lạng | thủ | `block_jade` / `shield_jade` |
| Điều Tức, Tụ Khí | vận khí | `charge_gold` → `burst_gold` |
| Tĩnh Tâm | vận khí | `bless_gold` |
| Trụ Bộ | bước | `landing` |
| Đòn trúng địch | địch rung | `hit` |
| Địch đánh cận chiến | địch ra đòn | `slash_dark` / `claw_dark` (quay mặt trái) |
| Ta trúng đòn | trúng đòn | `hit` |
| Thất Thế | địch choáng | `crit_gold` + `stun_gold` (sao xoay trên đầu) |
| Kiếm pháp nổ | xoay kiếm | `crit_gold` trên từng mục tiêu + cảnh riêng của kiếm pháp |
| +1 Kiếm Ý | | `burst_gold` |
| Trúng độc | | `poison` |
| Hạ địch | | `poof` |
| Boss sang dạng 2 | | `darkboom` |

## Kiểm tra
- Code biên dịch; 88 phép kiểm đạt.
- Lượt QA chụp thêm `px-fx-*-a/b.png` giữa lúc ra đòn ở 4 trận (2 địch, tinh anh, boss 3, boss cuối).
- Chưa tự chạy được trong Unity: vị trí hiệu ứng tính theo toạ độ, cần xem ảnh QA để tinh chỉnh.

## Giấy phép
Hiệu ứng xuất từ pixelfx (MIT). File `ArtPixel/FX/LICENSE-pixelfx.txt` phải đi kèm khi phát hành; nên ghi thêm ở phần credits.
