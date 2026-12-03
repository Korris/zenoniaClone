"""Frame-to-frame jumps of an installed walk (clothes top, chest centre, head anchor, weapon grip) per dir: usage CLASS [RES]. Jerk check 03/12/2026."""
# per dir, per walk frame: body clothes-top y, chest centre x, sole y, head anchor dx/dy vs idle, staff grip; prints frame-to-frame jumps
import json, sys
sys.path.insert(0, "D:/zenoniaClone/Tools")
import numpy as np
from PIL import Image
import female_v62_motion as M
CLS = sys.argv[1] if len(sys.argv) > 1 else "wizard"
R = (sys.argv[2] if len(sys.argv) > 2 else "D:/temp/zu-copy/Assets/Resources") + "/"
b = json.load(open(R + "Data/classes/" + CLS + "/test-skins/trickster-baked/body.json")); c = json.load(open(R + "Data/classes/" + CLS + "/test-skins/trickster-baked/class.json"))
W = np.array(Image.open(R + "Sprites/classes/" + CLS + "/body/trickster-baked/walk.png").convert("RGBA"))
idle = {h["dir"]: (h["x"], h["y"]) for h in b["head"] if h["anim"] == "idle"}
hd = {(h["dir"], h["f"]): (h["x"], h["y"]) for h in b["head"] if h["anim"] == "walk"}
gr = {(g["dir"], g["f"]): (g["x"], g["y"], g["angle"]) for g in c["grips"] if g["anim"] == "walk" and g["part"] == "weapon"}
for d in range(8):
    rows = []
    for f in range(8):
        cell = W[d*510:(d+1)*510, f*406:(f+1)*406]
        a = cell[..., 3] > 128; ys = np.nonzero(a.any(1))[0]
        rows.append((M.clothes_top(cell), round(M.chest_cx(cell)), ys.max(), round(hd[(d,f)][0]-idle[d][0]), round(hd[(d,f)][1]-idle[d][1]), tuple(round(v) for v in gr[(d,f)])))
    top = [r[0] for r in rows]; cx = [r[1] for r in rows]; hy = [r[4] for r in rows]; hx=[r[3] for r in rows]
    j = lambda v: max(abs(v[i]-v[(i+1)%8]) for i in range(8))
    print("d%d top %s cx %s sole %s | head dx %s dy %s | max jump top %d cx %d headdy %d headdx %d | head-top %s" % (d, top, cx, [r[2] for r in rows], hx, hy, j(top), j(cx), j(hy), j(hx), [h - (t - top[0]) for h, t in zip(hy, top)]))
    print("    grips", [r[5] for r in rows])
