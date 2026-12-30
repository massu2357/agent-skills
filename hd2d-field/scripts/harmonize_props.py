# harmonize_props.py: copies of props, creatures and parts of buildings, matched to the ground and the grass (the originals are not changed)
#
# Why: single pictures of a rock, a crate or a door often come with black outlines, strong colours and hard contrast, while tiles of
# ground and grass have no outline and soft contrast. Side by side, only the props stand out. This changes
#   1 outline   black line dots become a dark shade of the colour beside them
#   2 colour    a little less saturation (--sat), a small shift of hue (--tint)
#   3 contrast  a narrower range (--contrast), fine variation by dot (--grain), a little brighter (--lift)
#
# usage (a Python with numpy, or the Python inside Blender):
#   python3 -I harmonize_props.py in.png [in.png ...] --out folder [--preset harbor|forest] [--sat 0.88 --contrast 0.86 ...]
#   writes folder/<name>.png and <name>_cmp.png (before and after, 6 times as large)
#   --plant lowers saturation a little more. --face is for windows and doors with dark glass: glass is not taken for a line
#
# Choose the numbers once for a field and use them for every picture in it.
#   harbor: bright paving and plaster. forest: grey-green, neutral ground
# It makes new colours. For art on a fixed palette, bring the result to the palette afterwards (dots/rule.py, nearest()).
import argparse, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png, write_png

PRESETS = {
    "harbor": dict(sat=0.88, tint=(1.0, 1.0, 1.0), contrast=0.86, grain=0.03, edge=0.62, dark=0.20, lift=1.10, plant_sat=0.66),
    "forest": dict(sat=0.60, tint=(0.97, 1.0, 0.97), contrast=0.92, grain=0.035, edge=0.58, dark=0.20, lift=1.0, plant_sat=0.50),
}


def harmonize(img, sat, tint, contrast, grain, edge, dark, seed=7):
    rgb = img[..., :3].astype(float) / 255; op = img[..., 3] > 127; h, w = op.shape
    lum = rgb @ np.array([0.3, 0.59, 0.11])
    line = op & (lum < dark)
    # 1 line dots -> mean of the neighbours that are not line, times edge (repeated, to fill thick lines)
    fill = rgb.copy(); known = op & ~line
    for _ in range(4):
        acc = np.zeros_like(rgb); cnt = np.zeros((h, w))
        for dy, dx in ((1, 0), (-1, 0), (0, 1), (0, -1)):
            sh = np.roll(np.roll(fill, dy, 0), dx, 1); sk = np.roll(np.roll(known, dy, 0), dx, 1)
            acc += sh * sk[..., None]; cnt += sk
        new = line & ~known & (cnt > 0)
        fill[new] = acc[new] / cnt[new][:, None]; known = known | new
    rgb = np.where(line[..., None], fill * edge, rgb)
    # 2 saturation
    g = (rgb @ np.array([0.3, 0.59, 0.11]))[..., None]
    rgb = (g + (rgb - g) * sat) * np.asarray(tint)
    # 3 range of light, variation by dot
    m = rgb[op].mean(0) if op.any() else 0.5
    rgb = m + (rgb - m) * contrast
    rng = np.random.default_rng(seed); rgb *= 1 + (rng.random((h, w, 1)) - 0.5) * 2 * grain
    out = img.copy(); out[..., :3] = np.clip(rgb * 255 + 0.5, 0, 255).astype(np.uint8); out[~op, :3] = img[~op, :3]
    return out


def main():
    ap = argparse.ArgumentParser(description="Match pictures of props to the ground and the grass")
    ap.add_argument("inputs", nargs="+"); ap.add_argument("--out", required=True)
    ap.add_argument("--preset", default="harbor", choices=list(PRESETS))
    for k in ("sat", "contrast", "grain", "edge", "dark", "lift"): ap.add_argument("--" + k, type=float)
    ap.add_argument("--plant", action="store_true", help="plants: a little less saturation")
    ap.add_argument("--face", action="store_true", help="windows and doors with dark glass: only below 0.07 is a line")
    a = ap.parse_args()
    v = dict(PRESETS[a.preset])
    for k in ("sat", "contrast", "grain", "edge", "dark", "lift"):
        if getattr(a, k) is not None: v[k] = getattr(a, k)
    if a.plant: v["sat"] = v["plant_sat"]
    if a.face: v["dark"] = 0.07
    os.makedirs(a.out, exist_ok=True)
    for p in a.inputs:
        src = read_png(p); dst = harmonize(src, v["sat"], v["tint"], v["contrast"], v["grain"], v["edge"], v["dark"])
        op = dst[..., 3] > 127; dst[op, :3] = np.clip(dst[op, :3].astype(float) * v["lift"], 0, 255).astype(np.uint8)
        name = os.path.splitext(os.path.basename(p))[0]
        write_png(os.path.join(a.out, name + ".png"), dst)
        h, w = src.shape[:2]; pv = np.full((h, w * 2 + 4, 4), (96, 104, 92, 255), np.uint8)   # before and after on grey-green, 6 times as large
        for k, im in enumerate((src, dst)):
            al = im[..., 3:4] / 255.0; reg = pv[:, k * (w + 4):k * (w + 4) + w, :3]
            pv[:, k * (w + 4):k * (w + 4) + w, :3] = (im[..., :3] * al + reg * (1 - al)).astype(np.uint8)
        write_png(os.path.join(a.out, name + "_cmp.png"), np.repeat(np.repeat(pv, 6, 0), 6, 1))
        print("wrote", os.path.join(a.out, name + ".png"))


if __name__ == "__main__":
    main()
