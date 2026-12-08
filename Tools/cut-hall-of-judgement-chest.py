"""Cut the Hall of Judgement coffer (ChatGPT sheet: left = closed, right = open, flat #00FF00) into the two prop PNGs the dungeon chest view loads
(DungeonPointView: "<Art>Chest" / "<Art>ChestOpen", Art "hj"): green keyed (moss in the art is darker / yellower than the key), both states at ONE scale,
cropped to the union box per state and standing on the bottom edge (pivot = bottom centre, MapScenery.PropSprite at 4 px per unit).

    python Tools/cut-hall-of-judgement-chest.py
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "libra", "hall-of-judgement", "props", "hjChest-sheet-chatgpt-1.png")
OUT = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "props")
CLOSED_W = 68    # px = 17 world units: the closed coffer stands ~0.6 of the hero (26 units), docs/map-design-rules.md rule 29 (chests 0.4-0.6H)


def key(a):
    r, g, b = a[..., 0].astype(int), a[..., 1].astype(int), a[..., 2].astype(int)
    green = (g > 170) & (r < 120) & (b < 120) & (g - np.maximum(r, b) > 80)
    edge = (g - np.maximum(r, b) > 30) & (g > 120) & ~green     # anti-aliased fringe: soften + despill
    alpha = np.where(green, 0, 255).astype(np.float32)
    alpha[edge] = np.clip(255 - (g[edge] - np.maximum(r, b)[edge] - 30) * 4, 0, 255)
    out = a.copy()
    out[..., 1] = np.where(edge | green, np.minimum(g, np.maximum(r, b) + 10), g).astype(np.uint8)
    return np.dstack([out[..., :3], alpha.astype(np.uint8)])


def main():
    im = np.asarray(Image.open(SRC).convert("RGB"))
    h, w, _ = im.shape
    halves = [key(im[:, : w // 2]), key(im[:, w // 2:])]
    boxes = []
    for k in halves:
        ys, xs = np.nonzero(k[..., 3] > 40)
        boxes.append((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    scale = CLOSED_W / (boxes[0][2] - boxes[0][0])
    for k, (x0, y0, x1, y1), name in zip(halves, boxes, ("hjChest", "hjChestOpen")):
        crop = Image.fromarray(k).crop((x0, y0, x1, y1))
        crop = crop.resize((max(1, round(crop.width * scale)), max(1, round(crop.height * scale))), Image.LANCZOS)
        p = os.path.join(OUT, name + ".png"); crop.save(p, optimize=True); print(p, crop.size)


if __name__ == "__main__":
    main()
