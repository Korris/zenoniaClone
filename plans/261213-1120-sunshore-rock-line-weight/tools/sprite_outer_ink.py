"""Outer outline width of a sprite (alpha): from each silhouette pixel march inward along the alpha gradient while the pixel is ink
(luma < THR, alpha > 128). Median / p75 of run lengths (src px) x scale = screen px. Also prints the opaque bbox height.
Usage: sprite_outer_ink.py <png> [x0,y0,x1,y1 crop] [--scale s] [--thr 90]"""
import sys, numpy as np
from PIL import Image
from scipy import ndimage
args = sys.argv[1:]; scale = 1.0; thr = 90.0
if '--scale' in args: i = args.index('--scale'); scale = float(args[i+1]); del args[i:i+2]
if '--thr' in args: i = args.index('--thr'); thr = float(args[i+1]); del args[i:i+2]
im = Image.open(args[0]).convert('RGBA')
if len(args) > 1: im = im.crop(tuple(int(v) for v in args[1].split(',')))
a = np.asarray(im).astype(float)
al = a[..., 3] > 128
luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]
ink = al & (luma < thr)
edge = al & ~ndimage.binary_erosion(al)
sm = ndimage.gaussian_filter(al.astype(float), 1.5)
gy, gx = np.gradient(sm)
ys, xs = np.nonzero(edge)
runs = []
for y, x in zip(ys[::3], xs[::3]):
    n = np.hypot(gx[y, x], gy[y, x])
    if n < 1e-3: continue
    dx, dy = gx[y, x] / n, gy[y, x] / n          # gradient points into the opaque side
    k = 0
    while k < 14:
        yy, xx = int(round(y + dy * k)), int(round(x + dx * k))
        if not (0 <= yy < al.shape[0] and 0 <= xx < al.shape[1]) or not ink[yy, xx]: break
        k += 1
    if k > 0: runs.append(k)
runs = np.array(runs)
rows = np.nonzero(al.any(axis=1))[0]
print('%s: outer ink median %.1f p75 %.1f src px -> screen median %.1f p75 %.1f (n=%d, inked edge %.0f%%) bbox h %d' % (
    args[0].split('/')[-1], np.median(runs), np.percentile(runs, 75), np.median(runs)*scale, np.percentile(runs, 75)*scale, len(runs),
    100*len(runs)/max(1, len(ys[::3])), rows[-1]-rows[0]+1 if len(rows) else 0))
