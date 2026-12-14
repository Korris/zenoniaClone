"""Beach 1 prop styles A / B for the `--soft-cel --beach-props a|b` demo (14/12/2026, BeachPropsDemo.cs): cut ChatGPT's prop sheets
(Assets/ArtLibrary/soft-cel-demo/beach-props/beach-props-{a,b}-v1-chatgpt.png, flat #FF00FF / #00FF00 background) into single PNGs under
Assets/Resources/SoftCel/Sprites/props/beach-{a,b}/ and write the placement data Assets/Resources/Data/soft-cel/beach-props-{a,b}.json.

  python Tools/build-beach-props.py cut a|b [--preview OUT.png]   key + split the sheet, numbered pieces + a labelled contact sheet
  python Tools/build-beach-props.py place                        names (NAMES) + placements (PLACE) -> both json files

The key is a distance ramp to the sheet's background colour (no channel clamp: B's leaves are green on a green sheet), plus a despill only on
the outer 2 px rim and on see-through (glow) pixels. Pieces closer than MERGE px are one prop (lamp glow, butterflies, hammock ropes).
"""
import os
import sys
import json
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'Assets/ArtLibrary/soft-cel-demo/beach-props/beach-props-%s-v1-chatgpt.png')
OUT = os.path.join(REPO, 'Assets/Resources/SoftCel/Sprites/props/beach-%s')
DATA = os.path.join(REPO, 'Assets/Resources/Data/soft-cel/beach-props-%s.json')
MERGE = 2


def key(rgb):
    c = np.median(np.concatenate([rgb[:6].reshape(-1, 3), rgb[-6:].reshape(-1, 3)]), 0)
    d = np.sqrt(((rgb - c) ** 2).sum(-1))
    a = np.clip((d - 0.10) / 0.22, 0, 1)                       # 0 on the key, 1 from ~0.32 away (0-1 RGB units)
    a = ndimage.binary_opening(a > 0.5, iterations=1) * a
    # pastel glow drawn over the key (lamp halos, pearl shine): bright, key-tinted, both other channels high -> fade it out
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    if c[1] > 0.8 and c[0] < 0.3:
        ex = np.where((r > 0.45) & (b > 0.45) & (g > 0.8), g - np.maximum(r, b), 0)
        hot = np.clip((g - np.maximum(r, b) - 0.50) / 0.08, 0, 1) * (g > 0.8)   # key green flattened into a glow (B pearl): leaves stay < 0.47
        a = a * (1 - hot)
    else:
        ex = np.where((b > 0.8) & (r > 0.8) & (g > 0.45), np.minimum(r, b) - g, 0)
    a = a * np.clip(1 - (ex - 0.12) / 0.25, 0, 1)
    rim = ((a > 0) & ndimage.binary_dilation(a == 0, iterations=2)) | ((a > 0) & (a < 0.97))   # outer rim + every see-through glow pixel
    out = rgb.copy()
    if c[1] > 0.8 and c[0] < 0.3:                              # green key: pull G down on the rim only
        mx = np.maximum(rgb[..., 0], rgb[..., 2])
        out[..., 1] = np.where(rim & (rgb[..., 1] > mx), np.maximum(mx, rgb[..., 1] - 0.5 * (1 - a)), rgb[..., 1])
    else:                                                      # magenta key: pull R / B down on the rim
        g = rgb[..., 1]
        for ch in (0, 2):
            out[..., ch] = np.where(rim & (rgb[..., ch] > g), np.maximum(g, rgb[..., ch] - 0.5 * (1 - a)), rgb[..., ch])
    return np.dstack([out, a])


def pieces(style):
    rgb = np.asarray(Image.open(SRC % style).convert('RGB'), np.float64) / 255
    rgba = key(rgb)
    solid = rgba[..., 3] > 0.3
    lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=MERGE))
    boxes = []
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        ys, xs = sl
        m = (lab[sl] == i) & solid[sl]
        if m.sum() < 400:
            continue
        boxes.append((ys.start, ys.stop, xs.start, xs.stop, i))
    boxes.sort(key=lambda b: (round(b[0] / 120), b[2]))       # reading order, rows of ~120 px
    out = []
    for k, (y0, y1, x0, x1, i) in enumerate(boxes):
        m = (lab[y0:y1, x0:x1] == i)
        img = rgba[y0:y1, x0:x1].copy()
        img[..., 3] *= m
        out.append(((y0, y1, x0, x1), img))
    return out


def cut(style, preview=None):
    ps = pieces(style)
    d = OUT % style
    os.makedirs(d, exist_ok=True)
    names = NAMES.get(style, {})
    sheet = Image.open(SRC % style).convert('RGB')
    dr = ImageDraw.Draw(sheet)
    for k, (box, img) in enumerate(ps):
        y0, y1, x0, x1 = box
        name = names.get(k, 'piece%02d' % k)
        ys, xs = np.nonzero(img[..., 3] > 0.02)
        img = img[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        Image.fromarray((np.clip(img, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(os.path.join(d, name + '.png'), optimize=True)
        dr.rectangle((x0, y0, x1, y1), outline=(0, 0, 0), width=2)
        dr.text((x0 + 4, y0 + 2), '%d %s' % (k, name), fill=(0, 0, 0))
        print(k, name, (x1 - x0, y1 - y0))
    if preview:
        sheet.save(preview)


# piece index (reading order of the v1 sheets) -> name
NAMES = {
    'a': {0: 'lampPostA', 1: 'lampPostB', 2: 'bannerPost', 3: 'lampPostFlower', 4: 'hibiscusBush', 5: 'rockFlowersGrass', 6: 'hibiscusRock',
          7: 'handLantern', 8: 'yellowFlowers', 9: 'pinkFlower', 10: 'grassA', 11: 'grassB', 12: 'fishingRodBarrel', 13: 'fishLampPost',
          14: 'fishingStall', 15: 'fishBarrelStool', 16: 'crabRed', 17: 'crabBlue', 18: 'seagullStand', 19: 'seagullSit', 20: 'butterflyYellow',
          21: 'butterflyBlue', 22: 'seasideRetreat', 23: 'flowerPergolaDeck', 24: 'umbrellaDeck', 25: 'fruitBasket', 26: 'coconutBasket',
          27: 'fruitBowl', 28: 'towels', 29: 'tablesPair', 30: 'stool', 31: 'cratesRing', 32: 'hammockYellow', 33: 'hammockBlue'},
    'b': {0: 'shellCanopyPink', 1: 'shellCanopyBlue', 2: 'shellCanopyLilac', 3: 'shellLanternA', 4: 'shellLanternB', 5: 'shellLanternC',
          6: 'shellLanternD', 7: 'fairyBloomBell', 8: 'fairyBloomRose', 9: 'fairyBloomStar', 10: 'fairyBloomCoral', 11: 'moonPearlPeach',
          12: 'moonPearlAqua', 13: 'moonPearlLilac', 14: 'tideShrineCrystal', 15: 'tideShrineFountain', 16: 'tideSpiritB', 17: 'tideSpiritD',
          18: 'tideShrineOrb', 19: 'tideSpiritA', 20: 'tideSpiritC'},
}

# Same spots for both styles (Sunshore Beach 1 tiles, rows from the top; ChatGPT's B plan, A = its resort equivalent at the same place):
# rest spots at the two west umbrellas (B: shell canopies replace them), lamps by the rest area / seaside path, flower clusters by the palms and
# the foot of the big rocks east of the start, the river-bank corner (B moon pearls / A fishing corner), creatures at the shoreline (B tide
# spirits over the water / A crabs and gulls on the sand), one landmark on open sand west of the river (B Tide Shrine / A Seaside Retreat).
# h = height in hero heights (H = 31 world units), flat = lies on the ground under every unit.
FLAT = dict(flat=True)
SPOTS_L = [(27, 24), (32, 29), (27, 37), (27, 41)]
SPOTS_F = [(48, 24), (47, 26), (57, 27), (46, 20), (52, 18), (28, 30), (31, 31), (31, 39)]
SPOTS_P = [(60, 25), (59, 26.6), (58, 28)]
PLACE = {
    'a': [('fruitBasket', 30.6, 26.2, 0.32, FLAT), ('towels', 27.6, 34.6, 0.3, FLAT), ('hammockYellow', 25.8, 27.6, 0.9, {}),
          ('tablesPair', 31.0, 35.0, 0.45, FLAT)]
         + [(n, x, y, 0.72, {}) for n, (x, y) in zip(['lampPostA', 'lampPostFlower', 'lampPostB', 'lampPostA'], SPOTS_L)]
         + [(n, x, y, 0.26, FLAT) for n, (x, y) in zip(['hibiscusBush', 'hibiscusRock', 'yellowFlowers', 'pinkFlower', 'hibiscusBush',
                                                         'pinkFlower', 'yellowFlowers', 'hibiscusRock'], SPOTS_F)]
         + [('fishingRodBarrel', 60, 25, 0.8, {}), ('fishBarrelStool', 59, 26.6, 0.55, FLAT), ('fishLampPost', 57.6, 28.2, 0.85, {})]
         + [('crabRed', 27, 25, 0.2, FLAT), ('crabBlue', 28, 32, 0.2, FLAT), ('seagullStand', 26, 38, 0.3, {}),
            ('butterflyYellow', 50, 22, 0.12, dict(bob=0.25, bobHz=0.4))]
         + [('seasideRetreat', 62, 33, 2.3, {})],
    'b': [('shellCanopyPink', 29, 26, 1.8, {}), ('shellCanopyLilac', 29, 34, 1.8, {})]
         + [(n, x, y, 0.72, dict(glow=0.15, glowR=0.45, glowHz=0.25)) for n, (x, y) in zip(['shellLanternA', 'shellLanternB', 'shellLanternC',
                                                                                         'shellLanternD'], SPOTS_L)]
         + [(n, x, y, 0.26, dict(flat=True, glow=0.10, glowR=0.35, glowHz=0.2)) for n, (x, y) in zip(['fairyBloomBell', 'fairyBloomStar',
                 'fairyBloomCoral', 'fairyBloomRose', 'fairyBloomBell', 'fairyBloomStar', 'fairyBloomCoral', 'fairyBloomRose'], SPOTS_F)]
         + [(n, x, y, 0.75, dict(glow=0.14, glowR=0.4, glowHz=0.25)) for n, (x, y) in zip(['moonPearlPeach', 'moonPearlAqua', 'moonPearlLilac'], SPOTS_P)]
         + [('tideSpiritA', 23, 24, 0.3, dict(bob=0.08, bobHz=0.45)), ('tideSpiritC', 25, 31, 0.3, dict(bob=0.08, bobHz=0.4, flip=True)),
            ('tideSpiritB', 24, 38, 0.3, dict(bob=0.08, bobHz=0.5)), ('tideSpiritD', 50, 22, 0.3, dict(bob=0.08, bobHz=0.35))]
         + [('tideShrineFountain', 62, 33, 2.3, dict(glow=0.12, glowR=0.6, glowHz=0.25))],
}
# B: the shell canopies take the place of the two west umbrellas
HIDE = {'a': [], 'b': [('ssdUmbrellaBlueA', 29, 26), ('ssdUmbrellaBlueB', 29, 34)]}


def place():
    for style in ('a', 'b'):
        props = []
        for name, tx, ty, h, extra in PLACE[style]:
            p = dict(sprite='SoftCel/Sprites/props/beach-%s/%s' % (style, name), tx=tx, ty=ty, h=h)
            p.update(extra)
            props.append(p)
        data = dict(map='sunshoreBeach1', heroH=31.0, props=props, hide=[dict(type=t, tx=x, ty=y) for t, x, y in HIDE[style]])
        os.makedirs(os.path.dirname(DATA % style), exist_ok=True)
        with open(DATA % style, 'w', encoding='utf-8') as f:
            json.dump(data, f, indent=1)
        print(DATA % style, len(props))


if __name__ == '__main__':
    a = sys.argv[1:]
    if a[0] == 'cut':
        cut(a[1], a[a.index('--preview') + 1] if '--preview' in a else None)
    elif a[0] == 'place':
        place()
    else:
        raise SystemExit(__doc__)
