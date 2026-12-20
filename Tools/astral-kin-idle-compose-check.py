"""Compose the layered idle-down (tail behind, shared body, race head) in a 372 x (401+HEADROOM) frame and compare with a reference
whole figure of the same frame: writes OUT-composite.png, OUT-sbs.png (ref | composite, 2x) and OUT-neck.png (chin / nape / collar 5x).
usage: python Tools/astral-kin-idle-compose-check.py BODY(401) HEAD TAIL REF OUT [HEADROOM=120]"""
import sys
import numpy as np
from PIL import Image, ImageDraw
body, head, tail, ref, out = sys.argv[1:6]
HR = int(sys.argv[6]) if len(sys.argv) > 6 else 120
W, H = 372, 401 + HR
def pad(p):
    im = Image.open(p).convert('RGBA')
    if im.height == H: return im
    c = Image.new('RGBA', (W, H), (0, 0, 0, 0)); c.alpha_composite(im, (0, H - im.height)); return c
c = Image.new('RGBA', (W, H), (0, 0, 0, 0))
for p in (tail, body, head): c.alpha_composite(pad(p))
c.save(out + '-composite.png')
r = pad(ref)
def on(im, col=(150, 160, 150, 255)):
    b = Image.new('RGBA', im.size, col); b.alpha_composite(im); return b
s = Image.new('RGBA', (W * 4 + 20, H * 2), (40, 40, 48, 255))
s.alpha_composite(on(r).resize((W * 2, H * 2), Image.NEAREST), (0, 0)); s.alpha_composite(on(c).resize((W * 2, H * 2), Image.NEAREST), (W * 2 + 20, 0))
s.save(out + '-sbs.png')
box = (120, HR + 120, 260, HR + 215); S = 5
st = Image.new('RGBA', ((box[2] - box[0]) * S * 2 + 10, (box[3] - box[1]) * S), (40, 40, 48, 255))
for i, im in enumerate((r, c)):
    st.alpha_composite(on(im).crop(box).resize(((box[2] - box[0]) * S, (box[3] - box[1]) * S), Image.NEAREST), (i * ((box[2] - box[0]) * S + 10), 0))
d = ImageDraw.Draw(st)
for y in range(box[1], box[3], 5):
    yy = (y - box[1]) * S
    d.line([(0, yy), (st.width, yy)], fill=(255, 0, 0, 90) if y % 10 == 0 else (0, 0, 0, 40))
    if y % 10 == 0: d.text((2, yy + 1), str(y - HR), fill=(255, 255, 0, 255))
st.save(out + '-neck.png')
