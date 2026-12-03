"""Measure a ChatGPT walk picture against the walk guide (02/12/2026, rule 11: do not trust ChatGPT's self check).
usage: python Tools/warrior_v62_walk_measure.py PICTURE.png <rows> [OVERLAY.png]
Per figure: top (hair), chin (bottom of the face skin + 3), sole (lowest px of the figure without the sword: lowest px whose row is wider
than 25 px), B = sole - chin; differences to the guide lines in GAME px (x 240 / guide B).
"""
import sys

import numpy as np

import warrior_v62_walk_guide as G
import warrior_v6_layered_cells as C


def measure(path, nrows):
    figs = C.key_figures(path)
    rr = C.rows(figs, nrows, full=True)
    out = []
    for r, (sole_g, b_g) in zip(rr, G.rows(nrows)):
        k = 240.0 / b_g
        chin_g = sole_g - b_g
        top_g = chin_g - int(0.6 * b_g)
        line = []
        for f, cx, cy, x0, y0 in r:
            a = f[..., 3] > 128
            ys = np.nonzero(a.any(1))[0]
            wide = np.nonzero(a.sum(1) > 25)[0]
            sole = y0 + wide.max()
            chin = y0 + C.chin(f) - 3
            top = y0 + ys.min()
            line.append((int(cx), round((top - top_g) * k), round((chin - chin_g) * k), round((sole - sole_g) * k), round((sole - chin) * k)))
        out.append(line)
    return out


if __name__ == "__main__":
    res = measure(sys.argv[1], int(sys.argv[2]))
    for i, line in enumerate(res):
        print("row", i, "figures:", len(line), "(cx, top d, chin d, sole d, B) game px:")
        for t in line:
            print("   ", t)
    if len(sys.argv) > 3:
        G.make(int(sys.argv[2]), sys.argv[3], sys.argv[1])
