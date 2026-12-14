"""Before/after crops of the joined ground at in-game screen scale (x1.8 bilinear), with a palm prop pasted in for line-weight comparison.
Usage: compare_sheet.py <after.png (full joined or crop)> <out.png> x0,y0,x1,y1 [--crop-input] [palm_x,palm_y in crop px]"""
import sys
from PIL import Image
before_p = 'D:/zenoniaClone/docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v2-joined-5760.png'
after_p, out, box = sys.argv[1], sys.argv[2], tuple(int(v) for v in sys.argv[3].split(','))
crop_in = '--crop-input' in sys.argv
rest = [a for a in sys.argv[4:] if not a.startswith('--')]
px, py = (int(v) for v in rest[0].split(',')) if rest else (40, box[3] - box[1] - 10)
b = Image.open(before_p).convert('RGBA').crop(box)
a = Image.open(after_p).convert('RGBA'); a = a if crop_in else a.crop(box)
palm = Image.open('D:/zenoniaClone/Assets/Resources/Sprites/village/props/ssbPalmTallA.png').convert('RGBA')
palm = palm.resize((round(palm.width * 40 / 64), round(palm.height * 40 / 64)), Image.LANCZOS)
for im in (b, a): im.alpha_composite(palm, (px - palm.width // 2, py - palm.height))
w, h = b.size
s = Image.new('RGB', (w * 2 + 6, h), (0, 0, 0)); s.paste(b.convert('RGB'), (0, 0)); s.paste(a.convert('RGB'), (w + 6, 0))
s.resize((round(s.width * 1.8), round(h * 1.8)), Image.BILINEAR).save(out)
print(out)
