# Số liệu cân bằng mốc — 03/11/2026

BeatSim, 400 trận mỗi loại, bộ bài khởi đầu, chưa có vật phẩm.
**Trước** = commit mốc `ad84709` (đã có 13 bản sửa 30/10). **Sau** = sau 7 bản sửa Giai đoạn 1.

| Trận | Thắng trước | Thắng sau | Lượt trước | Lượt sau | Mất máu trước | Mất máu sau |
| --- | --- | --- | --- | --- | --- | --- |
| bandit | 100% | 100% | 2.6 | 2.8 | 6.3 | 7.0 |
| guard+assassin | 100% | 100% | 5.0 | 5.5 | 13.1 | 13.8 |
| elite1 | 100% | 100% | 3.2 | 3.4 | 4.6 | 5.2 |
| boss1 | 100% | 96% | 6.2 | 6.8 | 42.5 | 45.7 |
| elite | 100% | 100% | 4.2 | 4.5 | 16.1 | 17.2 |
| boss2 | 8% | 9% | 5.8 | 6.1 | 84.3 | 84.3 |
| boss3 | 0% | 0% | 7.9 | 10.7 | 90.0 | 90.0 |
| boss4 | 0% | 0% | 12.3 | 12.9 | 95.0 | 95.0 |
| boss5 | 0% | 0% | 6.4 | 3.3 | 100.0 | 100.0 |

**Nhận xét:**
- Chương 1–2 nằm trong giới hạn 5 điểm %. Thủ lĩnh chương 1 giảm 100% → 96%: chủ yếu do L5: bộ bài khởi đầu đổi 1 Trực Thứ (lá tấn công) lấy Hoành Bộ (lá thủ). Đây là thay đổi có chủ đích, để tuyệt kỹ khởi đầu Ngũ Phong dùng được. Bot chưa biết ghép tuyệt kỹ nên chỉ thấy phần mất sát thương.
- Boss cuối: số lượt giảm 6,4 → 3,3 vì trước đây bot "nhìn lén" đòn ẩn qua bản xem trước (lỗi L4). Tỉ lệ thắng vẫn 0% như trước.
