# Ghi chú — Tiếng Anh và bộ trang itch.io — 09/11/2026

## Tiếng Anh trong game
- **Đổi ngôn ngữ:** hai nút "Tiếng Việt" / "English" ở góc phải màn hình chính, và dòng "Ngôn ngữ / Language" trong Cài đặt. Lần chạy đầu, game tự chọn theo ngôn ngữ của Windows (Windows tiếng Việt → tiếng Việt, còn lại → tiếng Anh).
- **Cách làm:** game vẫn viết bằng tiếng Việt; tiếng Anh chỉ áp ở chỗ hiển thị chữ (`K.Txt`, khung gợi ý). Logic và dữ liệu không đổi, nên không ảnh hưởng luật chơi hay bản lưu.
- **Bảng dịch:** `Assets/Resources/Lang/en.txt`, mỗi dòng `tiếng Việt<TAB>tiếng Anh`, khoảng 1.380 mục. Câu ghép từ nhiều mảnh (vd. "Dự kiến: gây 12 · nhận 7") được dịch từng mảnh, mảnh dài trước, số giữ nguyên chỗ; số ít/số nhiều tiếng Anh tự sửa ("1 cards" → "1 card").
- **Thuật ngữ chính:** Sinh lực = HP · Nội Lực = Qi · Kiếm Ý = Sword Will · Đỡ = Block · Hộ Thể = Shield · Né = Dodge · Phá Thế = Break · Thất Thế = Staggered · Ý Đồ = Intent · Nhịp = Beat · Xuất Chiêu = STRIKE · Kiếm pháp = Technique · Tuyệt Học = Ultimate · Bạc = Silver · Tinh anh = Elite · Thủ lĩnh = Boss · Kiếm Cảnh = Ascension · sát thương = DMG · diện rộng = AoE. Phẩm: Common, Uncommon, Rare, Heroic, Epic, Legendary, Demonic.
- **Thêm chữ mới vào game:** viết tiếng Việt như cũ, rồi thêm một dòng vào `en.txt`. Test "tiếng Anh: mọi mục trong bảng dịch hết chữ Việt" và "tên/mô tả … hết chữ Việt" sẽ báo nếu tên thẻ, vật phẩm, địch… mới chưa có bản dịch.

## Sửa kèm
- Học Kiếm: vùng tô sáng từng bị vẽ thành khối vàng đặc che khung nhịp → nay chỉ còn viền vàng đôi và lớp sáng mờ "thở".
- Trang hướng dẫn: hạ thủ lĩnh +10 Sinh lực tối đa (trước ghi +5, sai so với Bước 1 cân bằng).
- Ảnh QA: thêm 10 ảnh tiếng Anh (`en-…`).

## Kiểm thử
- 84 phép kiểm hệ 5 Nhịp đạt (77 cũ + 7 mới cho ngôn ngữ), 76 test hệ cũ đạt.

## itch.io
Thư mục `outputs/itch-io/`: ảnh bìa, banner, ảnh chụp, file zip, `ITCH-IO.md` (các bước và chữ để dán), `make-zip.py` (nén lại bản build mới).

## Rà lại toàn bộ (09/11, lượt 2)
- **Quét tự động** `Tools/sim-beat/run-locscan.sh [số ván]`: bot chơi trọn ván ở chế độ English (60 ván, hơn 1.100 trận, tới chương 5, balo nhét vật phẩm ngẫu nhiên), cộng cả 19 kỳ ngộ × 2 lựa chọn × 5 chương. Gom mọi chữ game hiện ra (thông báo, nhật ký trận, sự kiện từng nhịp, lỗi đặt thẻ, gợi ý kiếm pháp, phần thưởng, vòng quay, dòng vật phẩm, chữ thẻ, các bước Học Kiếm) rồi in chỗ còn tiếng Việt. Kết quả: **0 chỗ sót**.
- **Quét chữ trong code**: 1.484 chuỗi tiếng Việt trong toàn bộ `Assets/Scripts`, dịch từng chuỗi → còn sót "trong kho" (balo) và tên riêng; đã sửa.
- **Tên riêng bỏ dấu** ở bản tiếng Anh: Lac Thanh Phong, Da Vo Cuc (chữ có dấu lẫn giữa câu tiếng Anh trông như sót dịch).
- **Bắt chữ sót lúc chạy thật**: `Loc.T` ghi lại mọi chuỗi vẫn còn chữ Việt sau khi dịch. Lượt QA tiếng Anh nay đi thêm Bộ bài, Kiếm Phổ, Kiếm pháp, Tẩy thẻ, Luyện kiếm, phần thưởng, nghỉ, người hướng dẫn, đủ 19 kỳ ngộ, màn kết, nhật ký, một trận thật (đặt thẻ → Xuất Chiêu) và 4 trận khác (2 địch, tinh anh, boss chương 3, boss cuối). Cuối lượt ghi `QA/en-missing.txt`; file rỗng nghĩa là sạch.
- Chỉ nút **"Tiếng Việt"** ở màn chính / cài đặt cố ý giữ tiếng Việt.
- Test: 86 phép kiểm (thêm: tên riêng bỏ dấu; kết quả 19 kỳ ngộ + vòng quay hết chữ Việt).

## Lượt 3 (09/11, 03:00–03:20)
- **Chữ tiếng Anh sửa thêm:** Deck has 3/3 needed cards · Move On · Continue · 0 Elites · Floor · "1 more pick after this" · nút kỳ ngộ dùng câu mệnh lệnh (Skip the reading, Sell scrap iron…), thông báo sau khi chọn giữ thì quá khứ.
- **QA ghi `en-all.txt`:** mọi cặp câu Việt → Anh mà game thật sự hiển thị ở lượt QA tiếng Anh, để rà toàn bộ.
- **Lá vàng (nhóm Khí: Điều Tức, Tụ Khí, Tĩnh Tâm, Tâm Nhãn, Kiếm Khí):** luôn chiếm 1 Nhịp và **tốn 1 Nội Lực** (Điều Tức/Tụ Khí tốn 1 cộng 2 = lời 1). Lá vàng **không ghi số** ở góc; lá đỏ/xanh giữ vòng số Nhịp như cũ. Hướng dẫn, Học Kiếm bài 4, màn kết Học Kiếm và tooltip Nội Lực đã ghi luật này. BeatSim không đổi (Nội Lực vẫn dư 3/lượt). Test: +2 phép kiểm (88).
- **C2 (báo cáo 09/11):** bảng chi tiết lá không còn dòng "Ấn" ở chế độ 5 Nhịp.
- **Học Kiếm:** ẩn gợi ý "Tay bài ghép được…" khi đang có bảng hướng dẫn (bị mũi tên ▼ và chữ LƯỢT đè).
