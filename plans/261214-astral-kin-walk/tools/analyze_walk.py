"""Measure a ChatGPT walk sheet (2x4 cells) against the approved lion idle: per frame head scale (template match of the idle
head), chin row, sole row, chin->sole vs idle, marker-leg vs normal-leg lowest row."""
import sys
import numpy as np
from PIL import Image
from scipy import ndimage
import cv2
sys.path.insert(0, 'D:/zenoniaClone/Tools')
from trickster_paperdoll_key import key_layers

SHEET = 'D:/zenoniaClone/Assets/ArtLibrary/astral-kin/sheets/warrior.png'
I_TOP, I_CHIN, I_SOLE = 226, 452, 777

def keyed(path):
    rgb = np.asarray(Image.open(path).convert('RGB'))
    alpha, col, _g, _r = key_layers(rgb)
    return rgb, alpha

def idle_head():
    rgb, a = keyed(SHEET)
    box = (82, I_TOP, 481, I_CHIN + 4)
    g = cv2.cvtColor(rgb, cv2.COLOR_RGB2GRAY).astype(np.float32)
    # head template: face + mane centre (avoid tail at far left)
    # face crop (brows, eyes, nose, mouth, chin): distinctive, no mane silhouette
    x0, x1, y0 = 285, 445, 330
    return g[y0:I_CHIN + 4, x0:x1], None, y0

def frames(path, ncol=4, nrow=2):
    rgb, a = keyed(path)
    H, W = a.shape
    cw, ch = W // ncol, H // nrow
    out = []
    for i in range(ncol * nrow):
        x0, y0 = (i % ncol) * cw, (i // ncol) * ch
        m = a[y0:y0 + ch, x0:x0 + cw] > 0.5
        out.append((rgb[y0:y0 + ch, x0:x0 + cw], m, x0, y0))
    return out

def blue_mask(c):
    c = c.astype(int)
    return (c[..., 2] > 150) & (c[..., 0] < 90) & (c[..., 1] < 110)

def main(path):
    tpl, tm, ty0 = idle_head()
    rows = []
    for i, (c, m, x0, y0) in enumerate(frames(path)):
        ys, xs = np.where(m)
        top, sole = ys.min(), ys.max()
        g = cv2.cvtColor(c, cv2.COLOR_RGB2GRAY).astype(np.float32)
        best = (-1, 0, 0, 0)
        for s in np.arange(0.60, 1.10, 0.005):
            t = cv2.resize(tpl, None, fx=s, fy=s, interpolation=cv2.INTER_AREA)
            gg = g[:int(g.shape[0] * 0.6)]
            r = cv2.matchTemplate(gg, t, cv2.TM_CCOEFF_NORMED)
            _, v, _, loc = cv2.minMaxLoc(r)
            if v > best[0]: best = (v, s, loc[0], loc[1])
        v, s, lx, ly = best
        chin = ly + (I_CHIN - ty0) * s
        bl = blue_mask(c) & m
        bys = np.where(bl)[0]
        blue_low = bys.max() if len(bys) else -1
        # normal boot: brownish pixels in lower 25 % not blue
        lowband = m.copy(); lowband[:int(sole - 0.25 * (sole - top))] = False
        cc = c.astype(int)
        brown = lowband & ~bl & (cc[..., 0] > cc[..., 2] + 15) & (cc[..., 0] < 200)
        nys = np.where(brown)[0]
        nrm_low = nys.max() if len(nys) else -1
        body = (sole - chin) / s  # in idle px
        rows.append((i + 1, round(v, 3), round(s, 3), int(top), round(chin, 1), int(sole), round(body, 1), int(blue_low), int(nrm_low), int(lx + x0), int(ly + y0)))
        print('F%d match %.3f headScale %.3f top %d chin %.1f sole %d chin->sole(idle px) %.1f (idle 325) blueLow %d normalLow %d' % rows[-1][:9])
    return rows

if __name__ == '__main__':
    main(sys.argv[1])
