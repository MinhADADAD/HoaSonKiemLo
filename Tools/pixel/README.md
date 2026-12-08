> **07/12/2026:** thư mục `Assets/Resources/Art` (hình Tranh vẽ) đã bị xóa, chỉ còn `UI/vignette.png`. `make_pixel_art.py` cần nguồn này: khôi phục bằng `git checkout 8d84eac -- Assets/Resources/Art` trước khi chạy lại.

# Bản Pixel — Hoa Sơn Kiếm Lộ (10/11/2026)

Toàn bộ bản pixel nằm tách riêng, hình gốc không bị sửa:

| Thứ | Ở đâu |
| --- | --- |
| Hình pixel (nền, nhân vật, viền, thẻ, giao diện) | `Assets/Resources/ArtPixel/{Bg,Chars,Rim,Cards,UI}` |
| Hiệu ứng (sprite sheet) | `Assets/Resources/ArtPixel/FX/*.png` + `index.txt` |
| Hào quang động | `Assets/Resources/ArtPixel/FX/aura_*.png` + `aura.txt` |
| Công cụ tạo lại | `Tools/pixel/` (thư mục này) |
| Code | khối `Pix` + `PixAnim` cuối `Assets/Scripts/UI/Art.cs`; các chỗ gọi có chữ `Pix.` trong `CombatScreen.cs`, `BeatScreen.cs`, `Overlays.cs` |

**Bật/tắt:** Cài đặt → Đồ họa → *Pixel* / *Tranh vẽ*. Tắt là game dùng lại hình gốc trong `Resources/Art`.
**Gỡ hẳn:** xóa thư mục `Assets/Resources/ArtPixel` (game tự quay về hình gốc vì thiếu hình pixel thì lấy hình gốc).
**Sao lưu:** chép `Assets/Resources/ArtPixel` và `Tools/pixel`.

## Nguyên tắc
- Nền, nhân vật, viền, tranh thẻ lưu ở **cỡ pixel gốc** (nhẹ: cả bộ ~10 MB), game phóng lên bằng lọc Point và giữ đúng tỉ lệ khung.
- Hình giao diện **giữ nguyên kích thước** hình gốc (ô pixel được phóng lại), nên bố cục và 9-slice không đổi.
- Lưới chung: 1 ô = 6 px màn hình (320×180 → 1920×1080). Nhân vật: ô 12 px nguồn (vẽ ở tỉ lệ 0,5).
- Nhân vật có viền mực 1 ô, mọi tư thế của một nhân vật dùng chung bảng màu.
- Nhân vật có hào quang vẽ sẵn (Dạ Vô Cực) được tách quầng sáng; game vẽ hào quang động 16 khung sau lưng.
- Nền chương 3/4/5 dùng lại tranh chương 1/2 nhưng đổi tông (đỏ máu / xanh lạnh / tím đêm).

## Tạo lại
```
python3 Tools/pixel/make_pixel_art.py Assets/Resources/Art Assets/Resources/ArtPixel
git clone https://github.com/patch-gg/pixelfx   # MIT
node Tools/pixel/export_fx.mjs <đường dẫn pixelfx> Assets/Resources/ArtPixel/FX
python3 Tools/pixel/make_metas.py Assets/Resources/ArtPixel
```
Thêm hiệu ứng: thêm một dòng vào `LIST` trong `export_fx.mjs` rồi gọi `PixAt("tên", vị_trí)` trong code.
Thêm hào quang cho nhân vật khác: thêm vào `AURA` trong `make_pixel_art.py` (tên → màu).

## Giấy phép hiệu ứng
Hiệu ứng xuất từ **pixelfx** của Patch (MIT, © 2026 Patch, © 2026 Hugo Duprez). Giữ `ArtPixel/FX/LICENSE-pixelfx.txt` khi phát hành.

## Bản vẽ lại bằng Krea (2026-11-11)

Toàn bộ nhân vật (nhân vật chính 14 tư thế, 15 kẻ địch/trùm × 8 tư thế, 2 NPC), 112 icon (vật phẩm, thuốc, nút, trạng thái, ý định địch, ô bản đồ), 26 tranh lá bài và 6 nền được vẽ lại bằng Krea (model `openai/gpt-image-2.6-flare`, nền trong suốt) rồi đưa vào `Assets/Resources/ArtPixel`.
Bảng gốc (đã thu ×1/4 khi tải) lưu ở `Tools/pixel/krea_sheets/` để làm lại khi cần:

- `krea_chars.py` — bảng tư thế nhân vật → `Chars/` + `Rim/` (giữ chân và cỡ cũ, cả nhân vật chung một tỉ lệ, tên có `!` = lật ngang).
  Ví dụ: `python3 Tools/pixel/krea_chars.py Assets/Resources/ArtPixel <ArtPixel cũ> Tools/pixel/krea_sheets/bandit.png:4:2:enemy_bandit_base,enemy_bandit_ready,enemy_bandit_run,enemy_bandit_attack,enemy_bandit_throw,enemy_bandit_guard,enemy_bandit_hurt,enemy_bandit`
- `krea_icons.py` — bảng icon → `UI/` (giữ cỡ hình gốc).
- `krea_cards.py` — bảng tranh lá → `Cards/` 64×40.
- `krea_bg.py` — nền → `Bg/` 320×180.
- `make_pixel_art.py <Art> <ArtPixel> aura` — làm lại hào quang Dạ Vô Cực theo dáng `_base` hiện có.

Thứ tự ô trong từng bảng xem `GHI-CHU-PIXEL-KREA-2026-11-11.md`. Khung nút, bảng, khung lá, thanh máu vẫn là bản thu nhỏ tự động (9-slice), hiệu ứng vẫn là pixelfx.
