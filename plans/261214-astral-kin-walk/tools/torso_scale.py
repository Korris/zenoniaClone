"""Per frame: scale + position of the idle torso (collar star .. belt gem) in a walk sheet (TM_CCOEFF_NORMED over scales)."""
import sys
import numpy as np, cv2
from PIL import Image
sys.path.insert(0, 'D:/zenoniaClone/plans/261214-astral-kin-walk/tools')
from analyze_walk import keyed, frames, SHEET
TX0, TX1, TY0, TY1 = 250, 420, 465, 600   # idle sheet px: fur collar inner, star, straps, belt + gem

def torso_fit(path, ncol=4, nrow=2, lo=0.6, hi=0.95):
    rgb, a = keyed(SHEET)
    g0 = cv2.cvtColor(rgb, cv2.COLOR_RGB2GRAY).astype(np.float32)
    tpl = g0[TY0:TY1, TX0:TX1]
    res = []
    for i, (c, m, x0, y0) in enumerate(frames(path, ncol, nrow)):
        g = cv2.cvtColor(c, cv2.COLOR_RGB2GRAY).astype(np.float32)
        best = (-1,)
        for s in np.arange(lo, hi, 0.0025):
            t = cv2.resize(tpl, None, fx=s, fy=s, interpolation=cv2.INTER_AREA)
            r = cv2.matchTemplate(g, t, cv2.TM_CCOEFF_NORMED)
            _, v, _, loc = cv2.minMaxLoc(r)
            if v > best[0]: best = (v, s, loc[0], loc[1])
        v, s, lx, ly = best
        # idle-sheet point (x, y) maps to frame (lx + (x - TX0) * s, ly + (y - TY0) * s)
        res.append(dict(f=i + 1, v=round(float(v), 3), s=round(float(s), 4), lx=int(lx), ly=int(ly)))
    return res

if __name__ == '__main__':
    for r in torso_fit(sys.argv[1]):
        s = r['s']; chin = r['ly'] + (452 - TY0) * s; sole_pred = r['ly'] + (777 - TY0) * s
        print(r, 'idleChin->', round(chin, 1), 'idleSole->', round(sole_pred, 1))
