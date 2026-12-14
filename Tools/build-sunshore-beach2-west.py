"""Sunshore Beach 2 west extension (13/12/2026: the user approved extending Beach 2, "it looks smaller than Beach 1"; layout by ChatGPT, design chat
https://chatgpt.com/c/6b1e72a4-b000-83ec-a057-b70f2e07b3bf, docs/reference/art-direction/vivid-chibi/sunshore-map/split/).

Beach 2 becomes 108 x 96: 54 NEW columns (x 0-53, painted between Beach 1's right edge and the old Beach 2) + the old Beach 2 (master x 90-143 at x - 36).
The new land is its own little master in Tools/data/sunshore-beach2-west/ (Tools/split-sunshore-beach.py stitches it in front of the master columns):

  python Tools/build-sunshore-beach2-west.py layout <png>   ChatGPT layout of the 144 x 96 canvas (Beach 1 cols 72-89 | new | old Beach 2) -> ECC-aligned,
                                                           cols 18-71 -> layout-40.png (2160 x 3840, 40 px / tile: geometry for rows / plants)
  python Tools/build-sunshore-beach2-west.py chunks        80 px chunks Beach 2 c0-c2 (1440 x 960): hi-res windows hires/win-r{r}c{c}.png where present,
                                                           else the layout upscaled (placeholder), + the Beach 2 minimap
  python Tools/build-sunshore-beach2-west.py guide R C      hi-res frame guide hires/guide-r{R}c{C}.png (1536 x 1024 = the 1440 x 960 chunk + 48 / 32 px of its
                                                           neighbours): the current 80 px canvas, Beach 1's c4 left of x 0, the old Beach 2 c3 right of x 54
  python Tools/build-sunshore-beach2-west.py install R C <png>  ChatGPT repaint of that frame: ECC-aligned to the guide, colour pulled to the guide near the
                                                           frame border, feathered into hires/canvas-80.png (frames go row by row, left to right)
  python Tools/build-sunshore-beach2-west.py rows          collision rows of the new land (colour pass of Tools/build-sunshore-beach-rows.py on layout-40.png,
                                                           FORCE_OPEN / FORCE_SOLID below, HUD rows) -> rows.txt (54 x 96)
"""
import importlib.util
import os
import sys
import numpy as np
import cv2
from PIL import Image

Image.MAX_IMAGE_PIXELS = None
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DATA = os.path.join(REPO, 'Tools/data/sunshore-beach2-west')
SPLITDOC = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/split')
CANVAS = os.path.join(SPLITDOC, 'beach2-west-ext-canvas.png')
LAYOUT40 = os.path.join(DATA, 'layout-40.png')
HIRES = os.path.join(SPLITDOC, 'hires')
TILES = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach2-ground')
W, H = 54, 96
C0 = 18                          # first new column in the 144-wide layout canvas
FORCE_OPEN = [                   # (x0, y0, x1, y1) inclusive local tiles, read on plans/reports/sunshore-split/b2west-solids-v1.jpg (layout pass)
    (10, 18, 15, 23),            # west stairs up to the Sunstone Terrace (rails x 9 / 16 stay solid)
    (38, 18, 43, 23),            # middle stairs
    (10, 38, 12, 38), (11, 37, 13, 37), (12, 36, 15, 36), (14, 35, 17, 35), (16, 34, 19, 34),   # Mirror Pool stone bridge (diagonal deck)
    (0, 73, 9, 77),              # the portal lane from Beach 1 (ChatGPT: open X 0-9, Y 73-77)
    # final repaint (plans/reports/sunshore-split/b2west-solids-final-top.jpg): the crisp sun mosaic and the courtyard paving read as 'rock'
    (23, 8, 40, 17),             # Sunstone Terrace sun mosaic (ChatGPT: the whole terrace floor is open)
    (26, 40, 53, 56),            # Ancient Courtyard paving + the four pillars (only their feet block, FORCE_SOLID; bodies are occluders, rule 11)
]
FORCE_SOLID = [(9, 18, 9, 23), (16, 18, 16, 23), (37, 18, 37, 23), (44, 18, 44, 23),   # stair rails
               (29, 45, 31, 45), (48, 45, 50, 45), (26, 54, 28, 54), (49, 54, 51, 54)]   # courtyard pillar feet
# occluder pieces (rule 11): (name, (x0, y0, x1, y1) tiles, sort row = the foot row), cut from the 80 px canvas with the rows tool's object mask
PILLARS = [('courtPillarNW', (28.8, 40.2, 32.6, 45.9), 45), ('courtPillarNE', (47.3, 39.9, 51.3, 45.7), 45),
           ('courtPillarSW', (25.6, 49.0, 29.6, 55.2), 54), ('courtPillarSE', (48.6, 49.0, 52.8, 55.3), 54)]
OCC_PNG = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-occluders-1.png')   # page 1 of Beach 2's occluders
PORTAL_ROWS = range(73, 78)      # left edge lane (same rows as Beach 1's right edge)


def layout(png):
    can = np.asarray(Image.open(CANVAS).convert('L').resize((1536, 1024)), np.float32) / 255
    img = Image.open(png).convert('RGB').resize((1536, 1024), Image.LANCZOS)
    gen = np.asarray(img.convert('L'), np.float32) / 255
    s = 1536 / 144
    mask = np.zeros_like(can, np.uint8); mask[:, :int(C0 * s)] = 1; mask[:, int(72 * s):int(126 * s)] = 1; mask[int(93 * s):] = 0
    w = np.eye(2, 3, dtype=np.float32)
    cc, w = cv2.findTransformECC(cv2.GaussianBlur(can, (0, 0), 2), cv2.GaussianBlur(gen, (0, 0), 2), w, cv2.MOTION_AFFINE,
                                 (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), mask, 5)
    print('ECC %.3f' % cc)
    a = np.asarray(img, np.float32)
    al = cv2.warpAffine(a, w, (1536, 1024), flags=cv2.INTER_LINEAR + cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE)
    crop = Image.fromarray(np.clip(al, 0, 255).astype(np.uint8)).crop((round(C0 * s), 0, round((C0 + W) * s), 1024))
    os.makedirs(DATA, exist_ok=True)
    crop.resize((W * 40, H * 40), Image.LANCZOS).save(LAYOUT40)
    print('->', LAYOUT40)


def chunks():
    """Beach 2 c0-c2 from the hi-res canvas (repainted frames feathered in; frames not yet repainted are still the upscaled layout)."""
    base = Image.fromarray(np.clip(canvas80() + 0.5, 0, 255).astype(np.uint8))
    for r in range(8):
        for c in range(3):
            base.crop((c * 1440, r * 960, (c + 1) * 1440, (r + 1) * 960)).save('%s-r%dc%d.png' % (TILES, r, c), optimize=True)
    minimap()


def minimap():
    """Beach 2 minimap from its six chunk columns (108 x 96 tiles -> 648 x 576)."""
    full = Image.new('RGB', (6 * 1440 // 10, 8 * 960 // 10))
    for r in range(8):
        for c in range(6):
            full.paste(Image.open('%s-r%dc%d.png' % (TILES, r, c)).convert('RGB').resize((144, 96), Image.LANCZOS), (c * 144, r * 96))
    full.resize((648, 576), Image.LANCZOS).save(TILES + '-minimap.png', optimize=True)


FW, FH, MX, MY = 1536, 1024, 48, 32   # frame size and its margin around a 1440 x 960 chunk
CANVAS80 = os.path.join(HIRES, 'canvas-80.png')
B1C4 = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach1-ground-r%dc4.png')
B2C3 = TILES + '-r%dc3.png'


def canvas80():
    if os.path.exists(CANVAS80): return np.asarray(Image.open(CANVAS80).convert('RGB'), np.float32)
    return np.asarray(Image.open(LAYOUT40).convert('RGB').resize((W * 80, H * 80), Image.LANCZOS), np.float32)


def wide_strip(path, take_right):
    """96 px of a neighbour chunk column (8 chunks stacked): Beach 1 c4's right side or the old Beach 2 c3's left side."""
    col = np.concatenate([np.asarray(Image.open(path % r).convert('RGB'), np.float32) for r in range(8)], axis=0)
    return col[:, -2 * MX:] if take_right else col[:, :2 * MX]


def guide_array(r, c, cv):
    left, right = wide_strip(B1C4, True), wide_strip(B2C3, False)
    full = np.concatenate([left, cv, right], axis=1)              # x offset 2 * MX
    full = np.pad(full, ((MY, MY), (0, 0), (0, 0)), mode='edge')   # rows above 0 / below the map
    x0, y0 = c * 1440 - MX + 2 * MX, r * 960 - MY + MY
    return full[y0:y0 + FH, x0:x0 + FW]


def guide(r, c):
    os.makedirs(HIRES, exist_ok=True)
    Image.fromarray(np.clip(guide_array(r, c, canvas80()), 0, 255).astype(np.uint8)).save(os.path.join(HIRES, 'guide-r%dc%d.png' % (r, c)))
    print('guide r%dc%d' % (r, c))


def install(r, c, png):
    cv = canvas80()
    g = guide_array(r, c, cv)
    p = np.asarray(Image.open(png).convert('RGB').resize((FW, FH), Image.LANCZOS), np.float32)
    gg, pg = cv2.cvtColor(g, cv2.COLOR_RGB2GRAY) / 255, cv2.cvtColor(p, cv2.COLOR_RGB2GRAY) / 255
    w = np.eye(2, 3, dtype=np.float32)
    try:
        cc, w = cv2.findTransformECC(cv2.GaussianBlur(gg, (0, 0), 3), cv2.GaussianBlur(pg, (0, 0), 3), w, cv2.MOTION_AFFINE,
                                     (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-6), None, 5)
    except cv2.error:
        cc = 0.0
    if cc < 0.8 or abs(w[0, 2]) > 60 or abs(w[1, 2]) > 60 or abs(w[0, 0] - 1) > 0.04 or abs(w[1, 1] - 1) > 0.04:
        print('PROBLEM r%dc%d: ECC %.3f, affine %s: not this frame or moved / zoomed, NOT installed: redraw' % (r, c, cc, np.round(w, 3).tolist()))
        sys.exit(1)
    p = cv2.warpAffine(p, w, (FW, FH), flags=cv2.INTER_LINEAR + cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE)
    # low-frequency colour pull to the guide in a band along the frame border (the neighbours are final art)
    yy, xx = np.mgrid[0:FH, 0:FW]
    d = np.minimum(np.minimum(xx, FW - 1 - xx), np.minimum(yy, FH - 1 - yy)).astype(np.float32)
    band = np.clip(1 - (d - 2 * MX) / 200, 0, 1)[..., None]
    p = p + (cv2.GaussianBlur(g, (0, 0), 40) - cv2.GaussianBlur(p, (0, 0), 40)) * band
    alpha = np.clip(d / (2 * MX), 0, 1)[..., None]                 # 0 at the frame edge -> 1 a margin inside it
    x0, y0 = c * 1440 - MX, r * 960 - MY
    ax0, ay0 = max(0, x0), max(0, y0)
    ax1, ay1 = min(cv.shape[1], x0 + FW), min(cv.shape[0], y0 + FH)
    sub = (slice(ay0 - y0, ay1 - y0), slice(ax0 - x0, ax1 - x0))
    a = alpha[sub]
    cv[ay0:ay1, ax0:ax1] = p[sub] * a + cv[ay0:ay1, ax0:ax1] * (1 - a)
    Image.fromarray(np.clip(cv + 0.5, 0, 255).astype(np.uint8)).save(CANVAS80)
    Image.fromarray(np.clip(p, 0, 255).astype(np.uint8)).save(os.path.join(HIRES, 'win-aligned-r%dc%d.png' % (r, c)))
    print('installed r%dc%d  ECC %.3f' % (r, c, cc))


SEAM_L = 1024                    # seam frames: 1024 px of the new land + 512 px of the old Beach 2 (c3)


def seam_guide_array(r, cv):
    right = np.concatenate([np.asarray(Image.open(B2C3 % k).convert('RGB'), np.float32) for k in range(8)], axis=0)[:, :FW - SEAM_L]
    full = np.pad(np.concatenate([cv[:, -SEAM_L:], right], axis=1), ((MY, MY), (0, 0), (0, 0)), mode='edge')
    y = int(round(r * 960)); return full[y:y + FH]


def seam_guide(r):
    Image.fromarray(np.clip(seam_guide_array(r, canvas80()), 0, 255).astype(np.uint8)).save(os.path.join(HIRES, 'seam-guide-r%s.png' % r))
    print('seam guide r%s' % r)


def seam_install(r, png):
    """A repaint across the new / old border (x 54): the right 512 px are the old art kept as is, so only the new side is written, fully up to
    the border (the repaint matches the old art there), ramped in over the first 96 px on the left."""
    cv = canvas80()
    g = seam_guide_array(r, cv)
    p = np.asarray(Image.open(png).convert('RGB').resize((FW, FH), Image.LANCZOS), np.float32)
    gg, pg = cv2.cvtColor(g, cv2.COLOR_RGB2GRAY) / 255, cv2.cvtColor(p, cv2.COLOR_RGB2GRAY) / 255
    w = np.eye(2, 3, dtype=np.float32)
    try:
        cc, w = cv2.findTransformECC(cv2.GaussianBlur(gg, (0, 0), 3), cv2.GaussianBlur(pg, (0, 0), 3), w, cv2.MOTION_AFFINE,
                                     (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-6), None, 5)
    except cv2.error:
        cc = 0.0
    if '--identity' in sys.argv: w = np.eye(2, 3, dtype=np.float32)   # flat sand gives ECC nothing to hold on to: checked by eye, placed as painted
    elif cc < 0.8 or abs(w[0, 2]) > 60 or abs(w[1, 2]) > 60 or abs(w[0, 0] - 1) > 0.06 or abs(w[1, 1] - 1) > 0.06:   # seam repaints come back up to ~4 % taller: the affine fixes it
        print('PROBLEM seam r%s: ECC %.3f, affine %s: NOT installed (check by eye, then --identity)' % (r, cc, np.round(w, 3).tolist())); sys.exit(1)
    p = cv2.warpAffine(p, w, (FW, FH), flags=cv2.INTER_LINEAR + cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REPLICATE)
    # match the old art's colour right at the border: low-frequency pull towards the guide's old side, strongest at x = SEAM_L
    xx = np.arange(FW, dtype=np.float32)[None, :, None]
    band = np.clip(1 - np.abs(xx - SEAM_L) / 260, 0, 1)
    p = p + (cv2.GaussianBlur(g, (0, 0), 30) - cv2.GaussianBlur(p, (0, 0), 30)) * band
    alpha = np.clip(xx / 96, 0, 1) * np.ones((FH, 1, 1), np.float32)
    yy = np.arange(FH, dtype=np.float32)[:, None, None]
    alpha = alpha * np.clip(np.minimum(yy, FH - 1 - yy) / (2 * MY), 0, 1)
    y0 = int(round(r * 960)) - MY
    ay0, ay1 = max(0, y0), min(cv.shape[0], y0 + FH)
    x0 = cv.shape[1] - SEAM_L
    sub = (slice(ay0 - y0, ay1 - y0), slice(0, SEAM_L))
    a = alpha[sub]
    cv[ay0:ay1, x0:] = p[sub] * a + cv[ay0:ay1, x0:] * (1 - a)
    Image.fromarray(np.clip(cv + 0.5, 0, 255).astype(np.uint8)).save(CANVAS80)
    print('seam installed r%s  ECC %.3f' % (r, cc))


def occluders():
    """Courtyard pillar pieces -> page 1 atlas + occluders.json (local px at 80 px / tile; Tools/split-sunshore-beach.py merges them into Beach 2)."""
    import json
    from scipy import ndimage
    from PIL import ImageFilter
    spec = importlib.util.spec_from_file_location('ssrows', os.path.join(REPO, 'Tools/build-sunshore-beach-rows.py'))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    m.JOINED, m.W, m.H = os.path.join(DATA, 'final-40.png'), W, H
    _, _, rock = m.classify()
    obj = Image.fromarray((rock * 255).astype(np.uint8)).resize((W * 80, H * 80), Image.NEAREST)
    g = Image.open(CANVAS80).convert('RGB')
    cut = []
    for name, (x0, y0, x1, y1), by in PILLARS:
        box = (int(x0 * 80), int(y0 * 80), int(x1 * 80), int(y1 * 80))
        mm = ndimage.binary_fill_holes(np.asarray(obj.crop(box)) > 0)
        rgb = np.asarray(g.crop(box), np.float32) / 255
        mean = ndimage.uniform_filter(rgb, size=(7, 7, 1)); sq = ndimage.uniform_filter(rgb * rgb, size=(7, 7, 1))
        flat = np.sqrt(np.maximum(sq - mean * mean, 0)).mean(axis=2) < 0.03
        mx, mn = rgb.max(axis=2), rgb.min(axis=2); sat = (mx - mn) / np.maximum(mx, 1e-6)
        flat &= (sat > 0.42) | (rgb[..., 1] > rgb[..., 0] + 0.02)
        mm = ndimage.binary_closing(mm & ~ndimage.binary_opening(flat, iterations=3), iterations=6)
        mm = ndimage.binary_fill_holes(mm)   # the pale fluted column faces read as flat: no see-through specks in a pillar
        a = Image.fromarray((mm * 255).astype(np.uint8)).filter(ImageFilter.MaxFilter(3)).filter(ImageFilter.GaussianBlur(0.8))
        piece = g.crop(box).convert('RGBA'); piece.putalpha(a)
        cut.append((name, box, by, piece))
    pw = sum(p.width + 2 for *_, p in cut); ph = max(p.height for *_, p in cut)
    assert pw <= 2048 and ph <= 2048
    page = Image.new('RGBA', (pw, ph), (0, 0, 0, 0))
    pieces, x = [], 0
    for name, box, by, piece in cut:
        page.paste(piece, (x, 0))
        al = np.asarray(piece.split()[3], np.float32) / 255
        mw, mh = -(-piece.width // 8), -(-piece.height // 8)
        mask = ''.join(''.join('1' if al[yy * 8:(yy + 1) * 8, xx * 8:(xx + 1) * 8].mean() > 0.5 else '0' for xx in range(mw)) for yy in range(mh))
        pieces.append({'p': 1, 'ax': x, 'ay': 0, 'w': piece.width, 'h': piece.height, 'mx': box[0], 'my': box[1],
                       'tx': box[0] // 80, 'ty': box[1] // 80, 'by': by, 'mc': 8, 'mw': mw, 'mask': mask, 'name': name})
        x += piece.width + 2
    page.save(OCC_PNG, optimize=True)
    json.dump(pieces, open(os.path.join(DATA, 'occluders.json'), 'w'), indent=1)
    page.resize((page.width // 2, page.height // 2)).save(os.path.join(REPO, 'plans/reports/sunshore-split/b2west-occluders-page.png'))
    print(len(pieces), 'pillar pieces ->', OCC_PNG, page.size)


EXT_KEEP_CLEAR = [   # local inclusive tiles: ways and their approaches (no plant / chair there)
    (0, 71, 10, 79),             # portal lane + arrival (3,75)
    (8, 16, 18, 26), (35, 16, 46, 26),   # both stairs, head and foot
    (9, 33, 20, 39),             # Mirror Pool bridge
    (30, 44, 49, 53),            # courtyard paving
]
EXT_CLUSTERS = [(22, 80), (42, 78), (14, 60)]   # chairs + umbrella groups (beach side, off the camps)


def plants():
    """Palms / bushes / grass / flowers, ground cover + grass edges + palm-foot clumps + sand grains, chairs / umbrellas and sand scatter on the new
    land: the master tools' own placement rules (Tools/cut-sunshore-beach-props.py, cut-sunshore-beach-decor.py) run on the finished 40 px picture,
    with their output paths moved to a temp folder so the shipped sprites / atlas are not rewritten. -> props.txt, decor.txt, cover.txt, scatter.txt"""
    import re, tempfile
    NL = '\n'
    tmp = tempfile.mkdtemp(prefix='b2west-')
    rows_txt = open(os.path.join(DATA, 'rows.txt'), encoding='utf-8').read().splitlines()[1:H + 1]
    fake_rows = os.path.join(tmp, 'rows.txt')
    open(fake_rows, 'w', encoding='utf-8').write('// BEGIN PAINTED ROWS' + NL + '{' + NL + NL.join('"%s",' % r for r in rows_txt) + NL + '}' + NL + '// END PAINTED ROWS' + NL)
    spec = importlib.util.spec_from_file_location('ssprops', os.path.join(REPO, 'Tools/cut-sunshore-beach-props.py'))
    pt = importlib.util.module_from_spec(spec); spec.loader.exec_module(pt)
    pt.JOINED, pt.MW, pt.MH, pt.PX, pt.START, pt.MAP_CS = os.path.join(DATA, 'final-40.png'), W, H, 40.0, (3, 75), fake_rows
    pt.KEEP_CLEAR, pt.PALM_FREE = EXT_KEEP_CLEAR, [(10, 6, 48, 16)]   # no palm crowns over the sun mosaic terrace
    pt.COVER_SRC, pt.COVER_ATLAS = os.path.join(tmp, 'cover'), os.path.join(tmp, 'atlas.png')
    pt.PROPS_CS = os.path.join(tmp, 'props.cs')
    props, _ = pt.place({})
    cov_sizes, _ = pt.cut_cover()
    cover_plants, patches, foot, grains = pt.place_cover(props, cov_sizes)
    prop_lines = ''.join('new MapProp("%s", %d, %d),%s' % (n, x, y, NL) for n, x, y, _, _ in props)
    open(os.path.join(DATA, 'props.txt'), 'w', encoding='utf-8', newline=NL).write(prop_lines)
    open(pt.PROPS_CS, 'w', encoding='utf-8').write(prop_lines)
    lines = [pt.data_line('C', c) for c in cover_plants] + [pt.data_line('M', c) for c in grains] + [pt.data_line('F', c) for c in foot]
    lines += ['P %.2f %.2f %.2f %.2f' % q for q in patches]
    open(os.path.join(DATA, 'cover.txt'), 'w', encoding='utf-8', newline=NL).write(NL.join(lines) + NL)
    spec = importlib.util.spec_from_file_location('ssdecor', os.path.join(REPO, 'Tools/cut-sunshore-beach-decor.py'))
    dm = importlib.util.module_from_spec(spec); spec.loader.exec_module(dm)
    dm.W, dm.H, dm.START, dm.CLUSTERS = W, H, (3, 75), EXT_CLUSTERS
    dm.PROPS, dm.DECAL_SRC = os.path.join(tmp, 'props'), os.path.join(tmp, 'decals'); os.makedirs(dm.PROPS); os.makedirs(dm.DECAL_SRC)
    spawn = open(os.path.join(REPO, 'Assets/Scripts/MapSpawnTable.cs'), encoding='utf-8').read()
    a = spawn.index('Zone[] SunshoreBeach2 ='); b = spawn.index('};', a)
    dm.camps = lambda: [tuple(map(int, m.groups())) for m in re.finditer(r'Zone\("\w+", \d+, (\d+), (\d+), (\d+), (\d+),', spawn[a:b]) if int(m.group(1)) < W]
    sizes = dm.cut(pt)
    dprops, solid_n, scatter = dm.place(pt, sizes)
    open(os.path.join(DATA, 'decor.txt'), 'w', encoding='utf-8', newline=NL).write(''.join('new MapProp("%s", %d, %d),%s' % (p + (NL,)) for p in dprops))
    open(os.path.join(DATA, 'scatter.txt'), 'w', encoding='utf-8', newline=NL).write(
        ''.join('D %s %.2f %.2f %.2f %d %.1f 1.000 0.000 %.1f%s' % (n, x, y, k, 1 if f else 0, r, sk, NL) for n, x, y, k, f, r, sk in scatter))
    print('west extension: %d plants, %d cover, %d edges/foot/grains, %d chairs+umbrellas, %d scatter' % (len(props), len(cover_plants), len(foot) + len(grains), len(dprops), len(scatter)))


GHOSTS = [(4150, 2330, 4320, 2620), (4140, 2600, 4320, 2880)]   # canvas px rects with a blurred green ghost left where two seam frames met (inpainted as sand)


def edge_match():
    """Last fix-up of the 80 px canvas against the old Beach 2 c3: inpaint GHOSTS (greenish blur) and pull the low-frequency colour of the last
    240 px towards the old art's first columns, per 120-px row band (the seam frames left a slight sand-tone step at x 54)."""
    cv = canvas80()
    img = np.clip(cv, 0, 255).astype(np.uint8)
    for x0, y0, x1, y1 in GHOSTS:
        sub = img[y0:y1, x0:x1].astype(np.int32)
        mask = ((sub[..., 1] > sub[..., 0] * 0.86) & (sub[..., 1] > sub[..., 2] + 30)).astype(np.uint8) * 255
        mask = cv2.dilate(mask, np.ones((9, 9), np.uint8))
        img[y0:y1, x0:x1] = cv2.inpaint(np.ascontiguousarray(img[y0:y1, x0:x1]), mask, 15, cv2.INPAINT_TELEA)
    cv = img.astype(np.float32)
    old = np.concatenate([np.asarray(Image.open(B2C3 % k).convert('RGB'), np.float32) for k in range(8)], axis=0)[:, :24]
    a = cv2.GaussianBlur(cv[:, -24:].mean(axis=1, keepdims=True), (1, 0), 0) if False else cv[:, -24:].mean(axis=1)
    b = old.mean(axis=1)
    d = cv2.GaussianBlur((b - a)[:, None, :], (1, 241), 60)[:, 0, :]            # per-row offset, smooth along y
    ramp = np.clip(1 - np.arange(240, dtype=np.float32)[::-1] / 240, 0, 1)        # 0 at 240 px in -> 1 at the border
    cv[:, -240:] += d[:, None, :] * ramp[None, :, None]
    Image.fromarray(np.clip(cv + 0.5, 0, 255).astype(np.uint8)).save(CANVAS80)
    print('edge matched; mean offset at the border', np.round(np.abs(d).mean(axis=0), 1))


def rows():
    spec = importlib.util.spec_from_file_location('ssrows', os.path.join(REPO, 'Tools/build-sunshore-beach-rows.py'))
    m = importlib.util.module_from_spec(spec); spec.loader.exec_module(m)
    geom = LAYOUT40
    if os.path.exists(CANVAS80):   # the finished 80 px repaint, at the 40 px / tile the colour pass is tuned for
        geom = os.path.join(DATA, 'final-40.png')
        Image.open(CANVAS80).convert('RGB').resize((W * 40, H * 40), Image.LANCZOS).save(geom)
    m.JOINED, m.W, m.H = geom, W, H
    water, foam, rock = m.classify()
    fw, ff, fr = m.tile_frac(water), m.tile_frac(foam), m.tile_frac(rock)
    from scipy import ndimage
    g = np.full((H, W), 'g')
    near = ndimage.binary_dilation(fw > 0.4, iterations=1)
    g[(fw + np.where(near, ff, 0)) >= 0.55] = 'w'
    g[(fr >= 0.42) & (g != 'w')] = 'R'
    cap = (g == 'g') & (fr >= m.CAP_FRAC) & np.vstack([g[1:] == 'R', np.zeros((1, W), bool)])
    g[cap] = 'R'
    for x0, y0, x1, y1 in FORCE_OPEN: g[y0:y1 + 1, x0:x1 + 1] = 'g'
    for x0, y0, x1, y1 in FORCE_SOLID: g[y0:y1 + 1, x0:x1 + 1] = 'R'
    g[0, :] = np.where(g[0, :] == 'w', 'w', 'R')
    g[H - 3:, :] = np.where(g[H - 3:, :] == 'w', 'w', 'R')
    out = [''.join(r) for r in g]
    open(os.path.join(DATA, 'rows.txt'), 'w', encoding='utf-8', newline='\n').write(
        'Sunshore Beach 2 west extension rows 54 x 96 (GENERATED by Tools/build-sunshore-beach2-west.py rows)\n' + '\n'.join(out) + '\n')
    print('walkable', int(np.sum(g == 'g')), 'portal lane open', [g[y, 0] for y in PORTAL_ROWS])


if __name__ == '__main__':
    cmd = sys.argv[1] if len(sys.argv) > 1 else ''
    if cmd == 'layout': layout(sys.argv[2])
    elif cmd == 'chunks': chunks()
    elif cmd == 'minimap': minimap()
    elif cmd == 'rows': rows()
    elif cmd == 'occluders': occluders()
    elif cmd == 'plants': plants()
    elif cmd == 'edge-match': edge_match()
    elif cmd == 'seam-guide': seam_guide(float(sys.argv[2]))   # fractional rows: extra frames across the join of two seam frames
    elif cmd == 'seam-install': seam_install(float(sys.argv[2]), sys.argv[3])
    elif cmd == 'guide': guide(int(sys.argv[2]), int(sys.argv[3]))
    elif cmd == 'install': install(int(sys.argv[2]), int(sys.argv[3]), sys.argv[4])
    else: print(__doc__)
