"""Walk sheet cells with skin blobs (cyan) + chosen staff fist (red; json from HOLD_FIST_DUMP of unity-branch-hold-pose --walk-track): usage RES FISTS.json OUT.png [class] (V6.3 Unity-style Walk, 03/12/2026; recipe docs/pending-tasks.md). env FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<copy>/Assets/Resources"""
# walk sheet cells with skin blobs outlined (cyan) and the chosen fist (red dot), idle cell first
import json, sys
sys.path.insert(0, "D:/zenoniaClone/Tools")
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage
import female_baked_figures as F
res, fj, out = sys.argv[1:4]
cls = sys.argv[4] if len(sys.argv) > 4 else "wizard"
fists = json.load(open(fj))
W = np.array(Image.open(res + "/Sprites/classes/" + cls + "/body/trickster-baked/walk.png").convert("RGBA"))
I = np.array(Image.open(res + "/Sprites/classes/" + cls + "/body/trickster-baked/idle.png").convert("RGBA"))
cw, ch = 406, 510
rows = []
for d in range(8):
    line = Image.new("RGB", (cw * 9 // 2, 300), (214, 196, 160))
    for i in range(9):
        cell = I[d * ch:(d + 1) * ch] if i == 0 else W[d * ch:(d + 1) * ch, (i - 1) * cw:i * cw]
        im = Image.new("RGBA", (cw, ch), (214, 196, 160, 255)); im.alpha_composite(Image.fromarray(cell))
        dr = ImageDraw.Draw(im)
        lab, n = ndimage.label(F.skin(cell))
        for j, sl in enumerate(ndimage.find_objects(lab), 1):
            if sl is None: continue
            z = int((lab[sl] == j).sum())
            if 40 <= z <= 1600:
                dr.rectangle([sl[1].start, sl[0].start, sl[1].stop, sl[0].stop], outline=(0, 200, 255))
        k = ("idle,%d,0" % d) if i == 0 else ("walk,%d,%d" % (d, i - 1))
        if k in fists:
            x, y = fists[k]; dr.ellipse([x - 6, y - 6, x + 6, y + 6], fill=(255, 0, 0))
        line.paste(im.crop((0, 200, cw, 500)).convert("RGB").resize((cw // 2, 150)), (i * cw // 2, 0))
        # 2x crop keeps detail: use crop rows 200-500 scaled 0.5 (300->150)
    rows.append(line.crop((0, 0, cw * 9 // 2, 150)))
sh = Image.new("RGB", (cw * 9 // 2, 150 * 8))
for i, r in enumerate(rows): sh.paste(r, (0, i * 150))
sh.save(out); print(out)
