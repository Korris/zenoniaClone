"""Clover Meadows V3.4: un-taper the long bridge B1 cut from the ChatGPT prop sheet (lead review: the near end was ~58 % wider than the far end,
which fights the straight 4-tile deck on the grid; ChatGPT asked for <= 5-10 %).

    python Tools/straighten-clover-bridge.py        # re-cuts Assets/ArtLibrary/maps/taurus/props/cut/tauCloverLongBridge.png from the sheet cut

Measures the opaque width of the rails on each row, fits a line (far rows narrow, near rows wide) and scales every row horizontally about the
centre to the mean width, so the rails become parallel. Run Tools/cut-magenta-prop-sheet.py first if the sheet changed (it rewrites the cut).
"""
import os
import numpy as np, cv2
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
P = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut", "tauCloverLongBridge.png")


def main():
    im = np.asarray(Image.open(P).convert("RGBA")).astype(np.float32)
    H, W = im.shape[:2]
    a = im[..., 3]
    ys, ws = [], []
    for y in range(int(H * 0.15), int(H * 0.85)):
        c = np.nonzero(a[y] > 128)[0]
        if len(c) > 10: ys.append(y); ws.append(c[-1] - c[0])
    k, b = np.polyfit(ys, ws, 1)
    if abs(k) * H < 0.1 * np.mean(ws): print("already straight"); return
    target = float(np.mean(ws))
    cx = W / 2.0
    out = np.zeros_like(im)
    for y in range(H):
        f = target / max(1.0, k * y + b)
        xs = (np.arange(W) - cx) / f + cx                               # source x for every destination x
        for ch in range(4):
            out[y, :, ch] = np.interp(xs, np.arange(W), im[y, :, ch], left=0, right=0)
    Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)).save(P)
    print("straightened: width %.0f -> %.0f px over %d rows, all rows now ~%.0f" % (b + k * ys[0], b + k * ys[-1], H, target))


if __name__ == "__main__":
    main()
