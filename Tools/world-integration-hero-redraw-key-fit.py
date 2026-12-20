"""Key #00FF00, fit the ChatGPT redraw onto the current warrior-lion.png canvas (372x401, pivot bottom-centre)."""
import sys, numpy as np
from PIL import Image
from scipy import ndimage
raw, out = sys.argv[1], sys.argv[2]
CUR = 'D:/zenoniaClone/Assets/Resources/Sprites/astral-kin/warrior-lion.png'
im = np.asarray(Image.open(raw).convert('RGB')).astype(float)
r, g, b = im[..., 0], im[..., 1], im[..., 2]
gd = g - np.maximum(r, b)                      # green dominance
key = gd > 60
# only background connected to the border counts as key (keeps green-free interior safe anyway)
lab, n = ndimage.label(key)
border = set(np.unique(np.concatenate([lab[0], lab[-1], lab[:, 0], lab[:, -1]]))) - {0}
bg = np.isin(lab, list(border))
# soft alpha on the 2 px rim: alpha from green dominance
alpha = np.where(bg, 0.0, 1.0)
rim = ndimage.binary_dilation(bg, iterations=2) & ~bg
a_rim = np.clip(1 - (gd - 15) / 120.0, 0, 1)
alpha[rim] = np.minimum(alpha[rim], a_rim[rim])
# despill: clamp green to max(r,b) where green dominates on kept pixels
rgb = im.copy()
sp = (alpha > 0) & (gd > 0)
rgb[..., 1][sp] = np.maximum(r, b)[sp]
rgba = np.dstack([rgb, alpha * 255]).clip(0, 255).astype(np.uint8)
src = Image.fromarray(rgba, 'RGBA')
src = src.crop(src.getchannel('A').point(lambda v: 255 if v > 40 else 0).getbbox())
cur = Image.open(CUR).convert('RGBA')
ca = np.asarray(cur)[..., 3] > 40
ys, xs = np.where(ca); cur_h = ys.max() - ys.min() + 1
# scale by total height (hair top -> sole), then search x shift for best alpha IoU (feet on row 400)
best = None
for k in np.arange(0.97, 1.0001, 0.005):
    h = round(cur_h * k); s = h / src.height; w = round(src.width * s)
    t = src.resize((w, h), Image.LANCZOS)
    ta = np.asarray(t)[..., 3] > 40
    for x0 in range(-40, cur.width - w + 41, 1):
        canvas = np.zeros_like(ca)
        y0 = cur.height - h
        xs0, xs1 = max(0, x0), min(cur.width, x0 + w)
        canvas[y0:, xs0:xs1] = ta[:, xs0 - x0:xs1 - x0]
        iou = (canvas & ca).sum() / (canvas | ca).sum()
        if best is None or iou > best[0]: best = (iou, k, x0, w, h)
iou, k, x0, w, h = best
t = src.resize((w, h), Image.LANCZOS)
outim = Image.new('RGBA', cur.size, (0, 0, 0, 0)); outim.alpha_composite(t, (x0, cur.height - h)) if x0 >= 0 else outim.paste(t, (x0, cur.height - h), t)
outim.save(out)
print('iou %.3f heightK %.2f x0 %d size %dx%d' % best[0:1] + best[1:] if False else ('iou', round(iou,3), 'k', round(k,2), 'x0', x0, 'w', w, 'h', h))
