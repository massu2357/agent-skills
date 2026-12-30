# fit_dots.py: makes a copy of a large picture at the number of dots the game uses (the original is not changed)
#
#   python3 -I fit_dots.py in.png out.png --size 128 [--colors 24] [--cut 0.5] [--tile]
#
# --size   width of the result in dots. At 32 dots a metre, 128 is 4 m wide. The height follows from the shape of the picture
# --colors number of colours; near ones are merged. 0 leaves them
# --cut    a dot is kept when the picture fills more than this share of it. Lower it to 0.2 to 0.35 when thin stems vanish
# --tile   for ground and walls that repeat. Prints how well the edges meet and writes <out>_offset.png, shifted by half.
#          seam near 1: the edge is as smooth as the inside. Above 1.5: look at the seam and think about drawing it again
#
# Needs numpy. One dot is the mean of the colours inside it; nothing half transparent is left.
# Without --tile the transparent margin is cut off first, so --size is the width of the thing itself.
# This only shrinks. A picture made this way still has to pass dots/dot_check.py on screen (see references/dots.md).
import argparse, os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png, write_png


def shrink(img, w, h, cut=.5):
    """Shrink by the mean of the area; cells that are cut count by their share."""
    def weights(n, m):
        lo = np.arange(m) * n / m; hi = lo + n / m; i = np.arange(n)
        t = np.clip(np.minimum(hi[:, None], i + 1) - np.maximum(lo[:, None], i), 0, None)
        return t / t.sum(1, keepdims=True)
    a = img[..., 3:].astype(float) / 255
    y, x = weights(img.shape[0], h), weights(img.shape[1], w)
    mix = lambda v: np.einsum('ij,jkc->ikc', y, np.einsum('kj,ijc->ikc', x, v))
    alpha = mix(a)
    rgb = mix(img[..., :3] * a) / np.maximum(alpha, 1e-6)
    solid = alpha > cut
    return np.dstack([np.where(solid, rgb, 0), solid * 255.])


def reduce_colors(img, k, seed=7):
    """Merge near colours (k-means)."""
    solid = img[..., 3] > 0; v = img[solid][:, :3]
    if len(np.unique(v.round(), axis=0)) <= k: return img
    rng = np.random.default_rng(seed); c = v[rng.choice(len(v), k, replace=False)]
    for _ in range(25):
        near = ((v[:, None] - c) ** 2).sum(2).argmin(1)
        c = np.array([v[near == i].mean(0) if (near == i).any() else c[i] for i in range(k)])
    out = img.copy(); out[solid, :3] = c[((v[:, None] - c) ** 2).sum(2).argmin(1)]
    return out


def seam(img):
    """Step in colour across the edge / step between neighbours inside (across, down)."""
    v = img[..., :3].astype(float)
    r = []
    for t in (v.transpose(1, 0, 2), v):
        r.append(np.abs(t[0] - t[-1]).mean() / max(np.abs(np.diff(t, axis=0)).mean(), 1e-6))
    return r


if __name__ == '__main__':
    p = argparse.ArgumentParser()
    p.add_argument('source'); p.add_argument('out'); p.add_argument('--size', type=int, required=True)
    p.add_argument('--colors', type=int, default=0); p.add_argument('--tile', action='store_true')
    p.add_argument('--cut', type=float, default=.5)
    o = p.parse_args()
    if os.path.abspath(o.source) == os.path.abspath(o.out): sys.exit('will not overwrite the original')
    img = np.asarray(read_png(o.source))
    if img.shape[2] == 3: img = np.dstack([img, np.full(img.shape[:2], 255)])
    if not o.tile:
        y, x = np.where(img[..., 3] > 127)
        if not len(y): sys.exit('the picture is all transparent')
        img = img[y.min():y.max() + 1, x.min():x.max() + 1]
    h = max(1, round(img.shape[0] * o.size / img.shape[1]))
    res = shrink(img, o.size, h, o.cut)
    if o.colors: res = reduce_colors(res, o.colors)
    res = res.round().clip(0, 255).astype(np.uint8)
    write_png(o.out, res)
    print(f'{img.shape[1]}x{img.shape[0]} -> {o.size}x{h}, colors {len(np.unique(res.reshape(-1, 4), axis=0))}')
    if o.tile:
        write_png(os.path.splitext(o.out)[0] + '_offset.png', np.roll(res, (h // 2, o.size // 2), (0, 1)))
        print('seam left-right %.2f, top-bottom %.2f' % tuple(seam(res)))
