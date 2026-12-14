"""Ink line width (px): ink = luma < THR (near-black outline ink), blobs >= 30 px; width on medial ridge = 2*EDT - 1.
Prints median / p75 / p90 (x scale). Usage: ink_width.py <img> [--thr 70] name:x0,y0,x1,y1[:scale] ..."""
import sys, numpy as np
from PIL import Image
from scipy import ndimage

def ink_widths(im, thr):
    a = np.asarray(im.convert('RGBA')).astype(float)
    luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]
    m = (luma < thr) & (a[...,3] > 128)
    lab, n = ndimage.label(m)
    if n == 0: return np.array([])
    sizes = ndimage.sum(m, lab, range(1, n+1))
    keep = np.isin(lab, np.where(sizes >= 30)[0] + 1)
    dt = ndimage.distance_transform_edt(keep)
    ridge = keep & (dt >= ndimage.maximum_filter(dt, size=3) - 1e-6)
    return 2*dt[ridge] - 1

if __name__ == '__main__':
    args = sys.argv[1:]; thr = 70.0
    if '--thr' in args: i = args.index('--thr'); thr = float(args[i+1]); del args[i:i+2]
    im = Image.open(args[0])
    for spec in args[1:]:
        p = spec.split(':'); box = tuple(int(v) for v in p[1].split(',')) if p[1] != 'all' else (0, 0) + im.size
        s = float(p[2]) if len(p) > 2 else 1.0
        w = ink_widths(im.crop(box), thr) * s
        if len(w) == 0: print(p[0], 'none'); continue
        print('%-16s n=%5d median %.1f  p75 %.1f  p90 %.1f' % (p[0], len(w), np.median(w), np.percentile(w,75), np.percentile(w,90)))
