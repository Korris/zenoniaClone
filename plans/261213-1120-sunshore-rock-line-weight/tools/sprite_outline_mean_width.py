"""Mean outer outline width of a sprite = area / centreline length of the ink (luma < THR) lying in the silhouette band (<= 7 px inside
the alpha edge), x scale = screen px. Same definition as Tools/thin-sunshore-ground-outlines.py --stats.
Usage: sprite_outline_mean_width.py <png> [x0,y0,x1,y1] --scale s [--thr 90]"""
import sys, importlib.util, numpy as np
from PIL import Image
from scipy import ndimage
spec = importlib.util.spec_from_file_location('t', 'D:/zenoniaClone/Tools/thin-sunshore-ground-outlines.py'); t = importlib.util.module_from_spec(spec); spec.loader.exec_module(t)
args = sys.argv[1:]; scale = 1.0; thr = 90.0
if '--scale' in args: i = args.index('--scale'); scale = float(args[i+1]); del args[i:i+2]
if '--thr' in args: i = args.index('--thr'); thr = float(args[i+1]); del args[i:i+2]
im = Image.open(args[0]).convert('RGBA')
if len(args) > 1: im = im.crop(tuple(int(v) for v in args[1].split(',')))
a = np.asarray(im).astype(float); al = a[..., 3] > 128
luma = 0.299*a[...,0] + 0.587*a[...,1] + 0.114*a[...,2]
band = al & (ndimage.distance_transform_edt(al) <= 7)
ink = band & (luma < thr)
lab, n = ndimage.label(ink); edge = al & ~ndimage.binary_erosion(al)
touch = np.unique(lab[edge & ink]); ink = np.isin(lab, touch[touch > 0])
sk = t.zhang_suen(ink)
w = ink.sum() / max(1, sk.sum())
print('%-28s outer outline mean width %.2f src px -> %.1f screen px' % (args[0].split('/')[-1], w, w * scale))
