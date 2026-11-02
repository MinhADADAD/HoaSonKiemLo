# Ghi chú sửa lỗi — 30/10/2026

Đợt này sửa 13 lỗi được xác nhận qua bốn vòng đánh giá GDD (Claude + Gemini).
Chỉ sửa lỗi, **không đổi thiết kế**. Các thay đổi cân bằng lớn (Nội Lực cho kiếm pháp,
ba trạng thái Độc / Xuất Huyết / Nghịch Mạch, Tâm Ma Kính, tuyệt kỹ theo nhóm lá)
để đợt sau, khi BeatSim có vật phẩm.

## Bản sao lưu

Code trước khi sửa nằm ở:

```
backup-code/truoc-sua-loi-2026-10-30/
```

Muốn quay lại bản cũ: chép đè thư mục `Assets` trong bản sao lưu vào dự án, rồi build lại.

## File đã thay đổi

| File | Nội dung thay đổi |
| --- | --- |
| Assets/Scripts/Core/BeatEngine.cs | Phần lớn các lỗi chiến đấu (mục 1–9) |
| Assets/Scripts/Core/ItemsV3.cs | Kính sao chép, Ấn Kim, mô tả vật phẩm (mục 6, 12, 13) |
| Assets/Scripts/Core/Journey.cs | Công thức giá kiếm pháp (mục 11) |
| Assets/Scripts/UI/BeatScreen.cs | Cảnh báo thiếu Nội Lực trên khung nhịp (mục 4) |
| Assets/Resources/content.json | Chuỗi lá của 4 kiếm pháp (mục 10) |
| Assets/Editor/BuildGame.cs, CardTests.cs | Cập nhật 2 bài test cũ theo chuỗi Phá Vân mới |

---

## Chi tiết từng lỗi

### 1. Nâng cấp lá bài không có tác dụng

- **Lỗi:** Thoái Bộ, Phi Bộ, Tứ Lạng Bạt Thiên Cân, Tâm Nhãn khi nâng cấp không đổi gì. Hoành Bộ và Điểm Kiếm chỉ tăng một phần, phần hiệu ứng chính giữ nguyên.
- **Vì sao phải sửa:** Quy tắc nâng cấp chỉ tăng các chỉ số có sẵn (sát thương, Đỡ, Phá Thế…). Mấy lá này không có các chỉ số đó, nên người chơi tốn một lượt nâng cấp mà không được gì.
- **Đã sửa:**

| Lá | Bản thường | Bản nâng cấp |
| --- | --- | --- |
| Thoái Bộ | Né đòn trực diện | Né + đỡ 4 trước đòn diện rộng |
| Phi Bộ | Né đòn trực diện | Né + đòn tấn công kế +3 |
| Tứ Lạng Bạt Thiên Cân | Dội 50% đòn | Dội 75% đòn |
| Hoành Bộ | Đòn kế +50% Phá Thế | Đòn kế +75% Phá Thế |
| Điểm Kiếm | Đòn địch kế −3 | Đòn địch kế −4 |
| Tâm Nhãn | Lộ sơ hở +30% | Lộ sơ hở +50% |

Thoái Bộ và Phi Bộ nay khác nhau khi đã nâng cấp: một bên thiên về thủ, một bên thiên về công.

### 2. Xuyên giáp theo phần trăm bị tính thành xuyên 100%

- **Lỗi:** Triều Dương Quán Kiếm ghi "Xuyên 30%", Triều Dương Phá Vân ghi "Xuyên 50%", nhưng code chỉ kiểm tra "có xuyên hay không", nên cả hai xuyên trọn giáp.
- **Vì sao phải sửa:** Mô tả hiển thị cho người chơi sai với thực tế, và hai chiêu mạnh hơn giá trị được định giá.
- **Đã sửa:** Xuyên là một tỉ lệ từ 0 đến 1. Xuyên 30% nghĩa là bỏ qua 30% giáp của địch. Các đòn phản (Gạt Kiếm, Tứ Lạng, Vô Ảnh Bộ…) vẫn xuyên trọn như cũ.

### 3. Phá Thế của kiếm pháp nhiều nhát bị hụt

- **Lỗi:** Phá Thế được chia đều cho các nhát bằng phép chia số nguyên, phần dư bị mất. Mai Vũ Tán Hoa ghi Phá Thế 9 nhưng chỉ gây 5; Mai Ảnh Tam Trùng ghi 7 nhưng chỉ gây 6.
- **Vì sao phải sửa:** Số trên mô tả và số thực tế lệch nhau.
- **Đã sửa:** Phần dư được chia vào các nhát, tổng luôn đúng bằng số ghi. Đã kiểm tra: Mai Vũ gây đủ 9.

### 4. Ghép kiếm pháp thiếu Nội Lực mà không có cảnh báo

- **Lỗi:** Triều Dương Quán Kiếm (tốn 2) và Triều Dương Phá Vân (tốn 4) ghép xong khi không đủ Nội Lực. Lúc lên kế hoạch game không báo gì; đến lúc ra đòn chiêu mới bị hụt.
- **Vì sao phải sửa:** Người chơi mất cả chiêu mà không biết lý do, đi ngược nguyên tắc "mọi con số hiện trước khi cam kết".
- **Đã sửa:** Khi chiêu đã ghép mà thiếu Nội Lực, bảng kiếm pháp hiện dòng đỏ "⚠ Thiếu Nội Lực: cần X, có Y — chiêu sẽ không nổ". Khi chiêu sắp thành, bảng ghi thêm "cần N Nội Lực". Game vẫn cho đặt lá, vì lá đó có thể vẫn hữu ích khi đánh riêng.

### 5. Trống Trận nhân đôi cả khi đòn địch đã bị hủy

- **Lỗi:** Danh sách "nhịp có đòn địch" chỉ tính một lần ở đầu lượt. Đòn bị hủy (Thất Thế, Lạc Nhạn) hoặc địch đã chết thì người chơi vẫn được ×2.
- **Vì sao phải sửa:** Trống Trận là thưởng cho việc dám trần đòn. Không có đòn thật thì không có trần đòn.
- **Đã sửa:** Mỗi nhịp kiểm tra lại: còn đòn thật, địch còn sống và đòn chưa bị hủy thì mới ×2.

### 6. Kính sao chép không chép được Chuỗi Hạt Gỗ

- **Lỗi:** Chuỗi Hạt Gỗ tính sát thương theo số món kề cạnh, nhưng code chỉ tìm đúng món Chuỗi Hạt, bỏ qua Kính Chiếu Hồn / Thủy Nguyệt Kính đang sao chép nó.
- **Vì sao phải sửa:** Bản sao không có tác dụng gì, trong khi mô tả của Kính hứa sao chép hiệu ứng.
- **Đã sửa:** Thêm hàm tìm "mọi món đang đóng vai món X", gồm cả Kính đang sao chép. Bản sao tính số món kề cạnh theo vị trí của chiếc Kính.

### 7. Trọng Kiếm Hoàn cộng dồn với Thời Sa Lậu

- **Lỗi:** Trọng Kiếm Hoàn (×3 cho lá từ 2 nhịp) đọc số nhịp **in trên lá**. Có thêm Thời Sa Lậu, Hạ Trảm chỉ còn 1 nhịp mà vẫn được ×3.
- **Vì sao phải sửa:** Thành lá 1 nhịp gây ×3, mỗi lượt đánh được 5 lá như thế, phá vỡ thế khó "lá nặng phải dồn lực".
- **Đã sửa:** Đọc số nhịp thực tế. Hai món giờ là lựa chọn đánh đổi: hoặc lá nặng mà khỏe, hoặc lá nhanh.

### 8. Đòn diện rộng làm tăng vọt bộ đếm "đòn thứ n"

- **Lỗi:** Một nhát diện rộng trúng 2 địch được tính là 2 đòn. Với các món "đòn thứ n" (Xích Luyện Thần Kiếm: đòn thứ n ×n), sát thương tăng vọt theo số địch.
- **Vì sao phải sửa:** Ta đã định nghĩa "Đòn = mỗi nhát". Một nhát quét ngang vẫn là một nhát.
- **Đã sửa:** Mỗi nhát diện rộng chỉ tăng bộ đếm một lần, mọi địch bị trúng cùng nhận chỉ số của nhát đó. Đã kiểm tra: Xích Luyện + Hoành Trảm, 2 địch nhận đúng bằng nhau.

### 9. Tâm Nhãn thành lá chết sau khi dùng

- **Lỗi:** Hiệu ứng chỉ chạy một lần mỗi trận, nhưng lá vẫn nằm trong bộ bài. Vì cả bộ được xáo lại mỗi lượt, các lượt sau vẫn rút trúng một lá vô dụng.
- **Vì sao phải sửa:** Mất một ô trên tay, giảm cơ hội ghép kiếm pháp.
- **Đã sửa:** Dùng xong, Tâm Nhãn rời bộ bài đến hết trận. Bộ bài của bạn không bị mất lá; trận sau lá lại có mặt.

### 10. Bốn kiếm pháp không vừa khung 5 nhịp

- **Lỗi:** Chuỗi có lá 2 nhịp nên tổng cần 6 nhịp, không thể tung ra trong khung thường, nhưng cửa hàng vẫn bán.
- **Vì sao phải sửa:** Người chơi có thể bỏ tới 275 Bạc mua một chiêu không bao giờ dùng được. Đây là lỗi nặng nhất của đợt này.
- **Đã sửa:** Thay một lá 2 nhịp trong mỗi chuỗi:

| Kiếm pháp | Chuỗi cũ (6 nhịp) | Chuỗi mới (5 nhịp) |
| --- | --- | --- |
| Mai Vũ Tán Hoa | Hoành → Hồi → **Hoành** → Điểm/Mai Hoa | Hoành → Hồi → **Liên Hoàn/Thượng Khiêu** → Điểm/Mai Hoa |
| Liên Hoa Phong Đoạn | **Trụ Bộ** → Gạt → Tấn → Hạ Trảm | **Hoành Bộ** → Gạt → Tấn → Hạ Trảm |
| Vạn Mai Quy Kiếm ★ | **Hoành** → Hồi → Thượng Khiêu → Điểm/Mai Hoa → Trực Thứ | **Liên Hoàn/Điểm** → Hồi → Thượng Khiêu → Điểm/Mai Hoa → Trực Thứ |
| Triều Dương Phá Vân ★ | Điều Tức → Tụ Khí → **Trụ Bộ** → Tấn → Trực Thứ | Điều Tức → Tụ Khí → **Hoành Bộ** → Tấn → Trực Thứ |

Đã thêm phép kiểm tra tự động: cả 16 kiếm pháp đều vừa 5 nhịp. Giá không đổi.

### 11. Định giá hiệu ứng kiếm pháp không nhất quán

- **Lỗi:** Mọi hiệu ứng đều được tính +8 vào giá trị chiêu. "Xuyên toàn bộ" của Vân Khích được tính +8, trong khi "xuyên 50%" của Phá Vân lại được +10. "Hủy hành động kế của mọi địch" của Lạc Nhạn cũng chỉ +8.
- **Vì sao phải sửa:** Hai chiêu mạnh nhất về hiệu ứng đang bán rẻ.
- **Đã sửa:** "Xuyên toàn bộ" tính như xuyên 1,0 (+20); "Hủy đòn mọi địch" +20. Mô tả Lạc Nhạn cũng được sửa cho đúng thực tế: "Hủy hành động kế của mọi địch (kể cả đòn diện rộng)".

| Kiếm pháp | Giá cũ | Giá mới |
| --- | --- | --- |
| Lạc Nhạn Chuyển Phong | 90 | 125 |
| Vân Khích Xuyên Phong | 105 | 140 |

### 12. Ấn Kim có thể rơi vào lá không gây sát thương

- **Lỗi:** Ấn Kim (sát thương ×1,5) được khắc lên một lá ngẫu nhiên, kể cả lá né hoặc lá Khí, khi đó ấn vô dụng.
- **Vì sao phải sửa:** Bút Khắc Ấn và Thất Bảo Khắc Đao có thể mất trắng tác dụng.
- **Đã sửa:** Ưu tiên khắc lên lá gây sát thương. Đã kiểm tra: 30/30 lần đều rơi đúng.

### 13. Mô tả vật phẩm hứa những thứ không tồn tại

- **Lỗi:** Bút Khắc Ấn ghi "khắc ấn Kim **hoặc Huyết**"; Thất Bảo Khắc Đao ghi "kể cả **Ngọc, Thủy Tinh**". Trong code chỉ có Ấn Kim.
- **Vì sao phải sửa:** Người chơi mua món theo mô tả sai.
- **Đã sửa:** Mô tả ghi đúng: khắc Ấn Kim (sát thương ×1,5) lên một lá tấn công chưa có ấn. Chưa thêm loại ấn mới; nếu cần chiều sâu cho họ "Ấn khắc" thì thiết kế ở đợt sau.

---

## Kết quả kiểm thử

| Kiểm tra | Kết quả |
| --- | --- |
| Toàn bộ test có sẵn của dự án | Đạt |
| Test mới cho 13 lỗi (sim/FixTest.cs, 20 phép kiểm) | Đạt hết |
| 19 sự kiện bản đồ | 0 lỗi |
| Giả lập cân bằng 300 trận mỗi loại | Gần như không đổi (thủ lĩnh ch.2: 4% → 8%) |

Cân bằng gần như giữ nguyên, đúng mục tiêu của một đợt chỉ sửa lỗi.

## Việc còn lại (chưa làm trong đợt này)

- **Cần bạn quyết định:** món trùng (đề xuất: không cho rơi món đã có); họ "Xác suất" chỉ có một món (đề xuất: thêm 2–3 món có tỉ lệ kích hoạt).
- **Cần chạy sim có vật phẩm:** Nội Lực cho kiếm pháp; ba trạng thái Độc / Xuất Huyết / Nghịch Mạch; Tĩnh Tâm xóa trạng thái; Tâm Ma Kính phản sát thương gốc; tuyệt kỹ dùng ô theo nhóm lá.
- **Dọn dẹp:** xóa dữ liệu chiến đấu cũ trong content.json (Hoa Ấn, mô tả cũ…), vì chúng gây hiểu nhầm.
