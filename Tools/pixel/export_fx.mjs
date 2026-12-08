#!/usr/bin/env node
// Xuất hiệu ứng pixelfx (MIT, https://github.com/patch-gg/pixelfx) thành sprite sheet cho Unity.
//   node Tools/pixel/export_fx.mjs <thư mục pixelfx đã clone> <Assets/Resources/ArtPixel/FX>
// Mỗi hiệu ứng → <tên>.png (lưới khung hình, pixel gốc, nền trong suốt, đã cắt sát) + một dòng trong index.txt:
//   tên  rộng  cao  số_khung  số_cột  fps  lặp(0/1)  tâm_x  tâm_y      (tâm = gốc toạ độ của hiệu ứng, tính trong khung đã cắt)
import { join } from "node:path";
import { mkdirSync, writeFileSync } from "node:fs";
const [, , REPO, OUT] = process.argv;
const lib = await import(join(REPO, "tools/lib/fxlib.mjs"));

// bảng màu võ hiệp (tối → sáng)
const RED = ["#2a0a0a", "#6b1714", "#b02a22", "#e8584a", "#f7a78c", "#fde6d6", "#ffffff"];
const GOLD = ["#2e1a05", "#6e420e", "#b07a1c", "#e8b84a", "#f7dc8c", "#fff5d6", "#ffffff"];
const PLUM = ["#2e0b1d", "#6e1a40", "#b83a6e", "#ec7fa8", "#f8c3d6", "#fff0f5", "#ffffff"];
const JADE = ["#0c2622", "#1a554a", "#348a74", "#78c4a8", "#c6eadb", "#f1fff9", "#ffffff"];
const DARK = ["#12060a", "#3a0b14", "#701422", "#a82030", "#d85a5a", "#f0b0a8", "#ffe8e0"];
const VIOLET = ["#12081f", "#2c1450", "#562a96", "#8a52d8", "#b88cf5", "#e6d4ff", "#ffffff"];
const SPARK = ["#fff3a6", "#ffe26b", "#ff8a2a", "#f2561d"];

const LIST = [
  // tên trong game        hiệu ứng pixelfx              tuỳ chọn
  ["slash_red", "melee/sword-slash", { palette: RED, sparks: SPARK, radius: 54 }],
  ["slash_gold", "melee/sword-slash", { palette: GOLD, sparks: SPARK, radius: 60 }],
  ["slash_dark", "melee/sword-slash", { palette: DARK, radius: 50 }],
  ["thrust_gold", "melee/thrust", { palette: GOLD }],
  ["thrust_plum", "melee/thrust", { palette: PLUM }],
  ["double_red", "melee/double-slash", { palette: RED }],
  ["flurry_plum", "melee/dagger-flurry", { palette: PLUM, sparks: PLUM.slice(3) }],
  ["cleave_red", "melee/heavy-cleave", { palette: RED }],
  ["spin_red", "melee/spin-slash", { palette: RED, radius: 60 }],
  ["uppercut_red", "melee/uppercut", { palette: RED }],
  ["sweep_red", "melee/spear-sweep", { palette: RED }],
  ["claw_dark", "melee/claw-swipe", { palette: DARK }],
  ["parry", "impacts/parry", { height: 34 }],
  ["block_jade", "impacts/shield-block", { palette: JADE }],
  ["shield_jade", "holy/divine-shield", { palette: JADE, radius: 34 }, { seconds: 1.6 }],
  ["hit", "impacts/hit-spark", { height: 30 }],
  ["crit_gold", "impacts/crit-hit", { palette: GOLD, height: 32 }],
  ["impact", "impacts/impact-frame", { palette: ["#14090a", "#fff4e8"] }],
  ["stun_gold", "status/stunned", { palette: GOLD }],
  ["charge_gold", "arcane/spell-charge", { palette: GOLD }],
  ["bless_gold", "holy/blessing", { palette: GOLD }, { fps: 15 }],
  ["burst_gold", "pickups/collect-burst", { palette: GOLD }],
  ["burst_jade", "pickups/collect-burst", { palette: JADE }],
  ["poof", "spawn/poof", {}],
  ["darkboom", "shadow/dark-explosion", { palette: VIOLET }, { fps: 15 }],
  ["landing", "impacts/heavy-landing", {}],
  ["slam", "impacts/ground-slam", {}, { fps: 15 }],
  ["bleed", "status/bleeding", {}, { fps: 15 }],
  ["poison", "nature/toxic-puddle", {}, { fps: 10 }],
];

mkdirSync(OUT, { recursive: true });
const index = [];
for (const [name, id, options, x = {}] of LIST) {
  const fx = await lib.loadEffect(id);
  const r = lib.renderFrames(fx, { bg: "none", actor: false, fps: x.fps, options });
  let frames = r.frames.map((f) => f.clear);
  if (x.seconds) frames = frames.slice(0, Math.round(x.seconds * r.fps));
  const { w, h } = r;
  // cắt sát phần có hình trên mọi khung
  let x0 = w, y0 = h, x1 = -1, y1 = -1;
  for (const f of frames) for (let y = 0; y < h; y++) for (let xx = 0; xx < w; xx++) if (f[(y * w + xx) * 4 + 3] > 8) { if (xx < x0) x0 = xx; if (xx > x1) x1 = xx; if (y < y0) y0 = y; if (y > y1) y1 = y; }
  if (x1 < 0) { console.log("bỏ (trống):", name); continue; }
  const bw = x1 - x0 + 1, bh = y1 - y0 + 1, n = frames.length;
  let cols = Math.min(n, Math.max(1, Math.floor(2048 / bw)));
  while (Math.ceil(n / cols) * bh > 2048 && cols * bw <= 2048 - bw) cols++;
  const rows = Math.ceil(n / cols);
  if (cols * bw > 2048 || rows * bh > 2048) { console.log("QUÁ LỚN:", name, cols * bw, rows * bh); continue; }
  const img = lib.canvas(cols * bw, rows * bh, [0, 0, 0, 0]);
  frames.forEach((f, i) => {
    const sub = new Uint8ClampedArray(bw * bh * 4);
    for (let y = 0; y < bh; y++) sub.set(f.subarray(((y + y0) * w + x0) * 4, ((y + y0) * w + x0 + bw) * 4), y * bw * 4);
    for (let k = 3; k < sub.length; k += 4) if (sub[k] <= 8) sub[k] = 0;
    img.paste(sub, bw, bh, (i % cols) * bw, Math.floor(i / cols) * bh);
  });
  writeFileSync(join(OUT, name + ".png"), img.png());
  const [ox, oy] = fx.meta.origin;
  index.push([name, bw, bh, n, cols, r.fps, fx.meta.loop ? 1 : 0, ox - x0, oy - y0].join("\t"));
  console.log(name.padEnd(14), `${bw}x${bh}`, n + "f", `sheet ${cols * bw}x${rows * bh}`);
}
writeFileSync(join(OUT, "index.txt"), index.join("\n") + "\n");
