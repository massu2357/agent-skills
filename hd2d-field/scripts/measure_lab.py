# measure_lab.py: the colours of a still in numbers (lightness L*, contrast sd L*, chroma C*, yellowness b*; CIE L*a*b*, D65)
# For checking the look of a new project (references/setup.md) and for comparing with a goal picture. Pick the same thing in both and use your eyes as well.
#
# usage (a Python with numpy):
#   python3 -I measure_lab.py picture.png [picture.png ...]
#       lower half (ground) and upper half (distance)
#   python3 -I measure_lab.py --patch y0 y1 x0 x1 picture.png [picture.png ...]
#       mean L*a*b* of the same box (the same paving, grass or wall). From the second picture on also dE to the first
#   python3 -I measure_lab.py --raw texture.png
#       mean of the source picture. Colour on screen / colour of the source shows what light and grading do
#
# The mean of a whole screen changes a lot with what is in it (white walls, sky). To see if light, volumes and shaders match, use --patch on the same thing, or the ratio to --raw.
import argparse, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png


def lab(rgb):
    c = rgb[..., :3].astype(np.float64) / 255.0
    c = np.where(c <= 0.04045, c / 12.92, ((c + 0.055) / 1.055) ** 2.4)
    M = np.array([[0.4124, 0.3576, 0.1805], [0.2126, 0.7152, 0.0722], [0.0193, 0.1192, 0.9505]])
    xyz = c @ M.T / np.array([0.95047, 1.0, 1.08883])
    f = np.where(xyz > 216 / 24389, np.cbrt(xyz), (24389 / 27 * xyz + 16) / 116)
    return 116 * f[..., 1] - 16, 500 * (f[..., 0] - f[..., 1]), 200 * (f[..., 1] - f[..., 2])


def main():
    ap = argparse.ArgumentParser(); ap.add_argument("images", nargs="+")
    ap.add_argument("--patch", nargs=4, type=int, metavar=("y0", "y1", "x0", "x1")); ap.add_argument("--raw", action="store_true")
    a = ap.parse_args()
    if a.patch or a.raw:
        first = None
        for p in a.images:
            im = read_png(p)
            if a.patch: y0, y1, x0, x1 = a.patch; im = im[y0:y1, x0:x1]
            op = im[..., 3] > 127; L, A, B = lab(im); m = np.array([L[op].mean(), A[op].mean(), B[op].mean()])
            d = "" if first is None else "  ΔE %.1f" % np.linalg.norm(m - first)
            first = m if first is None else first
            print("%-28s L* %5.1f  a* %5.1f  b* %5.1f  σL %4.1f%s" % (os.path.basename(p)[:28], m[0], m[1], m[2], L[op].std(), d))
        return
    print("%-28s %6s %6s %6s %6s | %6s %6s %6s" % ("picture", "L* low", "sdL low", "C* low", "b* low", "L* up", "C* up", "b* up"))
    for p in a.images:
        im = read_png(p); L, A, B = lab(im); h = L.shape[0] // 2; C = np.hypot(A, B)
        print("%-28s %6.1f %6.1f %6.1f %6.1f | %6.1f %6.1f %6.1f" % (os.path.basename(p)[:28], L[h:].mean(), L[h:].std(), C[h:].mean(), B[h:].mean(), L[:h].mean(), C[:h].mean(), B[:h].mean()))


if __name__ == "__main__":
    main()
