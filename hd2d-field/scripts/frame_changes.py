"""Compare a fixed patch of consecutive 8-bit PNG captures. Requires FFmpeg and NumPy."""
import argparse
import json
from pathlib import Path
import subprocess

import numpy as np

parser = argparse.ArgumentParser(description=__doc__)
parser.add_argument("folder", type=Path, help="0000.png, 0001.png, ...")
parser.add_argument("--start", type=int, default=0)
parser.add_argument("--count", type=int, required=True)
parser.add_argument("--roi", type=int, nargs=4, metavar=("X", "Y", "W", "H"), required=True)
args = parser.parse_args()
x, y, w, h = args.roi
if min(x, y, args.start) < 0 or w < 2 or h < 1 or args.count < 2:
    parser.error("Use nonnegative offsets, width >= 2, height >= 1 and count >= 2")

# Check every header. FFmpeg can otherwise stop early or silently shift a crop.
size = None
for n in range(args.start, args.start + args.count):
    path = args.folder / f"{n:04d}.png"
    if not path.is_file():
        parser.error(f"Missing {path}")
    with path.open("rb") as src:
        header = src.read(25)
    if len(header) != 25 or header[:8] != b"\x89PNG\r\n\x1a\n" or header[24] != 8:
        parser.error(f"Expected an 8-bit PNG at {path}")
    dims = (int.from_bytes(header[16:20], "big"), int.from_bytes(header[20:24], "big"))
    if (size and size != dims) or x+w > dims[0] or y+h > dims[1]:
        parser.error(f"Size changed or ROI out of bounds at {path}")
    size = dims

cmd = ["ffmpeg", "-v", "error", "-xerror", "-start_number", str(args.start),
       "-i", str(args.folder / "%04d.png"), "-frames:v", str(args.count),
       "-vf", f"format=rgb24,crop={w}:{h}:{x}:{y}", "-f", "rawvideo", "-"]
prev = None
temporal = spatial = 0.0
with subprocess.Popen(cmd, stdout=subprocess.PIPE) as proc:
    for _ in range(args.count):
        buf = proc.stdout.read(w*h*3)
        if len(buf) != w*h*3:
            parser.error("Incomplete decode")
        patch = np.frombuffer(buf, np.uint8).reshape(h, w, 3) @ [.2126, .7152, .0722]
        if prev is not None:
            temporal += np.abs(patch - prev).mean()
        spatial += np.abs(np.diff(patch, axis=1)).mean()
        prev = patch
    if proc.wait():
        parser.error("FFmpeg failed")
print(json.dumps(dict(start=args.start, count=args.count, roi=args.roi,
                      temporal=temporal/(args.count-1), horizontal=spatial/args.count)))
