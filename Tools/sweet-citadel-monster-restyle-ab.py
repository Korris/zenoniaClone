"""A/B of a restyled Sweet Citadel monster at TRUE in-game scale, pasted into real in-game captures (1600x900) next to the lion hero.

Scale 0.39 = sheet px -> capture px, measured by template matching a live Sugar Knight walk frame in
plans/reports/sweet-citadel2-v6-ground-sample/sc2-v6-knight-field_1.png (16/12/2026). Shadow = contact + cast blob like
GroundShadowBlobs (MapEnvironmentProfile Sweet Citadel #684B58, multiply, cast down-right).

  python Tools/sweet-citadel-monster-restyle-ab.py <id> <old_dir> <new_dir> <out_prefix> [row] [col] [sheet]
Writes <out_prefix>-new-ground.png / -old-ground.png (+ -zoom2x crops): OLD knight left, NEW knight right of the hero.
"""
import os, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFilter

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SCALE = 0.39            # Sugar Knight (RenderScale 0.93); other monsters: 0.39 / 0.93 x their RenderScale (env AB_RENDER_SCALE)
if os.environ.get('AB_RENDER_SCALE'):
    SCALE = 0.39 / 0.93 * float(os.environ['AB_RENDER_SCALE'])
SHADOW = (0x68, 0x4B, 0x58)
# capture, hero feet (x, y), slots for old / new monster feet (x, y)
SCENES = {
    'new-ground': ('plans/reports/sweet-citadel2-v6-ground-sample/sc2-v6-knight-field_1.png', (950, 493), (1190, 493)),
    'old-ground': ('plans/reports/shadow-unify-v54/after/sc2-knight-field_1.png', (1000, 495), (1230, 495)),
}
HERO_FEET = {'new-ground': (795, 493), 'old-ground': (792, 495)}
# another monster's field: AB_CAPTURE=path (relative to repo) AB_HERO=x,y AB_SLOTS=x1,y1,x2,y2 -> one scene 'field'
if os.environ.get('AB_CAPTURE'):
    _h = [int(v) for v in os.environ['AB_HERO'].split(',')]
    _s = [int(v) for v in os.environ['AB_SLOTS'].split(',')]
    SCENES = {'field': (os.environ['AB_CAPTURE'], (_s[0], _s[1]), (_s[2], _s[3]))}
    HERO_FEET = {'field': tuple(_h)}


def frame(path, r, c, C):
    im = Image.open(path).convert('RGBA').crop((c * C, r * C, (c + 1) * C, (r + 1) * C))
    n = round(C * SCALE)
    im = im.resize((n, n), Image.LANCZOS)
    a = np.asarray(im)[..., 3] > 60
    ys, xs = np.nonzero(a)
    return im, int(ys.max()) + 1, (int(xs.min()) + int(xs.max())) / 2, int(xs.max() - xs.min()), int(ys.max() - ys.min())


def shadow(base, fx, fy, w, h):
    m = Image.new('L', base.size, 0)
    d = ImageDraw.Draw(m)
    cw, ch = w * .62, h * .13
    d.ellipse((fx - cw / 2, fy - ch / 2, fx + cw / 2, fy + ch / 2), fill=int(255 * .38))
    cast = Image.new('L', base.size, 0)
    dc = ImageDraw.Draw(cast)
    L = h * .41
    dc.ellipse((fx - cw * .35, fy - ch * .4, fx + L * .8, fy + ch * .9), fill=int(255 * .2))
    m = Image.fromarray(np.maximum(np.asarray(m.filter(ImageFilter.GaussianBlur(3))), np.asarray(cast.filter(ImageFilter.GaussianBlur(5)))))
    b = np.asarray(base.convert('RGB'), np.float32)
    k = np.asarray(m, np.float32)[..., None] / 255
    mul = b * (np.array(SHADOW, np.float32) / 255)
    return Image.fromarray((b + (mul - b) * k).astype(np.uint8)).convert('RGBA')


def main(mid, old_dir, new_dir, out, r=0, c=0, sheet='%s-idle.png'):
    C = 512 if 'attack' in sheet else 384
    for name, (cap, slot_old, slot_new) in SCENES.items():
        base = Image.open(os.path.join(ROOT, cap)).convert('RGBA')
        for d, (fx, fy), lab in ((old_dir, slot_old, 'OLD'), (new_dir, slot_new, 'NEW')):
            im, bot, cx, w, h = frame(os.path.join(d, sheet % mid), r, c, C)
            base = shadow(base, fx, fy, w, h)
            base.alpha_composite(im, (round(fx - cx), fy - bot))
            ImageDraw.Draw(base).text((fx - 10, fy + 8), lab, fill=(60, 40, 50, 255))
        o = '%s-%s.png' % (out, name)
        base.convert('RGB').save(o)
        hx, hy = HERO_FEET[name]
        top = min(hy, slot_old[1], slot_new[1]) - round(300 * SCALE / .39 * .93) if SCALE > .45 else hy - 260
        bot = max(hy, slot_old[1], slot_new[1]) + 60
        crop = base.crop((hx - 120, top, hx - 120 + 760, bot))
        crop.resize((crop.width * 2, crop.height * 2), Image.NEAREST).convert('RGB').save(o.replace('.png', '-zoom2x.png'))
        print(o)


if __name__ == '__main__':
    a = sys.argv[1:]
    main(a[0], a[1], a[2], a[3], *(int(x) for x in a[4:6]), *(a[6:7]))
