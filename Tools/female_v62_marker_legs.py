"""Read the leg markers of a ChatGPT walk sheet (02/12/2026): anatomical RIGHT leg painted pure red (#FF0000), optionally the LEFT leg
pure blue (#0050FF). Per frame: the lowest red / blue px row and its x (the sole of each foot). For front views the leading foot is the
LOWER one on screen, for back views the HIGHER one; f1 and f5 must lead with different legs.
usage: python Tools/female_v62_marker_legs.py PICTURE.png <rows>
"""
import sys

import numpy as np

import female_v62_motion as M


def feet(f):
    rgb = f[..., :3].astype(np.int32)
    a = f[..., 3] > 128
    red = a & (rgb[..., 0] > 190) & (rgb[..., 1] < 80) & (rgb[..., 2] < 80)
    blue = a & (rgb[..., 2] > 170) & (rgb[..., 0] < 70) & (rgb[..., 1] < 140)
    out = {}
    for name, m in (("R", red), ("L", blue)):
        ys, xs = np.nonzero(m)
        out[name] = (int(ys.max()), int(np.median(xs[ys > ys.max() - 12]))) if ys.size > 30 else None
    return out


def main():
    rows = M.frames_of(sys.argv[1], int(sys.argv[2]))
    for i, r in enumerate(rows):
        print("row", i, " ".join("f%d R%s L%s" % (k + 1, feet(f)["R"], feet(f)["L"]) for k, f in enumerate(r)))


if __name__ == "__main__":
    main()
