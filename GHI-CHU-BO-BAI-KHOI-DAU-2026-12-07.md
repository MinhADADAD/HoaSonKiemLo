# Ghi chú — Bộ bài khởi đầu: đổi 1 Điều Tức thành Kiếm Khí (07/12/2026)

## Việc đã làm
- `Journey.New` (khung 5 Nhịp): lá thứ 16 của bộ khởi đầu đổi từ **Điều Tức** thành **Kiếm Khí**. Bộ vẫn đủ 16 lá:
  Hoành Trảm ×2, Trực Thứ ×2, Thượng Khiêu, Điểm Kiếm, Hạ Trảm, Tấn Bộ, Thoái Bộ ×2, Hoành Bộ, Gạt Kiếm ×2, Hồi Kiếm, **Điều Tức ×1, Kiếm Khí ×1**.
- Gói **Triều Dương Sơ Tức** giữ nguyên 2 Điều Tức (Triều Dương Quán Kiếm và Triều Dương Phá Vân đều cần Điều Tức trong chuỗi).
- Thêm 3 phép kiểm vào `BeatTests` (hệ 5 Nhịp: 92 → 95).
- Bản gốc của hai file đã sửa nằm ở `backup-code/truoc-bo-dieu-tuc-2026-12-07/`. Hoàn tác = chép đè lại hai file đó.

## Vì sao
- Số liệu giả lập (BeatSim, 400 trận mỗi giai đoạn): bot chỉ đặt Điều Tức lên khung **22–35%** số lần rút, thấp nhất bộ bài ở chương 1.
- Người chơi thật cũng không dùng lá này. Gốc rễ ghi trong `DE-XUAT-NOI-LUC-NHIP-2026-11-09.md`: Nội Lực luôn dư (3 mỗi lượt) và bộ khởi đầu không có lá nào cần tiêu Nội Lực.
- So sánh các cách sửa (300 trận mỗi ô, bot không vật phẩm; thủ lĩnh chương 1 = máu mất, thủ lĩnh chương 2 = tỉ lệ thắng):

| Bộ bài khởi đầu | Máu mất, thủ lĩnh ch1 | Thắng, thủ lĩnh ch2 |
|---|---|---|
| Cũ (2 Điều Tức) | 45,5 | 14% |
| Bot không bao giờ đặt Điều Tức | 40,5 | 29% |
| **1 Điều Tức + 1 Kiếm Khí (bản này)** | **38,7** | **27%** |
| 1 Điều Tức + 1 Hồi Kiếm | 40,9 | 25% |
| 1 Kiếm Khí + 1 Hồi Kiếm (bỏ cả 2 Điều Tức) | 35,7 | 41% |

## Vì sao KHÔNG bỏ cả hai Điều Tức
- Tuyệt kỹ khởi đầu **Ngũ Phong Quy Nhất** (42 sát thương, hiệu ứng "đa dạng") có công thức Tấn Bộ → Hoành Bộ → **Điều Tức** → Gạt Kiếm → Trực Thứ. Không có Điều Tức thì không ghép được.
- Test L5 (`bộ bài khởi đầu đủ lá ghép Ngũ Phong`) đã chặn bản đầu tiên của thay đổi này (bỏ cả hai).
- BeatSim hầu như không ghép tuyệt kỹ (1–3 lần trong 400 trận), nên các số ở bảng trên **đánh giá thấp** giá trị thật của việc giữ 1 Điều Tức.

## Ảnh hưởng cân bằng cần theo dõi
- Chương 1: trận nhẹ hơn một chút (thủ lĩnh ch1 mất ít máu hơn khoảng 7 điểm).
- Chương 2: bot không vật phẩm thắng thủ lĩnh 14% → 27%. Chưa có vật phẩm trong mô phỏng nên chưa đổi máu thủ lĩnh. Cần xem lại sau khi chơi thử.

## Không đổi
- Bộ bài của bài Học Kiếm (`Journey.cs` ~dòng 1097) và các tay bài kịch bản của nó.
- Chế độ chiến đấu cũ (`BeatMode` tắt).
- Bản thân lá Điều Tức (+2 Nội Lực, tốn 1, chiếm 1 Nhịp).

## Việc còn lại (chưa làm)
- Hướng B trong `DE-XUAT-NOI-LUC-NHIP-2026-11-09.md` (lá vàng không chiếm Nhịp, "Thúc Lực"): chờ quyết định.
- Cách khác để bỏ hẳn Điều Tức khỏi bộ khởi đầu: đổi công thức Ngũ Phong từ `dieu` thành `dieu|kiemkhi`. Việc này đổi chính tuyệt kỹ khởi đầu nên chưa làm.
