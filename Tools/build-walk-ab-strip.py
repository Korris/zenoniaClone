"""A/B strip of in-game walk shots (old vs R4 Mechanic), 24/12/2026.
Crops a box around the screen centre (the camera follows the hero) from each of the 8 shots of every <dir>-<version> folder
and writes rows: <dir> old / <dir> r4, plus a full-scene pair for context.
  python Tools/build-walk-ab-strip.py <walkshots dir>
"""
import os, sys
from PIL import Image

root = sys.argv[1]
BOX = (760, 300, 1160, 700)          # 400 x 400 around the hero at 1920x1080
dirs = sys.argv[2:] or ["walk-left", "walk-down"]
rows = []
for d in dirs:
    for v in ["old", "r4"]:
        rows.append([Image.open(os.path.join(root, f"{d}-{v}", f"s_{i}.png")).convert("RGB").crop(BOX) for i in range(1, 9)])
W, H = 400, 400
sheet = Image.new("RGB", (W * 8, H * len(rows)), (40, 40, 40))
for r, row in enumerate(rows):
    for c, im in enumerate(row):
        sheet.paste(im, (c * W, r * H))
sheet.save(os.path.join(root, "walk-old-vs-r4-strip.png"))
for d in dirs:
    for v in ["old", "r4"]:
        Image.open(os.path.join(root, f"{d}-{v}", "s_4.png")).convert("RGB").save(os.path.join(root, f"scene-{d}-{v}.png"))
print("ok", sheet.size)
