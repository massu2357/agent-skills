# foot_shade.py: the band of shade at the foot of walls and steps (white with alpha; the material gives the colour)
#
# Why: where paving meets a wall with a clean straight cut, it looks cheap. The band is dark at the wall and fades outward in 3 steps,
# and each step ends in a ragged line. Clumps of grass along the wall on top of it make the join more natural (references/architecture.md).
# Picture: across = 1 m away from the wall (32 dots), down = 2 m along the wall (64 dots, repeats). Import with Point and Repeat.
#
# usage (a Python with numpy): python3 -I foot_shade.py out.png [seed]
import os, sys
import numpy as np
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
from pngio import write_png

if __name__ == "__main__":
    out = sys.argv[1] if len(sys.argv) > 1 else "FootShade.png"; seed = int(sys.argv[2]) if len(sys.argv) > 2 else 11
    rng = np.random.default_rng(seed); fs = np.zeros((64, 32, 4), np.uint8)
    edge = np.convolve(rng.random(64 + 4), np.ones(5) / 5, "valid")[:64]
    for r in range(64):
        w = 10 + edge[r] * 14
        for c in range(32):
            t = c / w
            a = 0.0 if t >= 1 else (0.75 if t < 0.33 else 0.5 if t < 0.66 else 0.25)
            if 0 < t < 1 and rng.random() < 0.12: a = max(0.0, a - 0.25)
            fs[r, c] = (255, 255, 255, int(a * 255))
    write_png(out, fs); print("wrote", out)
