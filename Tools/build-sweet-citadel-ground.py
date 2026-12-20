"""Sweet Citadel map 1 ground (120 x 96 tiles, 64 px / tile = 7680 x 6144), composed from ChatGPT tileable textures on the material map
(Tools/build-sweet-citadel-paint-guide.py logic: zones, roads, farm fields, river, bridges, castle) so every road / field / river edge sits on
the exact layout tiles. Material borders are soft (noise-warped, ~0.35 tile feather); the river gets a cookie bank rim and a darker bed (the
flowing chocolate layers are the river shader's job, drawn over the 'w' tiles in game).

Textures: Tools/data/sweet-citadel/textures/<material>.png (made tileable by `swatches`), sources in docs/reference/art-direction/sweet-citadel-map/.
-> Assets/Resources/Sprites/village/tiles/sweet-citadel1-ground-r{0-3}c{0-4}.png (1536 x 1536) + sweet-citadel1-ground-minimap.png (600 x 480)
-> Tools/data/sweet-citadel/ground-preview.jpg

Usage: python Tools/build-sweet-citadel-ground.py swatches   (cut + make tileable from the swatch sheet + checker / river textures)
       python Tools/build-sweet-citadel-ground.py build
"""
import json, os, sys
import numpy as np
from PIL import Image, ImageFilter
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'docs/reference/art-direction/sweet-citadel-map')
D = os.path.join(REPO, 'Tools/data/sweet-citadel')
TEX = os.path.join(D, 'textures')
TILES = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles')
T = 64
SWATCH = ['butter', 'road', 'grass', 'crystal', 'castle', 'bank']   # swatch sheet order (3 x 2)
GRADE = {'grass': (0.97, 0.85, 1.0), 'crystal': (0.92, 0.9, 1.0), 'road': (1.0, 0.92, 0.78), 'checker': (1.0, 1.0, 0.87)}   # (brightness, saturation, contrast); ChatGPT terrain V1.0 review
PERIOD = {'checker': 4, 'butter': 6, 'road': 3, 'grass': 6, 'crystal': 6, 'castle': 6, 'bank': 6, 'river': 8}   # texture period in tiles


def tileable(im):
    """Make a square texture seamless: blend it with its half-offset copy through a radial mask (classic offset-and-blend)."""
    a = np.asarray(im.convert('RGB')).astype(np.float32); n = a.shape[0]
    b = np.roll(np.roll(a, n // 2, 0), n // 2, 1)
    y, x = np.mgrid[0:n, 0:n] / (n - 1)
    w = np.clip(1 - np.maximum(np.abs(x - 0.5), np.abs(y - 0.5)) * 2, 0, 1) ** 0.6   # 1 in the middle, 0 at the edges
    w = w[..., None]
    out = a * w + b * (1 - w)   # edges come from b, whose edges are a's (seamless) middle
    return Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))


def swatches():
    os.makedirs(TEX, exist_ok=True)
    sheet = Image.open(os.path.join(SRC, 'sweet-citadel-terrain-swatches-v1.png')).convert('RGB')
    # ChatGPT drew a 3 x 3 grid (rows 1-2 repeat butter / road / grass): hand boxes, 8 px inset, centre-cropped to a square
    boxes = {'butter': (22, 265, 347, 550), 'road': (370, 265, 692, 550), 'grass': (717, 265, 1010, 550),
             'crystal': (22, 568, 347, 856), 'castle': (370, 568, 692, 856), 'bank': (717, 568, 1010, 856)}
    for name, (x0, y0, x1, y1) in boxes.items():
        x0 += 8; y0 += 8; x1 -= 8; y1 -= 8; s = min(x1 - x0, y1 - y0); cx = (x0 + x1) // 2; cy = (y0 + y1) // 2
        crop = sheet.crop((cx - s // 2, cy - s // 2, cx - s // 2 + s, cy - s // 2 + s))
        size = PERIOD[name] * T
        own = os.path.join(SRC, 'sweet-citadel-tex-%s-v1.png' % name)    # a ChatGPT tileable texture of its own wins over the swatch
        if os.path.exists(own): Image.open(own).convert('RGB').resize((size, size), Image.LANCZOS).save(os.path.join(TEX, name + '.png'))
        else: tileable(crop).resize((size, size), Image.LANCZOS).save(os.path.join(TEX, name + '.png'))
    chk = Image.open(os.path.join(SRC, 'sweet-citadel-tex-checker-v1.png')).convert('RGB').resize((PERIOD['checker'] * T,) * 2, Image.LANCZOS)
    chk.save(os.path.join(TEX, 'checker.png'))    # already tileable (4 x 4 checks)
    riv = Image.open(os.path.join(SRC, 'sweet-citadel-river-surface-v1.png')).convert('RGB').resize((PERIOD['river'] * T,) * 2, Image.LANCZOS)
    riv.save(os.path.join(TEX, 'river.png'))
    print('textures ->', TEX)


def material_map():
    L = json.load(open(os.path.join(D, 'sweet-citadel-1-layout.json')))
    rows = open(os.path.join(D, 'sweet-citadel-1-rows.txt')).read().split()
    W, H = L['width'], L['height']
    m = np.full((H, W), 'grass', dtype=object)
    from sweet_citadel_terrain import terrain
    for x, y, material in terrain(L):
        m[y, x] = material
    m[0:2, :] = 'grass'; m[:, 0:2] = 'grass'; m[:, 118:] = np.where(m[:, 118:] == 'road', 'road', 'grass')
    return m, rows


def build():
    m, rows = material_map()
    H, W = m.shape; PH, PW = H * T, W * T
    mats = sorted(set(m.ravel()) | {'river'})
    tex = {}
    for k in mats:
        t = np.asarray(Image.open(os.path.join(TEX, k + '.png')).convert('RGB')).astype(np.float32)
        # Match the smaller paving in the concept without resizing props or units.
        if k in ('checker', 'road'):
            period = 164 if k == 'checker' else 136
            t = np.asarray(Image.fromarray(t.astype(np.uint8)).resize((period,period), Image.LANCZOS), np.float32)
        if k in GRADE:
            b, sat, con = GRADE[k]; g = t.mean(axis=2, keepdims=True); t = (g + (t - g) * sat) * b
            m0 = t.mean(axis=(0, 1), keepdims=True); t = m0 + (t - m0) * con
        if k == 'checker':
            t = .86*t + .14*np.array([255, 215, 182],np.float32)
        if k == 'grass':
            t *= np.array([.83, 1, .86], np.float32)
        tex[k] = t
    rng = np.random.default_rng(3)
    # two-scale smooth noise (fixed seed) for irregular material borders, the wavy river bank and broad colour variation
    def noise(cells, sigma):
        z = ndimage.gaussian_filter(rng.standard_normal((cells[1], cells[0])), sigma)
        z = np.clip(z / (z.std() * 6) + 0.5, 0, 1)          # std-normalised: +-0.5 covers +-3 sigma
        return np.asarray(Image.fromarray((z * 255).astype(np.uint8)).resize((PW, PH), Image.BICUBIC)).astype(np.float32) / 255 - 0.5
    nz = noise((W * 2, H * 2), 1.6) * 0.8 + noise((W * 4, H * 4), 1.5) * 0.4      # ~1-2 tile + ~0.5 tile wobble
    broad = noise((W // 3, H // 3), 1.2)                                              # 12-20 tile colour drift
    # warp field on the 4-cells-per-tile grid used for the material masks (+-2 cells = +-0.5 tile, ~1-2 tile wavelength)
    g2 = np.random.default_rng(11)
    def field():
        z = ndimage.gaussian_filter(g2.standard_normal((H * 4, W * 4)), 5); return z / (z.std() * 3) * 2.0
    yy, xx = np.mgrid[0:H * 4, 0:W * 4].astype(np.float32)
    WY, WX = yy + field(), xx + field()
    out = np.zeros((PH, PW, 3), np.float32); wsum = np.zeros((PH, PW), np.float32)
    profile = json.load(open(os.path.join(D, 'sweet-citadel-1-layout.json')))['riverQuarterRows']
    centres, widths = np.array(profile).T
    samples = (np.arange(PH)+.5)*4/T
    def interp(values):
        return np.interp(samples, np.arange(len(values)), values).astype(np.float32)[:, None]
    din = interp(widths) - np.abs((np.arange(PW, dtype=np.float32)+.5)/T - interp(centres))
    # Caramel lip on the land side, with a thin dark contact shadow.
    din += .46 + nz*.32
    riv_t = din > 0
    bank_w = .43
    inner = np.clip((din - bank_w) / 0.12, 0, 1)                                      # 1 = visible chocolate
    for k in mats:
        t = tex[k]; th, tw = t.shape[:2]
        tiled = np.tile(t, (PH // th + 1, PW // tw + 1, 1))[:PH, :PW]
        if k == 'river':
            w = riv_t.astype(np.float32); tiled = tiled * 0.85
        else:
            mask = (m == k).astype(np.float32)
            # Rounded clearings and soft borders along the garden paths.
            blur = 4.5 if k in ('butter','grass') else 2.4
            sm = ndimage.gaussian_filter(np.kron(mask, np.ones((4, 4))), blur)
            sm = ndimage.map_coordinates(sm, [WY, WX], order=1, mode='nearest')            # domain warp: borders wobble +-0.5 tile
            big = np.asarray(Image.fromarray((sm * 255).astype(np.uint8)).resize((PW, PH), Image.BILINEAR)).astype(np.float32) / 255
            amp = 0.55 if k in ('grass', 'butter') else 0.3                           # soft natural edges for grass / fields, tidier for paving
            w = 1 / (1 + np.exp(-((big - 0.5) + nz * amp * 0.5) * 12)) * (~riv_t)
        out += tiled * w[..., None]; wsum += w
    out /= np.maximum(wsum, 1e-3)[..., None]
    # cookie bank inside the river band, darker contact line where it meets the chocolate
    bank = tex['bank'] if 'bank' in tex else np.asarray(Image.open(os.path.join(TEX, 'bank.png')).convert('RGB')).astype(np.float32)
    bank = np.tile(bank, (PH // bank.shape[0] + 1, PW // bank.shape[1] + 1, 1))[:PH, :PW]
    bmask = (riv_t & (inner < 1)).astype(np.float32) * (1 - inner)
    out = out * (1 - bmask[..., None]) + bank * 0.95 * bmask[..., None]
    edge = np.clip(1 - np.abs(din - bank_w) / 0.18, 0, 1) * riv_t * 0.22
    out *= (1 - edge)[..., None]
    out *= (1 + broad * 0.10)[..., None]                                              # +-5 % broad variation
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))
    os.makedirs(TILES, exist_ok=True)
    for r in range(4):
        for c in range(5):
            img.crop((c * 1536, r * 1536, (c + 1) * 1536, (r + 1) * 1536)).save(os.path.join(TILES, 'sweet-citadel1-ground-r%dc%d.png' % (r, c)), optimize=True)
    img.resize((600, 480), Image.LANCZOS).save(os.path.join(TILES, 'sweet-citadel1-ground-minimap.png'))
    img.resize((1920, 1536), Image.LANCZOS).save(os.path.join(D, 'ground-preview.jpg'), quality=88)
    print('ground ->', TILES)


if __name__ == '__main__':
    {'swatches': swatches, 'build': build}[sys.argv[1]]()
