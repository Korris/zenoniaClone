"""Offline preview (review only): Sunshore ground + plants + cover + approximate FakeSun shadows (contact + silhouette) around a tile.
Usage: python preview-west-beach-cover.py cx cy out.png [half_w half_h]"""
import re, sys, os
import numpy as np
from PIL import Image, ImageFilter
REPO = 'D:/zenoniaClone'
cx, cy, out = float(sys.argv[1]), float(sys.argv[2]), sys.argv[3]
hw = float(sys.argv[4]) if len(sys.argv) > 4 else 13; hh = float(sys.argv[5]) if len(sys.argv) > 5 else 7.5
T = 64
J = Image.open(REPO + '/Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-5760.png').convert('RGB')
x0, y0 = cx - hw, cy - hh
crop = J.crop((int(x0 * 40), int(y0 * 40), int((cx + hw) * 40), int((cy + hh) * 40))).resize((int(2 * hw * T), int(2 * hh * T)), Image.LANCZOS)
base = np.asarray(crop, np.float32) / 255
W, H = crop.size
src = open(REPO + '/Assets/Scripts/Maps/SunshoreBeachProps.cs', encoding='utf-8').read() + open(REPO + '/Assets/Scripts/Maps/SunshoreBeachDecor.cs', encoding='utf-8').read()
items = []
for n, x, y in re.findall(r'new MapProp\("(\w+)", (\d+), (\d+)\)', src): items.append((n, int(x) + 0.5, int(y) + 1.0, 1.0, False))
ROT = {}
for m in re.finditer(r'new SunshoreCoverPlant\("(\w+)", ([\d.]+)f, ([\d.]+)f, ([\d.]+)f, (\w+)(?:, (-?[\d.]+)f)?', src):
    it = (m.group(1), float(m.group(2)), float(m.group(3)), float(m.group(4)), m.group(5) == 'true'); items.append(it); ROT[it] = float(m.group(6) or 0)
for fn in ['sunshore-ground-cover.txt', 'sunshore-sand-scatter.txt']:
    for ln in open(REPO + '/Assets/Resources/Data/maps/' + fn, encoding='utf-8'):
        t = ln.split()
        if t and t[0] in ('C', 'M', 'D', 'F'): items.append((t[1], float(t[2]), float(t[3]), float(t[4]), t[5] == '1'))
        if t and t[0] == 'S': src += ' new SunshoreCoverSprite("%s", %s, %s, %s, %s)' % tuple(t[1:6])
items = [i for i in items if x0 - 3 < i[1] < cx + hw + 3 and y0 - 1 < i[2] < cy + hh + 5]
cache = {}
RT = {}
def spr(n, s, f, r=0.0):
    k = (n, s, f, r); RT[n] = 0
    if k not in cache:
        p = REPO + '/Assets/Resources/Sprites/village/props/%s.png' % n
        if not os.path.exists(p): p = REPO + '/Assets/ArtLibrary/maps/sunshore-beach/ground-cover/%s.png' % n
        if not os.path.exists(p): p = REPO + '/Assets/ArtLibrary/maps/sunshore-beach/sand-decals/%s.png' % n
        if not os.path.exists(p):
            ex = re.search(r'new SunshoreCoverSprite\("%s", (\d+), (\d+), (\d+), (\d+)\)' % n, src)
            at = Image.open(REPO + '/Assets/Resources/Sprites/village/props/sunshore-ground-cover-atlas.png').convert('RGBA')
            X, Y, Wd, Hd = map(int, ex.groups()); im0 = at.crop((X, at.height - Y - Hd, X + Wd, at.height - Y))
            im0.save(REPO + '/plans/261213-1414-sunshore-depth-plants/review/_grain.png'); p = REPO + '/plans/261213-1414-sunshore-depth-plants/review/_grain.png' 
        im = Image.open(p).convert('RGBA')
        im = im.resize((max(1, round(im.width * s)), max(1, round(im.height * s))), Image.LANCZOS)
        if f: im = im.transpose(Image.FLIP_LEFT_RIGHT)
        if k[0] in RT and RT[k[0]]: im = im.rotate(RT[k[0]], expand=True, resample=Image.BICUBIC)
        cache[k] = im
    return cache[k]
sun = np.array([0.990, -0.139]); sun /= np.linalg.norm(sun)   # screen: right, down
sh = np.zeros((H, W), np.float32)
def kind(n):
    t = n.lower()
    if 'pebbles' in t: return None
    if 'palm' in t: return 'tree'
    if t.startswith('ssb') or t.startswith('ssc') or 'shell' in t or 'star' in t: return 'decor'
    return 'rock'
for n, x, y, s, f in items:
    k = kind(n)
    if k is None: continue
    im = spr(n, s, f); a = np.asarray(im, np.float32)[..., 3] / 255
    bx, by = (x - x0) * T, (y - y0) * T
    cast_a = {'tree': 0.46, 'rock': 0.41, 'decor': 0.27}[k]
    if not (k == 'decor' and ('shell' in n.lower() or 'star' in n.lower())):
        L = {'tree': 0.55, 'rock': 0.45, 'decor': 0.28}[k]
        hpx, wpx = a.shape
        perp = np.array([-sun[1], sun[0]]) * -1   # screen: up for u increasing (world p = (-d.y, d.x))
        for r in range(hpx):     # row r from top; height above foot = hpx - r
            hgt = hpx - 1 - r
            row = a[r] > 0.5
            if not row.any(): continue
            xs = np.nonzero(row)[0]
            u = (xs - wpx / 2) * 0.72 * 0.45
            xx = (bx + sun[0] * L * hgt + perp[0] * u).astype(int)
            yy = (by + sun[1] * L * hgt + perp[1] * u).astype(int)
            ok = (xx >= 0) & (xx < W) & (yy >= 0) & (yy < H)
            if ok.any(): sh[yy[ok], xx[ok]] = np.maximum(sh[yy[ok], xx[ok]], cast_a)
    rx = im.width * (0.16 if k == 'tree' else 0.42 if k == 'rock' else 0.36) * (1 if k != 'tree' else 1.4)
    ry = max(3, rx * (0.45 if k == 'tree' else 0.4))
    ca = {'tree': 0.52, 'rock': 0.48, 'decor': 0.36}[k]
    yy, xx = np.ogrid[:H, :W]
    d = np.sqrt(((xx - bx - 3) / rx) ** 2 + ((yy - by - 2) / ry) ** 2)
    kk = np.clip((1 - d) / 0.32, 0, 1); sh = np.maximum(sh, ca * kk * kk * (3 - 2 * kk))
shm = np.asarray(Image.fromarray((np.clip(sh, 0, 1) * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(2.5)), np.float32) / 255
shm = np.minimum(shm, 0.60)
tint = np.array([0x68, 0x4B, 0x58]) / 255
img = base * (1 - shm[..., None] * (1 - tint))
canvas = Image.fromarray((img * 255).astype(np.uint8)).convert('RGBA')
# flat plants first (sorted by y), then palms / chairs y-sorted on top
flat = sorted([i for i in items if kind(i[0]) == 'decor' or i[0].startswith('ssd') and ('shell' in i[0].lower() or 'star' in i[0].lower() or 'pebble' in i[0].lower())], key=lambda i: i[2])
stand = sorted([i for i in items if i not in flat], key=lambda i: i[2])
for n, x, y, s, f in flat + stand:
    im = spr(n, s, f)
    canvas.alpha_composite(im, (int((x - x0) * T - im.width / 2), int((y - y0) * T - im.height))) if 0 <= int((x - x0) * T - im.width / 2) and 0 <= int((y - y0) * T - im.height) else None
canvas.convert('RGB').save(out)
print(len(items), 'items')
