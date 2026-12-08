#!/usr/bin/env python3
"""Đưa bảng icon vẽ bằng Krea vào game (ArtPixel/UI).

Bảng là lưới cột×hàng các icon riêng, nền trong suốt (đã thu nhỏ ×1/4 khi tải về).
Mỗi icon: tách theo ô lưới, thu nhỏ để vừa khung pixel gốc (cỡ hình gốc / khối, khối = 4),
giữ tỉ lệ, đặt giữa khung, lượng tử bảng màu, viền mực 1 ô, rồi phóng lại đúng cỡ hình gốc bằng nearest
(hình giao diện phải giữ nguyên cỡ vì 9-slice và bố cục tính theo điểm ảnh).

Dùng:  python3 Tools/pixel/krea_icons.py <thư mục Art gốc> <thư mục ArtPixel> <sheet.png>:<cột>:<hàng>:<tên1,tên2,…> [...]
  tên "-" = bỏ ô; "tên@0.8" = icon chiếm 80% khung (mặc định 88%).
"""
import os, sys
import numpy as np
from PIL import Image
sys.path.insert(0, os.path.dirname(__file__))
from krea_chars import comps_by_cell, shrink, outline

def main():
    src, dst = sys.argv[1], sys.argv[2]
    os.makedirs(os.path.join(dst, "UI"), exist_ok=True)
    for spec in sys.argv[3:]:
        sheet_p, cols, rows, nm = spec.rsplit(":", 3)
        cells = comps_by_cell(Image.open(sheet_p).convert("RGBA"), int(cols), int(rows))
        for i, n in enumerate(nm.split(",")):
            if n == "-" or i not in cells:
                continue
            fill = 0.88
            if "@" in n:
                n, f = n.split("@"); fill = float(f)
            ow, oh = Image.open(os.path.join(src, "UI", n + ".png")).size
            block = 2 if min(ow, oh) < 100 else 4
            tw, th = ow // block, oh // block
            im = cells[i]
            k = min((tw - 2) * fill / im.width, (th - 2) * fill / im.height)
            sm, _ = shrink(im, k, colors=24)
            sm = outline(sm)
            canvas = Image.new("RGBA", (tw, th), (0, 0, 0, 0))
            canvas.alpha_composite(sm, ((tw - sm.width) // 2, (th - sm.height) // 2))
            canvas.resize((ow, oh), Image.NEAREST).save(os.path.join(dst, "UI", n + ".png"), optimize=True)
            print(n, (ow, oh), "→", (tw, th), sm.size)

if __name__ == "__main__":
    main()
