#!/usr/bin/env python3
"""Tranh lá bài vẽ bằng Krea → ArtPixel/Cards (64×40 ô, nền đầy).
Bảng là lưới đều cột×hàng các tranh chữ nhật sát nhau; cắt theo ô đều, bỏ mép 3%, cắt giữa về tỉ lệ 64:40, thu nhỏ BOX, lượng tử 28 màu.
Dùng:  python3 Tools/pixel/krea_cards.py <thư mục ArtPixel> <sheet.png>:<cột>:<hàng>:<mã1,mã2,…> [...]   (mã "-" = bỏ ô)"""
import os, sys
from PIL import Image, ImageEnhance
W, H = 64, 40
def main():
    dst = sys.argv[1]
    os.makedirs(os.path.join(dst, "Cards"), exist_ok=True)
    for spec in sys.argv[2:]:
        p, cols, rows, nm = spec.rsplit(":", 3)
        cols, rows = int(cols), int(rows)
        sh = Image.open(p).convert("RGBA")
        bg = Image.new("RGBA", sh.size, (240, 228, 205, 255)); bg.alpha_composite(sh); sh = bg.convert("RGB")
        cw, ch = sh.width / cols, sh.height / rows
        for i, n in enumerate(nm.split(",")):
            if n == "-":
                continue
            x0, y0 = (i % cols) * cw, (i // cols) * ch
            m = 0.03
            box = [x0 + cw * m, y0 + ch * m, x0 + cw * (1 - m), y0 + ch * (1 - m)]
            bw, bh = box[2] - box[0], box[3] - box[1]
            if bw / bh > W / H:      # quá rộng → cắt hai bên
                d = (bw - bh * W / H) / 2; box[0] += d; box[2] -= d
            else:                    # quá cao → cắt trên dưới (bớt dưới nhiều hơn, giữ đầu)
                d = bh - bw * H / W; box[1] += d * .3; box[3] -= d * .7
            im = sh.crop(tuple(int(round(v)) for v in box)).resize((W, H), Image.BOX)
            im = ImageEnhance.Contrast(im).enhance(1.05)
            im = im.quantize(colors=28, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
            im.save(os.path.join(dst, "Cards", f"card_{n}.png"), optimize=True)
            print(n)
if __name__ == "__main__":
    main()
