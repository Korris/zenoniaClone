"""Contact sheet of the old Warrior lion idle tricks captured in game (24/12/2026): keeps only the shots that differ from the previous kept
one (crop around the hero), so the key poses of the sword trick / sneeze can be sent to ChatGPT for the R5 repaint.
  python Tools/build-lion-idle-trick-contact-sheet.py <dir with s_N.png>
"""
import glob, os, re, sys
import numpy as np
from PIL import Image

d = sys.argv[1]
BOX = tuple(int(v) for v in sys.argv[2].split(",")) if len(sys.argv) > 2 else (820, 330, 1100, 620)   # zoomed captures (--zoom 36): 720,260,1200,710
files = sorted(glob.glob(os.path.join(d, "s_*.png")), key=lambda p: int(re.findall(r"_(\d+)\.png", p)[0]))
kept, prev = [], None
for p in files:
    im = Image.open(p).convert("RGB").crop(BOX)
    a = np.asarray(im, dtype=np.int16)
    if prev is None or np.abs(a - prev).mean() > 2.5:
        kept.append((os.path.basename(p), im)); prev = a
cols = 6
rows = (len(kept) + cols - 1) // cols
W, H = BOX[2] - BOX[0], BOX[3] - BOX[1]
sheet = Image.new("RGB", (cols * W, rows * H), (40, 40, 40))
for i, (_, im) in enumerate(kept):
    sheet.paste(im, ((i % cols) * W, (i // cols) * H))
sheet.save(os.path.join(d, "contact.png"))
print(len(kept), [n for n, _ in kept])
