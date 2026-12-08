#!/usr/bin/env python3
"""Chuyển toàn bộ hình trong Assets/Resources/Art sang pixel, ghi vào Assets/Resources/ArtPixel.
Nền, nhân vật, viền, tranh thẻ lưu ở cỡ pixel gốc (1 ô = 1 điểm ảnh; game phóng lên bằng lọc Point, tỉ lệ khung giữ nguyên).
Hình giao diện GIỮ NGUYÊN kích thước (ô pixel được phóng lại bằng nearest) vì 9-slice và bố cục tính theo điểm ảnh.
Hình gốc không bị đụng tới. Dùng:  python3 Tools/pixel/make_pixel_art.py <thư mục Art> <thư mục ArtPixel>
Cần Pillow + numpy."""
import os, sys, glob
import numpy as np
from PIL import Image, ImageEnhance

SRC, DST = sys.argv[1], sys.argv[2]
INK = (26, 16, 12)

def cells(n, block):
    return max(1, round(n / block))

def quant_rgb(rgb, colors, pal=None):
    if pal is not None:
        return rgb.quantize(palette=pal, dither=Image.Dither.NONE)
    return rgb.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)

def low(im, block, colors, pal=None, alpha="binary", thr=120, levels=4, pop=1.12):
    """Thu nhỏ về lưới ô pixel: trả về (ảnh RGBA cỡ nhỏ, bảng màu đã dùng)."""
    im = im.convert("RGBA")
    w, h = im.size
    cw, ch = cells(w, block), cells(h, block)
    a_full = np.asarray(im.getchannel("A"), dtype=np.float32) / 255.0
    rgb_full = np.asarray(im.convert("RGB"), dtype=np.float32)
    # trung bình có trọng số alpha để viền không bị xám do nền trong suốt
    pm = Image.fromarray(np.uint8(rgb_full * a_full[..., None]), "RGB").resize((cw, ch), Image.BOX)
    al = Image.fromarray(np.uint8(a_full * 255), "L").resize((cw, ch), Image.BOX)
    aa = np.asarray(al, dtype=np.float32) / 255.0
    rgb = np.asarray(pm, dtype=np.float32) / np.maximum(aa[..., None], 1e-3)
    rgb = Image.fromarray(np.uint8(np.clip(rgb, 0, 255)), "RGB")
    if pop != 1:
        rgb = ImageEnhance.Color(rgb).enhance(pop)
        rgb = ImageEnhance.Contrast(rgb).enhance(1.06)
    q = quant_rgb(rgb, colors, pal)
    out = q.convert("RGB")
    if alpha == "binary":
        a = np.where(aa * 255 > thr, 255, 0).astype(np.uint8)
    elif alpha == "levels":
        a = (np.round(aa * levels) / levels * 255).astype(np.uint8)
    else:
        a = np.full(aa.shape, 255, np.uint8)
    out.putalpha(Image.fromarray(a, "L"))
    return out, q

def outline(sm, color=INK):
    """Viền mực 1 ô quanh hình (chỉ vẽ vào ô trống trong khung)."""
    a = np.asarray(sm.getchannel("A")) > 0
    p = np.pad(a, 1)
    nb = p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]
    edge = nb & ~a
    arr = np.array(sm)
    arr[edge] = (*color, 255)
    return Image.fromarray(arr, "RGBA")

def up(sm, size):
    return sm.resize(size, Image.NEAREST)

def save(im, rel):
    p = os.path.join(DST, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    im.save(p, optimize=True)

def tone(im, mul, add=(0, 0, 0), sat=1.0, bright=1.0):
    a = np.asarray(im.convert("RGB"), dtype=np.float32)
    g = a.mean(axis=2, keepdims=True)
    a = g + (a - g) * sat
    a = a * np.array(mul, np.float32) * bright + np.array(add, np.float32)
    return Image.fromarray(np.uint8(np.clip(a, 0, 255)), "RGB")

# ---------------------------------------------------------------- nền: 320×180, phóng ×6
BG_TONE = {  # chương 3/4/5 dùng lại tranh chương 1/2 → đổi tông để mỗi chương một không khí riêng
    "bg_ch3": dict(mul=(1.18, .72, .66), sat=.9, bright=.95),            # Huyết Phong: đỏ máu hoàng hôn
    "bg_ch4": dict(mul=(.74, .9, 1.16), sat=.55, bright=1.12),           # Tần Lĩnh: núi lạnh, xanh xám
    "bg_ch5": dict(mul=(.78, .62, 1.05), sat=.7, bright=.72),            # Hắc Thiên: đêm tím
}
def do_bg():
    for f in sorted(glob.glob(os.path.join(SRC, "Bg", "*.jpg"))):
        n = os.path.splitext(os.path.basename(f))[0]
        im = Image.open(f).convert("RGB")
        if n in BG_TONE:
            im = tone(im, **BG_TONE[n])
        sm, _ = low(im, 6, 56, alpha="none", pop=1.1)
        save(sm.convert("RGB"), f"Bg/{n}.png")

# ---------------------------------------------------------------- nhân vật: ô 12 px nguồn = 6 px màn hình
AURA = {"enemy_boss5": (176, 96, 255)}   # nhân vật có hào quang vẽ sẵn → tách ra, game vẽ hào quang động

def strip_halo(im):
    """Bỏ quầng sáng vẽ dính quanh nhân vật: loang từ ngoài vào qua các điểm sáng nhạt, dừng ở nét mực."""
    a = np.asarray(im, dtype=np.int32)
    R, G, B, A = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    lum = (R + G + B) // 3
    halo = (A < 250) | ((lum > 135) & (R - G > 12) & (B - G > 12))   # trong mờ, hoặc hồng tím sáng (tóc bạc có G≈R nên không dính)
    h, w = A.shape
    seen = np.zeros((h, w), bool)
    front = np.zeros((h, w), bool)
    front[0, :] = front[-1, :] = front[:, 0] = front[:, -1] = True
    front &= halo
    seen |= front
    steps = 0
    while front.any() and steps < 70:                                # quầng dày tối đa ~70 px
        steps += 1
        p = np.pad(front, 1)
        nb = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & halo & ~seen
        seen |= nb
        front = nb
    out = np.array(im)
    out[seen] = (0, 0, 0, 0)
    return Image.fromarray(out, "RGBA")

def char_groups():
    files = sorted(glob.glob(os.path.join(SRC, "Chars", "*.png")))
    names = [os.path.splitext(os.path.basename(f))[0] for f in files]
    roots = [n for n in names if n.count("_") == 1]
    return {r: [n for n in names if n == r or n.startswith(r + "_")] for r in roots}

def do_chars():
    for root, members in char_groups().items():
        base = Image.open(os.path.join(SRC, "Chars", root + ".png")).convert("RGBA")
        if root in AURA:
            base = strip_halo(base)
        _, pal = low(base, 12, 28)
        for n in members:
            im = Image.open(os.path.join(SRC, "Chars", n + ".png")).convert("RGBA")
            if root in AURA:
                im = strip_halo(im)
            sm, _ = low(im, 12, 28, pal=pal, thr=110)
            sm = outline(sm)
            save(sm, f"Chars/{n}.png")
            # viền sáng (Rim): vòng 1 ô bao ngoài viền mực, game tô màu phe
            rp = os.path.join(SRC, "Rim", n + ".png")
            if os.path.exists(rp):
                rsize = Image.open(rp).size
                bw, bh = im.size[0] / sm.size[0], im.size[1] / sm.size[1]
                px, py = round((rsize[0] - im.size[0]) / 2 / bw), round((rsize[1] - im.size[1]) / 2 / bh)
                a = np.pad(np.asarray(sm.getchannel("A")) > 0, ((py, py), (px, px)))
                p = np.pad(a, 1)
                ring = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~a
                arr = np.zeros((*a.shape, 4), np.uint8)
                arr[ring] = (255, 255, 255, 255)
                save(Image.fromarray(arr, "RGBA"), f"Rim/{n}.png")

# ---------------------------------------------------------------- tranh thẻ: 64×40 ô
def do_cards():
    for f in sorted(glob.glob(os.path.join(SRC, "Cards", "*.png"))):
        im = Image.open(f).convert("RGB")
        sm, _ = low(im, 10, 28, alpha="none", pop=1.15)
        save(sm.convert("RGB"), "Cards/" + os.path.basename(f))

# ---------------------------------------------------------------- giao diện
SKIP_UI = {"vignette"}                                   # dải mờ toàn màn: để nguyên
SOFT_UI = {"shadow": (8, 2), "card_glow": (8, 3), "fx_burst": (6, 3), "fx_slash": (6, 3), "dot": (4, 2)}  # (ô, số mức alpha)
def do_ui():
    for f in sorted(glob.glob(os.path.join(SRC, "UI", "*.png"))):
        n = os.path.splitext(os.path.basename(f))[0]
        if n in SKIP_UI:
            continue
        im = Image.open(f).convert("RGBA")
        if n in SOFT_UI:
            b, lv = SOFT_UI[n]
            sm, _ = low(im, b, 12, alpha="levels", levels=lv, pop=1)
        else:
            m = min(im.size)
            block = 2 if m < 100 else 3 if m <= 120 else 4
            sm, _ = low(im, block, 24, thr=128, pop=1.12)
        save(up(sm, im.size), f"UI/{n}.png")

# ---------------------------------------------------------------- hào quang động (aura)
def do_aura(frames=16, fps=12, from_dst=False):
    """Ngọn lửa khí bốc quanh dáng nhân vật, lặp kín. Khung = đúng lưới ô của tư thế _base, game vẽ sau lưng nhân vật.
    from_dst=True: lấy dáng từ hình pixel đã có trong ArtPixel (vd. bản vẽ lại bằng Krea) thay vì thu nhỏ hình gốc."""
    lines = []
    for root, col in AURA.items():
        if from_dst:
            sm = Image.open(os.path.join(DST, "Chars", root + "_base.png")).convert("RGBA")
        else:
            bp = os.path.join(SRC, "Chars", root + "_base.png")
            if not os.path.exists(bp):
                bp = os.path.join(SRC, "Chars", root + ".png")
            sm, _ = low(strip_halo(Image.open(bp).convert("RGBA")), 12, 28, thr=110)
        body = np.asarray(sm.getchannel("A")) > 0
        h, w = body.shape
        # khoảng cách tới thân, kéo dài lên trên (lửa bốc lên): d = min_k dist(x, y+k) + 0.45k
        INF = 1e9
        d = np.where(body, 0.0, INF)
        for _ in range(40):                       # lan truyền khoảng cách 8 hướng
            p = np.pad(d, 1, constant_values=INF)
            d = np.minimum.reduce([d, p[:-2, 1:-1] + 1, p[2:, 1:-1] + 1, p[1:-1, :-2] + 1, p[1:-1, 2:] + 1,
                                   p[:-2, :-2] + 1.4, p[:-2, 2:] + 1.4, p[2:, :-2] + 1.4, p[2:, 2:] + 1.4])
        up_d = d.copy()
        for k in range(1, 24):
            sh = np.full_like(d, INF); sh[:-k, :] = d[k:, :]
            up_d = np.minimum(up_d, sh + 0.30 * k)
        yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
        r, g, b = col
        dark = (int(r * .30), int(g * .22), int(b * .50)); mid = (int(r * .78), int(g * .62), int(b * .92)); light = (min(255, r + 70), min(255, g + 110), 255)
        rng = np.random.RandomState(7)
        motes = [(rng.randint(4, w - 4), rng.rand(), rng.uniform(.6, 1.0), rng.uniform(0, 6.28)) for _ in range(26)]
        cols = 4; rows = (frames + cols - 1) // cols
        sheet = Image.new("RGBA", (w * cols, h * rows), (0, 0, 0, 0))
        TAU = 2 * np.pi
        for f in range(frames):
            t = f / frames
            # nhiễu lặp kín theo thời gian, trôi lên trên (y giảm)
            n = (np.sin(xx * .55 + TAU * t) + np.sin(yy * .42 + TAU * 2 * t + xx * .21) + np.sin((xx + yy) * .31 - TAU * t) + np.sin(xx * .93 - yy * .27 + TAU * 3 * t)) / 4
            reach = 2.6 + 6.0 * (n * .5 + .5) ** 1.6                   # tầm lửa: 2,6–8,6 ô, lưỡi lửa nhọn
            v = 1 - up_d / reach
            arr = np.zeros((h, w, 4), np.uint8)
            arr[v > .08] = (*dark, 150)
            arr[v > .40] = (*mid, 215)
            arr[v > .72] = (*light, 255)
            arr[body] = (0, 0, 0, 0)                                   # thân che mất phần này
            for mx, ph, sp, wob in motes:                              # đốm khí bay lên
                k = (t * round(1 + sp) + ph) % 1.0
                my = int(h - 4 - k * (h - 8)); x = int(mx + 2 * np.sin(wob + TAU * k * 2))
                if 0 <= x < w and 0 <= my < h and up_d[my, x] < 9 and not body[my, x]:
                    arr[my, x] = (*light, 255) if k < .7 else (*mid, 200)
            sheet.paste(Image.fromarray(arr, "RGBA"), ((f % cols) * w, (f // cols) * h))
        save(sheet, f"FX/aura_{root}.png")
        lines.append("\t".join(map(str, [f"aura_{root}", w, h, frames, cols, fps, 1, 0, 0])))
    p = os.path.join(DST, "FX", "aura.txt")
    os.makedirs(os.path.dirname(p), exist_ok=True)
    open(p, "w").write("\n".join(lines) + "\n")

if __name__ == "__main__":
    if len(sys.argv) > 3 and sys.argv[3] == "aura":          # chỉ làm lại hào quang theo dáng pixel đang có
        do_aura(from_dst=True); sys.exit(0)
    do_bg(); do_chars(); do_cards(); do_ui(); do_aura()
    n = sum(len(fs) for _, _, fs in os.walk(DST))
    print("xong:", n, "hình →", DST)
