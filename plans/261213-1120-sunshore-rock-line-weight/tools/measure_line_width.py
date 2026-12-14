"""Outline width (px) of dark ink lines in a crop.
Dark line = black top-hat (grey closing - luma) > T with a disc larger than the widest line, so broad shadow areas are not lines.
Width on the medial ridge = 2*EDT - 1. Reports median / p75 of ridge widths over line blobs >= 30 px.
Usage: measure_line_width.py <img> name:x0,y0,x1,y1[:scale] ...   (scale multiplies widths, e.g. source px -> screen px)"""
import sys, numpy as np
from PIL import Image
from scipy import ndimage

def disc(r):
    y, x = np.ogrid[-r:r+1, -r:r+1]; return x*x + y*y <= r*r

def line_widths(rgb, T=45, R=12):
    a = np.asarray(rgb.convert('RGB')).astype(float)
    luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]
    th = ndimage.grey_closing(luma, footprint=disc(R)) - luma
    m = (th > T) & (luma < 120)
    lab, n = ndimage.label(m)
    if n == 0: return np.array([]), 0
    sizes = ndimage.sum(m, lab, range(1, n+1))
    keep = np.isin(lab, np.where(sizes >= 30)[0] + 1)
    dt = ndimage.distance_transform_edt(keep)
    mx = ndimage.maximum_filter(dt, size=3)
    ridge = keep & (dt >= mx - 1e-6)
    return 2*dt[ridge] - 1, keep.mean()

if __name__ == '__main__':
    im = Image.open(sys.argv[1])
    for spec in sys.argv[2:]:
        p = spec.split(':'); name = p[0]; box = tuple(int(v) for v in p[1].split(',')); s = float(p[2]) if len(p) > 2 else 1.0
        w, cov = line_widths(im.crop(box))
        if len(w) == 0: print(name, 'none'); continue
        w = w * s
        print('%-16s n=%5d median %.1f  p75 %.1f  p90 %.1f  ink%% %.1f' % (name, len(w), np.median(w), np.percentile(w,75), np.percentile(w,90), cov*100))
