# pngio.py: reads and writes PNG with numpy only (no Pillow). The tools in this folder load it
# Use a Python with numpy. Blender brings one: Blender.app/Contents/Resources/<version>/python/bin/python3.x
import zlib, struct, numpy as np
def read_png(path):
    data = open(path, "rb").read()
    assert data[:8] == b"\x89PNG\r\n\x1a\n"
    pos, idat, plte, trns = 8, b"", None, None
    while pos < len(data):
        length = struct.unpack(">I", data[pos:pos+4])[0]; kind = data[pos+4:pos+8]; body = data[pos+8:pos+8+length]
        if kind == b"IHDR": w, h, depth, ctype, comp, filt, inter = struct.unpack(">IIBBBBB", body)
        elif kind == b"IDAT": idat += body
        elif kind == b"PLTE": plte = np.frombuffer(body, np.uint8).reshape(-1, 3)
        elif kind == b"tRNS": trns = np.frombuffer(body, np.uint8)
        pos += 12 + length
    assert inter == 0, "interlaced not supported"
    ch = {0:1, 2:3, 3:1, 4:2, 6:4}[ctype]
    bps = max(1, depth // 8)
    if depth < 8:
        stride = (w * ch * depth + 7) // 8; bpp = 1
    else:
        stride = w * ch * bps; bpp = ch * bps
    raw = zlib.decompress(idat)
    out = np.zeros((h, stride), np.uint8); prev = np.zeros(stride, np.int32); i = 0
    for y in range(h):
        f = raw[i]; line = np.frombuffer(raw[i+1:i+1+stride], np.uint8).astype(np.int32); i += 1 + stride
        if f == 0: cur = line
        elif f == 2: cur = (line + prev) & 255
        else:
            cur = line.copy()
            for x in range(stride):
                a = cur[x-bpp] if x >= bpp else 0; b = prev[x]; c = prev[x-bpp] if x >= bpp else 0
                if f == 1: cur[x] = (cur[x] + a) & 255
                elif f == 3: cur[x] = (cur[x] + ((a + b) >> 1)) & 255
                elif f == 4:
                    p = a + b - c; pa, pb, pc = abs(p-a), abs(p-b), abs(p-c)
                    cur[x] = (cur[x] + (a if pa <= pb and pa <= pc else b if pb <= pc else c)) & 255
        out[y] = cur; prev = cur
    if depth == 16: arr = out.reshape(h, w, ch, 2)[..., 0]
    elif depth < 8:
        bits = np.unpackbits(out, axis=1)[:, :w*depth].reshape(h, w, depth)
        arr = (bits * (1 << np.arange(depth-1, -1, -1))).sum(-1).astype(np.uint8)[..., None]
    else: arr = out.reshape(h, w, ch)
    if ctype == 3:
        idx = arr[..., 0]
        rgba = np.zeros((h, w, 4), np.uint8); rgba[..., :3] = plte[idx]; rgba[..., 3] = 255
        if trns is not None:
            t = np.full(len(plte), 255, np.uint8); t[:len(trns)] = trns; rgba[..., 3] = t[idx]
        return rgba
    if ch == 1: return np.dstack([arr[...,0]]*3 + [np.full((h,w),255,np.uint8)])
    if ch == 2: return np.dstack([arr[...,0]]*3 + [arr[...,1]])
    if ch == 3: return np.dstack([arr, np.full((h,w,1),255,np.uint8)])
    return arr.copy()
def write_png(path, rgba):
    rgba = np.asarray(rgba)
    if rgba.ndim == 3 and rgba.shape[2] == 3: rgba = np.dstack([rgba, np.full(rgba.shape[:2], 255, np.uint8)])   # RGB works too
    rgba = np.ascontiguousarray(rgba.astype(np.uint8)); h, w = rgba.shape[:2]
    raw = b"".join(b"\x00" + rgba[y].tobytes() for y in range(h))
    def chunk(k, b): return struct.pack(">I", len(b)) + k + b + struct.pack(">I", zlib.crc32(k + b) & 0xffffffff)
    png = b"\x89PNG\r\n\x1a\n" + chunk(b"IHDR", struct.pack(">IIBBBBB", w, h, 8, 6, 0, 0, 0)) + chunk(b"IDAT", zlib.compress(raw, 9)) + chunk(b"IEND", b"")
    open(path, "wb").write(png)
def upscale(rgba, k): return np.repeat(np.repeat(rgba, k, 0), k, 1)
