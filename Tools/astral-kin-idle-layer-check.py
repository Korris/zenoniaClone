"""Composite idle-down layers (tail behind, body, head on top) and compare with the approved V1.3 whole figure:
writes composite PNG + a zoom strip of chin / nape / collar (approved | composite) and prints head x / neck metrics.
usage: python Tools/astral-kin-idle-layer-check.py BODY HEAD TAIL OUT_PREFIX [REF]"""
import sys
import numpy as np
from PIL import Image, ImageDraw
body, head, tail, out = sys.argv[1:5]
ref = sys.argv[5] if len(sys.argv) > 5 else 'D:/zenoniaClone/Assets/ArtLibrary/classes/warrior/astral-kin-v11/warrior-lion-idle-v11.png'
c = Image.new('RGBA', (372, 401), (0, 0, 0, 0))
for p in (tail, body, head):
    c.alpha_composite(Image.open(p).convert('RGBA'))
c.save(out + '-composite.png')
r = Image.open(ref).convert('RGBA')
def skin_metrics(im):
    a = np.asarray(im).astype(int)
    R, G, B, A = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    skin = (R > 215) & (G > 165) & (B > 125) & (R - B > 35) & (R - B < 115) & (A > 200)
    face = skin[90:200, 140:240]
    ys, xs = np.where(face)
    return dict(face_x=round(xs.mean() + 140, 1), skin_bottom=int(ys.max() + 90))
print('approved', skin_metrics(r), 'composite', skin_metrics(c))
box = (120, 120, 260, 215); S = 5
strip = Image.new('RGBA', ((box[2] - box[0]) * S * 2 + 10, (box[3] - box[1]) * S), (40, 40, 48, 255))
for i, im in enumerate((r, c)):
    bg = Image.new('RGBA', im.size, (150, 160, 150, 255)); bg.alpha_composite(im)
    strip.alpha_composite(bg.crop(box).resize(((box[2] - box[0]) * S, (box[3] - box[1]) * S), Image.NEAREST), (i * ((box[2] - box[0]) * S + 10), 0))
d = ImageDraw.Draw(strip)
for y in range(box[1], box[3], 5):
    yy = (y - box[1]) * S
    d.line([(0, yy), (strip.width, yy)], fill=(255, 0, 0, 90) if y % 10 == 0 else (0, 0, 0, 40))
    if y % 10 == 0: d.text((2, yy + 1), str(y), fill=(255, 255, 0, 255))
strip.save(out + '-neck-strip.png')
