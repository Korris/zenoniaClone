"""Contact sheet of recorded game frames (--record-frames ... --record-every 2 = 33 ms) for motion review: crop box x zoom, frame number +
time on every cell, 6 per row.  python Tools/motion-contact-sheet.py <frames_dir> <x0,y0,x1,y1> <first> <count> <out.png> [zoom=2] [step=1]"""
import sys
from PIL import Image, ImageDraw

d, box, first, count, out = sys.argv[1], [int(v) for v in sys.argv[2].split(',')], int(sys.argv[3]), int(sys.argv[4]), sys.argv[5]
zoom = float(sys.argv[6]) if len(sys.argv) > 6 else 2.0
step = int(sys.argv[7]) if len(sys.argv) > 7 else 1
w, h = round((box[2] - box[0]) * zoom), round((box[3] - box[1]) * zoom)
cols = 6
rows = (count + cols - 1) // cols
sheet = Image.new('RGB', (cols * w, rows * (h + 16)), (40, 40, 40))
dr = ImageDraw.Draw(sheet)
for k in range(count):
    i = first + k * step
    im = Image.open('%s/frame_%05d.png' % (d, i)).convert('RGB').crop(box).resize((w, h), Image.NEAREST)
    x, y = (k % cols) * w, (k // cols) * (h + 16)
    sheet.paste(im, (x, y + 16))
    dr.text((x + 4, y + 2), 'f%d  %d ms' % (i, round(i * 1000 / 30)), fill=(255, 255, 255))
sheet.save(out)
print(out, sheet.size)
