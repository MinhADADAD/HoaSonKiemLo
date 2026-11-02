"""Procedural hand-drawn UI art for Hoa Son Kiem Lo (Slay the Spire style).
Everything is drawn at 4x and downsampled for soft, inked edges."""
import math, random, sys
from pathlib import Path
import numpy as np
from PIL import Image, ImageDraw, ImageFilter, ImageChops

OUT = Path(sys.argv[1] if len(sys.argv) > 1 else "Assets/Resources/Art/UI")
OUT.mkdir(parents=True, exist_ok=True)
S = 4
INK = (28, 26, 23); PAPER = (234, 219, 184); PAPER_D = (205, 186, 146)
RED = (168, 50, 42); JADE = (62, 122, 94); INDIGO = (47, 78, 122); GOLD = (200, 150, 62)
PURPLE = (107, 74, 138); BLOOD = (122, 31, 31); DARK = (43, 40, 34); WOOD = (108, 78, 46)
ORANGE = (206, 112, 46); GREY = (120, 116, 104); WHITE = (246, 240, 226); PINK = (214, 120, 140)

def canvas(w, h):
    return Image.new("RGBA", (w * S, h * S), (0, 0, 0, 0))

def finish(img, name, blur=0):
    w, h = img.size[0] // S, img.size[1] // S
    out = img.resize((w, h), Image.LANCZOS)
    out.save(OUT / (name + ".png"))

class Noise:
    def __init__(self, seed):
        r = random.Random(seed)
        self.p = [(r.uniform(0, 6.28), r.uniform(0.6, 1.4)) for _ in range(4)]
    def __call__(self, t):
        return sum(math.sin(t * (k + 1) * f + ph) / (k + 1) for k, (ph, f) in enumerate(self.p))

def rr_points(x, y, w, h, r, amp=1.6, seed=1, step=6):
    """Wobbly rounded rect polygon (coords in final px, returned *S)."""
    n = Noise(seed); pts = []
    r = min(r, w / 2, h / 2)
    path = []
    def arc(cx, cy, a0, a1):
        for i in range(9):
            a = a0 + (a1 - a0) * i / 8
            path.append((cx + r * math.cos(a), cy + r * math.sin(a)))
    def line(x0, y0, x1, y1):
        L = math.hypot(x1 - x0, y1 - y0); k = max(2, int(L / step))
        for i in range(k):
            path.append((x0 + (x1 - x0) * i / k, y0 + (y1 - y0) * i / k))
    line(x + r, y, x + w - r, y); arc(x + w - r, y + r, -math.pi / 2, 0)
    line(x + w, y + r, x + w, y + h - r); arc(x + w - r, y + h - r, 0, math.pi / 2)
    line(x + w - r, y + h, x + r, y + h); arc(x + r, y + h - r, math.pi / 2, math.pi)
    line(x, y + h - r, x, y + r); arc(x + r, y + r, math.pi, 1.5 * math.pi)
    cx, cy = x + w / 2, y + h / 2
    for i, (px, py) in enumerate(path):
        d = n(i * 0.21) * amp
        dx, dy = px - cx, py - cy; L = math.hypot(dx, dy) or 1
        pts.append(((px + dx / L * d) * S, (py + dy / L * d) * S))
    return pts

def circle_points(cx, cy, r, amp=1.2, seed=3, n=64):
    no = Noise(seed)
    return [((cx + (r + no(i * 0.3) * amp) * math.cos(2 * math.pi * i / n)) * S,
             (cy + (r + no(i * 0.3) * amp) * math.sin(2 * math.pi * i / n)) * S) for i in range(n)]

def poly(img, pts, fill=None, outline=INK, width=5, closed=True):
    d = ImageDraw.Draw(img)
    if fill is not None:
        d.polygon(pts, fill=fill + (255,) if len(fill) == 3 else fill)
    if outline is not None and width > 0:
        p = pts + [pts[0]] if closed else pts
        d.line(p, fill=outline + (255,), width=int(width * S), joint="curve")
        rr = width * S / 2
        for (px, py) in (p[:1] + p[-1:]) if not closed else []:
            d.ellipse((px - rr, py - rr, px + rr, py + rr), fill=outline + (255,))

def path_pts(points):
    return [(x * S, y * S) for x, y in points]

def grain(img, strength=0.10, seed=7, scale=2.0):
    """Paper/gouache texture: multiply RGB by low-frequency + fine noise inside alpha."""
    rng = np.random.default_rng(seed)
    a = np.asarray(img).astype(np.float32)
    h, w = a.shape[:2]
    fine = rng.normal(0, 1, (h // 2 + 1, w // 2 + 1)).astype(np.float32)
    fine = np.asarray(Image.fromarray(((fine * 40) + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BILINEAR)
                      .filter(ImageFilter.GaussianBlur(scale)), dtype=np.float32) / 128 - 1
    low = rng.normal(0, 1, (h // 40 + 2, w // 40 + 2)).astype(np.float32)
    low = np.asarray(Image.fromarray(((low * 40) + 128).clip(0, 255).astype(np.uint8)).resize((w, h), Image.BICUBIC),
                     dtype=np.float32) / 128 - 1
    m = 1 + strength * (0.6 * fine + 0.8 * low)
    a[..., :3] = (a[..., :3] * m[..., None]).clip(0, 255)
    return Image.fromarray(a.astype(np.uint8), "RGBA")

def strokes(img, box, color, n=6, seed=5, alpha=50, width=10):
    """Loose brush highlight strokes clipped to the existing alpha."""
    r = random.Random(seed)
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0)); d = ImageDraw.Draw(layer)
    x0, y0, x1, y1 = box
    for _ in range(n):
        y = r.uniform(y0, y1); xa = r.uniform(x0, (x0 + x1) / 2); xb = r.uniform((x0 + x1) / 2, x1)
        d.line([(xa * S, y * S), (xb * S, (y + r.uniform(-6, 6)) * S)], fill=color + (alpha,), width=int(width * S))
    layer = layer.filter(ImageFilter.GaussianBlur(3 * S))
    mask = img.getchannel("A")
    layer.putalpha(ImageChops.multiply(layer.getchannel("A"), mask))
    return Image.alpha_composite(img, layer)

def soft_shadow(w, h, name, color=(0, 0, 0), alpha=150):
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.ellipse((w * .08, h * .2, w * .92, h * .8), fill=color + (alpha,))
    img.filter(ImageFilter.GaussianBlur(h * .14)).save(OUT / (name + ".png"))

# ---------------------------------------------------------------- panels & buttons
def panel(name, w, h, fill, outline=INK, inner=None, r=22, seed=1, g=0.10, hl=None):
    img = canvas(w, h)
    poly(img, rr_points(6, 6, w - 12, h - 12, r, 1.8, seed), fill, outline, 6)
    img = grain(img, g, seed)
    if hl: img = strokes(img, (12, 12, w - 12, h * .45), hl, 5, seed, 45, 8)
    if inner:
        poly(img, rr_points(16, 16, w - 32, h - 32, r - 8, 1.2, seed + 9), None, inner, 2)
    finish(img, name)

panel("panel_paper", 192, 192, PAPER, inner=PAPER_D, seed=11, hl=WHITE)
panel("panel_dark", 192, 192, DARK, inner=GOLD, seed=12, g=0.18)
panel("panel_wood", 192, 192, WOOD, inner=(160, 118, 66), seed=13, g=0.25, hl=(170, 130, 80))
panel("btn_red", 192, 96, RED, seed=21, r=26, hl=(230, 120, 100))
panel("btn_jade", 192, 96, JADE, seed=22, r=26, hl=(130, 190, 150))
panel("btn_paper", 192, 96, PAPER, seed=23, r=26, hl=WHITE)
panel("btn_dark", 192, 96, (58, 54, 46), seed=24, r=26, hl=(110, 100, 86))
panel("btn_gold", 192, 96, GOLD, seed=25, r=26, hl=(250, 210, 120))

def top_bar():
    w, h = 256, 84
    img = canvas(w, h); d = ImageDraw.Draw(img)
    d.rectangle((0, 0, w * S, (h - 8) * S), fill=(30, 27, 23, 255))
    img = grain(img, 0.2, 31)
    poly(img, path_pts([(0, h - 10), (w * .3, h - 9), (w * .7, h - 11), (w, h - 10)]), None, GOLD, 4, closed=False)
    poly(img, path_pts([(0, h - 5), (w, h - 5)]), None, INK, 4, closed=False)
    finish(img, "top_bar")
top_bar()

def scroll_banner():
    w, h = 480, 120
    img = canvas(w, h)
    poly(img, rr_points(34, 14, w - 68, h - 28, 10, 1.4, 41), PAPER, INK, 5)
    for x in (10, w - 46):
        poly(img, rr_points(x, 6, 36, h - 12, 16, 1.0, 42 + x), PAPER_D, INK, 5)
        poly(img, path_pts([(x + 18, 14), (x + 18, h - 14)]), None, (150, 130, 96), 2, closed=False)
    img = grain(img, 0.12, 43)
    finish(img, "scroll_banner")
scroll_banner()

def tooltip_tail():
    pass

# ---------------------------------------------------------------- bars & orbs
def bar_frame():
    w, h = 320, 44
    img = canvas(w, h)
    poly(img, rr_points(4, 4, w - 8, h - 8, 18, 1.0, 51), (40, 18, 16), INK, 5)
    finish(img, "bar_frame")
    img = canvas(w, h)
    poly(img, rr_points(9, 9, w - 18, h - 18, 13, 0.6, 52), WHITE, None, 0)
    img = strokes(img, (9, 9, w - 9, 18), (255, 255, 255), 3, 53, 90, 5)
    finish(img, "bar_fill")
bar_frame()

def orb(name, size, color, ring, seed):
    img = canvas(size, size); c = size / 2
    poly(img, circle_points(c, c, c - 6, 1.4, seed), color, INK, 7)
    layer = canvas(size, size); d = ImageDraw.Draw(layer)
    d.ellipse(((c - c * .55) * S, (c - c * .75) * S, (c + c * .15) * S, (c - c * .05) * S), fill=(255, 255, 255, 70))
    layer = layer.filter(ImageFilter.GaussianBlur(6 * S))
    img = Image.alpha_composite(img, layer)
    if ring: poly(img, circle_points(c, c, c - 18, 1.0, seed + 1), None, ring, 3)
    img = grain(img, 0.12, seed)
    finish(img, name)
orb("orb_qi", 200, GOLD, (250, 220, 150), 61)
orb("orb_beat", 80, PAPER, None, 62)
orb("orb_heart", 120, RED, (240, 160, 140), 63)
orb("seal_paper", 120, PAPER, PAPER_D, 64)
orb("seal_red", 120, RED, (230, 140, 120), 65)
orb("seal_dark", 120, (50, 46, 40), GOLD, 66)

def diamond(name, color, fill=True):
    img = canvas(40, 40)
    pts = path_pts([(20, 3), (37, 20), (20, 37), (3, 20)])
    poly(img, pts, color if fill else None, INK if fill else (110, 100, 86), 4)
    finish(img, name)
diamond("pip_on", (242, 193, 78)); diamond("pip_off", (128, 116, 92))

# ---------------------------------------------------------------- glyph library
def g_sword(d_img, cx, cy, s, blade=WHITE, angle=-45, hilt=GOLD, width=5):
    a = math.radians(angle); ux, uy = math.cos(a), math.sin(a); px, py = -uy, ux
    tip = (cx + ux * s * .55, cy + uy * s * .55); base = (cx - ux * s * .25, cy - uy * s * .25)
    bw = s * .07
    blade_pts = [(base[0] + px * bw, base[1] + py * bw), (tip[0] - ux * bw * 2 + px * bw * .6, tip[1] - uy * bw * 2 + py * bw * .6),
                 tip, (tip[0] - ux * bw * 2 - px * bw * .6, tip[1] - uy * bw * 2 - py * bw * .6), (base[0] - px * bw, base[1] - py * bw)]
    poly(d_img, path_pts(blade_pts), blade, INK, width)
    g = s * .2
    poly(d_img, path_pts([(base[0] + px * g, base[1] + py * g), (base[0] - px * g, base[1] - py * g)]), None, INK, width + 4, closed=False)
    poly(d_img, path_pts([(base[0] + px * g, base[1] + py * g), (base[0] - px * g, base[1] - py * g)]), None, hilt, width, closed=False)
    end = (base[0] - ux * s * .25, base[1] - uy * s * .25)
    poly(d_img, path_pts([base, end]), None, INK, width + 4, closed=False)
    poly(d_img, path_pts([base, end]), None, (120, 60, 40), width, closed=False)

def g_drop(img, cx, cy, s, color):
    pts = []
    for i in range(40):
        t = 2 * math.pi * i / 40
        x = math.sin(t) * (1 - math.cos(t)) * .5; y = -math.cos(t)
        pts.append((cx + x * s * .55, cy + y * s * .5 + s * .05))
    poly(img, path_pts(pts), color, INK, 5)
    d = ImageDraw.Draw(img); d.ellipse(((cx - s * .2) * S, (cy) * S, (cx - s * .05) * S, (cy + s * .2) * S), fill=(255, 255, 255, 110))

def g_shield(img, cx, cy, s, color):
    pts = [(cx - s * .4, cy - s * .38), (cx, cy - s * .48), (cx + s * .4, cy - s * .38), (cx + s * .36, cy + s * .05),
           (cx, cy + s * .48), (cx - s * .36, cy + s * .05)]
    poly(img, path_pts(pts), color, INK, 5)
    poly(img, path_pts([(cx, cy - s * .36), (cx, cy + s * .34)]), None, (255, 255, 255), 3, closed=False)

def g_swirl(img, cx, cy, s, color, turns=1.6):
    pts = [(cx + math.cos(t) * s * .45 * (t / (turns * 6.28)), cy + math.sin(t) * s * .45 * (t / (turns * 6.28))) for t in np.linspace(0.3, turns * 6.28, 50)]
    poly(img, path_pts(pts), None, INK, 9, closed=False); poly(img, path_pts(pts), None, color, 5, closed=False)

def g_flame(img, cx, cy, s, color, inner=(250, 210, 120)):
    def fl(sc, c):
        pts = [(cx, cy - s * .5 * sc), (cx + s * .22 * sc, cy - s * .12 * sc), (cx + s * .32 * sc, cy + s * .18 * sc),
               (cx + s * .15 * sc, cy + s * .42 * sc), (cx - s * .15 * sc, cy + s * .42 * sc), (cx - s * .32 * sc, cy + s * .18 * sc),
               (cx - s * .12 * sc, cy - s * .05 * sc), (cx - s * .05 * sc, cy - s * .25 * sc)]
        poly(img, path_pts(pts), c, INK, 5 if sc == 1 else 0)
    fl(1, color); fl(.55, inner)

def g_skull(img, cx, cy, s, color=WHITE):
    poly(img, circle_points(cx, cy - s * .08, s * .34, .8, 91), color, INK, 5)
    poly(img, rr_points(cx - s * .2, cy + s * .14, s * .4, s * .24, 6, .6, 92), color, INK, 5)
    d = ImageDraw.Draw(img)
    for ex in (-.13, .13):
        d.ellipse(((cx + ex * s - s * .08) * S, (cy - s * .14) * S, (cx + ex * s + s * .08) * S, (cy + s * .02) * S), fill=INK + (255,))

def g_rings(img, cx, cy, s, color):
    for k, r in enumerate((.18, .32, .46)):
        poly(img, circle_points(cx, cy, s * r, .8, 95 + k), None, INK, 8); poly(img, circle_points(cx, cy, s * r, .8, 95 + k), None, color, 4)

def g_flower(img, cx, cy, s, color):
    for i in range(5):
        a = -math.pi / 2 + i * 2 * math.pi / 5
        poly(img, circle_points(cx + math.cos(a) * s * .22, cy + math.sin(a) * s * .22, s * .17, .5, 100 + i), color, INK, 4)
    poly(img, circle_points(cx, cy, s * .1, .3, 106), (250, 220, 120), INK, 3)

def g_feather(img, cx, cy, s, color):
    pts = [(cx - s * .3, cy + s * .42), (cx - s * .1, cy - s * .05), (cx + s * .3, cy - s * .45), (cx + s * .12, cy + s * .05)]
    poly(img, path_pts(pts), color, INK, 5)
    poly(img, path_pts([(cx - s * .34, cy + s * .48), (cx + s * .25, cy - s * .38)]), None, INK, 3, closed=False)

def g_crack(img, cx, cy, s, color):
    pts = [(cx - s * .1, cy - s * .45), (cx + s * .08, cy - s * .12), (cx - s * .12, cy + s * .05), (cx + s * .1, cy + s * .45)]
    poly(img, path_pts(pts), None, INK, 10, closed=False); poly(img, path_pts(pts), None, color, 5, closed=False)

def g_coin(img, cx, cy, s):
    poly(img, circle_points(cx, cy, s * .42, .8, 111), GOLD, INK, 5)
    poly(img, rr_points(cx - s * .1, cy - s * .1, s * .2, s * .2, 1, .3, 112), INK, INK, 1)

def g_page(img, cx, cy, s):
    pts = [(cx - s * .32, cy - s * .42), (cx + s * .18, cy - s * .42), (cx + s * .34, cy - s * .26), (cx + s * .34, cy + s * .42), (cx - s * .32, cy + s * .42)]
    poly(img, path_pts(pts), PAPER, INK, 5)
    for k in range(3):
        poly(img, path_pts([(cx - s * .2, cy - s * .12 + k * s * .16), (cx + s * .22, cy - s * .12 + k * s * .16)]), None, (120, 100, 70), 3, closed=False)

def g_heart(img, cx, cy, s, color=RED):
    pts = []
    for i in range(48):
        t = 2 * math.pi * i / 48
        x = 16 * math.sin(t) ** 3; y = -(13 * math.cos(t) - 5 * math.cos(2 * t) - 2 * math.cos(3 * t) - math.cos(4 * t))
        pts.append((cx + x * s / 38, cy + y * s / 38))
    poly(img, path_pts(pts), color, INK, 5)

def g_bottle(img, cx, cy, s, color):
    poly(img, rr_points(cx - s * .1, cy - s * .46, s * .2, s * .18, 3, .3, 121), (150, 110, 70), INK, 4)
    pts = [(cx - s * .1, cy - s * .3), (cx + s * .1, cy - s * .3), (cx + s * .1, cy - s * .16), (cx + s * .34, cy + s * .1),
           (cx + s * .3, cy + s * .42), (cx - s * .3, cy + s * .42), (cx - s * .34, cy + s * .1), (cx - s * .1, cy - s * .16)]
    poly(img, path_pts(pts), color, INK, 5)
    d = ImageDraw.Draw(img); d.ellipse(((cx - s * .22) * S, (cy) * S, (cx - s * .08) * S, (cy + s * .22) * S), fill=(255, 255, 255, 90))

def g_mask(img, cx, cy, s, color):
    pts = [(cx - s * .38, cy - s * .4), (cx - s * .2, cy - s * .22), (cx + s * .2, cy - s * .22), (cx + s * .38, cy - s * .4),
           (cx + s * .34, cy + s * .12), (cx, cy + s * .46), (cx - s * .34, cy + s * .12)]
    poly(img, path_pts(pts), color, INK, 5)
    d = ImageDraw.Draw(img)
    for ex in (-.15, .15):
        d.polygon(path_pts([(cx + ex * s - s * .1, cy - s * .05), (cx + ex * s + s * .1, cy - s * .05), (cx + ex * s, cy + s * .06)]), fill=INK + (255,))

def g_question(img, cx, cy, s, color=INK):
    pts = [(cx - s * .2, cy - s * .2), (cx - s * .12, cy - s * .36), (cx + s * .08, cy - s * .4), (cx + s * .22, cy - s * .28),
           (cx + s * .2, cy - s * .1), (cx, cy + s * .04), (cx, cy + s * .18)]
    poly(img, path_pts(pts), None, color, 9, closed=False)
    d = ImageDraw.Draw(img); d.ellipse(((cx - s * .07) * S, (cy + s * .28) * S, (cx + s * .07) * S, (cy + s * .42) * S), fill=color + (255,))

def g_pouch(img, cx, cy, s, color=(150, 104, 60)):
    pts = [(cx - s * .16, cy - s * .3), (cx + s * .16, cy - s * .3), (cx + s * .4, cy + s * .2), (cx + s * .25, cy + s * .42),
           (cx - s * .25, cy + s * .42), (cx - s * .4, cy + s * .2)]
    poly(img, path_pts(pts), color, INK, 5)
    poly(img, path_pts([(cx - s * .2, cy - s * .24), (cx + s * .2, cy - s * .24)]), None, RED, 5, closed=False)
    g_coin(img, cx, cy + s * .1, s * .35)

def g_book(img, cx, cy, s, color=INDIGO):
    poly(img, rr_points(cx - s * .36, cy - s * .42, s * .72, s * .84, 4, .5, 131), color, INK, 5)
    poly(img, rr_points(cx - s * .2, cy - s * .3, s * .4, s * .22, 2, .3, 132), PAPER, INK, 3)
    poly(img, path_pts([(cx - s * .28, cy - s * .42), (cx - s * .28, cy + s * .42)]), None, (240, 220, 160), 3, closed=False)

def g_map(img, cx, cy, s):
    pts = [(cx - s * .42, cy - s * .32), (cx - s * .14, cy - s * .4), (cx + s * .14, cy - s * .32), (cx + s * .42, cy - s * .4),
           (cx + s * .42, cy + s * .32), (cx + s * .14, cy + s * .4), (cx - s * .14, cy + s * .32), (cx - s * .42, cy + s * .4)]
    poly(img, path_pts(pts), PAPER, INK, 5)
    poly(img, path_pts([(cx - s * .25, cy + s * .2), (cx, cy - s * .05), (cx + s * .25, cy + s * .1)]), None, RED, 4, closed=False)

def g_deck(img, cx, cy, s):
    for k, c in enumerate(((150, 140, 120), PAPER)):
        o = (1 - k) * s * .12
        poly(img, rr_points(cx - s * .26 + o, cy - s * .38 - o, s * .52, s * .76, 5, .5, 141 + k), c, INK, 4)

def g_gear(img, cx, cy, s):
    pts = []
    for i in range(32):
        a = 2 * math.pi * i / 32; r = s * (.44 if (i // 2) % 2 == 0 else .32)
        pts.append((cx + math.cos(a) * r, cy + math.sin(a) * r))
    poly(img, path_pts(pts), (180, 170, 150), INK, 4)
    poly(img, circle_points(cx, cy, s * .13, .3, 151), DARK, INK, 3)

def g_speaker(img, cx, cy, s, on=True):
    pts = [(cx - s * .38, cy - s * .14), (cx - s * .2, cy - s * .14), (cx + s * .05, cy - s * .38), (cx + s * .05, cy + s * .38),
           (cx - s * .2, cy + s * .14), (cx - s * .38, cy + s * .14)]
    poly(img, path_pts(pts), PAPER, INK, 4)
    if on:
        for r in (.2, .34):
            arc = [(cx + s * .1 + math.cos(t) * s * r, cy + math.sin(t) * s * r) for t in np.linspace(-.9, .9, 12)]
            poly(img, path_pts(arc), None, PAPER, 4, closed=False)
    else:
        poly(img, path_pts([(cx + s * .15, cy - s * .15), (cx + s * .42, cy + s * .15)]), None, RED, 5, closed=False)
        poly(img, path_pts([(cx + s * .42, cy - s * .15), (cx + s * .15, cy + s * .15)]), None, RED, 5, closed=False)

def g_bag(img, cx, cy, s):
    poly(img, rr_points(cx - s * .38, cy - s * .2, s * .76, s * .6, 8, .6, 161), WOOD, INK, 5)
    poly(img, rr_points(cx - s * .16, cy - s * .42, s * .32, s * .26, 6, .4, 162), None, INK, 5)
    poly(img, rr_points(cx - s * .1, cy - s * .02, s * .2, s * .14, 2, .3, 163), GOLD, INK, 3)

def g_check(img, cx, cy, s):
    pts = [(cx - s * .28, cy), (cx - s * .06, cy + s * .24), (cx + s * .32, cy - s * .26)]
    poly(img, path_pts(pts), None, WHITE, 8, closed=False)

def icon(name, size, draw, seal=None, seal_color=None, seed=0):
    img = canvas(size, size)
    if seal:
        poly(img, circle_points(size / 2, size / 2, size / 2 - 5, 1.2, 170 + seed), seal_color, INK, 5)
        img = grain(img, 0.12, 170 + seed)
    draw(img, size / 2, size / 2, size * (0.7 if seal else 0.92))
    finish(img, name)

# intents (on seals)
icon("intent_attack", 112, lambda i, x, y, s: g_sword(i, x, y, s, WHITE, -45), True, RED, 1)
icon("intent_bleed", 112, lambda i, x, y, s: (g_sword(i, x - s * .08, y, s * .9, WHITE, -45), g_drop(i, x + s * .22, y + s * .18, s * .4, BLOOD)), True, RED, 2)
icon("intent_poison", 112, lambda i, x, y, s: g_drop(i, x, y, s, (150, 200, 90)), True, PURPLE, 3)
icon("intent_guard", 112, lambda i, x, y, s: g_shield(i, x, y, s, (110, 150, 200)), True, INDIGO, 4)
icon("intent_evade", 112, lambda i, x, y, s: g_swirl(i, x, y, s, WHITE), True, JADE, 5)
icon("intent_area", 112, lambda i, x, y, s: g_rings(i, x, y, s, (250, 200, 120)), True, ORANGE, 6)
icon("intent_counter", 112, lambda i, x, y, s: (g_sword(i, x, y, s * .9, WHITE, -45), g_sword(i, x, y, s * .9, WHITE, -135)), True, GOLD, 7)
icon("intent_overload", 112, lambda i, x, y, s: g_flame(i, x, y, s, (230, 90, 50)), True, BLOOD, 8)
icon("intent_final", 112, lambda i, x, y, s: g_skull(i, x, y, s), True, (40, 30, 40), 9)
icon("intent_recover", 112, lambda i, x, y, s: g_swirl(i, x, y, s * .8, (200, 200, 190), 1.2), True, GREY, 10)
icon("intent_unknown", 112, lambda i, x, y, s: g_question(i, x, y, s, WHITE), True, GREY, 11)
# statuses (bare glyphs)
icon("st_block", 64, lambda i, x, y, s: g_shield(i, x, y, s, (90, 130, 190)))
icon("st_dodge", 64, lambda i, x, y, s: g_feather(i, x, y, s, (160, 210, 180)))
icon("st_poison", 64, lambda i, x, y, s: g_drop(i, x, y, s, (150, 200, 90)))
icon("st_bleed", 64, lambda i, x, y, s: g_drop(i, x, y, s, (200, 40, 40)))
icon("st_flower", 64, lambda i, x, y, s: g_flower(i, x, y, s, PINK))
icon("st_reverse", 64, lambda i, x, y, s: g_swirl(i, x, y, s, ORANGE))
icon("st_injury", 64, lambda i, x, y, s: g_crack(i, x, y, s, (230, 80, 60)))
icon("st_counter", 64, lambda i, x, y, s: (g_sword(i, x, y, s * .9, WHITE, -45), g_sword(i, x, y, s * .9, WHITE, -135)))
icon("st_buff", 64, lambda i, x, y, s: g_flame(i, x, y, s, GOLD))
icon("st_hidden", 64, lambda i, x, y, s: g_swirl(i, x, y, s, (180, 180, 220)))
# currency + hud
icon("ic_heart", 64, lambda i, x, y, s: g_heart(i, x, y, s))
icon("ic_coin", 64, lambda i, x, y, s: g_coin(i, x, y, s))
icon("ic_page", 64, lambda i, x, y, s: g_page(i, x, y, s))
icon("ic_map", 64, lambda i, x, y, s: g_map(i, x, y, s))
icon("ic_deck", 64, lambda i, x, y, s: g_deck(i, x, y, s))
icon("ic_book", 64, lambda i, x, y, s: g_book(i, x, y, s))
icon("ic_help", 64, lambda i, x, y, s: g_question(i, x, y, s, PAPER))
icon("ic_gear", 64, lambda i, x, y, s: g_gear(i, x, y, s))
icon("ic_sound_on", 64, lambda i, x, y, s: g_speaker(i, x, y, s, True))
icon("ic_sound_off", 64, lambda i, x, y, s: g_speaker(i, x, y, s, False))
icon("ic_bag", 64, lambda i, x, y, s: g_bag(i, x, y, s))
for k, c in enumerate((RED, GOLD, JADE, PURPLE)):
    icon("potion_%d" % k, 64, lambda i, x, y, s, c=c: g_bottle(i, x, y, s, c))
# map nodes (paper seals)
icon("map_combat", 112, lambda i, x, y, s: (g_sword(i, x, y, s * .9, WHITE, -45), g_sword(i, x, y, s * .9, WHITE, -135)), True, PAPER, 21)
icon("map_elite", 112, lambda i, x, y, s: g_mask(i, x, y, s, RED), True, PAPER, 22)
icon("map_event", 112, lambda i, x, y, s: g_question(i, x, y, s), True, PAPER, 23)
icon("map_shop", 112, lambda i, x, y, s: g_pouch(i, x, y, s), True, PAPER, 24)
icon("map_rest", 112, lambda i, x, y, s: g_flame(i, x, y, s, ORANGE), True, PAPER, 25)
icon("map_mentor", 112, lambda i, x, y, s: g_book(i, x, y, s), True, PAPER, 26)
icon("map_boss", 180, lambda i, x, y, s: (g_sword(i, x, y + s * .05, s * .9, WHITE, -45), g_sword(i, x, y + s * .05, s * .9, WHITE, -135), g_skull(i, x, y - s * .05, s * .55)), True, RED, 27)
icon("stamp_check", 64, lambda i, x, y, s: g_check(i, x, y, s), True, RED, 28)

# ---------------------------------------------------------------- items (13)
ITEMS = {
    "sword": lambda i, x, y, s: g_sword(i, x, y, s * 1.1, WHITE, -60, GOLD),
    "light": lambda i, x, y, s: g_sword(i, x, y, s * 1.1, (220, 240, 245), -60, JADE, 4),
    "heavy": lambda i, x, y, s: g_sword(i, x, y, s * 1.15, (170, 170, 170), -60, (90, 90, 90), 7),
    "plum": lambda i, x, y, s: (g_sword(i, x, y, s * 1.1, WHITE, -60, PINK), g_flower(i, x + s * .22, y + s * .25, s * .35, PINK)),
    "quiet": lambda i, x, y, s: g_sword(i, x, y, s * 1.1, (200, 210, 235), -60, INDIGO),
    "tassel": lambda i, x, y, s: (g_drop(i, x, y + s * .1, s * .6, JADE), poly(i, path_pts([(x, y - s * .45), (x, y - s * .15)]), None, RED, 6, False)),
    "maitassel": lambda i, x, y, s: (g_drop(i, x, y + s * .1, s * .6, PINK), poly(i, path_pts([(x, y - s * .45), (x, y - s * .15)]), None, RED, 6, False)),
    "jade": lambda i, x, y, s: (poly(i, circle_points(x, y, s * .36, .6, 181), (110, 180, 140), INK, 6), poly(i, circle_points(x, y, s * .12, .3, 182), PAPER, INK, 4)),
    "mirror": lambda i, x, y, s: (poly(i, circle_points(x, y, s * .4, .6, 183), (190, 140, 70), INK, 6), poly(i, circle_points(x, y, s * .26, .4, 184), (230, 225, 210), INK, 3)),
    "book": lambda i, x, y, s: g_book(i, x, y, s * .95),
    "pouch": lambda i, x, y, s: g_pouch(i, x, y, s * .95),
    "belt": lambda i, x, y, s: (poly(i, rr_points(x - s * .45, y - s * .12, s * .9, s * .24, 6, .5, 185), RED, INK, 5), poly(i, rr_points(x - s * .1, y - s * .16, s * .2, s * .32, 3, .3, 186), GOLD, INK, 4)),
    "guard": lambda i, x, y, s: (poly(i, rr_points(x - s * .24, y - s * .4, s * .48, s * .8, 12, .6, 187), (110, 120, 140), INK, 5), poly(i, path_pts([(x - s * .2, y - s * .1), (x + s * .2, y - s * .1)]), None, GOLD, 4, False), poly(i, path_pts([(x - s * .2, y + s * .12), (x + s * .2, y + s * .12)]), None, GOLD, 4, False)),
}
for k, f in ITEMS.items():
    icon("item_" + k, 128, f)

# ---------------------------------------------------------------- cards
GROUPS = {"kiem": RED, "bo": JADE, "thu": INDIGO, "khi": GOLD}
WIN = (28, 70, 244, 152)  # art window x, y, w, h
def card_frame(name, color, seed):
    w, h = 300, 420
    img = canvas(w, h)
    poly(img, rr_points(6, 6, w - 12, h - 12, 22, 1.4, seed), color, INK, 7)
    img = grain(img, 0.14, seed)
    img = strokes(img, (14, 14, w - 14, 120), (255, 255, 255), 4, seed, 40, 10)
    # title ribbon
    poly(img, rr_points(22, 18, w - 44, 44, 8, 1.0, seed + 1), (32, 29, 25), INK, 3)
    # type ribbon
    poly(img, rr_points(44, 228, w - 88, 28, 6, .8, seed + 2), (32, 29, 25), INK, 3)
    # description parchment
    desc = canvas(w, h)
    poly(desc, rr_points(24, 262, w - 48, 136, 10, 1.0, seed + 3), PAPER, INK, 5)
    desc = grain(desc, 0.10, seed + 4)
    img = Image.alpha_composite(img, desc)
    # art window: ink border, then punch hole
    x, y, ww, hh = WIN
    poly(img, rr_points(x - 3, y - 3, ww + 6, hh + 6, 6, .8, seed + 5), (32, 29, 25), INK, 6)
    a = np.asarray(img).copy()
    a[(y + 2) * S:(y + hh - 2) * S, (x + 2) * S:(x + ww - 2) * S, 3] = 0
    img = Image.fromarray(a, "RGBA")
    finish(img, name)
for k, (g, c) in enumerate(GROUPS.items()):
    card_frame("card_frame_" + g, c, 200 + k * 10)

def card_glow():
    w, h = 360, 480
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    d.rounded_rectangle((24, 24, w - 24, h - 24), 30, fill=(255, 210, 90, 255))
    img.filter(ImageFilter.GaussianBlur(14)).save(OUT / "card_glow.png")
card_glow()

def card_back():
    w, h = 300, 420
    img = canvas(w, h)
    poly(img, rr_points(6, 6, w - 12, h - 12, 22, 1.4, 251), (60, 44, 34), INK, 7)
    img = grain(img, 0.2, 252)
    poly(img, rr_points(26, 26, w - 52, h - 52, 14, 1.0, 253), None, GOLD, 3)
    g_flower(img, w / 2, h / 2, 120, (200, 90, 80))
    finish(img, "card_back")
card_back()

# ---------------------------------------------------------------- fx / misc
def slash():
    w, h = 512, 256
    img = Image.new("RGBA", (w, h), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    for k in range(18):
        t = k / 17
        r = 300 - t * 40
        d.arc((w / 2 - r, h - r * .6 + 40, w / 2 + r, h + r * .6 + 40), 200, 340, fill=(255, 255, 255, int(255 * (1 - t) ** 1.5)), width=int(28 * (1 - t) + 2))
    img.filter(ImageFilter.GaussianBlur(2)).save(OUT / "fx_slash.png")
slash()

def burst():
    w = 256
    img = Image.new("RGBA", (w, w), (0, 0, 0, 0)); d = ImageDraw.Draw(img)
    r = random.Random(3)
    for i in range(14):
        a = 2 * math.pi * i / 14 + r.uniform(-.1, .1); L = r.uniform(70, 120)
        d.polygon([(w / 2 + math.cos(a - .08) * 20, w / 2 + math.sin(a - .08) * 20), (w / 2 + math.cos(a) * L, w / 2 + math.sin(a) * L),
                   (w / 2 + math.cos(a + .08) * 20, w / 2 + math.sin(a + .08) * 20)], fill=(255, 240, 200, 230))
    d.ellipse((w / 2 - 34, w / 2 - 34, w / 2 + 34, w / 2 + 34), fill=(255, 255, 240, 255))
    img.filter(ImageFilter.GaussianBlur(2)).save(OUT / "fx_burst.png")
burst()

soft_shadow(256, 64, "shadow")

def vignette():
    w, h = 480, 270
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.sqrt(((xx - w / 2) / (w / 2)) ** 2 + ((yy - h / 2) / (h / 2)) ** 2)
    a = (np.clip((d - 0.55) / 0.6, 0, 1) ** 1.6 * 210).astype(np.uint8)
    img = np.zeros((h, w, 4), np.uint8); img[..., 3] = a; img[..., :3] = (12, 10, 8)
    Image.fromarray(img, "RGBA").save(OUT / "vignette.png")
vignette()

def dot():
    img = canvas(20, 20); poly(img, circle_points(10, 10, 5, .6, 301), INK, None, 0); finish(img, "dot")
dot()

def map_scroll():
    w, h = 900, 1040
    img = canvas(w, h)
    poly(img, rr_points(40, 40, w - 80, h - 80, 12, 2.2, 311), PAPER, INK, 6)
    img = grain(img, 0.16, 312, 3)
    img = strokes(img, (60, 60, w - 60, h - 60), PAPER_D, 14, 313, 60, 26)
    for y in (12, h - 58):
        poly(img, rr_points(10, y, w - 20, 46, 22, 1.2, 314 + y), WOOD, INK, 6)
        poly(img, path_pts([(30, y + 16), (w - 30, y + 16)]), None, (160, 120, 70), 3, closed=False)
        for x in (4, w - 40):
            poly(img, circle_points(x + 18, y + 23, 26, .8, 316 + x), (80, 56, 32), INK, 6)
    finish(img, "map_scroll")
map_scroll()

def target_arrow():
    img = canvas(64, 64)
    poly(img, path_pts([(8, 12), (32, 52), (56, 12), (32, 26)]), RED, INK, 4)
    finish(img, "target_arrow")
target_arrow()

def inv_cell(name, fill, seed):
    img = canvas(96, 96)
    poly(img, rr_points(6, 6, 84, 84, 10, 1.0, seed), fill, INK, 4)
    img = grain(img, 0.14, seed)
    finish(img, name)
inv_cell("inv_cell", (190, 168, 124), 321)
inv_cell("inv_locked", (90, 82, 70), 322)
print("ok", len(list(OUT.glob("*.png"))))
