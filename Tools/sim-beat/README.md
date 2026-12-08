# Bộ test hệ 5 Nhịp

## Trong Unity (Windows)
Mỗi lần chạy `Build-StS.cmd` hoặc `Build-va-QA.cmd`, Unity tự chạy:
- 76 test hệ chiến đấu cũ;
- **95 phép kiểm hệ 5 Nhịp** (class `BeatTests`, nằm cuối `Assets/Editor/CardTests.cs`).

Test nào hỏng thì build dừng lại, không ra file .exe. Chạy tay: menu **Hoa Son → Run regression tests**.

## Ngoài Unity (Linux, macOS hoặc WSL trên Windows; cần `mono` và `mcs`)
| Lệnh | Việc |
| --- | --- |
| `./run-tests.sh` | Chạy toàn bộ test như trong Unity |
| `./run-beatsim.sh 300` | Giả lập cân bằng: bot chơi bộ bài khởi đầu, chưa có vật phẩm, 300 trận mỗi loại |

Các file khác: `EventTest.cs` (chạy cả 19 sự kiện), `ItemTest.cs` (sát thương lượt đầu theo từng vật phẩm), `KnifeTest.cs` (Huyết Tế Đao).
Thư mục `Tools/sim` cũ chỉ kiểm hệ chiến đấu cũ (CombatEngine).

## Giới hạn hiện tại
- BeatSim chưa mang vật phẩm, nên thủ lĩnh chương 3–5 luôn 0% thắng. Bản có vật phẩm làm ở Giai đoạn 4 của lộ trình.
- Bot không cố ý dùng Tâm Nhãn, nên đánh boss cuối luôn "mù".
