# lit_mask.py: pictures of lights at night. Of a window or a street lamp, only the glass, in a warm colour, at the same size (the rest is transparent)
#
# Why: a round orange glow in front of a window looks pasted on. Let only the glass of the picture itself shine: put this one on a quad of the
# same size at the same place and raise its brightness at night (blend it, do not add it; bloom gives the glow).
#   window: blue dots enclosed by the frame = glass. Orange above, bright yellow below, since the lamp of the room is low. Pale reflections turn cream
#   lamp:   bright yellow dots in the upper 30% = glass of the lamp. A warm near-white
#
# usage (a Python with numpy):
#   python3 -I lit_mask.py window window.png windowLit.png
#   python3 -I lit_mask.py lamp lamp.png lampLit.png
# It prints the number of glass dots. When that is 0 or far too high, the colours are not the expected ones: change the conditions in pick
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png, write_png


def lit_mask(im, pick, top, bot, hi=None):
    h, w = im.shape[:2]; rgb = im[..., :3].astype(float); a = im[..., 3] > 127
    out = np.zeros_like(im); m = pick(rgb) & a
    pad = np.pad(m, 1); m = m & ((sum(np.roll(np.roll(pad, dy, 0), dx, 1) for dy in (-1, 0, 1) for dx in (-1, 0, 1))[1:-1, 1:-1] - 1) > 0)   # drop single dots
    ys = np.where(m.any(axis=1))[0]; y0, y1 = (ys.min(), ys.max()) if len(ys) else (0, h - 1)
    for y, x in zip(*np.where(m)):
        t = (y - y0) / max(1, y1 - y0); c = np.array(top) * (1 - t) + np.array(bot) * t
        if hi is not None and hi(rgb[y, x]): c = np.array((255, 244, 214))
        c = c * (0.94 + 0.06 * ((x * 7 + y * 13) % 5) / 4)   # slight variation by dot
        out[y, x, :3] = np.clip(c, 0, 255).astype(np.uint8); out[y, x, 3] = 255
    return out, int(m.sum())


def glass(c):
    blue = (c[..., 2] > c[..., 0] + 10) & ~(((c[..., 1] - c[..., 0]) > 40) & (c.sum(axis=-1) < 380))   # pale reflections are glass, deep teal is the frame
    h, w = blue.shape; seen = np.zeros_like(blue); st = [(y, x) for y in range(h) for x in (0, w - 1)] + [(y, x) for x in range(w) for y in (0, h - 1)]
    while st:
        y, x = st.pop()
        if y < 0 or x < 0 or y >= h or x >= w or seen[y, x] or not (blue[y, x] or c[y, x].sum() == 0): continue
        seen[y, x] = True; st += [(y + 1, x), (y - 1, x), (y, x + 1), (y, x - 1)]
    return blue & ~seen


def lamp(c):
    return (np.arange(c.shape[0])[:, None] < c.shape[0] * 0.3) & (c[..., 0] > 170) & (c[..., 1] > 140) & (c[..., 0] > c[..., 2] + 30)


if __name__ == "__main__":
    if len(sys.argv) != 4 or sys.argv[1] not in ("window", "lamp"):
        print(__doc__ or "usage: lit_mask.py window|lamp in.png out.png"); sys.exit(1)
    kind, src, dst = sys.argv[1:]
    im = read_png(src)
    if kind == "window": out, n = lit_mask(im, glass, (226, 128, 58), (255, 206, 120), lambda p: p.sum() >= 280)
    else: out, n = lit_mask(im, lamp, (255, 236, 190), (255, 214, 150))
    write_png(dst, out); print("wrote", dst, "dots of glass", n)
