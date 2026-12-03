"""Leg check of a headless edit vs its source picture: IoU of the lowest 30 % per frame + legs strip: usage SRC.png EDIT.png STRIP.png (V6.3 Unity-style Walk, 03/12/2026; recipe docs/pending-tasks.md). env FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<copy>/Assets/Resources"""
# leg IoU per frame between a whole picture and its headless edit (lowest 30 % of the whole figure, canvas coords, +-8 px search)
import sys
sys.path.insert(0, "D:/zenoniaClone/Tools")
import numpy as np
import female_v62_motion as M
w, h = sys.argv[1], sys.argv[2]
W = M.frames_of(w, 1)[0]; H = M.frames_of(h, 1)[0]
def canvas(f):
    p, x0, y0 = M.ORIG[id(f)]
    return x0, y0, f[..., 3] > 128
out = []
for a, b in zip(W, H):
    ax, ay, am = canvas(a); bx, by, bm = canvas(b)
    cut = ay + int(am.shape[0] * 0.70)
    S = 2600
    A = np.zeros((900, S), bool); A[ay:ay + am.shape[0], ax:ax + am.shape[1]] = am; A[:cut] = False
    best = 0
    for dy in range(-8, 9, 2):
        for dx in range(-8, 9, 2):
            B = np.zeros((900, S), bool); B[by + dy:by + dy + bm.shape[0], bx + dx:bx + dx + bm.shape[1]] = bm; B[:cut] = False
            best = max(best, (A & B).sum() / float((A | B).sum() or 1))
    out.append(round(best, 2))
print("leg IoU", out, "frames", len(W), len(H))

from PIL import Image
A, B = Image.open(w).convert("RGB"), Image.open(h).convert("RGB"); y0, y1 = int(A.height * 0.50), int(A.height * 0.75)
im = Image.new("RGB", (A.width, 2 * (y1 - y0) + 6), (255, 255, 255)); im.paste(A.crop((0, y0, A.width, y1)), (0, 0)); im.paste(B.crop((0, y0, B.width, y1)), (0, y1 - y0 + 6)); im.save(sys.argv[3])
