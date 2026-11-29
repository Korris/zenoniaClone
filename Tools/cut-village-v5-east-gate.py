"""Cuts the V5 east gatehouse (ChatGPT, Assets/ArtLibrary/maps/taurus/village-v5/wv5-east-gate-chatgpt-1.png, 1024x1536 on #FF00FF) into two props.

    python Tools/cut-village-v5-east-gate.py

The painting stacks, top to bottom: the NORTH tower, the crenellated arch bridge over the avenue, the SOUTH tower (the avenue runs left -> right
between the towers). One sprite would y-sort as a whole, so it is split:
  tauV5EastGateBack  = north tower + bridge, its canvas padded down to the row just south of the gate passage (BACK_ROW): drawn over a hero walking
                       the passage, who shows through the arch opening;
  tauV5EastGateFront = the south tower, standing on its tower block (bottom row FRONT_ROW).
Both keep the painting's tower axis (x 512) on the canvas centre and one common scale (PX_PER_TILE: the two tower bases are FRONT_ROW - NORTH_ROW rows
apart), so Tools/place-tau-25d-props.py, which scales each PNG to SIZE width = its alpha bbox width, reproduces the painting when SIZE carries
the widths printed here.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "village-v5", "wv5-east-gate-chatgpt-1.png")
CUT = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut")
NORTH_ROW, BACK_ROW, FRONT_ROW = 35, 44, 49        # tile rows: north tower block bottom, sort row of the back piece, south tower block bottom
NORTH_BASE_PX, SOUTH_BASE_PX = 495, 1530           # painting y of the two tower bases
FRONT_TOP_PX, FRONT_X = 790, (245, 780)            # the south tower's box in the painting


def main():
    im = np.asarray(Image.open(SRC).convert("RGB")).astype(np.float32)
    R, G, B = im[..., 0], im[..., 1], im[..., 2]
    a = 1 - np.clip(np.minimum(R, B) - G - 120, 0, None) / 80.0          # strict magenta key (purple banners keep their alpha)
    a = np.clip(a, 0, 1)
    spill = np.clip(np.minimum(R, B) - G, 0, None) * (1 - a)
    rgb = np.clip(np.stack([R - spill, G, B - spill], -1), 0, 255)
    a[a < 0.06] = 0
    ppt = (SOUTH_BASE_PX - NORTH_BASE_PX) / float(FRONT_ROW - NORTH_ROW)
    yy, xx = np.mgrid[0:im.shape[0], 0:im.shape[1]]
    front = (yy >= FRONT_TOP_PX) & (xx >= FRONT_X[0]) & (xx <= FRONT_X[1])
    back_bottom = int(round(SOUTH_BASE_PX - (FRONT_ROW - BACK_ROW) * ppt))
    for name, mask, bottom in (("tauV5EastGateBack", ~front, back_bottom), ("tauV5EastGateFront", front, SOUTH_BASE_PX)):
        al = np.where(mask, a, 0)
        al[bottom:] = 0
        rgba = np.dstack([rgb, al * 255]).astype(np.uint8)[:bottom]
        cols = np.nonzero(al.max(0) > 0.15)[0]
        Image.fromarray(rgba, "RGBA").save(os.path.join(CUT, name + ".png"), optimize=True)
        print('%s: SIZE width %.2f tiles (%.1f px / tile), canvas %dx%d' % (name, (cols[-1] - cols[0] + 1) / ppt, ppt, rgba.shape[1], rgba.shape[0]))


if __name__ == "__main__":
    main()
