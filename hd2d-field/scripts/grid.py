# grid.py: puts stills at half size in two rows, such as references above and your own below
# usage (a Python with numpy): python3 -I grid.py out.png 1.png 2.png ...   (an even number: the first half above, the second half below)
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import read_png, write_png

if __name__ == "__main__":
    out, files = sys.argv[1], sys.argv[2:]
    ims = [read_png(p)[::2, ::2] for p in files]
    cols = (len(ims) + 1) // 2; h, w = ims[0].shape[:2]
    big = np.zeros((h * 2 + 4, w * cols + 4 * (cols - 1), 4), np.uint8); big[..., 3] = 255
    for i, im in enumerate(ims):
        r, c = divmod(i, cols); big[r * (h + 4):r * (h + 4) + h, c * (w + 4):c * (w + 4) + w] = im[:h, :w]
    write_png(out, big); print("wrote", out)
