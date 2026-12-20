"""Re-render the layered idle-down keys exactly as AstralKinWalkFigure.Idle.cs places them (warrior-walk.json `idleDown`), per race and
frame: body + fingers + front overlay squashed / leaned about the sole, head / tail / sword unscaled at the transformed anchors, so the
exported data can be checked without Unity.
usage: python Tools/astral-kin-idle-render-from-json.py OUT_PREFIX [frame | all]   (all: one sheet, rows = races, columns = key frames)"""
import json
import math
import os
import sys

from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, 'Assets', 'Resources')
d = json.load(open(os.path.join(RES, 'Data', 'astral-kin', 'warrior-walk.json'), encoding='utf-8'))
idle, sw = d['idleDown'], d['sword']
FW, FH = idle['frameW'], idle['frameH']
HR, PADX = 150, 40
CW, CH = int(FW) + 2 * PADX, int(FH) + HR
_cache = {}


def load(p):
    if p not in _cache:
        _cache[p] = Image.open(os.path.join(RES, p + '.png')).convert('RGBA')
    return _cache[p]


def xf(p, sq, lean):
    """Idle-frame point -> canvas px after squash (about the sole centre) and lean (deg CCW, y down on screen)."""
    x, y = (p[0] - FW / 2) * sq[0], (FH - p[1]) * sq[1]
    a = math.radians(lean)
    xr, yr = x * math.cos(a) - y * math.sin(a), x * math.sin(a) + y * math.cos(a)
    return CW / 2 + xr, HR + FH - yr


def put(c, img, pivot, at, rot):
    big = Image.new('RGBA', (1000, 1000), (0, 0, 0, 0))
    big.alpha_composite(img, (int(500 - pivot[0]), int(500 - pivot[1])))
    if rot:
        big = big.rotate(rot, resample=Image.BICUBIC)
    c.alpha_composite(big, (int(round(at[0] - 500)), int(round(at[1] - 500))))


def full_frame(img, sq, lean):
    """A full idle-frame image (pivot bottom centre) squashed + leaned like the body renderer."""
    w, h = img.size
    s = img.resize((max(1, round(w * sq[0])), max(1, round(h * sq[1]))), Image.BICUBIC)
    big = Image.new('RGBA', (1200, 1200), (0, 0, 0, 0))
    big.alpha_composite(s, (600 - s.width // 2, 600 - s.height))
    if lean:
        big = big.rotate(lean, resample=Image.BICUBIC, center=(600, 600))
    out = Image.new('RGBA', (CW, CH), (0, 0, 0, 0))
    out.alpha_composite(big, (int(CW / 2 - 600), int(HR + FH - 600)))
    return out


def render(race, fi):
    fr = idle['frames'][fi]
    r = [x for x in idle['races'] if x['race'] == race][0]
    sq, lean = fr.get('squash') or [1, 1], fr.get('lean', 0.0)
    c = Image.new('RGBA', (CW, CH), (150, 160, 150, 255))
    hv = next((h for h in r['heads'] if h['name'] == fr.get('head')), r['heads'][0])
    tail = load(r['tailSprite'])
    if not r['tailFront']:
        put(c, tail, r['tailPivot'], xf(fr['hip'], sq, lean), fr['tailRot'] + lean)
    c.alpha_composite(full_frame(load(fr['body']), sq, lean))
    put(c, load(sw['sprite']), sw['pivot'], xf(fr['hand'], sq, lean), -fr['swordAngle'] + lean)
    c.alpha_composite(full_frame(load(fr['fingers']), sq, lean))
    put(c, load(hv['sprite']), hv['pivot'], xf(fr['neck'], sq, lean), fr['headRot'] + lean)
    if r['tailFront']:
        put(c, tail, r['tailPivot'], xf(fr['hip'], sq, lean), fr['tailRot'] + lean)
    if fr.get('front'):
        c.alpha_composite(full_frame(load(fr['front']), sq, lean))
    return c


out = sys.argv[1]
which = sys.argv[2] if len(sys.argv) > 2 else '0'
races = [x['race'] for x in idle['races']]
idx = list(range(len(idle['frames']))) if which == 'all' else [int(which)]
sheet = Image.new('RGBA', (CW * len(idx), CH * len(races)), (40, 40, 48, 255))
for ri, race in enumerate(races):
    for j, fi in enumerate(idx):
        sheet.alpha_composite(render(race, fi), (j * CW, ri * CH))
sheet.save(out + ('-all.png' if which == 'all' else '-f%s.png' % which))
