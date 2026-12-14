"""Integrated ink width (px): black top-hat th = grey_closing(luma, disc R) - luma (darkness below the local fill);
line pixels = th > 35; width = sum(th on lines) / p90(th on lines) / centreline length (Zhang-Suen skeleton of the line mask).
= the width of a solid line of the line's own contrast holding the same total darkness: robust to anti-aliasing / bilinear softening.
Usage: ink_width2.py <img> name:x0,y0,x1,y1|all[:scale] ..."""
import sys, importlib.util, numpy as np
from PIL import Image
from scipy import ndimage
spec = importlib.util.spec_from_file_location('t', 'D:/zenoniaClone/Tools/thin-sunshore-ground-outlines.py'); t = importlib.util.module_from_spec(spec); spec.loader.exec_module(t)

def disc(r):
    y, x = np.ogrid[-r:r+1, -r:r+1]; return x*x + y*y <= r*r

def width(im, R=8):
    a = np.asarray(im.convert('RGB')).astype(float)
    luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]
    th = ndimage.grey_closing(luma, footprint=disc(R)) - luma
    m = th > 35
    lab, n = ndimage.label(m); sizes = ndimage.sum(m, lab, range(1, n+1)); m = np.isin(lab, np.where(sizes >= 20)[0] + 1)
    sk = t.zhang_suen(m)
    return th[m].sum() / np.percentile(th[m], 90) / max(1, sk.sum())

if __name__ == '__main__':
    im = Image.open(sys.argv[1])
    for spec in sys.argv[2:]:
        p = spec.split(':'); box = (0, 0) + im.size if p[1] == 'all' else tuple(int(v) for v in p[1].split(','))
        c = im.crop(box); s = float(p[2]) if len(p) > 2 else 1.0
        if s != 1.0: c = c.convert('RGB').resize((round(c.width*s), round(c.height*s)), Image.BILINEAR)
        print('%-14s integrated ink width %.2f px' % (p[0], width(c)))
