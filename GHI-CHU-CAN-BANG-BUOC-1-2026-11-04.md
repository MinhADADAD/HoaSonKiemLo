# Ghi chú cân bằng máu — Bước 1 — 04/11/2026

Làm theo Bước 1 của `DANH-GIA-LUONG-MAU-CHUONG-1-5-2026-11-04.md` (bản sửa). Chỉ áp cho hệ Khung 5 Nhịp; chế độ đánh cũ giữ nguyên.

## Thay đổi

| Việc | Trước | Sau | File |
| --- | --- | --- | --- |
| Hệ số máu tinh anh | 1,7 | 2,4 | `BeatEngine.cs` (`HpMul`) |
| +9% máu mỗi chương cho tinh anh | Có | Không (chia ra trong `BeatEngine.Begin`, hàm `EliteChapterHp`) | `BeatEngine.cs` |
| Boss sang dạng 2 hồi máu | 60% mọi chương | 40% ở chương 3, 60% từ chương 4 (`PhaseTwoHeal`) | `BeatEngine.cs` |
| Sinh lực tối đa khi hạ thủ lĩnh | +5 | +10 (`Journey.BossMaxHpGain`); chế độ cũ giữ +5 | `Journey.cs` |

**Vì sao không sửa thẳng `BalanceRules.cs`:** hàm `Ascension.HpScale` dùng chung cho cả chế độ đánh cũ. Sửa ở đó sẽ đổi máu chế độ cũ và 76 test cũ.

## Máu tinh anh so với boss dạng 1 (độ khó Thường)

| Chương | Tinh anh trước | Tinh anh sau | Boss dạng 1 | Tinh anh / boss |
| --- | --- | --- | --- | --- |
| 1 | 99 | 140 | 175 | 80% |
| 2 | 189 | 245 | 284 | 86% |
| 3 | 333 | 398 | 453 | 88% |
| 4 | 625 | 694 | 827 | 84% |
| 5 | 792 – 1.007 | 822 – 1.046 | 1.296 | 63 – 81% |

Boss chương 3 tổng hai dạng: 453 + 272 → 453 + 181 = 634 (trước 725).

## Kiểm thử

| Kiểm tra | Kết quả |
| --- | --- |
| Test hệ 5 Nhịp | **61 phép kiểm đạt** (48 cũ + 13 mới) |
| 13 phép mới | Mọi chương: mỗi tinh anh ít máu hơn boss dạng 1 (7) · chương 1: tinh anh nhiều máu hơn từng quái thường đi lẻ (3) · dạng 2 hồi 40% ở chương 3, 60% ở chương 4 (2) · +10 Sinh lực ở 5 Nhịp, +5 ở chế độ cũ (1) |
| Thử ngược 4 thay đổi (gỡ ra thì test phải báo lỗi) | 4/4 bắt đúng |
| 76 test hệ cũ, 19 sự kiện | Đạt |
| BeatSim 400 trận | Xem `Tools/sim-beat/MOC-CAN-BANG-2026-11-03.md`, mục "Sau Bước 1" |

## Còn lại cho Bước 2 (Giai đoạn 4, cần BeatSim có vật phẩm)
Hệ số chương 1,5 → khoảng 1,35 · sát thương quái +12%/chương · hệ số ×0,8 boss cuối · trần cho món nhân sát thương. Thước đo: quái thường 3–5 lượt, tinh anh 5–7, boss 8–10.
