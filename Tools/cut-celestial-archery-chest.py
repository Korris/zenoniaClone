"""Cut the Celestial Archery Grounds reward chest (ChatGPT sheet: left = closed, right = open, flat #00FF00) into caChest / caChestOpen for DungeonPointView
(Art "ca", Rpg/DungeonPoints.cs ca-quiver). Same keying / one-scale cut as Tools/cut-hall-of-judgement-chest.py (reused, not copied).

    python Tools/cut-celestial-archery-chest.py
"""
import importlib.util, os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "sagittarius", "celestial-archery-grounds", "props", "caChest-sheet-chatgpt-1.png")
OUT = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "props")
CLOSED_W = 76    # px = 19 world units: a little bigger than the Judgement Coffer (68) — the boss court's reward, still ~0.6-0.7 of the hero (rule 29)

spec = importlib.util.spec_from_file_location("hj_chest", os.path.join(ROOT, "Tools", "cut-hall-of-judgement-chest.py"))
hj = importlib.util.module_from_spec(spec); spec.loader.exec_module(hj)


def main():
    im = np.asarray(Image.open(SRC).convert("RGB"))
    w = im.shape[1]
    halves = [hj.key(im[:, : w // 2]), hj.key(im[:, w // 2:])]
    boxes = []
    for k in halves:
        ys, xs = np.nonzero(k[..., 3] > 40)
        boxes.append((xs.min(), ys.min(), xs.max() + 1, ys.max() + 1))
    scale = CLOSED_W / (boxes[0][2] - boxes[0][0])
    for k, (x0, y0, x1, y1), name in zip(halves, boxes, ("caChest", "caChestOpen")):
        crop = Image.fromarray(k).crop((x0, y0, x1, y1))
        crop = crop.resize((max(1, round(crop.width * scale)), max(1, round(crop.height * scale))), Image.LANCZOS)
        p = os.path.join(OUT, name + ".png"); crop.save(p, optimize=True); print(p, crop.size)


if __name__ == "__main__":
    main()
