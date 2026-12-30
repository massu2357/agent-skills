# density_bands.py: how much of the picture is grain and how much is shape, by size (differences of L*; CIE L*a*b*, D65)
# Use it when adding flowers and stones does not help: is there only more fine grain, and are shapes of middle size missing?
#
#   uv run --no-project --with numpy python scripts/density_bands.py picture.png [picture.png ...]
#
# A 16:9 PNG. It is brought to 1280x720 and only the middle 768x512 is measured, away from the blur at the edges and from the HUD.
#   fine      differences over 2 to 4 dots: tips of grass, faces of stones, roughness
#   middle    8 to 64 dots: groups of flowers, bushes, rocks, paving, shapes of shadows
#   large     128 dots: trees, cliffs, water, sun and shade
#   fine/mid  the higher, the more grain without shape
#   dark      L* at the lowest 5%. Low: crushed to black. High: hazy
# The numbers depend on the framing. Compare before and after at the same place with the same camera. Numbers of another work are a guide, never a pass mark.
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png
from measure_lab import lab


def shrink(a, w, h):
    """shrink by the mean of the area"""
    for axis, n in ((0, h), (1, w)):
        m = a.shape[axis]
        if m == n: continue
        if m < n: raise SystemExit("use a picture of 1280x720 or more")
        e = np.linspace(0, m, n + 1); s = np.concatenate([np.zeros_like(a.take([0], axis)), a.cumsum(axis)], axis)
        i = np.minimum(e.astype(int), m - 1); f = (e - i).reshape((-1, 1, 1) if axis == 0 else (1, -1, 1))
        v = s.take(i, axis) + (s.take(i + 1, axis) - s.take(i, axis)) * f
        a = np.diff(v, axis=axis) * n / m
    return a


def bands(path):
    im = read_png(path)[..., :3].astype(np.float64)
    if abs(im.shape[1] / im.shape[0] - 16 / 9) > .02: raise SystemExit("use a 16:9 picture: " + path)
    L, a, b = lab(shrink(im, 1280, 720)[144:656, 256:1024]); out = []; c = L
    for _ in range(7):
        h, w = c.shape; n = c.reshape(h // 2, 2, w // 2, 2).mean((1, 3))
        out.append(np.sqrt(((c - np.kron(n, np.ones((2, 2)))) ** 2).mean())); c = n
    return np.mean(out[:2]), np.mean(out[2:6]), out[6], np.percentile(L, 5), np.hypot(a, b).mean()


if __name__ == "__main__":
    if len(sys.argv) < 2: raise SystemExit("usage: density_bands.py picture.png [picture.png ...]")
    print(" fine  middle large fine/mid dark chroma  picture")
    for p in sys.argv[1:]:
        f, m, l, d, c = bands(p); print("%5.1f %5.1f %5.1f %6.2f %5.0f %6.0f    %s" % (f, m, l, f / m, d, c, os.path.basename(p)))
