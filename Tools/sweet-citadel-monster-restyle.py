"""Sweet Citadel monster RESTYLE to Style Bible V2.0 / Sweet Citadel palette V2.0 (16/12/2026, Sugar Knight sample).

Technical restyle, not a redesign: ChatGPT repaints the idle-DOWN row (4 frames) of the live sheet; that repaint is the colour / edge
reference. Every frame of every sheet (walk, idle, attack) is then re-coloured from the live frame by a colour-shift LUT learned from the
(live idle-down, repaint) pair (Tools/soft-cel-monster-anim-transfer.py), so alpha, silhouette, size, feet line, pivots and timing are the
live ones in every frame (no size drift), plus a body-coloured outline pass (the dark outer line takes a darkened tone of the body colour
next to it, lighter on the lit top-left side = lost edges).

  python Tools/sweet-citadel-monster-restyle.py strip <id> out.png            ChatGPT input: idle-down 4 frames x1.3 on #00FF00 1536x1024
  python Tools/sweet-citadel-monster-restyle.py fit <id> repaint.png          repaint -> ArtLibrary/.../<id>/restyle/<id>-idle-down-repaint.png
                                                                              (4 cells 384, fitted on the live frames: same box height + feet)
  python Tools/sweet-citadel-monster-restyle.py transfer <id> [outdir]        all sheets -> outdir (default ArtLibrary/.../<id>/restyle/sheets)
  python Tools/sweet-citadel-monster-restyle.py measure <id> <dir_a> <dir_b>  per-frame alpha box (top, bottom, left, right) diff, FAIL > 2 px
"""
import importlib.util, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LIVE = os.path.join(ROOT, 'Assets/Resources/Sprites/monsters/sweet-citadel')
ART = os.path.join(ROOT, 'Assets/ArtLibrary/monsters/sweet-citadel')
SHEETS = (('%s.png', 384), ('%s-idle.png', 384), ('%s-attack.png', 512))
STRIP_K = float(os.environ.get('RESTYLE_STRIP_K', '1.2'))   # wide monsters (Golem): 1.0 so the 4 figures keep >= 30 px gaps
KEY = tuple(int(os.environ.get('RESTYLE_KEY', '00FF00')[i:i + 2], 16) for i in (0, 2, 4)) + (255,)   # FF00FF for art with green (leaves)


def _load(name, rel):
    spec = importlib.util.spec_from_file_location(name, os.path.join(ROOT, rel))
    mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
    return mod


def _f(path):
    return np.asarray(Image.open(path).convert('RGBA'), np.float32) / 255


def _save(arr, path):
    os.makedirs(os.path.dirname(path), exist_ok=True)
    Image.fromarray((np.clip(arr, 0, 1) * 255 + .5).astype(np.uint8), 'RGBA').save(path, optimize=True)


def _box(a, thr=.3):
    ys, xs = np.nonzero(a > thr)
    if not len(ys):
        return 0, 0, 0, 0
    return int(ys.min()), int(ys.max()) + 1, int(xs.min()), int(xs.max()) + 1


def strip(mid, out, row=0, sheet='%s-idle.png', C=384):
    """One row (4 frames) of a live sheet on flat #00FF00 1536x1024, feet on one line, 4 slots of 384 px (attack cells scaled to fit)."""
    im = Image.open(os.path.join(LIVE, mid, sheet % mid)).convert('RGBA')
    W, H, feet = 1536, 1024, 820
    k = STRIP_K * 384 / C if C != 384 else STRIP_K
    canvas = Image.new('RGBA', (W, H), KEY)
    for i in range(4):
        cell = im.crop((i * C, row * C, (i + 1) * C, (row + 1) * C))
        big = cell.resize((round(C * k),) * 2, Image.LANCZOS)
        y0, y1, x0, x1 = _box(np.asarray(big)[..., 3] / 255.)
        canvas.alpha_composite(big, (i * 384 + 192 - round((x0 + x1) / 2), feet - y1))
    canvas.convert('RGB').save(out)
    print(out)


def live_alpha_fill(new, live, lut=None, slack=1, gap=2):
    """Fitted repaint -> game cell that keeps the LIVE silhouette within `slack` px:
    - repaint pixels count only inside the live alpha grown by `slack` px (nothing new outside the old figure);
    - key-tinted (olive) rim pixels of the repaint take a darker tone of the body colour next to them (outline coloured by material);
    - parts of the live figure the repaint left out by more than `gap` px (a plume lock drawn a little smaller) = live pixel re-coloured
      by the row's colour LUT, so no part of the design goes missing. Thin slivers <= gap px are left to the repaint's own outline
      (filling them drew a second, ghost outline inside the plume)."""
    la = live[..., 3]
    grown = ndimage.binary_dilation(la > .1, iterations=slack)
    ys = np.nonzero((la > .1).any(1))[0]
    if len(ys):                                   # feet line is sacred: nothing below the live figure's lowest row
        grown[ys.max() + 1:] = False
    ra = new[..., 3] * grown
    solid = ra > .85
    r, g, b = new[..., 0], new[..., 1], new[..., 2]
    edge = ndimage.distance_transform_edt(solid) <= 3
    olive = edge & (g > r - .12) & (b < g * .62) & ((r + g + b) / 3 < .6)
    clean = solid & ~olive
    _, (iy, ix) = ndimage.distance_transform_edt(~clean, return_indices=True)
    rgb = np.where(clean[..., None], new[..., :3], new[iy, ix, :3] * .62)
    alpha = ra
    dist = ndimage.distance_transform_edt(ra < .5)
    missing = (la > .5) & (dist > gap)
    missing = ndimage.binary_dilation(missing, iterations=gap) & (la > .05) & (ra < .5)
    if lut is not None and missing.any():
        tr = _load('softcelanim', 'Tools/soft-cel-monster-anim-transfer.py')
        rec = tr.apply_lut(live, lut)[..., :3]
        rgb = np.where(missing[..., None], rec, rgb)
        alpha = np.where(missing, la, alpha)
    out = np.zeros_like(new)
    out[..., :3] = rgb
    out[..., 3] = alpha
    return out


def register(new, lv, k0, cx, bottom, C):
    """Best scale (k0 +-4 %) and shift (+-8 px) of the repaint figure onto the live alpha (max IoU), feet near the live feet."""
    la = lv[..., 3] > .5
    best = None
    for k in k0 * np.linspace(.96, 1.04, 9):
        im = new.resize((max(1, round(new.width * k)), max(1, round(new.height * k))), Image.LANCZOS)
        for dy in range(-8, 9, 2):
            for dx in range(-8, 9, 2):
                cell = Image.new('RGBA', (C, C))
                cell.alpha_composite(im, (int(round(cx - im.width / 2.)) + dx, bottom - im.height + dy))
                a = np.asarray(cell)[..., 3] > 127
                iou = (a & la).sum() / max(1, (a | la).sum())
                if best is None or iou > best[0]:
                    best = (iou, cell, k, dx, dy)
    # refine 1 px
    iou, cell, k, dx0, dy0 = best
    im = new.resize((max(1, round(new.width * k)), max(1, round(new.height * k))), Image.LANCZOS)
    for dy in range(dy0 - 1, dy0 + 2):
        for dx in range(dx0 - 1, dx0 + 2):
            c2 = Image.new('RGBA', (C, C))
            c2.alpha_composite(im, (int(round(cx - im.width / 2.)) + dx, bottom - im.height + dy))
            a = np.asarray(c2)[..., 3] > 127
            v = (a & la).sum() / max(1, (a | la).sum())
            if v > best[0]:
                best = (v, c2, k, dx, dy)
    print('   register k %.3f (x%.3f of box fit) dx %+d dy %+d IoU %.3f' % (best[2], best[2] / k0, best[3], best[4], best[0]))
    return best[1]


def fit(mid, src, row=0, sheet='%s-idle.png', C=384, dst=None):
    """Repaint strip -> 4 cells 384 fitted onto the live idle-down frames (box height, bottom centre), alpha = repaint alpha."""
    rs = _load('rosoft', 'Tools/build-ro-soft-monsters.py')
    rgba = np.asarray(rs.key_any(src), np.float32)
    if rgba.max() > 1.5:
        rgba = rgba / 255.
    mx = np.maximum(rgba[..., 0], rgba[..., 2])
    rgba[..., 1] = np.where((rgba[..., 3] > 0) & (rgba[..., 1] > mx), mx, rgba[..., 1])   # despill the key fringe
    xs = rs.mm.valleys((rgba[..., 3] > .2).sum(0), 4)
    live = _f(os.path.join(LIVE, mid, sheet % mid))[row * C:(row + 1) * C]
    out = np.zeros_like(live)
    for i in range(4):
        sub = rgba[:, xs[i]:xs[i + 1]]
        # drop stray specks: keep the largest blob
        lab, n = ndimage.label(ndimage.binary_dilation(sub[..., 3] > .2, iterations=3))
        if n > 1:
            keep = lab == 1 + int(np.argmax(ndimage.sum(sub[..., 3] > .2, lab, range(1, n + 1))))
            sub = sub * keep[..., None]
        y0, y1, x0, x1 = _box(sub[..., 3])
        new = Image.fromarray((np.clip(sub[y0:y1, x0:x1], 0, 1) * 255 + .5).astype(np.uint8), 'RGBA')
        lv = live[:, i * C:(i + 1) * C]
        ly0, ly1, lx0, lx1 = _box(lv[..., 3])
        k = (ly1 - ly0) / float(y1 - y0)
        w, h = max(1, round(new.width * k)), ly1 - ly0
        cell = register(new, lv, k, (lx0 + lx1) / 2., ly1, C)
        w = cell.getbbox()[2] - cell.getbbox()[0]
        out[:, i * C:(i + 1) * C] = np.asarray(cell, np.float32) / 255
        iou = ((cell_a := np.asarray(cell)[..., 3] > 127) & (lv[..., 3] > .5)).sum() / max(1, (cell_a | (lv[..., 3] > .5)).sum())
        print('F%d live box w %d h %d | repaint w %d (x%.3f) width diff %+d px, alpha IoU %.3f' % (i + 1, lx1 - lx0, h, w, k, w - (lx1 - lx0), iou))
    tr = _load('softcelanim', 'Tools/soft-cel-monster-anim-transfer.py')
    src_c, dst_c = tr._pairs(live, out, C)
    lut = tr.build_lut(src_c, dst_c)
    for i in range(4):
        out[:, i * C:(i + 1) * C] = live_alpha_fill(out[:, i * C:(i + 1) * C], live[:, i * C:(i + 1) * C], lut)
    dst = dst or os.path.join(ART, mid, 'restyle', mid + '-idle-down-repaint.png')
    _save(out, dst)
    print(dst)


def body_outline(rgba, dark_k=.55, lit_k=.75, depth=4):
    """Outer outline coloured by the body: dark rim pixels (<= depth px from the alpha edge, darker than the body beside them) become the
    body colour beside them x dark_k (x lit_k on the lit top-left side = lost edge). Alpha untouched."""
    rgb, a = rgba[..., :3], rgba[..., 3]
    solid = a > .5
    L = rgb @ np.array([.299, .587, .114], np.float32)
    d = ndimage.distance_transform_edt(solid)
    body = solid & (d > depth)
    _, (iy, ix) = ndimage.distance_transform_edt(~body, return_indices=True)
    near = rgb[iy, ix]
    nl = near @ np.array([.299, .587, .114], np.float32)
    rim = (a > 0) & (d <= depth) & (L < nl * .8)
    # lit side: the outward normal points up / left
    gy, gx = np.gradient(ndimage.gaussian_filter(solid.astype(np.float32), 2))
    lit = np.clip((gy + gx) * 6, 0, 1)                      # +y and +x gradient into the body = edge on the top / left
    k = dark_k + (lit_k - dark_k) * lit
    target = near * k[..., None]
    # keep the line at least as dark as the target, never lighter than the drawn line by more than the target
    w = rim.astype(np.float32) * np.clip((nl - L) / np.maximum(nl, 1e-3) * 2, 0, 1)
    out = rgba.copy()
    out[..., :3] = rgb + (target - rgb) * w[..., None]
    return out


def transfer(mid, outdir=None, soft=None, outline=True):
    tr = _load('softcelanim', 'Tools/soft-cel-monster-anim-transfer.py')
    outdir = outdir or os.path.join(ART, mid, 'restyle', 'sheets')
    live_idle = _f(os.path.join(LIVE, mid, mid + '-idle.png'))
    ref = _f(os.path.join(ART, mid, 'restyle', mid + '-idle-down-repaint.png'))
    src, dst = tr._pairs(live_idle[:384], ref)
    lut = tr.build_lut(src, dst)
    print('%s: %d samples, mean shift %s' % (mid, len(src), np.round((dst - src).mean(0) * 255, 1)))
    for pat, C in SHEETS:
        p = os.path.join(LIVE, mid, pat % mid)
        rgba = _f(p)
        new = tr.apply_lut(rgba, lut)
        if soft:
            new = tr.soften(new, soft, C)
        if outline:
            new = body_outline(new)
        new[..., 3] = rgba[..., 3]
        _save(new, os.path.join(outdir, pat % mid))
        print(os.path.join(outdir, pat % mid))


def tone(rgba, sat=.86, hi=.22, keep_glow=True):
    """Asset-level finishing pass baked into the sheet (not a runtime shader): chroma x sat, light tones above L .78 pulled down
    by `hi` (metal / cream highlights -20 %), glowing eyes (saturated warm yellow-orange, bright) kept."""
    rgb = rgba[..., :3]
    L = rgb @ np.array([.299, .587, .114], np.float32)
    mx, mn = rgb.max(-1), rgb.min(-1)
    s = (mx - mn) / np.maximum(mx, 1e-4)
    glow = (s > .55) & (L > .55) & (rgb[..., 0] > rgb[..., 2] + .35) & (rgb[..., 1] > .55) if keep_glow else np.zeros(L.shape, bool)
    out = L[..., None] + (rgb - L[..., None]) * sat
    over = np.clip((L - .78) / .22, 0, 1)
    out = out - (over * hi * (L - .78))[..., None]
    out = np.where(glow[..., None], rgb, out)
    res = rgba.copy()
    res[..., :3] = np.clip(out, 0, 1)
    return res


KINDS = {'walk': ('%s.png', 384), 'idle': ('%s-idle.png', 384), 'attack': ('%s-attack.png', 512)}


def assemble(mid, outdir=None):
    """restyle/repaints/<kind>-r<row>.png (ChatGPT repaint of that row's strip) -> fitted rows pasted over copies of the live sheets in
    restyle/final/ (rows without a repaint stay live). Alpha of every frame = live alpha."""
    base = os.path.join(ART, mid, 'restyle')
    outdir = outdir or os.path.join(base, 'final')
    for kind, (pat, C) in KINDS.items():
        sheet = _f(os.path.join(LIVE, mid, pat % mid))
        for row in range(4):
            src = os.path.join(base, 'repaints', '%s-r%d.png' % (kind, row))
            if not os.path.exists(src):
                continue
            tmp = os.path.join(base, 'fitted', '%s-r%d.png' % (kind, row))
            print('%s row %d' % (kind, row))
            fit(mid, src, row, pat, C, tmp)
            sheet[row * C:(row + 1) * C] = _f(tmp)
        _save(sheet, os.path.join(outdir, pat % mid))
        _save(tone(sheet), os.path.join(base, 'final-toned', pat % mid))


def measure(mid, da, db):
    bad = 0
    for pat, C in SHEETS:
        A, B = _f(os.path.join(da, pat % mid)), _f(os.path.join(db, pat % mid))
        for r in range(4):
            for c in range(4):
                ba = _box(A[r * C:(r + 1) * C, c * C:(c + 1) * C, 3])
                bb = _box(B[r * C:(r + 1) * C, c * C:(c + 1) * C, 3])
                diff = max(abs(x - y) for x, y in zip(ba, bb))
                bad += diff > 2
                if diff:
                    print('%s r%d f%d box %s vs %s diff %d' % (pat % mid, r, c, ba, bb, diff))
    print('FAIL frames (>2 px):', bad)


if __name__ == '__main__':
    cmd, mid = sys.argv[1], sys.argv[2]
    if cmd == 'strip':           # strip <id> out.png [row] [sheet pattern] [cell]
        a = sys.argv[4:]
        strip(mid, sys.argv[3], int(a[0]) if a else 0, a[1] if len(a) > 1 else '%s-idle.png', int(a[2]) if len(a) > 2 else 384)
    elif cmd == 'fit':           # fit <id> repaint.png [row] [sheet pattern] [cell] [dst]
        a = sys.argv[4:]
        fit(mid, sys.argv[3], int(a[0]) if a else 0, a[1] if len(a) > 1 else '%s-idle.png', int(a[2]) if len(a) > 2 else 384,
            a[3] if len(a) > 3 else None)
    elif cmd == 'transfer':
        transfer(mid, sys.argv[3] if len(sys.argv) > 3 else None)
    elif cmd == 'assemble':
        assemble(mid, sys.argv[3] if len(sys.argv) > 3 else None)
    elif cmd == 'measure':
        measure(mid, sys.argv[3], sys.argv[4])
