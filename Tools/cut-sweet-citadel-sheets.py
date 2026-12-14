"""Cuts the Sweet Citadel ChatGPT sheets (docs/reference/art-direction/sweet-citadel-map/) into game-ready PNGs at the engine scale.

Engine scale (measured 14/12/2026, sweet-citadel-master-layout-chatgpt.txt): 1 tile = 16 world units, hero H = 2.228 tiles; the Sweet Citadel ground is
painted at 64 px / tile, so H = 142.6 px. Each prop is resized so its opaque height = target H * 142.6 px (targets from ChatGPT's kit reviews).
Key: the sheet's flat background colour (#00FF00 or #FF00FF, read from the corner) is keyed out with a soft edge and the fringe despilled.
Steam sheets (flat black) use luminance as alpha. Blobs are found by connected components (dilated so a prop's parts stay together) and named
row by row (top to bottom, left to right) from the lists below; a contact sheet is written for checking the names.

-> Assets/Resources/Sprites/village/props/scp<Name>.png  (props, pivot = bottom centre like MapScenery props)
-> Assets/Resources/Sprites/fx/sweet-citadel/<name>.png   (floating candies, steam, river surface)
-> Tools/data/sweet-citadel/cut-<sheet>-contact.png        (labelled contact sheet)

Usage: python Tools/cut-sweet-citadel-sheets.py [kit2|candy|steam|river|tea|all]
"""
import os, sys, json
import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'docs/reference/art-direction/sweet-citadel-map')
PROPS = os.path.join(REPO, 'Assets/Resources/Sprites/village/props')
FX = os.path.join(REPO, 'Assets/Resources/Sprites/fx/sweet-citadel')
DATA = os.path.join(REPO, 'Tools/data/sweet-citadel')
H = 2.228 * 64   # hero height in ground px

# (name, target height in H); None = skip blob
KIT2 = [
    ('scpCottonTreeLargePink', 2.75), ('scpCottonTreeLargeLilac', 2.75), ('scpCottonTreeSmallPink', 1.6), ('scpCottonTreeSmallLilac', 1.6),
    ('scpBushWhiteFlower', 0.5), ('scpBushPinkFlower', 0.5), ('scpLeafyBush', 0.5),
    ('scpLollipopPink', 1.2), ('scpLollipopBlue', 1.2), ('scpLollipopStar', 1.2), ('scpCandyCanePink', 1.5), ('scpCandyCaneLilac', 1.5),
    ('scpGumdropPlantPink', 0.6), ('scpGumdropPlantPurple', 0.6), ('scpCreamBulbPlant', 0.6), ('scpFlowerPatchWhite', 0.25), ('scpFlowerPatchPink', 0.25),
    ('scpFlowerBushYellow', 0.55), ('scpFlowerBushPink', 0.55), ('scpFlowerBushViolet', 0.55), ('scpFlowerSmallWhite', 0.3), ('scpFlowerSmallYellow', 0.3),
    ('scpFlowerSmallPink', 0.3), ('scpCookieRockLarge', 0.45), ('scpCookieRockMedium', 0.35), ('scpCookieRockSmall', 0.22), ('scpCookieCrumbs', 0.12),
    ('scpCandyLampTall', 1.8), ('scpCandyLampShort', 1.5), ('scpCandyJarBalls', 0.5), ('scpCandyJarStars', 0.5), ('scpBreadBasket', 0.45),
    ('scpBreadCart', 0.75), ('scpChestWood', 0.8), ('scpChestPink', 0.8), ('scpCrumbStar', 0.12), (None, None), (None, None), ('scpCrumbHeart', 0.12), (None, None), ('scpCrumbMacaron', 0.12),
]
CANDY = [('candy0', .22), ('candy6', .22), ('candy1', .22), ('candy7', .22), ('candy2', .2), ('candy8', .2), ('candy3', .2), ('candy9', .2),
         ('candy4', .2), ('candy10', .2), ('candy5', .22), ('candy11', .22)]   # contract: candy0-5 = star, marshmallow, macaron, twist, chocolate, heart; 6-11 = 2nd variants
TEA = [('scpTeaRug', ('w', 1000)), ('scpTeaTable', ('w', 800)), ('scpTeaChairBackL', 2.2), ('scpTeaChairBackR', 2.2), ('scpTeaChairFrontL', 2.2),
       ('scpTeaChairFrontR', 2.2), ('scpTeapot', 2.5), ('scpTeacupA', 0.8), ('scpTeacupB', 0.8), ('scpDessertStand', 1.6), ('scpTeaVase', 0.8)]
# chairs: Back* = behind the table (seat faces the viewer), Front* = in front (we see the backrest); table / rug sized by width (footprint 12 x 5 tiles)
PETALS = [('petal%d' % i, 0.28) for i in range(6)]   # garden petals, ~40 px
STEAM = [('steam0', 1.0), ('steam1', 1.0), ('steam2', 1.0), ('steam3', 1.0), ('smoke0', 1.2), ('smoke1', 1.2)]


def key_alpha(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    c = rgb[2, 2]
    if c[1] > 200 and c[0] < 80 and c[2] < 80:      # green key
        d = g - np.maximum(r, b)
        a = np.clip(1 - (d - 60) / 120, 0, 1)
        spill = np.clip(g - np.maximum(r, b), 0, None) * (1 - a)
        out = rgb.copy(); out[..., 1] = g - spill
    elif c[0] > 200 and c[2] > 200 and c[1] < 80:   # magenta key
        d = np.minimum(r, b) - g
        a = np.clip(1 - (d - 60) / 120, 0, 1)
        out = rgb.copy(); m = np.clip(np.minimum(r, b) - g, 0, None) * (1 - a)
        out[..., 0] = r - m; out[..., 2] = b - m
    else:                                            # black: luminance alpha (steam)
        lum = rgb.mean(axis=2)
        a = np.clip((lum - 12) / 200, 0, 1)
        out = np.ones_like(rgb) * np.array([255, 240, 223], np.float32)
    return out, a


def blobs(a, dil, minarea=150):
    m = ndimage.binary_dilation(a > 0.5, iterations=dil)
    lab, n = ndimage.label(m)
    objs = ndimage.find_objects(lab)
    res = []
    for i, sl in enumerate(objs):
        area = (lab[sl] == i + 1).sum()
        if area < minarea: continue
        res.append((sl, i + 1))
    # row grouping: sort by vertical centre band then x
    res.sort(key=lambda t: (t[0][0].start + t[0][0].stop) / 2)
    rows, cur = [], []
    for t in res:
        cy = (t[0][0].start + t[0][0].stop) / 2
        if cur and cy - np.mean([(u[0][0].start + u[0][0].stop) / 2 for u in cur]) > 80:
            rows.append(cur); cur = []
        cur.append(t)
    if cur: rows.append(cur)
    out = []
    for r in rows: out += sorted(r, key=lambda t: t[0][1].start)
    return out, lab


def cut(sheet, names, outdir, dil=6, fixed=None, minarea=150):
    rgb = np.asarray(Image.open(os.path.join(SRC, sheet)).convert('RGB')).astype(np.float32)
    col, a = key_alpha(rgb)
    found, lab = blobs(a, dil, minarea)
    print(sheet, 'blobs', len(found), 'names', len(names))
    os.makedirs(outdir, exist_ok=True)
    contact = Image.fromarray(rgb.astype(np.uint8)); d = ImageDraw.Draw(contact)
    manifest = []
    for k, (sl, idx) in enumerate(found):
        name, th = names[k] if k < len(names) else ('unnamed%d' % k, None)
        d.rectangle((sl[1].start, sl[0].start, sl[1].stop, sl[0].stop), outline=(255, 0, 0), width=2)
        d.text((sl[1].start + 3, sl[0].start + 3), str(name), fill=(0, 0, 0))
        if name is None or th is None: continue
        mask = (lab[sl] == idx)
        aa = a[sl] * ndimage.binary_dilation(mask, iterations=2)
        rgba = np.dstack([np.clip(col[sl], 0, 255), aa * 255]).astype(np.uint8)
        im = Image.fromarray(rgba, 'RGBA'); bb = im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox(); im = im.crop(bb)
        if isinstance(th, tuple):   # ('w', px): fixed width
            s = th[1] / im.width
        else:
            s = (int(round(th * H)) if fixed is None else fixed) / im.height
        im = im.resize((max(1, int(round(im.width * s))), max(1, int(round(im.height * s)))), Image.LANCZOS)
        im.save(os.path.join(outdir, name + '.png'), optimize=True)
        manifest.append({'name': name, 'px': [im.width, im.height], 'tiles': [round(im.width / 64, 2), round(im.height / 64, 2)], 'H': th})
    contact.save(os.path.join(DATA, 'cut-%s-contact.png' % os.path.splitext(sheet)[0]))
    json.dump(manifest, open(os.path.join(DATA, 'cut-%s.json' % os.path.splitext(sheet)[0]), 'w'), indent=1)
    return manifest


TEA_BOXES = [(40, 35, 745, 362), (795, 55, 1485, 358), (140, 355, 345, 642), (430, 355, 615, 642), (750, 375, 992, 642), (1118, 375, 1366, 642),
             (25, 665, 490, 992), (505, 795, 695, 947), (710, 795, 900, 947), (935, 650, 1240, 987), (1270, 695, 1505, 967)]


def cut_boxes(sheet, names, boxes, outdir):
    """Hand-placed boxes (blobs touch on this sheet); inside each box keep the largest connected part (+ the parts within 6 px of it)."""
    rgb = np.asarray(Image.open(os.path.join(SRC, sheet)).convert('RGB')).astype(np.float32)
    col, a = key_alpha(rgb)
    manifest = []
    for (name, th), (x0, y0, x1, y1) in zip(names, boxes):
        aa = a[y0:y1, x0:x1].copy()
        lab, n = ndimage.label(ndimage.binary_dilation(aa > 0.5, iterations=6))
        if n > 1:
            sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1)); keep = 1 + int(np.argmax(sizes))
            aa = aa * ndimage.binary_dilation(lab == keep, iterations=2)
        rgba = np.dstack([np.clip(col[y0:y1, x0:x1], 0, 255), aa * 255]).astype(np.uint8)
        im = Image.fromarray(rgba, 'RGBA'); im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox())
        s = th[1] / im.width if isinstance(th, tuple) else th * H / im.height
        im = im.resize((max(1, int(round(im.width * s))), max(1, int(round(im.height * s)))), Image.LANCZOS)
        im.save(os.path.join(outdir, name + '.png'), optimize=True)
        manifest.append({'name': name, 'px': [im.width, im.height], 'tiles': [round(im.width / 64, 2), round(im.height / 64, 2)], 'H': th})
    json.dump(manifest, open(os.path.join(DATA, 'cut-%s.json' % os.path.splitext(sheet)[0]), 'w'), indent=1)
    print(sheet, len(manifest), 'props')


# Kit 3 (architecture) + two Kit 1 pieces: hand boxes; size = ('w', px) or ('h', px); foot = footprint tiles (w, h) for prop-sizes.json
KIT3 = [('scpCandyWallH', (25, 125, 445, 275), ('w', 448), (7, 1)), ('scpCandyWallV', (498, 15, 608, 292), ('h', 352), (1, 4)),
        ('scpCandyTower', (650, 15, 825, 297), ('w', 154), (2, 2)), ('scpSugarGate', (900, 12, 1510, 302), ('w', 1024), (16, 1)),
        ('scpCastleTerraceStairs', (60, 305, 480, 605), ('w', 420), (6, 0)), ('scpWaferBridge', (535, 335, 1035, 612), ('w', 576), (8, 0)),
        ('scpCandyFenceH', (1102, 390, 1365, 495), ('w', 256), (4, 1)), ('scpCandyFenceV', (1415, 335, 1480, 600), ('h', 300), (1, 4)),
        ('scpCastleFacade', (75, 610, 1475, 1005), ('w', 2048), (32, 2))]
PLAZA = [('scpPlazaDecalFlower', (60, 360, 530, 685), ('w', 384), (6, 0)), ('scpPlazaDecalStar', (590, 280, 1460, 760), ('w', 512), (8, 0))]   # flat floor decals (footH 0)
KIT1 = [('scpRoyalBakery', (770, 705, 1008, 905), ('w', 470), (7, 7)), ('scpChessHorseWhite', (512, 738, 608, 885), ('h', 257), (2, 2)),
        ('scpChessHorseDark', (632, 738, 728, 885), ('h', 257), (2, 2))]


def cut_arch(sheet, items):
    rgb = np.asarray(Image.open(os.path.join(SRC, sheet)).convert('RGB')).astype(np.float32)
    col, a = key_alpha(rgb)
    sizes = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json')))
    for name, (x0, y0, x1, y1), (axis, px), (fw, fh) in items:
        aa = a[y0:y1, x0:x1].copy()
        lab, n = ndimage.label(ndimage.binary_dilation(aa > 0.5, iterations=4))
        if n > 1:
            sz = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1)); keep = 1 + int(np.argmax(sz))
            aa = aa * ndimage.binary_dilation(lab == keep, iterations=2)
        im = Image.fromarray(np.dstack([np.clip(col[y0:y1, x0:x1], 0, 255), aa * 255]).astype(np.uint8), 'RGBA')
        im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox())
        s = px / (im.width if axis == 'w' else im.height)
        im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
        im.save(os.path.join(PROPS, name + '.png'), optimize=True)
        sizes['props'][name] = {'pxW': im.width, 'pxH': im.height, 'tilesW': round(im.width / 64, 2), 'tilesH': round(im.height / 64, 2),
                                'footW': fw, 'footH': fh}
        print(name, im.size, (fw, fh))
    json.dump(sizes, open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json'), 'w'), indent=1)


# highlight toning (ChatGPT terrain V1.0 review: props glossier than the heroes): pull luminance above the 80th percentile down by `amt`
TONE = {'scpCottonTreeLargePink': .22, 'scpCottonTreeLargeLilac': .22, 'scpCottonTreeSmallPink': .22, 'scpCottonTreeSmallLilac': .22,
        'scpLollipopPink': .17, 'scpLollipopBlue': .17, 'scpLollipopStar': .17, 'scpCandyLampTall': .12, 'scpCandyLampShort': .12}


# build 2 review (P1-01): a few props still glossier / harder-edged than V3.0 -> extra highlight pull on the tea set, gate, bridge, fences, chests
TONE2 = {'scpTeaChairBackL': .15, 'scpTeaChairBackR': .15, 'scpTeaChairFrontL': .15, 'scpTeaChairFrontR': .15, 'scpTeapot': .15,
         'scpTeacupA': .12, 'scpTeacupB': .12, 'scpDessertStand': .12, 'scpTeaTable': .10, 'scpSugarGate': .12, 'scpWaferBridge': .10,
         'scpCandyFenceH': .10, 'scpCandyFenceH2': .10, 'scpCandyFenceV': .10, 'scpChestPink': .12, 'scpChestWood': .10}


def tone(table=None):
    table = TONE if table is None else table
    for name, amt in table.items():
        path = os.path.join(PROPS, name + '.png')
        a = np.asarray(Image.open(path).convert('RGBA')).astype(np.float32)
        rgb, al = a[..., :3], a[..., 3]
        lum = rgb.mean(axis=2); thr = np.percentile(lum[al > 128], 80)
        k = np.clip((lum - thr) / (255 - thr + 1e-3), 0, 1) * amt          # 0 below the threshold, up to amt at white
        rgb = rgb - (rgb - thr) * k[..., None] * (rgb > thr)
        Image.fromarray(np.dstack([np.clip(rgb, 0, 255), al]).astype(np.uint8), 'RGBA').save(path, optimize=True)
    print('toned', len(table))


def cut_bank():
    """Bank-stone / clump / crumb sheet (P0-03, P1-01 of ChatGPT's in-game review): 4 row bands, one uniform scale (keeps the size variety),
    walk-through decor (footH 0). Names follow the code agent's auto-load contract: scpBankStone*, scpClump*."""
    sheet = 'sweet-citadel-bankstone-clump-sheet-v1.png'
    rgb = np.asarray(Image.open(os.path.join(SRC, sheet)).convert('RGB')).astype(np.float32)
    col, a = key_alpha(rgb)
    bands = [((40, 290), 'scpBankStone%02d', 0), ((300, 540), 'scpBankStone%02d', 5), ((560, 800), 'scpClump%02d', 0), ((820, 990), 'scpClumpCrumb%02d', 0)]
    SCALE = 0.42
    sz = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json')))
    names = []
    for (y0, y1), pat, base in bands:
        band = a[y0:y1]
        lab, n = ndimage.label(ndimage.binary_dilation(band > 0.5, iterations=22))
        objs = sorted([(sl, i + 1) for i, sl in enumerate(ndimage.find_objects(lab))], key=lambda t: t[0][1].start)
        for k, (sl, idx) in enumerate(objs):
            ys, xs = sl; m = (lab[sl] == idx)
            aa = band[sl] * ndimage.binary_dilation(m, iterations=2)
            im = Image.fromarray(np.dstack([np.clip(col[y0:y1][sl], 0, 255), aa * 255]).astype(np.uint8), 'RGBA')
            im = im.crop(im.getchannel('A').point(lambda v: 255 if v > 20 else 0).getbbox())
            im = im.resize((max(1, round(im.width * SCALE)), max(1, round(im.height * SCALE))), Image.LANCZOS)
            name = pat % (base + k + 1); im.save(os.path.join(PROPS, name + '.png'), optimize=True); names.append(name)
            sz['props'][name] = {'pxW': im.width, 'pxH': im.height, 'tilesW': round(im.width / 64, 2), 'tilesH': round(im.height / 64, 2), 'footW': 1, 'footH': 0}
    json.dump(sz, open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json'), 'w'), indent=1)
    print(len(names), names)


def river():
    im = Image.open(os.path.join(SRC, 'sweet-citadel-river-surface-v1.png')).convert('RGB').resize((512, 512), Image.LANCZOS)
    os.makedirs(FX, exist_ok=True); im.save(os.path.join(FX, 'river-flow.png'), optimize=True)
    a = np.asarray(im).astype(np.float32); lum = a.mean(axis=2)
    hi = np.clip((lum - np.percentile(lum, 85)) / (lum.max() - np.percentile(lum, 85) + 1e-3), 0, 1)
    Image.fromarray((hi * 255).astype(np.uint8), 'L').save(os.path.join(FX, 'river-highlight.png'), optimize=True)
    print('river textures ->', FX)


def main():
    os.makedirs(DATA, exist_ok=True)
    which = sys.argv[1] if len(sys.argv) > 1 else 'all'
    if which in ('kit2', 'all'): cut('sweet-citadel-kit-sheet-2-v1.png', KIT2, PROPS); tone()
    if which in ('candy', 'all'): cut('sweet-citadel-floating-candy-sheet-v1.png', CANDY, FX)
    if which in ('steam', 'all'): cut('sweet-citadel-steam-sheet-v1.png', STEAM, FX, dil=14, minarea=20000)
    if which in ('tea', 'all'): cut_boxes('sweet-citadel-tea-landmark-sheet-v1.png', TEA, TEA_BOXES, PROPS)
    if which in ('arch', 'all'):
        cut_arch('sweet-citadel-kit-sheet-3-v1.png', KIT3); cut_arch('sweet-citadel-kit-sheet-1-v1.png', KIT1)
        fh = Image.open(os.path.join(PROPS, 'scpCandyFenceH.png')); half = fh.crop((0, 0, fh.width // 2 + 18, fh.height))   # 2-tile fence piece
        half.save(os.path.join(PROPS, 'scpCandyFenceH2.png'), optimize=True)
        sz = json.load(open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json')))
        sz['props']['scpCandyFenceH2'] = {'pxW': half.width, 'pxH': half.height, 'tilesW': round(half.width / 64, 2), 'tilesH': round(half.height / 64, 2), 'footW': 2, 'footH': 1}
        json.dump(sz, open(os.path.join(REPO, 'Tools/data/sweet-citadel1/prop-sizes.json'), 'w'), indent=1)
    if which in ('plaza', 'all'): cut_arch('sweet-citadel-plaza-motif-sheet-v1.png', PLAZA)
    if which in ('tone2', 'all'): tone(TONE2)
    if which in ('bank', 'all'): cut_bank()
    if which in ('petals', 'all'): cut('sweet-citadel-petal-sheet-v1.png', PETALS, FX, dil=6, minarea=2000)
    if which in ('river', 'all'): river()


if __name__ == '__main__':
    main()


def noise():
    """river-noise.png: tileable grey fBm (sum of periodic sines on a 256 grid), for the river shader's UV distortion."""
    n = 256; rng = np.random.default_rng(7); y, x = np.mgrid[0:n, 0:n] / n
    v = np.zeros((n, n))
    for octave in range(1, 6):
        for _ in range(6):
            fx, fy = rng.integers(1, 2 ** octave + 1, 2); ph = rng.random() * 6.283
            v += np.sin(2 * np.pi * (fx * x + fy * y) + ph) / (2 ** octave)
    v = (v - v.min()) / (v.max() - v.min())
    Image.fromarray((v * 255).astype(np.uint8), 'L').save(os.path.join(FX, 'river-noise.png'), optimize=True)


if __name__ == '__main__' and len(sys.argv) > 1 and sys.argv[1] in ('noise', 'all'):
    noise()
