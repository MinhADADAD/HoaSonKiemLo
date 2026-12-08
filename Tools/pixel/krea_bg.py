#!/usr/bin/env python3
"""Nền vẽ bằng Krea → ArtPixel/Bg/<tên>.png ở 320×180 (game phóng ×6, lọc Point).
Dùng:  python3 Tools/pixel/krea_bg.py <thư mục ArtPixel> <ảnh.png>:<tên> [...]"""
import os, sys
from PIL import Image
for spec in sys.argv[2:]:
    p, n = spec.rsplit(":", 1)
    im = Image.open(p).convert("RGB")
    w, h = im.size
    if w / h > 16 / 9:
        d = int((w - h * 16 / 9) / 2); im = im.crop((d, 0, w - d, h))
    else:
        d = int(h - w * 9 / 16); im = im.crop((0, d // 2, w, h - (d - d // 2)))
    sm = im.resize((320, 180), Image.BOX).quantize(colors=64, method=Image.Quantize.MEDIANCUT, dither=Image.Dither.NONE).convert("RGB")
    os.makedirs(os.path.join(sys.argv[1], "Bg"), exist_ok=True)
    sm.save(os.path.join(sys.argv[1], "Bg", n + ".png"), optimize=True)
    print(n, sm.size)
