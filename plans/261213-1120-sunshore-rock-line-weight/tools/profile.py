"""Cross-section of an ink line: sample luma along a segment (x0,y0)->(x1,y1) (1 px steps, bilinear), report the dark run width
= samples darker than halfway between the darkest sample and the darker of the two flank medians (FWHM-like)."""
import sys, numpy as np
from PIL import Image
from scipy import ndimage

def fwhm(luma, x0, y0, x1, y1):
    n = int(round(np.hypot(x1-x0, y1-y0))) + 1
    xs, ys = np.linspace(x0, x1, n), np.linspace(y0, y1, n)
    v = ndimage.map_coordinates(luma, [ys, xs], order=1)
    k = max(3, n // 6)
    flank = min(np.median(v[:k]), np.median(v[-k:]))
    mn = v.min(); half = (mn + flank) / 2
    i = int(v.argmin()); a = i; b = i
    while a > 0 and v[a-1] < half: a -= 1
    while b < n-1 and v[b+1] < half: b += 1
    return (b - a + 1), mn, flank

def load(f):
    a = np.asarray(Image.open(f).convert('RGB')).astype(float)
    return 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]

if __name__ == '__main__':
    luma = load(sys.argv[1])
    for spec in sys.argv[2:]:
        name, seg = spec.split(':'); x0, y0, x1, y1 = [float(t) for t in seg.split(',')]
        w, mn, fl = fwhm(luma, x0, y0, x1, y1)
        print('%-12s width %d  (min %.0f flank %.0f)' % (name, w, mn, fl))
