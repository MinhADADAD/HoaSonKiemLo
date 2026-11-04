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

## Sau D1 (bỏ đòn ẩn) + D2 (Kiếm Ý) — 03/11

So với dòng "Sau" ở bảng trên (sau Giai đoạn 1), 400 trận mỗi loại.

| Trận | Thắng trước | Thắng sau | Lượt trước | Lượt sau | Mất máu trước | Mất máu sau |
| --- | --- | --- | --- | --- | --- | --- |
| bandit | 100% | 100% | 2.8 | 2.7 | 7.0 | 6.7 |
| guard+assassin | 100% | 100% | 5.5 | 5.1 | 13.8 | 14.2 |
| elite1 | 100% | 100% | 3.4 | 3.3 | 5.2 | 4.9 |
| boss1 | 96% | 98% | 6.8 | 6.4 | 45.7 | 44.8 |
| elite | 100% | 100% | 4.5 | 4.0 | 17.2 | 13.8 |
| boss2 | 9% | 12% | 6.1 | 6.1 | 84.3 | 83.7 |
| boss3 | 0% | 0% | 10.7 | 10.2 | 90.0 | 90.0 |
| boss4 | 0% | 0% | 12.9 | 12.3 | 95.0 | 95.0 |
| boss5 | 0% | 0% | 3.3 | 6.5 | 100.0 | 100.0 |

**Nhận xét:**
- Chương 1–2 trong giới hạn 5 điểm %: thủ lĩnh chương 1 96% → 98%, chương 2 9% → 12%. Trận ngắn hơn một chút nhờ Kiếm Ý.
- Tinh anh Vô Ảnh Kiếm Sứ: trận ngắn hơn (4,5 → 4,0 lượt) nên mất máu ít hơn (17,2 → 13,8). Né của nó giờ hiện trên khung, bot không còn phí đòn vào nhịp bị né, cộng thêm Kiếm Ý.
- Boss cuối: số lượt sống 3,3 → 6,5 vì mọi đòn đều hiện. Tỉ lệ thắng vẫn 0% do chưa có vật phẩm; hệ số ×0,8 sát thương boss cuối **chưa chỉnh**, chờ BeatSim có vật phẩm (Giai đoạn 4).

## Sau Bước 1 cân bằng máu — 04/11

Tinh anh hệ số máu 1,7 → 2,4 và bỏ +9%/chương cho tinh anh · dạng 2 boss chương 3 hồi 40% · +10 Sinh lực tối đa mỗi thủ lĩnh (giả lập: +10 × chương).
So với dòng "Sau D1 + D2", 400 trận mỗi loại.

| Trận | Thắng trước | Thắng sau | Lượt trước | Lượt sau | Mất máu trước | Mất máu sau |
| --- | --- | --- | --- | --- | --- | --- |
| bandit | 100% | 100% | 2.7 | 2.7 | 6.7 | 6.7 |
| guard+assassin | 100% | 100% | 5.1 | 5.1 | 14.2 | 14.2 |
| elite1 | 100% | 100% | 3.3 | 4.4 | 4.9 | 7.4 |
| boss1 | 98% | 98% | 6.4 | 6.4 | 44.8 | 44.8 |
| elite | 100% | 100% | 4.0 | 5.4 | 13.8 | 18.8 |
| boss2 | 12% | 16% | 6.1 | 6.3 | 83.7 | 88.2 |
| boss3 | 0% | 0% | 10.2 | 11.2 | 90.0 | 100.0 |
| boss4 | 0% | 0% | 12.3 | 13.7 | 95.0 | 110.0 |
| boss5 | 0% | 0% | 6.5 | 7.5 | 100.0 | 120.0 |

**Nhận xét:**
- Tinh anh chương 1 giờ khó hơn quái thường đi lẻ (mất 7,4 máu so với 6,7; trước là 4,9), đúng thứ bậc.
- Thủ lĩnh chương 1 không đổi; chương 2 12% → 16% nhờ +10 Sinh lực.
- Chương 3–5 vẫn 0% khi không có vật phẩm: nhân vật sống lâu hơn (thêm 1–1,4 lượt) nhưng chưa đủ. Phần còn lại thuộc Bước 2 (BeatSim có vật phẩm).
- "Mất máu" chương 3–5 tăng chỉ vì máu tối đa cao hơn (chết = mất hết máu).
