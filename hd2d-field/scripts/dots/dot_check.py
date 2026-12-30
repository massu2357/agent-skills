#!/usr/bin/env python3
"""Is there fake pixel art left? Measured on bare stills. Exit code 1 when any limit is passed.

  uv run --no-project --with numpy,pillow python dot_check.py still.png ... [--dot 2] [--palette colours.txt] [--mask area.png] [--out folder]
  uv run --no-project --with numpy,pillow python dot_check.py --self-test

A bare still: a lossless PNG without blur, fog, bloom or grading, without effects, HUD, UI or people. (255,0,255) where nothing stands.
Leave people out when drawing the picture. Painting them over afterwards makes edges that count as wrong.

--dot      pixels to a dot: 2 at 1080 lines, 4 at 2160.
--palette  "R G B" a line, 0 to 255. If all are 1 or less they are taken as linear values (*_Ink.txt) and turned into screen colours.
--mask     measures only where it is white (rock, water, buildings one by one). For several stills, a folder with masks of the same names.
--out      writes <still>_bad.png with the wrong pixels in red.

What is measured, and the limits (%)
  grid  .05  changes of colour that are not on the lattice of dot x dot. The lattice starts where most changes fall (across and down apart). Edges to nothing count too.
  soft  .2   changes whose largest channel differs by 1 to 4 only: smooth shading.
  mixed 2    dots whose colour lies between those of their two neighbours, in the picture at one pixel a dot.
  alien 0    pixels that are not in the palette (1 off is allowed). Only with --palette.
  size  1    boxes of 24 x 24 dots whose changes all fall on a lattice 2, 3 or 4 times as coarse: dots of another size. Boxes with fewer than 6 lines across or down are left out.
"""
import argparse, os, sys, tempfile
import numpy as np
from PIL import Image

LIMIT = {'grid': .05, 'soft': .2, 'mixed': 2., 'alien': 0., 'size': 1.}
LEAST = 2000          # fails with fewer pixels than this
TILE, LINES = 24, 6   # box for size, in dots, and the lines it needs


class Refused(Exception):
    pass


def load(path):
    with Image.open(path) as im:
        if im.format != 'PNG':
            raise Refused(f'{im.format} will not do. Take a lossless PNG')
        return np.array(im.convert('RGB')).astype(int)


def load_palette(path):
    try:
        p = np.array([[float(v) for v in l.split()] for l in open(path) if l.strip() and not l.startswith('#')])
    except ValueError as e:
        raise Refused(f'cannot read the palette: {e}')
    if p.ndim != 2 or p.shape[1] != 3:
        raise Refused('the palette needs R G B on every line')
    if p.max() <= 1:
        p = np.clip(p, 0, 1)
        p = np.where(p <= .0031308, p * 12.92, 1.055 * p ** (1 / 2.4) - .055) * 255
    return np.rint(p).astype(int)


def outside(a, palette):
    code = a[..., 0] << 16 | a[..., 1] << 8 | a[..., 2]
    u, back = np.unique(code, return_inverse=True)
    rgb = np.stack([u >> 16, u >> 8 & 255, u & 255], 1)
    far = np.concatenate([np.abs(q[:, None] - palette[None]).max(2).min(1) > 1 for q in np.array_split(rgb, len(rgb) // 4096 + 1)])
    return far[back.reshape(-1)].reshape(code.shape)


def measure(a, dot=2, palette=None, mask=None):
    """Shares in %, wrong pixels, pixels measured, boxes measured."""
    if dot < 2:
        raise Refused('--dot is 2 or more. For art of one pixel a dot, check the palette and look at it enlarged')
    if mask is not None and mask.shape != a.shape[:2]:
        raise Refused(f'the mask has another size: {mask.shape[::-1]} and {a.shape[1::-1]}')
    H, W = a.shape[:2]
    none = (a == [255, 0, 255]).all(2)
    ok = ~none if mask is None else ~none & mask
    n = int(ok.sum())
    if n < LEAST:
        raise Refused(f'only {n} pixels to measure ({LEAST} needed)')
    bad = np.zeros((H, W), bool)
    r = {}

    edge, phase, off, total, soft, both_n = [], [], 0, 0, 0, 0
    for ax in (1, 0):                       # 1: neighbours across, 0: down
        cut = lambda m, s: m[:, s] if ax else m[s]
        one, two = slice(None, -1), slice(1, None)
        d = np.abs(cut(a, two) - cut(a, one)).max(2)
        p, q, x, y = cut(ok, one), cut(ok, two), cut(none, one), cut(none, two)
        both = p & q
        e = (d > 0) & (both | p & y | q & x)
        where = np.arange(1, a.shape[ax]) % dot
        lines = e.sum(1 - ax)
        ph = int(np.argmax([lines[where == k].sum() for k in range(dot)]))
        phase.append(ph)
        wrong = e & ((where != ph)[None] if ax else (where != ph)[:, None])
        s = both & (d >= 1) & (d <= 4)
        for m in (wrong, s):
            cut(bad, one)[...] |= m
            cut(bad, two)[...] |= m
        off += int(wrong.sum()); total += int(e.sum()); soft += int(s.sum()); both_n += int((both & (d > 0)).sum())
        full = np.zeros((H, W), bool)       # a change is kept at the second pixel
        cut(full, two)[...] = e
        edge.append(full)
    if not total:
        raise Refused('no change of colour at all, nothing to measure')
    r['grid'] = 100 * off / total
    r['soft'] = 100 * soft / max(both_n, 1)

    px, py = phase
    s, so = a[py::dot, px::dot].astype(float), ok[py::dot, px::dot]
    mix = np.zeros(so.shape, bool)
    for ax in (0, 1):
        v, o, m = (np.swapaxes(t, 0, 1) if ax else t for t in (s, so, mix))
        if v.shape[0] < 3:
            continue
        l, c, h = v[:-2], v[1:-1], v[2:]
        g = h - l
        len2 = (g ** 2).sum(2)
        t = ((c - l) * g).sum(2) / np.maximum(len2, 1)
        away = np.sqrt((((c - l) - t[..., None] * g) ** 2).sum(2))
        m[1:-1] |= o[:-2] & o[1:-1] & o[2:] & (np.abs(g).max(2) > 24) & (t >= .1) & (t <= .9) & (away <= 1.5)
    r['mixed'] = 100 * mix.sum() / max(so.sum(), 1)
    big = np.kron(mix, np.ones((dot, dot), bool))[:H - py, :W - px]
    bad[py:py + big.shape[0], px:px + big.shape[1]] |= big

    if palette is not None:
        o = ok & outside(a, palette)
        r['alien'] = 100 * o.sum() / n
        bad |= o

    size, tried, coarse = TILE * dot, 0, 0
    for y in range(0, H - size + 1, size):
        for x in range(0, W - size + 1, size):
            box = slice(y, y + size), slice(x, x + size)
            ln = [np.flatnonzero(edge[0][box].any(0)) + x, np.flatnonzero(edge[1][box].any(1)) + y]
            if min(map(len, ln)) < LINES:
                continue
            tried += 1
            if any(all(len(set(v % (k * dot))) == 1 for v in ln) for k in (2, 3, 4)):
                coarse += 1
                bad[box] |= ok[box]
    r['size'] = 100 * coarse / max(tried, 1)
    return r, bad, n, tried


def fails(r):
    return [k for k, v in r.items() if v > LIMIT[k]]


def run(args):
    if not args.pictures:
        raise Refused('no still given')
    pal = load_palette(args.palette) if args.palette else None
    if pal is None:
        print('note: no --palette, so "alien" is not measured. Half transparent layers can stay hidden without it')
    folder = args.mask and os.path.isdir(args.mask)
    if args.mask and not folder and len(args.pictures) > 1:
        raise Refused('for several stills, --mask takes a folder with masks of the same names')
    worst = 0
    for f in args.pictures:
        try:
            a, m = load(f), None
            if args.mask:
                with Image.open(os.path.join(args.mask, os.path.basename(f)) if folder else args.mask) as im:
                    m = np.array(im.convert('L')) > 127
            r, bad, n, tried = measure(a, args.dot, pal, m)
        except (Refused, OSError) as e:
            print(f'NG {f}: {e}'); worst = 1
            continue
        no = fails(r)
        worst |= bool(no)
        print('NG' if no else 'OK', os.path.basename(f), ' '.join(f'{k} {v:.3f}%{"!" if k in no else ""}' for k, v in r.items()),
              f'| measured {100 * n / bad.size:.1f}%, boxes for size {tried}' + (' (size not measured)' if not tried else ''))
        if args.out:
            os.makedirs(args.out, exist_ok=True)
            show = np.repeat((a.mean(2) * .5 + 90).astype(np.uint8)[..., None], 3, 2)
            show[bad] = 255, 0, 0
            Image.fromarray(show).save(os.path.join(args.out, os.path.splitext(os.path.basename(f))[0] + '_bad.png'))
    print('NG: fake pixel art is left, or it could not be measured. Not finished' if worst else 'OK')
    return worst


# ---- self-test ----

STONE = np.array([[58, 44, 62], [104, 72, 70], [150, 104, 80], [196, 150, 104]])
LEAF = np.array([[22, 52, 60], [34, 92, 58], [92, 142, 50], [178, 196, 84]])


def dice(x, y, s):
    h = (x * 374761393 + y * 668265263 + s * 1274126177) & 0xffffffff
    h = (h ^ h >> 13) * 1103515245 & 0xffffffff
    return (h ^ h >> 16) & 0xffff


def draw(w=480, h=270):
    """A brick wall and leaves, drawn with whole numbers only: the same every time. 1 pixel = 1 dot."""
    y, x = np.mgrid[:h, :w]
    row = y // 9
    bx = x + row % 2 * 8 + dice(row, 0, 1) % 5
    tone = 1 + dice(bx // 17, row, 2) % 2
    tone = np.where((y % 9 == 1) & (bx % 17 > 1), 3, tone)
    tone = np.where(dice(x // 2, y, 3) % 23 == 0, 1, tone)
    tone = np.where((y % 9 == 0) | (bx % 17 == 0), 0, tone)
    a = STONE[tone]
    for i in range(420):
        cx, cy, rad = (int(dice(i, k, 7)) for k in range(3))
        cx, cy, rad = cx % w, h - 1 - cy % 110, 3 + rad % 4
        dx, dy = x - cx, y - cy
        inside = dx * dx + 2 * dy * dy <= rad * rad
        t = np.where(dx + 2 * dy < -rad, 3, np.where(dx + 2 * dy < 1, 2, np.where(dx + dy < rad, 1, 0)))
        a = np.where(inside[..., None], LEAF[t], a)
    return a.astype(np.uint8)


def self_test():
    small = draw()
    pal = np.concatenate([STONE, LEAF])
    im = Image.fromarray(small)
    W, H = im.width * 2, im.height * 2
    good = np.array(im.resize((W, H), Image.NEAREST))
    same = (draw() == small).all()
    print('OK' if same else 'NG', 'the same when drawn twice')
    wrong = not same

    line = good.copy()
    k = np.arange(60, 460); line[k, k + 200] = STONE[0]
    light = good.astype(float)
    light[100:300, 100:500] *= (1 + .4 * np.linspace(0, 1, 400))[None, :, None]
    coarse = good.copy()
    part = im.crop((100, 40, 180, 100)).resize((320, 240), Image.NEAREST)      # dots 4 times as large
    coarse[96:336, 192:512] = np.array(part)
    veil = good.astype(float); veil[200:400, 300:700] = veil[200:400, 300:700] * .5 + np.array([200, 210, 230]) * .5
    odd = np.array(im.resize((int(im.width * 2.3), int(im.height * 2.3)), Image.NEAREST))
    with tempfile.TemporaryDirectory() as t:
        Image.fromarray(good).save(t + '/a.jpg', quality=90)
        jpeg = np.array(Image.open(t + '/a.jpg').convert('RGB'))
        try:
            load(t + '/a.jpg'); print('NG took a JPEG file'); wrong = True
        except Refused:
            print('OK refuses a JPEG file')
    u8 = lambda v: np.clip(np.rint(v), 0, 255).astype(np.uint8)
    # name, picture, with palette, what has to be found
    for name, a, p, want in [
            ('right', good, 0, ''), ('right, with palette', good, 1, ''),
            ('blurred enlargement', np.array(im.resize((W, H), Image.BILINEAR)), 0, 'grid'), ('slanting line of 1 pixel', line, 0, 'grid'),
            ('smooth light in one part', u8(light), 0, 'soft'), ('one part 4 times as coarse', coarse, 0, 'size'),
            ('half transparent veil, with palette', u8(veil), 1, 'alien'), ('odd scale', odd, 0, 'grid'), ('JPEG 90 saved as PNG', jpeg, 0, 'soft')]:
        r = measure(a.astype(int), 2, pal if p else None)[0]
        no = fails(r)
        fine = want in no if want else not no
        wrong |= not fine
        print('OK' if fine else 'NG', name, '->', ', '.join(no) or 'passes', ' '.join(f'{k} {v:.3f}' for k, v in r.items()))
    g = good.astype(int)
    few = np.zeros((H, W), bool); few[:40, :40] = True
    for name, kw in [('--dot 1', dict(dot=1)), ('mask of another size', dict(mask=few[:-2])), ('mask too small', dict(mask=few))]:
        try:
            measure(g, **kw); print('NG took', name); wrong = True
        except Refused:
            print('OK refuses', name)
    print('self-test ' + ('NG' if wrong else 'OK'))
    return int(wrong)


if __name__ == '__main__':
    p = argparse.ArgumentParser(description=__doc__, formatter_class=argparse.RawDescriptionHelpFormatter)
    p.add_argument('pictures', nargs='*'); p.add_argument('--dot', type=int, default=2)
    p.add_argument('--palette'); p.add_argument('--mask'); p.add_argument('--out'); p.add_argument('--self-test', action='store_true')
    args = p.parse_args()
    try:
        if args.dot < 2:
            raise Refused('--dot is 2 or more. For art of one pixel a dot, check the palette and look at it enlarged')
        sys.exit(self_test() if args.self_test else run(args))
    except (Refused, OSError) as e:
        sys.exit(f'NG {e}')
