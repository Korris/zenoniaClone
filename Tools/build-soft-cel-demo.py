"""Soft Cel V2.0 DEMO (14/12/2026): soft-cel twins of Beach 1 art under Assets/Resources/SoftCel/<same path> (`--soft-cel`, SoftCelDemo.cs).
The approved art is never written. Art director = ChatGPT (chat https://chatgpt.com/c/6b1ed94d-2370-83ec-8328-c87ac2eb3996), plan + offline
grade preset "V2.0-R1": docs/reference/art-direction/soft-cel-demo/soft-cel-demo-plan-chatgpt.txt.

  python Tools/build-soft-cel-demo.py grade            Beach 1 ground chunks + minimap, occluder atlas, ground-cover atlas, chairs / umbrellas
                                                       (until repainted) graded per material (sand / grass / rock / sea / small decor)
  python Tools/build-soft-cel-demo.py plants SHEET.png cut ChatGPT's soft-cel edit of the plant sheet (same layout as the v3 sheet) into the
                                                       21 ssb*.png twins (same names, sizes, pivots as Tools/cut-sunshore-beach-props.py)
  python Tools/build-soft-cel-demo.py patch X0 Y0 SRC.png [rock]   ChatGPT repaint of the graded 1440x960 window at world px (X0, Y0), pasted
                                                       back on the rock mask only (64 px rim locked)
  python Tools/build-soft-cel-demo.py decor SHEET.png  chairs / umbrellas from ChatGPT's edit of the v3 decor sheet
  python Tools/build-soft-cel-demo.py monster ID SRC.png   idle-down row (4 frames) of ChatGPT's soft-cel edit -> SoftCel/.../<id>-idle.png row 0
  python Tools/build-soft-cel-demo.py monster-anims [ID ...]   EVERY frame (walk, idle, attack, Puffle blink) of the 4 Beach 1 monsters,
                                                       "Monster Soft Cel 65% - Grade Plus V2.0" (ChatGPT 14/12): colour shift learned from the
                                                       approved idle-down repaint + fixed structure pass, live alpha / layout
                                                       (Tools/soft-cel-monster-anim-transfer.py). The repaint is kept as reference in
                                                       Assets/ArtLibrary/soft-cel-demo/monster-idle-down-repaint/ (the idle twin is overwritten).
  python Tools/build-soft-cel-demo.py preview OUT.png  graded vs current crops side by side
"""
import os
import sys
import importlib.util
import numpy as np
from PIL import Image, ImageFilter

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(REPO, 'Assets/Resources')
OUT = os.path.join(RES, 'SoftCel')
TILES = 'Sprites/village/tiles/'
PROPS = 'Sprites/village/props/'
GROUND = [TILES + 'sunshore-beach1-ground-r%dc%d' % (r, c) for r in range(8) for c in range(5)] + [TILES + 'sunshore-beach1-ground-minimap']
DECOR = [PROPS + n for n in ('ssdChairBlueA', 'ssdChairBlueB', 'ssdChairRedA', 'ssdChairRedB',
                             'ssdUmbrellaBlueA', 'ssdUmbrellaBlueB', 'ssdUmbrellaYellowA', 'ssdUmbrellaYellowB')]
COVER = PROPS + 'sunshore-ground-cover-atlas'
REPAINTED_DECOR = os.path.join(REPO, 'Assets/ArtLibrary/soft-cel-demo/decor-repainted.txt')   # marker: chairs / umbrellas came from the repaint
OCCLUDER = TILES + 'sunshore-beach-occluders-0'


def rgb_to_hsv(rgb):
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    mx, mn = rgb.max(-1), rgb.min(-1)
    d = mx - mn
    h = np.zeros_like(mx)
    m = d > 1e-6
    rm = m & (mx == r); gm = m & (mx == g) & ~rm; bm = m & ~rm & ~gm
    h[rm] = ((g - b)[rm] / d[rm]) % 6
    h[gm] = (b - r)[gm] / d[gm] + 2
    h[bm] = (r - g)[bm] / d[bm] + 4
    h = h * 60.0
    s = np.where(mx > 1e-6, d / np.maximum(mx, 1e-6), 0)
    return h, s, mx


def hsv_to_rgb(h, s, v):
    h = (h % 360) / 60.0
    i = np.floor(h).astype(int) % 6
    f = h - np.floor(h)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    out = np.zeros(h.shape + (3,))
    for k, (a, b, c) in enumerate(((v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q))):
        sel = i == k
        out[sel] = np.stack([a[sel], b[sel], c[sel]], -1)
    return out


def smooth(x, a, b):
    t = np.clip((x - a) / (b - a), 0, 1)
    return t * t * (3 - 2 * t)


def band(h, lo, hi, soft=12.0):
    """Membership of hue h in [lo, hi] degrees, soft edges."""
    return smooth(h, lo - soft, lo) * (1 - smooth(h, hi, hi + soft))


# V2.0-R1 (ChatGPT): (hue shift deg, sat mul, value mul bright, value mul dark, contrast, dark lift)
PRESET = {
    'sand': (-1.0, 0.80, 1.06, 1.06, 0.94, 0.00),   # R2 (ChatGPT in-game R1: less pink, sunnier cream; V x1.035 + the contrast pull -> 1.06)
    'green': (5.0, 0.85, 1.00, 1.04, 0.94, 0.00),   # R2: R1 x (sat 1.04, bright 1.04, dark 0.96, contrast 1.04)
    'rock': (0.0, 0.81, 1.03, 1.00, 0.78, 0.16),   # R2: outline contrast -10-12 %, outlines +6 %, shade sat -5 %, top cream +3 %
    'sea': (0.0, 0.93, 1.01, 1.01, 0.96, 0.00),
    'decor': (0.0, 0.90, 1.00, 1.00, 0.81, 0.10),   # R2: decal outlines -8-10 %
}


def apply_preset(rgb, h, s, v, p):
    dh, sm, vb, vd, con, lift = p
    hh = h + dh
    ss = np.clip(s * sm, 0, 1)
    vv = v * (vd + (vb - vd) * smooth(v, 0.35, 0.75))
    vv = vv + lift * (1 - smooth(v, 0.15, 0.6)) * (1 - vv) * 0.9
    out = hsv_to_rgb(hh, ss, np.clip(vv, 0, 1))
    return np.clip(0.5 + (out - 0.5) * con, 0, 1)


def weights(h, s, v, mode):
    """Per-pixel material weights (sum 1). mode 'ground' / 'cover' / 'decor'."""
    if mode == 'decor':
        return {'decor': np.ones_like(h)}
    green = band(h, 70, 165, 10) * smooth(s, 0.12, 0.3)   # sand reaches hue ~50-55: greens start at 60
    sea = band(h, 172, 235) * smooth(s, 0.15, 0.35)
    warm = np.clip(1 - green - sea, 0, 1)
    if mode == 'cover':   # grass atlas: greens on the green preset, flowers / petals keep their colour (decor preset)
        return {'green': green + sea, 'decor': warm}
    # warm ground: bright, mid-saturated yellow-orange = sand; darker / pinker / desaturated = rock (and outlines)
    sandy = band(h, 22, 52, 8) * smooth(v, 0.70, 0.85) * smooth(s, 0.18, 0.3)
    return {'green': green, 'sea': sea, 'sand': warm * sandy, 'rock': warm * (1 - sandy)}


def texture_soften(rgb, k, radius=6):
    """Sand 'texture contrast x0.88': shrink detail around a blurred base (no blur of the picture itself)."""
    img = Image.fromarray((np.clip(rgb, 0, 1) * 255).astype(np.uint8))
    base = np.asarray(img.filter(ImageFilter.GaussianBlur(radius)), np.float32) / 255
    return base + (rgb - base) * k


def grade_array(rgba, mode):
    rgb = rgba[..., :3].astype(np.float64) / 255
    h, s, v = rgb_to_hsv(rgb)
    w = weights(h, s, v, mode)
    out = np.zeros_like(rgb)
    for name, wt in w.items():
        g = apply_preset(rgb, h, s, v, PRESET[name])
        if name == 'sand':
            g = texture_soften(g, 0.92)   # R2 texture contrast x0.92
        out += g * wt[..., None]
    total = sum(w.values())[..., None]
    out = out + rgb * np.clip(1 - total, 0, 1)
    res = rgba.copy()
    res[..., :3] = (np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)
    return res


def grade_file(rel, mode):
    src = os.path.join(RES, rel + '.png')
    if not os.path.exists(src):
        return False
    rgba = np.asarray(Image.open(src).convert('RGBA'))
    dst = os.path.join(OUT, rel + '.png')
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    Image.fromarray(grade_array(rgba, mode), 'RGBA').save(dst, optimize=True)
    return True


def grade():
    n = 0
    for rel in GROUND:
        n += grade_file(rel, 'ground')
    n += grade_file(OCCLUDER, 'ground')
    n += grade_file(COVER, 'cover')
    for rel in DECOR:
        if not os.path.exists(REPAINTED_DECOR):
            n += grade_file(rel, 'decor')
    print('graded %d textures -> %s' % (n, OUT))


def _load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
    return mod


def plants(sheet):
    """Same cut as Tools/cut-sunshore-beach-props.py (bands, colour-to-alpha, sizes), written into SoftCel/ instead of the live props."""
    cp = _load('cutprops', os.path.join(REPO, 'Tools/cut-sunshore-beach-props.py'))
    cp.SHEET = os.path.abspath(sheet)
    cp.PROPS = os.path.join(OUT, PROPS)
    os.makedirs(cp.PROPS, exist_ok=True)
    out = cp.cut_sheet()
    live = os.path.join(RES, PROPS)
    for name, (tw, th) in sorted(out.items()):
        old = Image.open(os.path.join(live, name + '.png')).size
        new = Image.open(os.path.join(cp.PROPS, name + '.png')).size
        flag = '' if abs(old[0] - new[0]) <= max(4, 0.06 * old[0]) and old[1] == new[1] else '  <-- size differs from live'
        print('%-14s live %s soft %s%s' % (name, old, new, flag))


MONSTERS = 'Sprites/monsters/sunshore/'


def _alpha_box(a, thr=0.5):
    ys, xs = np.nonzero(a > thr)
    return ys.min(), ys.max() + 1, xs.min(), xs.max() + 1


def monster(mid, src):
    """Row 0 (idle DOWN, 4 frames, 384 cells) of <id>-idle.png from ChatGPT's soft-cel edit of the 4-frame strip: each new frame is fitted
    onto the live frame (height of the opaque box, bottom centre on the live bottom centre), so feet line, size and breath stay as approved."""
    rs = _load('rosoft', os.path.join(REPO, 'Tools/build-ro-soft-monsters.py'))
    rgba = np.asarray(rs.key_any(src), np.float32)
    if rgba.max() > 1.5:
        rgba = rgba / 255.0
    if rgba[:8, :8, 1].mean() > 0.5 or np.asarray(Image.open(src).convert('RGB'))[:8, :8, 1].mean() > 150:   # green key: no Beach 1 monster has a green hue
        mx = np.maximum(rgba[..., 0], rgba[..., 2])
        rgba[..., 1] = np.where((rgba[..., 3] > 0) & (rgba[..., 1] > mx), mx, rgba[..., 1])   # despill the key fringe
    alpha = rgba[..., 3] > 0.2
    xs = rs.mm.valleys(alpha.sum(0), 4)
    live_path = os.path.join(RES, MONSTERS + '%s/%s-idle.png' % (mid, mid))
    sheet = Image.open(live_path).convert('RGBA')
    C = 384
    for i in range(4):
        sub = rgba[:, xs[i]:xs[i + 1]]
        y0, y1, x0, x1 = _alpha_box(sub[..., 3])
        new = Image.fromarray((np.clip(sub[y0:y1, x0:x1], 0, 1) * 255 + 0.5).astype(np.uint8), 'RGBA')
        live = np.asarray(sheet.crop((i * C, 0, (i + 1) * C, C)), np.float32) / 255
        ly0, ly1, lx0, lx1 = _alpha_box(live[..., 3])
        k = (ly1 - ly0) / float(y1 - y0)
        w, h = max(1, int(round(new.width * k))), ly1 - ly0
        new = new.resize((w, h), Image.LANCZOS)
        cell = Image.new('RGBA', (C, C))
        cx = (lx0 + lx1) / 2.0
        cell.alpha_composite(new, (int(round(cx - w / 2.0)), ly0))
        sheet.paste(cell, (i * C, 0))
        print('%s F%d: live box w %d h %d, new w %d (x%.3f)' % (mid, i + 1, lx1 - lx0, h, w, k))
    dst = os.path.join(OUT, MONSTERS + '%s/%s-idle.png' % (mid, mid))
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    sheet.save(dst, optimize=True)
    print(dst)


BEACH1_MONSTERS = ('sunSandyPuffle', 'sunHermitBouncer', 'sunCoralHopper', 'sunTideJelly')
REPAINT_REF = os.path.join(REPO, 'Assets/ArtLibrary/soft-cel-demo/monster-idle-down-repaint')


def monster_anims(ids):
    """All sheets of each monster -> SoftCel/ twins. The approved idle-down repaint (what `monster` wrote) is the colour reference: it is
    copied once to REPAINT_REF and read from there, because the twin idle sheet itself gets overwritten by the Grade Plus version."""
    import shutil
    tr = _load('softcelanim', os.path.join(REPO, 'Tools/soft-cel-monster-anim-transfer.py'))
    os.makedirs(REPAINT_REF, exist_ok=True)
    for mid in ids or BEACH1_MONSTERS:
        ref = os.path.join(REPAINT_REF, mid + '-idle.png')
        twin = os.path.join(OUT, MONSTERS + '%s/%s-idle.png' % (mid, mid))
        if not os.path.exists(ref):
            shutil.copyfile(twin, ref)
        for f in tr.transfer(RES, mid, OUT, ref=ref):
            print(f)


CH_W, CH_H = 1440, 960


def _world(rows, cols):
    """Graded Beach 1 ground as one picture (only the chunks listed; others black)."""
    W = Image.new('RGB', (CH_W * 5, CH_H * 8))
    for r in rows:
        for c in cols:
            W.paste(Image.open(os.path.join(OUT, TILES + 'sunshore-beach1-ground-r%dc%d.png' % (r, c))).convert('RGB'), (c * CH_W, r * CH_H))
    return W


def patch(x0, y0, src, what='rock'):
    """ChatGPT's repaint of the 1440 x 960 window at world px (x0, y0) of the GRADED ground, pasted back only where `what` is (rock mask of
    the graded window, grown 10 px, feathered 6 px; 64 px window rim locked), after a phase-correlation shift check; writes the touched chunks."""
    rows = range(max(0, y0 // CH_H), min(8, (y0 + CH_H - 1) // CH_H + 1))
    cols = range(max(0, x0 // CH_W), min(5, (x0 + CH_W - 1) // CH_W + 1))
    W = _world(rows, cols)
    base = np.asarray(W.crop((x0, y0, x0 + CH_W, y0 + CH_H)), np.float64) / 255
    new = np.asarray(Image.open(src).convert('RGB').resize((CH_W, CH_H), Image.LANCZOS), np.float64) / 255
    # shift check (whole-pixel), luminance phase correlation
    la, lb = base.mean(2), new.mean(2)
    F = np.fft.fft2(la - la.mean()) * np.conj(np.fft.fft2(lb - lb.mean()))
    corr = np.fft.ifft2(F / np.maximum(np.abs(F), 1e-9)).real
    dy, dx = np.unravel_index(np.argmax(corr), corr.shape)
    dy = dy - CH_H if dy > CH_H // 2 else dy
    dx = dx - CH_W if dx > CH_W // 2 else dx
    print('repaint shift vs window: dx %d dy %d (applied)' % (dx, dy))
    new = np.roll(np.roll(new, dy, 0), dx, 1)
    # R2 (ChatGPT in-game R1, P1.1) on the repainted rock itself: outline contrast -10 %, outlines / shade lifted 6 %, sat -5 %, top +3 %
    hn, sn, vn = rgb_to_hsv(new)
    new = apply_preset(new, hn, sn, vn, (0.0, 0.95, 1.03, 1.00, 0.90, 0.06))
    h, s_, v = rgb_to_hsv(base)
    m = weights(h, s_, v, 'ground')[what] > 0.5
    from scipy import ndimage
    m = ndimage.binary_opening(m, iterations=2)
    lab, n = ndimage.label(m)
    if n:
        sz = ndimage.sum(m, lab, range(1, n + 1))
        m = np.isin(lab, 1 + np.nonzero(sz > 400)[0])
    m = ndimage.binary_dilation(m, iterations=10).astype(np.float64)
    m = np.asarray(Image.fromarray((m * 255).astype(np.uint8)).filter(ImageFilter.GaussianBlur(6)), np.float64) / 255
    rim = np.ones_like(m)
    for k in range(64):
        f = k / 64.0
        rim[k, :] = np.minimum(rim[k, :], f); rim[-1 - k, :] = np.minimum(rim[-1 - k, :], f)
        rim[:, k] = np.minimum(rim[:, k], f); rim[:, -1 - k] = np.minimum(rim[:, -1 - k], f)
    m = m * rim
    out = base * (1 - m[..., None]) + new * m[..., None]
    W.paste(Image.fromarray((np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)), (x0, y0))
    for r in rows:
        for c in cols:
            p = os.path.join(OUT, TILES + 'sunshore-beach1-ground-r%dc%d.png' % (r, c))
            rgba = Image.open(p).convert('RGBA')
            piece = W.crop((c * CH_W, r * CH_H, (c + 1) * CH_W, (r + 1) * CH_H)).convert('RGBA')
            piece.putalpha(rgba.getchannel('A'))
            piece.save(p, optimize=True)
            print('wrote', p)
    Image.fromarray((m * 255).astype(np.uint8)).save(os.path.join(REPO, 'plans/261214-softcel-demo/review/patch-mask-%d-%d.png' % (x0, y0)))


def decor(sheet):
    """Chairs + umbrellas from ChatGPT's soft-cel edit of the v3 decor sheet (same cut as Tools/cut-sunshore-beach-decor.py), into SoftCel/;
    the decals of that sheet (shells / stars / pebbles) are dropped (they live in the graded ground-cover atlas)."""
    import tempfile
    cd = _load('cutdecor', os.path.join(REPO, 'Tools/cut-sunshore-beach-decor.py'))
    cd.SHEET = os.path.abspath(sheet)
    cd.PROPS = os.path.join(OUT, PROPS)
    cd.DECAL_SRC = tempfile.mkdtemp(prefix='softcel-decals-')
    sizes = cd.cut(cd.palm_tool())
    open(REPAINTED_DECOR, 'w').write('chairs / umbrellas repainted from %s: grade leaves them alone' % os.path.basename(sheet))
    for rel in DECOR:
        name = os.path.basename(rel)
        print('%-20s live %s soft %s' % (name, Image.open(os.path.join(RES, rel + '.png')).size, Image.open(os.path.join(OUT, rel + '.png')).size))


def preview(out):
    rows = []
    for rel, box in ((TILES + 'sunshore-beach1-ground-r2c2', (0, 0, 1440, 960)), (COVER, None)):
        a = Image.open(os.path.join(RES, rel + '.png')).convert('RGBA')
        b = Image.open(os.path.join(OUT, rel + '.png')).convert('RGBA')
        if box:
            a, b = a.crop(box), b.crop(box)
        w, h = a.size
        pair = Image.new('RGBA', (w * 2 + 10, h), (40, 40, 40, 255))
        pair.alpha_composite(a, (0, 0)); pair.alpha_composite(b, (w + 10, 0))
        rows.append(pair)
    W = max(r.width for r in rows)
    sheet = Image.new('RGB', (W, sum(r.height for r in rows)), (40, 40, 40))
    y = 0
    for r in rows:
        sheet.paste(r.convert('RGB'), (0, y)); y += r.height
    sheet.thumbnail((2400, 2400))
    sheet.save(out)
    print(out)


if __name__ == '__main__':
    cmd = sys.argv[1]
    if cmd == 'grade':
        grade()
    elif cmd == 'plants':
        plants(sys.argv[2])
    elif cmd == 'patch':
        patch(int(sys.argv[2]), int(sys.argv[3]), sys.argv[4], sys.argv[5] if len(sys.argv) > 5 else 'rock')
    elif cmd == 'decor':
        decor(sys.argv[2])
    elif cmd == 'monster':
        monster(sys.argv[2], sys.argv[3])
    elif cmd == 'monster-anims':
        monster_anims(sys.argv[2:])
    elif cmd == 'preview':
        preview(sys.argv[2])
    else:
        raise SystemExit(__doc__)
