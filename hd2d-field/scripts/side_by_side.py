# Puts two or more PNG side by side at half size (standard library only)
# usage: python3 -I side_by_side.py left.png right.png [more.png ...] out.png
import sys, zlib, struct

def read_png(path):
    data = open(path, "rb").read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n", "not a PNG"
    pos, idat, w = 8, b"", None
    while pos < len(data):
        length = struct.unpack(">I", data[pos:pos + 4])[0]
        kind = data[pos + 4:pos + 8]
        body = data[pos + 8:pos + 8 + length]
        if kind == b"IHDR":
            w, h, depth, ctype = struct.unpack(">IIBB", body[:10])
            assert depth == 8 and ctype in (2, 6), "8 bit RGB or RGBA only"
            bpp = 3 if ctype == 2 else 4
        elif kind == b"IDAT":
            idat += body
        pos += 12 + length
    raw = zlib.decompress(idat)
    stride = w * bpp
    rows, prev, i = [], bytearray(stride), 0
    for _ in range(h):
        f = raw[i]; line = bytearray(raw[i + 1:i + 1 + stride]); i += 1 + stride
        for x in range(stride):
            a = line[x - bpp] if x >= bpp else 0
            b = prev[x]
            c = prev[x - bpp] if x >= bpp else 0
            if f == 1: line[x] = (line[x] + a) & 255
            elif f == 2: line[x] = (line[x] + b) & 255
            elif f == 3: line[x] = (line[x] + ((a + b) >> 1)) & 255
            elif f == 4:
                p = a + b - c; pa, pb, pc = abs(p - a), abs(p - b), abs(p - c)
                line[x] = (line[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        rows.append(line); prev = line
    # to RGB
    if bpp == 4:
        rows = [bytearray(b for k in range(w) for b in r[k * 4:k * 4 + 3]) for r in rows]
    return w, h, rows

def half(w, h, rows):
    out = []
    for y in range(0, h - 1, 2):
        r = rows[y]
        out.append(bytearray(b for x in range(0, w - 1, 2) for b in r[x * 3:x * 3 + 3]))
    return w // 2, h // 2, out

def write_png(path, w, h, rows):
    raw = b"".join(b"\x00" + bytes(r) for r in rows)
    def chunk(k, d): return struct.pack(">I", len(d)) + k + d + struct.pack(">I", zlib.crc32(k + d) & 0xffffffff)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 2, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 6)) + chunk(b"IEND", b"")
    open(path, "wb").write(png)

def native_panels(paths, output):
    """Join equal-time GIFs or still panels at their supplied resolution (requires Pillow)."""
    from contextlib import ExitStack
    from PIL import Image

    with ExitStack() as held:
        src = [held.enter_context(Image.open(path)) for path in paths]
        counts = [getattr(im, "n_frames", 1) for im in src]
        # GIF encoders merge identical consecutive frames. Join on actual frame
        # boundaries, so one set holding a pose cannot shift the following actions.
        tracks = []
        for im, count in zip(src, counts):
            track = []
            end = 0
            for i in range(count):
                im.seek(i)
                end += im.info.get("duration", 100)
                track.append((end, im.convert("RGB")))
            tracks.append(track)
        if max(counts) > 1 and len({track[-1][0] for track in tracks}) != 1:
            raise ValueError("GIF durations differ")
        bounds = sorted({t for track in tracks for t, _ in track})
        indices = [0] * len(tracks)
        frames, durations = [], []
        start = 0
        for end in bounds:
            panels = []
            for j, track in enumerate(tracks):
                while indices[j]+1 < len(track) and track[indices[j]][0] <= start:
                    indices[j] += 1
                panels.append(track[indices[j]][1])
            combined = Image.new("RGB", (sum(im.width for im in panels)+12*(len(panels)-1),
                                         max(im.height for im in panels)), "white")
            left = 0
            for im in panels:
                combined.paste(im, (left,0))
                left += im.width+12
            frames.append(combined)
            durations.append(end-start)
            start = end
        if len(frames)==1:
            frames[0].save(output)
        else:
            swatch = Image.new("RGB", (120, 28*len(frames)))
            for i, frame in enumerate(frames):
                swatch.paste(frame.resize((120,28)), (0,28*i))
            palette = swatch.quantize(240)
            indexed = [im.quantize(palette=palette,dither=Image.Dither.NONE) for im in frames]
            indexed[0].save(output, save_all=True, append_images=indexed[1:], duration=durations,
                            loop=0, disposal=1, optimize=False)


if sys.argv[1:2] == ["--native"]:
    native_panels(sys.argv[2:-1],sys.argv[-1])
    sys.exit(0)

imgs = [half(*read_png(f)) for f in sys.argv[1:-1]]
out = sys.argv[-1]
gap = 12
h = max(im[1] for im in imgs)
white = bytearray(b"\xff" * (gap * 3))
rows = []
for y in range(h):
    line = bytearray()
    for k, (w_, h_, R_) in enumerate(imgs):
        line += R_[y] if y < h_ else bytearray(b"\xff" * w_ * 3)
        if k < len(imgs) - 1: line += white
    rows.append(line)
W = sum(im[0] for im in imgs) + gap * (len(imgs) - 1)
write_png(out, W, h, rows)
print("saved", out, f"{W}x{h}")
