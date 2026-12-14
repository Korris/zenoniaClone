"""Outer outline width of the rocks / cliffs painted in the ground: from every open-ground pixel (rows outline pass: sand / grass / plateau
top / water) that touches ink, march away from the ground (mask gradient) counting ink pixels (luma < THR). Median / p75 x 1.8 = screen px.
The ground mask is always taken from the BEFORE picture so before / after are measured on the same edges.
Usage: ground_outer_ink.py <img> name:x0,y0,x1,y1 ... [--thr 90]"""
import sys, importlib.util, numpy as np
from PIL import Image
from scipy import ndimage
spec = importlib.util.spec_from_file_location('t', 'D:/zenoniaClone/Tools/thin-sunshore-ground-outlines.py'); t = importlib.util.module_from_spec(spec); spec.loader.exec_module(t)
args = sys.argv[1:]; thr = 90.0
if '--thr' in args: i = args.index('--thr'); thr = float(args[i+1]); del args[i:i+2]
before = np.asarray(Image.open(t.SRC).convert('RGB')).astype(np.float32) / 255
GROUND = t.open_ground(before)
img = np.asarray(Image.open(args[0]).convert('RGB')).astype(float)
for spec_ in args[1:]:
    name, box = spec_.split(':'); x0, y0, x1, y1 = (int(v) for v in box.split(','))
    bf = before[y0:y1, x0:x1]
    ground = GROUND[y0:y1, x0:x1]
    bink = (bf.max(axis=2) < t.INK_V)
    ground = ndimage.binary_erosion(ground, iterations=1) & ~bink
    a = img[y0:y1, x0:x1]; luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]; ink = luma < thr
    edge = ground & ndimage.binary_dilation(~ground, iterations=1)
    sm = ndimage.gaussian_filter(ground.astype(float), 2.0); gy, gx = np.gradient(sm)
    runs = []
    ys, xs = np.nonzero(edge)
    for y, x in zip(ys[::2], xs[::2]):
        n = np.hypot(gx[y, x], gy[y, x])
        if n < 1e-3: continue
        dx, dy = -gx[y, x] / n, -gy[y, x] / n
        k0 = None; k = 0
        for s in range(1, 20):
            yy, xx = int(round(y + dy * s)), int(round(x + dx * s))
            if not (0 <= yy < ink.shape[0] and 0 <= xx < ink.shape[1]): break
            if ink[yy, xx]: k += 1; k0 = s if k0 is None else k0
            elif k0 is not None: break
            elif s > 6: break
        if k: runs.append(k)
    runs = np.array(runs)
    print('%-14s outer ink median %.1f p75 %.1f src px -> screen median %.1f p75 %.1f (n=%d)' % (name, np.median(runs), np.percentile(runs, 75), np.median(runs)*1.8, np.percentile(runs, 75)*1.8, len(runs)))
