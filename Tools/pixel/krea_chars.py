#!/usr/bin/env python3
"""Đưa sprite sheet nhân vật vẽ bằng Krea vào game (ArtPixel/Chars + Rim).

Mỗi bảng là lưới cột×hàng các tư thế của CÙNG một nhân vật, nền trong suốt (đã thu nhỏ ×1/4 khi tải về).
Mỗi tư thế được: tách theo ô lưới (theo trọng tâm từng mảng, nên ám khí bay rời vẫn đúng ô),
thu nhỏ CÙNG một tỉ lệ cho cả nhân vật (tỉ lệ lấy từ tư thế đứng so với hình pixel cũ),
lượng tử về một bảng màu chung, thêm viền mực 1 ô, rồi đặt vào khung có cùng cỡ với hình cũ:
đáy chân trùng đáy chân cũ, tâm bàn chân trùng tâm bàn chân cũ (nên vị trí trên sân khấu không đổi).
Nếu tư thế mới tràn khung, mọi khung tư thế (_base, _ready…) của nhân vật được nới ra như nhau.

Dùng:  python3 Tools/pixel/krea_chars.py <thư mục ArtPixel> <thư mục ArtPixel cũ> <sheet.png>:<cột>:<hàng>:<tên1,tên2,…> [<sheet2>:…]
  Mọi bảng của CÙNG một nhân vật phải đưa vào một lần (để chung tỉ lệ và chung cỡ khung). Tên "-" = bỏ ô đó; tên có "!" ở cuối = lật ngang ô đó. Tư thế đứng (để lấy tỉ lệ) là tên đầu tiên kết thúc bằng _base, nếu không có thì tên đầu.
"""
import os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

INK = (26, 16, 12)

def comps_by_cell(sheet, cols, rows):
    a = np.asarray(sheet.getchannel("A")) > 0
    h, w = a.shape
    lab, n = ndimage.label(ndimage.binary_dilation(a, iterations=2))
    lab = lab * a
    cells = {}
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is None:
            continue
        m = lab[sl] == i
        if m.sum() < 6:
            continue
        ys, xs = np.nonzero(m)
        cy, cx = ys.mean() + sl[0].start, xs.mean() + sl[1].start
        c = min(cols - 1, int(cx / (w / cols))) + cols * min(rows - 1, int(cy / (h / rows)))
        cells.setdefault(c, []).append(i)
    out = {}
    arr = np.asarray(sheet)
    for c, ids in cells.items():
        m = np.isin(lab, ids)
        ys, xs = np.nonzero(m)
        y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
        crop = arr[y0:y1, x0:x1].copy()
        crop[~m[y0:y1, x0:x1]] = 0
        out[c] = Image.fromarray(crop, "RGBA")
    return out

def bbox(a):
    ys, xs = np.nonzero(a)
    return ys.min(), ys.max() + 1, xs.min(), xs.max() + 1

def feet_x(a):
    y0, y1, x0, x1 = bbox(a)
    band = a[max(y0, y1 - max(2, (y1 - y0) // 8)):y1]
    ys, xs = np.nonzero(band)
    return xs.mean()

def shrink(im, k, pal=None, colors=28):
    """Thu nhỏ theo hệ số k (<1): trung bình có trọng số alpha, alpha nhị phân, lượng tử bảng màu."""
    w, h = im.size
    cw, ch = max(1, round(w * k)), max(1, round(h * k))
    a = np.asarray(im.getchannel("A"), np.float32) / 255
    rgb = np.asarray(im.convert("RGB"), np.float32)
    pm = Image.fromarray(np.uint8(rgb * a[..., None]), "RGB").resize((cw, ch), Image.BOX)
    al = np.asarray(Image.fromarray(np.uint8(a * 255), "L").resize((cw, ch), Image.BOX), np.float32) / 255
    col = np.asarray(pm, np.float32) / np.maximum(al[..., None], 1e-3)
    col = Image.fromarray(np.uint8(np.clip(col, 0, 255)), "RGB")
    q = col.quantize(palette=pal, dither=Image.Dither.NONE) if pal is not None else \
        col.quantize(colors=colors, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE)
    out = q.convert("RGB")
    out.putalpha(Image.fromarray(np.where(al > .45, 255, 0).astype(np.uint8), "L"))
    return out, q

def outline(sm):
    a = np.asarray(sm.getchannel("A")) > 0
    p = np.pad(a, 1)
    edge = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~a
    arr = np.array(sm)
    arr[edge] = (*INK, 255)
    return Image.fromarray(arr, "RGBA")

def main():
    dst, old = sys.argv[1], sys.argv[2]
    pick, names = {}, []
    for spec in sys.argv[3:]:
        sheet_p, cols, rows, nm = spec.rsplit(":", 3)
        nm = nm.split(",")
        cells = comps_by_cell(Image.open(sheet_p).convert("RGBA"), int(cols), int(rows))
        for i, n in enumerate(nm):
            if n == "-" or i not in cells:
                continue
            im = cells[i]
            if n.endswith("!"):                      # tên kết thúc bằng "!" = lật ngang (Krea vẽ nhầm hướng)
                n = n[:-1]; im = im.transpose(Image.FLIP_LEFT_RIGHT)
            pick[n] = im; names.append(n)
    ref = next((n for n in names if n.endswith("_base")), names[0])
    oldref = np.asarray(Image.open(os.path.join(old, "Chars", ref + ".png")).getchannel("A")) > 0
    y0, y1, _, _ = bbox(oldref)
    newref = np.asarray(pick[ref].getchannel("A")) > 0
    k = (y1 - y0) / newref.shape[0] * 0.97          # mới hơi gọn hơn cũ một chút vì có thêm viền mực
    _, pal = shrink(pick[ref], k)
    # thu nhỏ + viền
    small = {n: outline(shrink(im, k, pal)[0]) for n, im in pick.items()}
    # đặt vào khung cũ
    placed, need = {}, {}
    for n, sm in small.items():
        oa = Image.open(os.path.join(old, "Chars", n + ".png"))
        W, H = oa.size
        oal = np.asarray(oa.getchannel("A")) > 0
        _, ob, _, _ = bbox(oal)
        ofx = feet_x(oal)
        na = np.asarray(sm.getchannel("A")) > 0
        nfx = feet_x(na)
        h, w = na.shape
        left = int(round(ofx - nfx)); top = ob - h
        placed[n] = (W, H, left, top)
        need[n] = (max(0, -left), max(0, left + w - W), max(0, -top))
    pose = [n for n in placed if n.count("_") >= 2]
    gx = max([max(need[n][0], need[n][1]) for n in pose] or [0])
    gt = max([need[n][2] for n in pose] or [0])
    os.makedirs(os.path.join(dst, "Chars"), exist_ok=True)
    os.makedirs(os.path.join(dst, "Rim"), exist_ok=True)
    for n, sm in small.items():
        W, H, left, top = placed[n]
        ex, et = (gx, gt) if n in pose else (max(need[n][0], need[n][1]), need[n][2])
        canvas = Image.new("RGBA", (W + 2 * ex, H + et), (0, 0, 0, 0))
        canvas.alpha_composite(sm, (left + ex, top + et))
        canvas.save(os.path.join(dst, "Chars", n + ".png"), optimize=True)
        # viền sáng: vòng 1 ô quanh hình, khung rộng hơn hình đúng như cũ
        orp = os.path.join(old, "Rim", n + ".png")
        if os.path.exists(orp):
            rw, rh = Image.open(orp).size
            px, py = (rw - W) // 2, (rh - H) // 2
            a = np.pad(np.asarray(canvas.getchannel("A")) > 0, ((py, py), (px, px)))
            p = np.pad(a, 1)
            ring = (p[:-2, 1:-1] | p[2:, 1:-1] | p[1:-1, :-2] | p[1:-1, 2:]) & ~a
            arr = np.zeros((*a.shape, 4), np.uint8)
            arr[ring] = (255, 255, 255, 255)
            Image.fromarray(arr, "RGBA").save(os.path.join(dst, "Rim", n + ".png"), optimize=True)
        print(f"{n}: {canvas.size} (cũ {W}x{H}) nới {ex},{et}")

if __name__ == "__main__":
    main()
