import sys
from PIL import Image, ImageDraw
src, out = sys.argv[1], sys.argv[2]
box = tuple(int(v) for v in sys.argv[3].split(','))
k = float(sys.argv[4]) if len(sys.argv) > 4 else 2
im = Image.open(src).convert('RGB').crop(box)
im = im.resize((int(im.width*k), int(im.height*k)), Image.NEAREST)
d = ImageDraw.Draw(im)
for y in range(box[1] - box[1] % 10, box[3], 10):
    yy = (y - box[1]) * k
    w = 30 if y % 50 == 0 else 10
    d.line([(0, yy), (w, yy)], fill=(0, 0, 0))
    if y % 50 == 0: d.text((32, yy - 5), str(y), fill=(0, 0, 0))
for x in range(box[0] - box[0] % 50, box[2], 50):
    xx = (x - box[0]) * k
    d.line([(xx, 0), (xx, 15)], fill=(0, 0, 0)); d.text((xx + 2, 16), str(x), fill=(0, 0, 0))
im.save(out)
