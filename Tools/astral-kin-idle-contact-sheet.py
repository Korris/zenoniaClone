"""Numbered contact sheets + GIF of an idle capture (Tools/capture-astral-idle-parts.ps1): crops the hero at the screen centre, 2x, labels
each tile with the recorded frame index and its time (ms, 60 Hz x EVERY), FROM..TO frame range.
usage: python Tools/astral-kin-idle-contact-sheet.py DIR EVERY FROM TO [COLS]"""
import glob
import os
import sys

from PIL import Image, ImageDraw

d, every, a, b = sys.argv[1], int(sys.argv[2]), int(sys.argv[3]), int(sys.argv[4])
cols = int(sys.argv[5]) if len(sys.argv) > 5 else 8
fs = sorted(glob.glob(os.path.join(d, 'frame_*.png')))
box = (480 - 70, 270 - 125, 480 + 70, 270 + 40)
tiles = []
for i in range(a, min(b, len(fs))):
    t = Image.open(fs[i]).convert('RGB').crop(box).resize(((box[2] - box[0]) * 2, (box[3] - box[1]) * 2), Image.NEAREST)
    dr = ImageDraw.Draw(t)
    dr.rectangle([0, 0, 120, 18], fill=(0, 0, 0))
    dr.text((4, 3), '#%d  %d ms' % (i - a, round((i - a) * every * 1000 / 60.0)), fill=(255, 255, 0))
    tiles.append(t)
tw, th = tiles[0].size
rows = (len(tiles) + cols - 1) // cols
sheet = Image.new('RGB', (tw * cols, th * rows), (30, 30, 36))
for k, t in enumerate(tiles):
    sheet.paste(t, ((k % cols) * tw, (k // cols) * th))
name = os.path.basename(os.path.normpath(d))
sheet.save(os.path.join(os.path.dirname(os.path.normpath(d)), name + '-sheet.png'))
gif = [t.resize((tw // 2, th // 2)) for t in tiles]
gif[0].save(os.path.join(os.path.dirname(os.path.normpath(d)), name + '.gif'), save_all=True, append_images=gif[1:],
            duration=round(every * 1000 / 60.0), loop=0)
print(name, len(tiles), 'tiles', sheet.size)
