"""Cut white backgrounds from generated character art, trim, and place assets."""
import sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

RAW = Path("Tools/_raw"); OUT = Path("Assets/Resources/Art")
(OUT / "Chars").mkdir(parents=True, exist_ok=True); (OUT / "Bg").mkdir(exist_ok=True); (OUT / "Cards").mkdir(exist_ok=True)

def cutout(src, dst, flip=False, height=760):
    im = Image.open(src).convert("RGB"); a = np.asarray(im).astype(np.int16)
    # background candidates: near white / very light & low saturation
    mx = a.max(2); mn = a.min(2)
    light = (mn > 214) & (mx - mn < 26)
    # keep only light regions connected to the border
    lab, n = ndimage.label(light)
    border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
    bg = np.isin(lab, list(border))
    # enclosed holes (between arms, inside coils): pure white, reasonably large
    pure = (mn > 238) & (mx - mn < 14)
    lab3, n3 = ndimage.label(pure & ~bg)
    if n3:
        sz = ndimage.sum(pure, lab3, range(1, n3 + 1)); bg |= np.isin(lab3, np.where(sz >= 300)[0] + 1)
    # also drop very pale ghost/fog pixels (e.g. afterimages) that touch background with high lightness
    bg = ndimage.binary_opening(np.pad(bg, 2, constant_values=True), iterations=1)[2:-2, 2:-2]
    # drop tiny specks of foreground isolated in the background
    fg = ~bg; lab2, n2 = ndimage.label(fg)
    if n2:
        sizes = ndimage.sum(fg, lab2, range(1, n2 + 1)); keep = np.isin(lab2, np.where(sizes >= 400)[0] + 1); bg = ~keep
    alpha = (~bg).astype(np.float32)
    # feather: distance-based soft edge (1.5px)
    dist = ndimage.distance_transform_edt(alpha)
    alpha = np.clip(dist / 1.6, 0, 1)
    # de-halo: pull edge colours toward darker interior
    rgba = np.dstack([a.astype(np.uint8), (alpha * 255).astype(np.uint8)])
    out = Image.fromarray(rgba, "RGBA")
    bbox = out.getchannel("A").point(lambda v: 255 if v > 8 else 0).getbbox()
    out = out.crop(bbox)
    if flip: out = out.transpose(Image.FLIP_LEFT_RIGHT)
    s = height / out.height
    if s < 1: out = out.resize((round(out.width * s), height), Image.LANCZOS)
    pad = Image.new("RGBA", (out.width + 8, out.height + 8), (0, 0, 0, 0)); pad.paste(out, (4, 4))
    pad.save(dst); return pad.size

for f in sorted(RAW.glob("*.png")):
    n = f.stem
    if n.startswith(("char_", "enemy_", "npc_")):
        print(n, cutout(f, OUT / "Chars" / (n + ".png")))
    elif n.startswith(("bg_", "scene_")):
        im = Image.open(f).convert("RGB"); im = im.resize((1920, round(1920 * im.height / im.width)), Image.LANCZOS)
        im.save(OUT / "Bg" / (n + ".jpg"), quality=90); print(n, im.size)
    elif n.startswith("card_"):
        im = Image.open(f).convert("RGB"); w, h = im.size
        # crop to card window aspect 244:152
        tw = w; th = round(w * 152 / 244)
        if th > h: th = h; tw = round(h * 244 / 152)
        im = im.crop(((w - tw) // 2, (h - th) // 2, (w + tw) // 2, (h + th) // 2)).resize((488, 304), Image.LANCZOS)
        im.save(OUT / "Cards" / (n + ".jpg"), quality=90); print(n, im.size)
