"""Astral Kin Warrior IDLE DOWN as layers, World Integration V1.3 (16/12/2026).

User: "tạm thời làm idle down trước nhưng nhớ cắt đầu và đuôi ra vì nhân vật warrior thú này cho phép chọn theo loài vật nữa":
ONE shared body for every race + race head (ears, hair, neck stub) + race tail, same anchor scheme as the walk layers
(head pivot on the frame `neck`, tail pivot on the frame `hip`), so the Race button swaps only head + tail.

Sources: Assets/ArtLibrary/classes/warrior/astral-kin-v11/layers/ (ChatGPT 이은창 chat "Vẽ lại Warrior Lion"):
  body frames  BODY_FRAMES (372 x 401 idle frame, feet centre x 186, sole row 400)
  heads/tails  <race>-head*.png / <race>-tail*.png in the same frame (+ HEADROOM rows on top for the rabbit / fox ears)
Outputs:
  Resources/Sprites/astral-kin/idle/warrior-idle-down-body-f<i>.png, -fingers-f<i>.png (full frame)
  Resources/Sprites/astral-kin/idle/warrior-<race>-idle-down-head[-<variant>].png, warrior-<race>-idle-down-tail.png (cropped, pivot in json)
  Resources/Data/astral-kin/warrior-walk.json  key `idleDown` (AstralKinWalkFigure.Idle.cs); the rest of the json is left as it is
usage: python Tools/build-astral-kin-idle-down.py write
"""
import json
import os
import sys

import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, 'Assets', 'ArtLibrary', 'classes', 'warrior', 'astral-kin-v20' if os.environ.get('AK_IDLE_SRC') == 'v23' else 'astral-kin-v11', 'layers')  # AK_IDLE_SRC=v23: style V2.3 layers
OUT = os.path.join(ROOT, 'Assets', 'Resources', 'Sprites', 'astral-kin', 'idle')
JSON = os.path.join(ROOT, 'Assets', 'Resources', 'Data', 'astral-kin', 'warrior-walk.json')
RES = 'Sprites/astral-kin/idle/'
FW, FH = 372, 401
NECK = (192.0, 166.0)   # frame px: under the V1.3 chin, top of the stand collar (head pivot)
HIP = (186.0, 262.0)    # frame px: belt centre (tail pivot)
ORIG_FINGERS = os.path.join(ROOT, 'Assets', 'Resources', 'Sprites', 'astral-kin', 'walk', 'hand', 'warrior-hand-idle-lion.png')

# Body key frames (layers/, ChatGPT edits of the shared V2.3 body, Tools/astral-kin-idle-body-frame.py measured the anchors:
# boots locked on B0, neck / hip / grip found by template matching; B3's fist faces the camera, grip read on a grid).
# fingers: ('strip', dx, dy) = the old finger-strip mask moved by (dx, dy); ('disk', cx, cy, r) = the whole fist drawn over the sword.
# front: ('disk', cx, cy, r) = part of the body drawn OVER the head (B6: the hand at the mouth).
BODY_FRAMES = [
    dict(body='body-r1.png', hand=(135.7, 275.0), neck=NECK, hip=HIP, fingers=('strip', 2, 2), swordAngle=235.0, ms=400.0),      # B0 still
    dict(body='fun-B2.png', hand=(132.7, 277.0), neck=(185.0, 170.0), hip=(186.0, 263.0), fingers=('strip', -1, 4), swordAngle=235.0, ms=400.0),  # B2 proud
    dict(body='fun-B3.png', hand=(107.0, 212.0), neck=(198.0, 168.0), hip=(184.0, 261.0), fingers=('disk', 107, 211, 17), swordAngle=330.0, ms=400.0),  # B3 lift
    dict(body='fun-B6.png', hand=(137.7, 277.0), neck=(191.0, 172.0), hip=(186.0, 265.0), fingers=('strip', 4, 4), swordAngle=235.0, ms=400.0,
         front=('disk', 216, 186, 19)),                                                                                            # B6 sneeze
    # V3.1 transition frames (ChatGPT naturalness review 16/12: every arm change passes through an in-between)
    dict(body='fun-T1.png', hand=(135.7, 275.0), neck=(192.0, 166.0), hip=(186.0, 262.0), fingers=('strip', 2, 2), swordAngle=235.0, ms=400.0),   # T1 half proud
    dict(body='fun-T2.png', hand=(140.0, 232.0), neck=(198.0, 172.0), hip=(187.0, 263.0), fingers=('disk', 140, 231, 17), swordAngle=300.0, ms=400.0),  # T2 half lift
    dict(body='fun-T3.png', hand=(95.0, 298.0), neck=(159.0, 168.0), hip=(186.0, 260.0), fingers=('disk', 95, 298, 17), swordAngle=203.0, ms=400.0,
         headRotCW=-16.0),                                                                                                         # T3 heavy drop (upper body tilted)
    dict(body='fun-T4.png', hand=(135.7, 276.0), neck=(191.0, 167.0), hip=(186.0, 263.0), fingers=('strip', 2, 3), swordAngle=235.0, ms=400.0,
         front=('disk', 226, 205, 19)),                                                                                            # T4 half sneeze
    dict(body='fun-T5.png', hand=(101.0, 290.0), neck=(179.0, 171.0), hip=(182.0, 263.0), fingers=('disk', 101, 290, 17), swordAngle=218.0, ms=400.0,
         headRotCW=-7.0),                                                                                                          # T5 half balance (V3.2)
]
if os.environ.get('AK_IDLE_SRC') != 'v23':
    BODY_FRAMES = BODY_FRAMES[:1]
# Idle V3.1 "Little Hero, Big Sword", natural motion (ChatGPT review 16/12, warrior-idle-down-naturalness-review-chatgpt.txt): feet locked,
# only the upper body squashes / leans about the hip (shader AstralIdleWarp); every arm change goes through a T frame; the proud pose in
# half of the loops (main = A proud + B calm weight shift); body index: 0 B0, 1 B2, 2 B3, 3 B6, 4 T1, 5 T2, 6 T3, 7 T4, 8 T5.
# user 16/12: no smile (E1) anywhere; default face = eyes-open head; specials alternate (code)
MAIN = [  # user 16/12: plain standing, no lean / sway, no proud pose; breathing (~2 s) is done in code, so 1 s keys only set the special granularity
    dict(body=0, ms=1000),
    dict(body=0, ms=1000),
]
HEAVY = [  # "Kiếm nặng quá!"
    dict(body=0, ms=180, ease='in', squash=(1.0, 0.97)),
    dict(body=5, ms=190, squash=(1.0, 0.99)),
    dict(body=2, ms=300, ease='out', leanCW=2, tailRotCW=-8),
    dict(body=2, ms=80, sword=336, leanCW=2.5, tailRotCW=-8),   # tremble, two different beats
    dict(body=2, ms=60, sword=327, leanCW=1, tailRotCW=-6),
    dict(body=5, ms=70, ease='in', head='E2', sword=300),
    dict(body=8, ms=70, ease='in', head='E2', sword=240, leanCW=-1),      # T5: the left arm starts to swing out
    dict(body=6, ms=150, ease='out', head='E2', sword=203, squash=(1.0, 0.98), tailRotCW=-25, fx='swordImpact'),
    dict(body=6, ms=200, ease='back', head='E2', sword=203, tailRotCW=-20),
    dict(body=8, ms=120, head='E2', sword=218, squash=(1.0, 1.015), tailRotCW=4),  # T5 back: the left arm comes in through half way
    dict(body=0, ms=120, head='E2', squash=(1.0, 1.02), tailRotCW=10),
    dict(body=4, ms=130, tailRotCW=-4),
    dict(body=1, ms=450, headRotCW=-3, tailRotCW=-10),
    dict(body=4, ms=150),
    dict(body=0, ms=150),
]
SNEEZE = [  # "Hắt xì"
    dict(body=7, ms=130, head='E3'),
    dict(body=3, ms=230, ease='in', head='E3', headRotCW=-6, squash=(1.0, 1.02)),
    dict(body=3, ms=70, head='E3', headRotCW=-7, squash=(1.0, 1.025)),
    dict(body=3, ms=80, ease='in', head='E4', headRotCW=8, squash=(1.0, 0.97), tailRotCW=22, fx='sneeze'),
    dict(body=3, ms=160, ease='back', head='E4', headRotCW=4, squash=(1.0, 1.01), tailRotCW=10),
    dict(body=7, ms=140, head='E2', tailRotCW=-6),
    dict(body=0, ms=350, head='E2'),
    dict(body=0, ms=250),
]
# ChatGPT review 16/12 (fun 9,35 / style 9,12, DUYỆT): squash kept within 95-103 %, proud pose +10-15 %, falling sword tip above the sole
IDLE_TIMELINE = MAIN + HEAVY + SNEEZE
LOOP_LEN = len(MAIN)
SPECIALS = [dict(frames=list(range(len(MAIN), len(MAIN) + len(HEAVY))), weight=0.6),
            dict(frames=list(range(len(MAIN) + len(HEAVY), len(IDLE_TIMELINE))), weight=0.4)]
EXPRESSIONS = ['E1', 'E2', 'E3', 'E4']
RACES = {
    # race: head layer, tail layer, headroom rows of those layers, tail in front of the body
    'lion': ('lion-head-visible-r1.png', 'lion-tail-r1.png', 0, False),
    'rabbit': ('rabbit-head-r1.png', 'rabbit-tail-r1.png', 120, True),   # cotton tail on the hip, in front (approved idle)
    'fox': ('fox-head-r1.png', 'fox-tail-r1.png', 120, False),
}
if os.environ.get('AK_IDLE_SRC') == 'v23':
    RACES['lion'] = ('lion-head-visible-r1.png', 'lion-tail-r1-401.png', 0, False)


# race head moved (frame px, +y down) so every race shows the same neck as the approved lion (chin row 163, stand collar 166)
HEAD_SHIFT = {'rabbit': (0, 3)} if os.environ.get('AK_IDLE_SRC') == 'v23' else {}


def clean_green(im):
    """Key-colour leftovers (16/12: teal strands in enclosed hair pockets, green rims on the cape): soft ones go, solid ones lose the green."""
    a = np.asarray(im.convert('RGBA')).astype(int)
    r, g, b, al = a[..., 0], a[..., 1], a[..., 2], a[..., 3]
    m = (al > 0) & (g > r + 35) & (g >= b - 25) & (r < 140)
    a[..., 3] = np.where(m & (al < 160), 0, al)
    a[..., 1] = np.where(m, np.minimum(g, np.maximum(r, b)), g)
    # teal (green key mixed into blue / purple hair or cape): hue 150-195 -> the neighbouring blue-violet hue, same value / saturation
    import colorsys
    rgb = a[..., :3] / 255.0
    mx, mn = rgb.max(2), rgb.min(2)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    hsv = np.vectorize(lambda R, G, B: colorsys.rgb_to_hsv(R, G, B)[0], otypes=[float])
    sel = (a[..., 3] > 0) & (sat > 0.08)
    ys, xs = np.where(sel)
    if len(ys):
        h = hsv(rgb[ys, xs, 0], rgb[ys, xs, 1], rgb[ys, xs, 2]) * 360
        t = (h >= 150) & (h <= 195)
        for y, x in zip(ys[t], xs[t]):
            v, sv = mx[y, x], sat[y, x]
            a[y, x, :3] = (np.array(colorsys.hsv_to_rgb(245 / 360.0, sv, v)) * 255).round()
    return Image.fromarray(a.astype(np.uint8), 'RGBA')


# ChatGPT review 16/12 (rabbit 9,30 fidelity): head +6 % anchored at the chin, tail -9 % (scaled about the hip, so it also moves inwards)
HEAD_SCALE = {'rabbit': 1.06} if os.environ.get('AK_IDLE_SRC') == 'v23' else {}
TAIL_XFORM = {'rabbit': (0.91, (0, 0))}  # scaling about the hip pivot already pulls it ~6 px inwards if os.environ.get('AK_IDLE_SRC') == 'v23' else {}


def crop_layer(path, headroom, anchor, out_name, shift=(0, 0), scale=1.0):
    """Crop a frame layer to its alpha box (+2 px); pivot = anchor (frame px) in the cropped image (top-left origin)."""
    im = clean_green(Image.open(os.path.join(SRC, path)))
    a = np.asarray(im)[..., 3]
    ys, xs = np.where(a > 0)
    x0, y0 = max(0, xs.min() - 2), max(0, ys.min() - 2)
    x1, y1 = min(im.width, xs.max() + 3), min(im.height, ys.max() + 3)
    c = im.crop((x0, y0, x1, y1))
    px, py = anchor[0] - shift[0] - x0, anchor[1] - shift[1] + headroom - y0
    if scale != 1.0:  # scale about the pivot (the pivot stays on the anchor)
        c = c.resize((round(c.width * scale), round(c.height * scale)), Image.LANCZOS)
        px, py = px * scale, py * scale
    c.save(os.path.join(OUT, out_name + '.png'))
    return [round(px, 2), round(py, 2)], c.width, c.height


def fingers(body_path, spec, out_name, vs=1.0):
    """Overlay cut from this body: ('strip', dx, dy) = the old approved finger-strip mask moved onto this fist; ('disk', cx, cy, r) =
    the body's pixels inside a soft disk (a whole fist / hand drawn over the sword or the head)."""
    b = np.asarray(clean_green(Image.open(os.path.join(SRC, body_path)))).copy()
    if spec[0] == 'strip':
        o = np.asarray(Image.open(ORIG_FINGERS).convert('RGBA'))
        m = np.roll(np.roll(o[..., 3], spec[2], 0), spec[1], 1)
    else:
        _, cx, cy, r = spec
        yy, xx = np.mgrid[0:b.shape[0], 0:b.shape[1]]
        d = np.sqrt((xx - cx) ** 2 + (yy - cy) ** 2)
        m = (np.clip((r - d) / 2.0 + 0.5, 0, 1) * 255).astype(np.uint8)
    b[..., 3] = np.minimum(b[..., 3], m)
    vstretch(Image.fromarray(b), vs).save(os.path.join(OUT, out_name + '.png'))


def vscale_of(f):
    """User 16/12 ("hình hắt xì ... nhìn nó lùn hơn"): ChatGPT drew some body frames with the collar / neck lower (B2 +4 px, B6 +6 px),
    so the whole hero looked shorter. Each body frame is stretched vertically about the sole so its neck sits on the approved row."""
    return (FH - NECK[1]) / float(FH - f['neck'][1])


def vstretch(img, vs):
    if abs(vs - 1.0) < 1e-4:
        return img
    w, h = img.size
    nh = round(h * vs)
    r = img.resize((w, nh), Image.LANCZOS)
    out = Image.new('RGBA', (w, h), (0, 0, 0, 0))
    out.alpha_composite(r.crop((0, nh - h, w, nh)) if nh >= h else r, (0, 0 if nh >= h else h - nh))
    return out


def vy(y, vs):
    return FH - (FH - y) * vs


def cape_fur_mask(body_png, hip_y, out_name):
    """AstralIdleWarp mask: R = cloak flanks below the hip (outside the legs / boots column) that sway with a lag,
    G = cream fur collar (rows 135-225) that wobbles 1-2 px. Soft edges so the warp never tears."""
    from scipy import ndimage
    a = np.asarray(Image.open(body_png).convert('RGBA')).astype(float)
    al = a[..., 3] > 30
    yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
    dx = np.abs(xx - FW / 2)
    cape = al & (yy > hip_y) & (dx > 48) & ~((yy > 338) & (dx < 82))
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = np.maximum(np.maximum(r, g), b), np.minimum(np.minimum(r, g), b)
    fur = al & (yy > 135) & (yy < 225) & (mx > 200) & ((mx - mn) / np.maximum(mx, 1) < 0.32)
    R = ndimage.gaussian_filter(cape.astype(float), 3) * 255
    G = ndimage.gaussian_filter(ndimage.binary_closing(fur, iterations=2).astype(float), 2) * 255
    out = np.zeros(a.shape, np.uint8); out[..., 0] = np.clip(R, 0, 255); out[..., 1] = np.clip(G, 0, 255); out[..., 3] = 255
    Image.fromarray(out).save(os.path.join(OUT, out_name + '.png'))


def write():
    os.makedirs(OUT, exist_ok=True)
    frames = []
    for i, f in enumerate(BODY_FRAMES):
        vs = vscale_of(f)
        vstretch(clean_green(Image.open(os.path.join(SRC, f['body']))), vs).save(os.path.join(OUT, 'warrior-idle-down-body-f%d.png' % i))
        fingers(f['body'], f['fingers'], 'warrior-idle-down-fingers-f%d' % i, vs)
        if f.get('front'):
            fingers(f['body'], f['front'], 'warrior-idle-down-front-f%d' % i, vs)
        print('body f%d %s: neck row %.0f -> %.0f, vertical x%.4f' % (i, f['body'], f['neck'][1], NECK[1], vs))
        cape_fur_mask(os.path.join(OUT, 'warrior-idle-down-body-f%d.png' % i), vy(f['hip'][1], vs), 'warrior-idle-down-mask-f%d' % i)
    timeline = IDLE_TIMELINE if os.environ.get('AK_IDLE_SRC') == 'v23' else [dict(body=0)]
    for k in timeline:
        f = BODY_FRAMES[k.get('body', 0)]
        bi = k.get('body', 0)
        vs = vscale_of(f)
        neck = (f['neck'][0] + k.get('headDx', 0.0), vy(f['neck'][1], vs) + k.get('headDy', 0.0))
        frames.append(dict(body=RES + 'warrior-idle-down-body-f%d' % bi, fingers=RES + 'warrior-idle-down-fingers-f%d' % bi,
                           front=(RES + 'warrior-idle-down-front-f%d' % bi) if f.get('front') else '', mask=RES + 'warrior-idle-down-mask-f%d' % bi,
                           head=k.get('head', ''), neck=list(neck), hip=[f['hip'][0], vy(f['hip'][1], vs)], hand=[f['hand'][0], vy(f['hand'][1], vs)],
                           swordAngle=k.get('sword', f['swordAngle']), headRot=-(k.get('headRotCW', 0.0) + f.get('headRotCW', 0.0)), tailRot=-k.get('tailRotCW', 0.0),
                           lean=-k.get('leanCW', 0.0), squash=list(k.get('squash', (1.0, 1.0))), ease=k.get('ease', ''),
                           ms=k.get('ms', f['ms']), fx=k.get('fx', '')))
    races = []
    for race, (head, tail, hr, front) in RACES.items():
        if not os.path.exists(os.path.join(SRC, head)):
            print('skip', race, '(no head layer yet)')
            continue
        hp, _, _ = crop_layer(head, hr, NECK, 'warrior-%s-idle-down-head' % race, HEAD_SHIFT.get(race, (0, 0)), HEAD_SCALE.get(race, 1.0))
        ts, tsh = TAIL_XFORM.get(race, (1.0, (0, 0)))
        tp, _, _ = crop_layer(tail, hr, HIP, 'warrior-%s-idle-down-tail' % race, tsh, ts)
        heads = [dict(name='', sprite=RES + 'warrior-%s-idle-down-head' % race, pivot=hp)]
        for e in (EXPRESSIONS if os.environ.get('AK_IDLE_SRC') == 'v23' else []):
            vp = '%s-head-%s.png' % (race, e)
            if os.path.exists(os.path.join(SRC, vp)):
                ep, _, _ = crop_layer(vp, hr, NECK, 'warrior-%s-idle-down-head-%s' % (race, e), HEAD_SHIFT.get(race, (0, 0)), HEAD_SCALE.get(race, 1.0))
                heads.append(dict(name=e, sprite=RES + 'warrior-%s-idle-down-head-%s' % (race, e), pivot=ep))
        blink, bp = '', [0, 0]
        if os.path.exists(os.path.join(SRC, '%s-head-blink.png' % race)):
            bp, _, _ = crop_layer('%s-head-blink.png' % race, hr, NECK, 'warrior-%s-idle-down-head-blink' % race, HEAD_SHIFT.get(race, (0, 0)), HEAD_SCALE.get(race, 1.0))
            blink = RES + 'warrior-%s-idle-down-head-blink' % race
        races.append(dict(race=race, heads=heads, blinkSprite=blink, blinkPivot=bp,
                          tailSprite=RES + 'warrior-%s-idle-down-tail' % race, tailPivot=tp, tailFront=front))
    with open(JSON, encoding='utf-8') as fh:
        data = json.load(fh)
    data['idleDown'] = dict(note='Layered idle down V1.3 (Tools/build-astral-kin-idle-down.py, AstralKinWalkFigure.Idle.cs): shared body '
                                 'frames + race head / tail; idle-frame px (372 x 401, top-left origin, figure pivot bottom centre)',
                            frameW=FW, frameH=FH, frames=frames, races=races, loop=list(range(min(LOOP_LEN, len(frames)))),
                            specials=SPECIALS if len(frames) > LOOP_LEN else [], specialEveryMin=6.0, specialEveryMax=12.0)
    with open(JSON, 'w', encoding='utf-8') as fh:
        json.dump(data, fh, indent=1, ensure_ascii=False)
    print('wrote', len(frames), 'frames,', [r['race'] for r in races])


if __name__ == '__main__':
    if len(sys.argv) > 1 and sys.argv[1] == 'write':
        write()
    else:
        print(__doc__)
