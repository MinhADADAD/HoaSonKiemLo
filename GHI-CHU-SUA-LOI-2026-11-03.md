# Ghi chú sửa lỗi — 03/11/2026 (Giai đoạn 0 và 1 của lộ trình)

Đợt này đưa bộ test hệ 5 Nhịp vào dự án và sửa 7 lỗi do báo cáo Claude Code Game Studios (03/11) tìm ra.
Code trước khi sửa nằm ở commit Git `ad84709` ("Moc ban build 03-11"). Muốn quay lại thì dùng Git; không còn tạo thư mục sao lưu.

## Giai đoạn 0 — Bộ test 5 Nhịp đã có trong dự án

- **34 phép kiểm hệ 5 Nhịp** (class `BeatTests`, cuối file `Assets/Editor/CardTests.cs`).
  Unity tự chạy chúng **mỗi lần build** và khi bấm menu *Hoa Son → Run regression tests*. Test hỏng thì build dừng, không ra .exe.
- Gồm 20 phép kiểm cho 13 bản sửa ngày 30/10 (trước đây chỉ nằm ngoài dự án) và 14 phép kiểm mới cho 7 lỗi dưới đây.
- **Mỗi bản sửa đã được thử ngược:** gỡ bản sửa ra thì test tương ứng báo lỗi. Test không chỉ "đạt cho có".
- `Tools/sim-beat/`: chạy test và giả lập cân bằng ngoài Unity (Linux, macOS hoặc WSL). Xem `Tools/sim-beat/README.md`.
- Số liệu cân bằng trước/sau: `Tools/sim-beat/MOC-CAN-BANG-2026-11-03.md`.

**Vì sao làm trước:** báo cáo 03/11 chỉ ra đúng rằng 76 test cũ chỉ kiểm hệ chiến đấu cũ, còn test hệ 5 Nhịp nằm ngoài dự án nên không ai chạy lại được (L2).

## Giai đoạn 1 — 7 lỗi đã sửa

### L3. Tâm Nhãn khi đánh boss cuối (lỗi do đợt sửa 30/10 gây ra)
- **Lỗi:** bản sửa 30/10 cho Tâm Nhãn rời bộ bài sau lần dùng đầu. Nhưng với Dạ Vô Cực, Tâm Nhãn là cách duy nhất để lộ 4 đòn ẩn mỗi lượt, nên từ lượt 2 người chơi đánh mù.
- **Đã sửa:** Tâm Nhãn chỉ rời bộ bài khi trận **không có** boss cuối.
- **File:** `BeatEngine.cs`, hàm `NewTurn`.

### L4. Bản xem trước làm lộ đòn ẩn
- **Lỗi:** số dự kiến tính cả đòn ẩn. Không chỉ số "nhận": số "gây" cũng lộ, vì Trống Trận ×2 và đòn phản của địch ×2 ở nhịp có đòn. Đặt thử lá vào từng nhịp là dò ra vị trí đòn ẩn.
- **Đã sửa:** đòn của địch đang ẩn không đưa vào bản xem trước. Ô dự kiến ghi thêm "+ ? (đòn ẩn)". Khi ra đòn thật, đòn ẩn vẫn đánh trúng bình thường.
- **File:** `BeatEngine.cs` (`Preview`), `BeatScreen.cs` (ô dự kiến).

### L5. Tuyệt kỹ khởi đầu Ngũ Phong không dùng được
- **Lỗi:** tuyệt kỹ mặc định là Ngũ Phong Quy Nhất (cần Hoành Bộ), nhưng bộ bài khởi đầu đã đổi lá Hoành Bộ duy nhất thành Trực Thứ. Từ 30/10, Liên Hoa Phong Đoạn và Triều Dương Phá Vân cũng cần Hoành Bộ.
- **Đã sửa:** bộ bài khởi đầu giữ Hoành Bộ (còn 2 Trực Thứ thay vì 3).
- **Thay đổi cân bằng có chủ đích:** thủ lĩnh chương 1 giảm 100% → 96% thắng trong giả lập, vì bot chưa biết ghép tuyệt kỹ nên chỉ thấy phần mất một lá tấn công.
- **File:** `Journey.cs`, hàm `New`.

### L6. Né hoặc đỡ trọn đòn vẫn dính Độc / Xuất Huyết
- **Lỗi:** trạng thái luôn được cộng, dù người chơi đã né hay đỡ hết đòn.
- **Đã sửa:**

| Tình huống | Có dính trạng thái? |
| --- | --- |
| Né | Không |
| Đỡ trọn đòn có sát thương | Không |
| Đỡ một phần, đứng yên, trần đòn | Có |
| Đòn 0 sát thương (Pha độc, Pha sương độc) mà chỉ đỡ | **Có**: đòn này chỉ tránh được bằng né |

Quy tắc dòng cuối để tránh việc đặt bất kỳ lá thủ nào cũng miễn độc hoàn toàn (0 sát thương thì luôn "đỡ trọn").
- **File:** `BeatEngine.cs`, phần xử lý đòn địch.

### L7. Bản xem trước làm lộ kết quả Xúc Xắc Gỗ Đào
- **Lỗi:** bản xem trước và lúc ra đòn dùng chung hạt ngẫu nhiên, nên đổi thứ tự lá là "dò" được nhát ×2.
- **Đã sửa:** bản xem trước không tung xúc xắc; ô dự kiến ghi "chưa tính xúc xắc". Lúc ra đòn vẫn tung như cũ.
- **File:** `BeatEngine.cs`, `BeatScreen.cs`.

### L10. Tràn số khi sát thương quá lớn
- **Lỗi:** với các món nhân dồn, sát thương có thể vượt giới hạn số nguyên và thành số âm, tức là hồi máu cho địch.
- **Đã sửa:** chặn trần 999.999 trước khi làm tròn.
- **File:** `BeatEngine.cs`, hàm `hurt`.

### Thôn Thiên Hồ Lô nuốt nhầm đồ khởi đầu
- **Lỗi:** món này nuốt món Trắng/Xanh dương đầu tiên trong danh sách, có thể là Kiếm Gỗ Luyện Tập khởi đầu.
- **Đã sửa:** không bao giờ nuốt Kiếm Gỗ khởi đầu; nuốt món rẻ nhất trước. Mô tả vật phẩm được sửa theo.
- **File:** `ItemsV3.cs`.

## Kiểm thử

| Kiểm tra | Kết quả |
| --- | --- |
| 76 test hệ cũ | Đạt |
| 34 phép kiểm hệ 5 Nhịp | Đạt |
| Thử ngược từng bản sửa (gỡ ra thì test phải báo lỗi) | 7/7 bắt đúng lỗi |
| 19 sự kiện | 0 lỗi |
| Cân bằng chương 1–2 so với mốc | Trong giới hạn 5 điểm % |

## Ghi chú về Git
Đợt này gộp vào **một commit**: lỗi L3, L4, L6, L7, L10 cùng nằm trong `BeatEngine.cs`, nên tách mỗi lỗi một commit sẽ phải chia nhỏ từng đoạn trong cùng file. File này liệt kê đủ từng lỗi thay cho việc đó.

## Việc tiếp theo
- **Giai đoạn 2:** build lại bằng `Build-va-QA.cmd` (lần này Unity tự chạy 34 phép kiểm), dọn thư mục `outputs`.
- **Giai đoạn 3:** cần bạn chốt 4 quyết định — món trùng, họ Xác suất, lưu khi vào nút, ba trạng thái.
