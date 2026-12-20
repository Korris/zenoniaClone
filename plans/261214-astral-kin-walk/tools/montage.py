import sys
from PIL import Image
pre, out = sys.argv[1], sys.argv[2]
n = int(sys.argv[3]) if len(sys.argv) > 3 else 8
box = tuple(int(v) for v in sys.argv[4].split(',')) if len(sys.argv) > 4 else (440, 160, 840, 560)
ims = [Image.open('%s_%d.png' % (pre, i + 1)).convert('RGB').crop(box) for i in range(n)]
o = Image.new('RGB', (ims[0].width * n, ims[0].height))
for i, im in enumerate(ims): o.paste(im, (i * im.width, 0))
o.save(out)
