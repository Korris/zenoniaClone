#!/usr/bin/env python3
"""Willowbrook Village V3 (26/11/2026, "terraced village" try of ChatGPT concept 1): the central lake's stone rim as ONE flat prop.

    python Tools/build-village-v3-lake-rim.py            # key + crop the ChatGPT paintings -> Assets/ArtLibrary/maps/taurus/props/cut/tauLakeRim.png,
                                                         # tauLakeRimIsland.png (the oak island: grass top + stone kerb, same chat)

Art: Assets/ArtLibrary/maps/taurus/village-v3/wv3-lake-rim-chatgpt-1.png (chat "Ragnarok Và Đạo Chúa", Tay): a stadium-shaped low stone rim with gold-ball
posts and steps down to the water on the north side, painted at the game's 58 degree view on flat #FF00FF (inside and outside).
Why one painting and not a kit of straight / corner pieces: ChatGPT warned a repeated straight segment shows its seams round a curved lake; one painting has
no seams. The prop lies FLAT on the lake (MapScenery.LiesFlat: name contains "LakeRim"), its painted south parapet ends exactly on the plaza edge, and the
lake's water tiles are DERIVED from this painting (Tools/tau_village_greybox_layout.lake_rim_tiles), so the rim always sits on solid water tiles.
The rows' water keeps the approved 2.5D water look (ground builder); only the edge is covered by the rim. The bridge rows are erased from the rim
(the long bridge lands on the plaza there).
"""
import os, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "village-v3", "wv3-lake-rim-chatgpt-1.png")
OUT = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut", "tauLakeRim.png")
ISLAND_SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "village-v3", "wv3-oak-island-chatgpt-1.png")
ISLAND_OUT = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut", "tauLakeRimIsland.png")
GRASS = np.array([0x88, 0xB6, 0x5A], np.float32)   # Taurus grass (Tools/build-tau-25d-ground.py PALETTE): ChatGPT's island lawn came out lime
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))


def key_magenta(rgb):
    """Alpha from the magenta excess min(R, B) - G (pure #FF00FF = 255 -> 0 alpha), colour despilled on the soft edge (sprite-rules Sổ lỗi 31/10)."""
    r, g, b = (rgb[..., i].astype(np.float32) for i in range(3))
    excess = np.minimum(r, b) - g
    a = np.clip(1.0 - (excess - 60.0) / 150.0, 0, 1)          # excess <= 60: art; >= 210: background
    a[(r > 235) & (b > 235) & (g < 40)] = 0
    k = np.clip(excess, 0, None) * (1 - a) / np.maximum(a, 0.05)   # remove the magenta blended into the edge pixels
    out = np.stack([np.clip(r - k, 0, 255), g, np.clip(b - k, 0, 255)], -1)
    return out, a


def main():
    import tau_village_greybox_layout as VL
    im = np.asarray(Image.open(SRC).convert("RGB"))
    rgb, a = key_magenta(im)
    a[a < 0.08] = 0
    ys, xs = np.nonzero(a > 0.5)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    rgb, a = rgb[y0:y1, x0:x1], a[y0:y1, x0:x1]
    # erase the rim where the long bridge lands on the west shore (its rows + half a tile each side), so the flat bridge planks reach the plaza
    tx, ty, wt, sy = VL.LAKE_RIM_TX, VL.LAKE_RIM_TY, VL.LAKE_RIM_W, VL.LAKE_RIM_SY
    ppt = a.shape[1] / float(wt)                                # source px per tile horizontally
    def col(x): return int(round((x - tx) * ppt))
    def row(y): return int(round(a.shape[0] - ((ty + 1) - y) * ppt / sy))
    bx0, by0, bx1, by1 = VL.BRIDGE
    a[max(0, row(by0 - 1.15)):row(by1 + 1.15), max(0, col(bx0 - 1)):col(bx0 + 3.5)] = 0
    out = np.dstack([rgb, a * 255]).astype(np.uint8)
    os.makedirs(os.path.dirname(OUT), exist_ok=True)
    Image.fromarray(out, "RGBA").save(OUT, optimize=True)
    print(OUT, out.shape)
    island()
    terrace_ends()


ENDS_SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "village-v3", "wv3-terrace-ends-sides-chatgpt-1.png")


def terrace_ends():
    """Round 2 (ChatGPT review: wall ends looked cut off): the two corner pieces of the ends sheet, where a retaining wall turns back into depth.
    Item 1 has its return on the RIGHT (a wall's east end) -> tauTerraceWallEndR, item 2 on the LEFT -> tauTerraceWallEndL. Items 3-4 (side runs) are
    drawn oblique (they slant), so they cannot stack along a north-south tile column: not used."""
    cut_row_sheet(ENDS_SRC, ("tauTerraceWallEndR", "tauTerraceWallEndL"))
    # round 2 (ChatGPT: houses sat straight on the paving): 3 house plinths with front steps, flat under the houses
    cut_row_sheet(PLINTHS_SRC, ("tauHousePlinthWide", "tauHousePlinthMid", "tauHousePlinthSmall"))


PLINTHS_SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "village-v3", "wv3-house-plinths-chatgpt-1.png")


def cut_row_sheet(src, names):
    """Items laid out in one row on #FF00FF, split at empty columns, keyed, cropped -> props/cut/<name>.png in order."""
    rgb, a = key_magenta(np.asarray(Image.open(src).convert("RGB")))
    a[a < 0.08] = 0
    cols = np.nonzero((a > 0.5).any(0))[0]
    runs, s0 = [], cols[0]
    for i, j in zip(cols, cols[1:]):
        if j > i + 5: runs.append((s0, i)); s0 = j
    runs.append((s0, cols[-1]))
    for name, (c0, c1) in zip(names, runs):
        sub = a[:, c0:c1 + 1]; ys = np.nonzero((sub > 0.5).any(1))[0]
        out = np.dstack([rgb[ys.min():ys.max() + 1, c0:c1 + 1], sub[ys.min():ys.max() + 1] * 255]).astype(np.uint8)
        path = os.path.join(os.path.dirname(OUT), name + ".png")
        Image.fromarray(out, "RGBA").save(path, optimize=True); print(path, out.shape)


def island():
    """The oak island: keyed, its lime lawn graded to the Taurus grass (offset grade keeps the painted strokes, 80 %), cropped."""
    rgb, a = key_magenta(np.asarray(Image.open(ISLAND_SRC).convert("RGB")))
    a[a < 0.08] = 0
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    lawn = ((g > r + 25) & (g > b + 60)).astype(np.float32)
    import cv2
    lawn = cv2.GaussianBlur(lawn, (0, 0), 1.2)[..., None]
    m = rgb[lawn[..., 0] > 0.9].mean(0)
    graded = np.clip((rgb - m) * 0.85 + GRASS, 0, 255)
    rgb = rgb * (1 - 0.85 * lawn) + graded * 0.85 * lawn
    ys, xs = np.nonzero(a > 0.5)
    rgb, a = rgb[ys.min():ys.max() + 1, xs.min():xs.max() + 1], a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    Image.fromarray(np.dstack([rgb, a * 255]).astype(np.uint8), "RGBA").save(ISLAND_OUT, optimize=True)
    print(ISLAND_OUT, a.shape)


if __name__ == "__main__":
    main()
