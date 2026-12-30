# colour_split.py: is the picture stained with one colour, and are the shadows blue? (CIE L*a*b*, D65)
#
#   uv run --no-project --with numpy python scripts/colour_split.py picture.png [picture.png ...]
#
#   warm        share of pixels with b* above 10 (yellow, orange, red, yellow-green)
#   cool        share with b* below -5 or a* below -12 (blue, teal, green). A green lawn can be in both
#   shade b*, sun b*   mean b* of the darkest and of the brightest quarter. Lower is bluer
#   chroma      mean C*. Raising it does not give more colours
#   hues        how many 30 degree sectors of hue hold 2% of the picture or more (pixels with C* above 18)
# The numbers depend on the framing: much sky or water lowers the yellow of the sunlit part. Compare before and after at the same place with the same camera.
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png
from measure_lab import lab


def split(path):
    im = read_png(path)[..., :3].astype(np.float64)
    k = max(1, im.shape[1] // 640); h, w = im.shape[0] // k * k, im.shape[1] // k * k
    L, a, b = lab(im[:h, :w].reshape(h // k, k, w // k, k, 3).mean((1, 3)))
    c = np.hypot(a, b); hue = np.degrees(np.arctan2(b, a)) % 360
    n = np.histogram(hue[c > 18], bins=12, range=(0, 360))[0] / c.size
    lo, hi = np.percentile(L, [25, 75])
    return 100 * (b > 10).mean(), 100 * ((b < -5) | (a < -12)).mean(), b[L <= lo].mean(), b[L >= hi].mean(), c.mean(), int((n >= .02).sum())


if __name__ == "__main__":
    if len(sys.argv) < 2: raise SystemExit("usage: colour_split.py picture.png [picture.png ...]")
    print("  warm   cool  shade b*  sun b*  chroma  hues  picture")
    for p in sys.argv[1:]:
        print("%6.0f%% %6.0f%% %8.1f %10.1f %8.0f %6d    %s" % (*split(p), os.path.basename(p)))
