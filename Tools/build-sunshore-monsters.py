"""Sunshore Beach monsters (13/12/2026, Vivid Chibi Fantasy): cut the ChatGPT 4 x 3 sheets (4 frames x rows down, up, right;
left = right mirrored) into game WALK + IDLE sheets. Same cutting as Tools/build-taurus-monsters.py (keying, row / column valleys,
feet placement come from Tools/build-ro-soft-monsters.py / build-meadow-monsters.py); the second sheet is a standing loop
(`<id>-idle.png`, Monster.Visuals plays it at 260 ms a frame while the monster stands) instead of an attack sheet.

Source  Assets/ArtLibrary/monsters/sunshore/<id>/<id>-{walk,idle}-chatgpt-N.png   (highest N wins, flat #FF00FF or #00FF00)
Output  Assets/Resources/Sprites/monsters/sunshore/<id>/<id>.png        walk 4x4 cells 384 (1536x1536), rows down, up, left, right, feet = last px row
        Assets/Resources/Sprites/monsters/sunshore/<id>/<id>-idle.png   idle, same layout
Check   Assets/ArtLibrary/monsters/sunshore/<id>/check/<id>-frames.png  walk (left) + idle (right) on sand + dark, hero for scale

Body height = fraction of the hero height H (164 px in a 192 cell, x2 here). Design: docs/reference/art-direction/beach-tone/
sunshore-beach/sunshore-monsters-final-chatgpt.png (crops in .../monsters/design-crops/).

  python Tools/build-sunshore-monsters.py build <id> [...]
  python Tools/build-sunshore-monsters.py check <id> [...]
"""
import importlib.util, os, sys
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC = f"{ROOT}/Assets/ArtLibrary/monsters/sunshore"
OUT = f"{ROOT}/Assets/Resources/Sprites/monsters/sunshore"
HERO_H = 164
MUL = 2                      # every Sunshore sheet uses double cells (walk 384); MonsterDef WalkCellPx = 384
# body height (tallest painted part, main blob) as a fraction of H; the four normals +27 % (Agent A / ChatGPT: Puffle ~0.77 of the hero; MapUnitScale draws hero AND monsters x1.5 on Sunshore, so this ratio is what shows) after the in-game check on the 144x96 map (13/12)
SIZE_H = {"sunSandyPuffle": 0.79, "sunHermitBouncer": 0.91, "sunCoralHopper": 0.84, "sunTideJelly": 0.91,
          "sunMangoPuffer": 1.00, "sunReefShaman": 1.00, "sunCoconutBruiser": 1.10, "sunSuncrestColossus": 2.40}
# floaters: body lifted this many px (192 cell) above the feet line; the game draws the shadow at the feet
HOVER = {"sunTideJelly": 12, "sunMangoPuffer": 12}
DESPECK = {k: 0.03 for k in SIZE_H}   # small detached chips (water drops, sparkles) dropped


def _load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
    return mod


tm = _load("taurusmon", f"{ROOT}/Tools/build-taurus-monsters.py")   # despeck hook + shared helpers
rs, mm = tm.rs, tm.mm
tm.DESPECK.update(DESPECK)


# sheets drawn with 4 rows (down, up, LEFT, right) instead of 3 (left = right mirrored): a held prop must stay in the same hand
# (Reef Shaman's staff). Key = (id, kind).
FOUR_ROWS = {("sunReefShaman", "attack")}


def frames(mid, kind):
    path = rs.latest(mid, kind)
    if (mid, kind) not in FOUR_ROWS:
        return rs.frames_4x3(path)
    rgba = rs.key_any(path)
    alpha = rgba[..., 3] > 0.2
    ys = mm.valleys(alpha.sum(1), 4)
    out = []
    for r in range(4):
        xs = mm.valleys(alpha[ys[r]:ys[r + 1]].sum(0), 4)
        out += [mm.extract(rgba, (ys[r], ys[r + 1], xs[c], xs[c + 1])) for c in range(4)]
    return out


def align_on_mass(frs):
    """Floaters: a tail / tentacle swinging down must not lift the body, so each row is aligned on the body's centre of mass."""
    for r in range(4):
        row = frs[r * 4:(r + 1) * 4]
        cys = [f["oy"] + float(np.average(np.arange(f["h"]), weights=f["img"][..., 3].sum(1) + 1e-6)) for f in row]
        d = float(np.median([f["bottom"] - cy for f, cy in zip(row, cys)]))
        for f, cy in zip(row, cys):
            f["bottom"] = cy + d


def build_attack(mid, s_walk, walk, lift):
    """Attack sheet like the Taurus / Libra monsters: 4x4 cells of 512 (2 x 256), feet on row 448 (Monster.LoadSheets pivot 32/256),
    rows down, up, left, right; columns = Monster.AttackIndex 0-1 wind-up, 2 strike (the damage instant = end of the wind-up), 3 recovery.
    Body scale = walk scale, matched on the recovery frame (column 4) to the walk median height (+-25 %), capped by the cell."""
    try:
        atk = frames(mid, "attack")
    except SystemExit:
        return
    ac, feet = 256 * MUL, 224 * MUL
    if mid in HOVER:
        align_on_mass(atk)
    k =float(np.median([f["main_h"] for f in walk])) / float(np.median([atk[r * 4 + 3]["main_h"] for r in range(4)]))
    sa = s_walk * min(1.25, max(0.8, k))
    sa = min([sa] + [min((ac - 2 * mm.MARGIN) / f["w"], (feet - lift - mm.MARGIN) / f["h"]) for f in atk])
    sheet = mm.sheet_from(mm.place(atk, sa, ac, feet - lift), ac)
    mm.to_image(sheet).save(f"{OUT}/{mid}/{mid}-attack.png")
    print(f"  attack: scale {sa:.3f} = x{sa / s_walk:.3f} of walk; halo {mm.halo_count(sheet)}")


BLINK_ACTIVE = {"sunSandyPuffle"}   # monsters whose -idle-blink.png is written into Resources (13/12: Puffle only until the user approves)


EYE_BOX = {   # blink edits that drift the pose (claws / shell): paste the eyes only, (x0, y0, x1, y1) of the figure bbox per row
    "sunCoralHopper": {2: (0.0, 0.35, 0.32, 0.75), 3: (0.68, 0.35, 1.0, 0.75)},
    "sunMangoPuffer": {0: (0.22, 0.30, 0.78, 0.62), 2: (0.05, 0.25, 0.45, 0.62), 3: (0.55, 0.25, 0.95, 0.62)},
    "sunReefShaman": {0: (0.33, 0.40, 0.80, 0.585), 2: (0.25, 0.32, 0.55, 0.56), 3: (0.42, 0.32, 0.75, 0.56)},
    "sunCoconutBruiser": {0: (0.30, 0.38, 0.70, 0.62), 2: (0.12, 0.38, 0.48, 0.64), 3: (0.52, 0.38, 0.88, 0.64)},
    "sunSuncrestColossus": {0: (0.36, 0.12, 0.64, 0.36), 2: (0.10, 0.12, 0.45, 0.36), 3: (0.55, 0.12, 0.90, 0.36)},
    "sunHermitBouncer": {0: (0.30, 0.55, 0.70, 0.80), 2: (0.02, 0.48, 0.30, 0.75), 3: (0.70, 0.48, 0.98, 0.75)},
}
DARK_FACE = {"sunReefShaman", "sunCoconutBruiser", "sunSuncrestColossus"}
FULL_BLINK_FRAME = True   # 13/12: eye-blob masks missed eyes (one-eyed blinks); the whole frame, registered to 1 px on the idle frame


def shift0(a, dy, dx):
    """Shift an image by (dy, dx) with zero fill (np.roll would wrap the feet round to the top)."""
    out = np.zeros_like(a)
    h, w = a.shape[:2]
    out[max(0, dy):h + min(0, dy), max(0, dx):w + min(0, dx)] = a[max(0, -dy):h - max(0, dy), max(0, -dx):w - max(0, dx)]
    return out


def eye_disks(idle_c):
    """Mask of discs round the open eyes of an idle frame: eyes = white catch-lights sitting in a dark iris (cute eyes), or bright
    yellow-orange glow blobs in a dark face (Reef Shaman, Coconut Bruiser, Suncrest Colossus). None when no eye is found."""
    from scipy import ndimage
    rgb, a = idle_c[..., :3], idle_c[..., 3] > 0.5
    lum = rgb @ np.array([0.3, 0.59, 0.11])
    iris = (lum < 0.32) & (rgb[..., 0] + 0.02 >= rgb[..., 2])          # dark brown / black iris, not the blue goggles
    dark = ndimage.uniform_filter(iris.astype(np.float32), 7) > 0.25
    white = a & (rgb.min(2) > 0.85) & dark
    glow = a & (rgb[..., 0] > 0.9) & (rgb[..., 1] > 0.55) & (rgb[..., 2] < 0.45) & dark
    fy, fx = np.where(a)
    fw = fx.max() - fx.min() + 1
    for cand in (white, glow):
        lab, n = ndimage.label(ndimage.binary_dilation(cand, iterations=2))
        if not n:
            continue
        cs = [(s, c) for c, s in zip(ndimage.center_of_mass(cand, lab, range(1, n + 1)), ndimage.sum(cand, lab, range(1, n + 1))) if 3 <= s <= 0.004 * a.sum() + 40]
        centres = [c for s, c in sorted(cs, key=lambda t: -t[0])[:2]]   # at most two eyes
        if not centres:
            continue
        r = max(10, int(0.075 * fw))
        yy, xx = np.mgrid[0:a.shape[0], 0:a.shape[1]]
        m = np.zeros_like(a)
        for cy, cx in centres:
            m |= (yy - cy) ** 2 + (xx - cx) ** 2 <= r * r
        return m
    return None


GLYPH_PATCH = {   # blink edits that redraw the face / add an eye: erase each idle eye, then paste only ChatGPT's drawn >< stroke on it.
    # row: [(idle eye x, y in the game cell of frame 2), (glyph x, y in the source png), mirror]; left row = right row mirrored
    "sunSuncrestColossus": {
        0: [((173, 184), (555, 87), False), ((210, 184), (595, 87), False)],
        2: [((119, 154), (625, 758), True)],
        3: [((266, 154), (625, 758), False)],
    },
    "sunReefShaman": {
        0: [((222, 233), (612, 165), False), ((269, 233), (650, 165), False)],
        2: [((155, 206), (595, 815), True)],
        3: [((230, 206), (595, 815), False)],
    },
    "sunTideJelly": {
        2: [((138, 160), (595, 790), True)],
        3: [((247, 160), (595, 790), False)],
    },
}
GLYPH_KIND = {"sunSuncrestColossus": "glow", "sunReefShaman": "glow", "sunTideJelly": "dark"}   # eye / glyph pixels: glowing or ink


def _eye_pixels(img, kind):
    c = img[..., :3]
    if kind == "glow":
        return (c[..., 0] > 0.75) & (c[..., 1] > 0.45) & (c[..., 2] < 0.7) & (img[..., 3] > 0.5)
    return ((c @ np.array([0.3, 0.59, 0.11])) < 0.3) & (img[..., 3] > 0.5)


def _blob_near(mask, x, y, rad):
    """Connected blob of `mask` nearest (x, y) within `rad` px (None if none)."""
    from scipy import ndimage as _nd
    h, w = mask.shape
    yy, xx = np.mgrid[0:h, 0:w]
    win = np.hypot(yy - y, xx - x) < rad
    lab, n = _nd.label(mask & win)
    if not n:
        return None
    best, bd = None, 1e9
    for k in range(1, n + 1):
        cy, cx = _nd.center_of_mass(lab == k)
        sz = (lab == k).sum()
        d = np.hypot(cy - y, cx - x) - 0.02 * sz
        if sz >= 6 and d < bd:
            best, bd = k, d
    return None if best is None else lab == best


def glyph_patch(mid, idle_c, row, scale, blink_c):
    """Closed eyes for faces ChatGPT redrew: find each idle eye near its hand-set point, repaint it with the face colour round
    it, then lay ChatGPT's drawn >< (found near its hand-set point in the source, soft alpha from its contrast to the face) on
    the eye centre. Rows without a spec return None (the caller keeps the other blink logic)."""
    spec = GLYPH_PATCH.get(mid, {}).get(row)
    if spec is None:
        return None
    from PIL import Image as _I
    from scipy import ndimage as _nd
    kind = GLYPH_KIND[mid]
    lumw = np.array([0.3, 0.59, 0.11])
    src = np.asarray(_I.open(f"{SRC}/{mid}/{mid}-blink-chatgpt-1.png").convert("RGBA")).astype(np.float32) / 255
    out = idle_c.copy()
    for (ex, ey), (gx, gy), mirror in spec:
        eye = _blob_near(_eye_pixels(out, kind), ex, ey, 22)
        if eye is None:
            continue
        eye = _nd.binary_fill_holes(eye)
        cy, cx = _nd.center_of_mass(eye)
        er = _nd.binary_dilation(eye, iterations=3 if kind == "glow" else 2)
        ring = _nd.binary_dilation(er, iterations=4) & ~er & (out[..., 3] > 0.5)
        rl = out[..., :3] @ lumw
        pick = ring & ((rl < 0.3) if kind == "glow" else (rl > 0.35))
        fill = np.median(out[pick if pick.any() else ring][:, :3], axis=0)
        wgt = np.clip(_nd.gaussian_filter(er.astype(np.float32), 1.0) * 1.6, 0, 1) * (out[..., 3] > 0.5)
        out[..., :3] = out[..., :3] * (1 - wgt[..., None]) + fill * wgt[..., None]
        # the drawn glyph
        g = _blob_near(_eye_pixels(src, kind), gx, gy, 30)
        if g is None:
            continue
        ys, xs = np.where(g)
        pad = 4
        y0, y1, x0, x1 = ys.min() - pad, ys.max() + pad + 1, xs.min() - pad, xs.max() + pad + 1
        crop = src[y0:y1, x0:x1]
        gm = _nd.binary_dilation(g[y0:y1, x0:x1], iterations=2)
        flum = float(np.median((src[..., :3] @ lumw)[_nd.binary_dilation(g, iterations=7) & ~_nd.binary_dilation(g, iterations=3)]))
        cl = crop[..., :3] @ lumw
        alpha = np.clip((cl - flum) / max(0.05, 0.85 - flum), 0, 1) if kind == "glow" else np.clip((flum - cl) / max(0.05, flum - 0.12), 0, 1)
        alpha = alpha * gm
        nh, nw = max(2, int(round((y1 - y0) * scale))), max(2, int(round((x1 - x0) * scale)))
        rsz = lambda a2: np.asarray(_I.fromarray(np.ascontiguousarray(a2.astype(np.float32))).resize((nw, nh), _I.BILINEAR))
        rgb = np.dstack([rsz(crop[..., k]) for k in range(3)])
        al = rsz(alpha)
        if mirror:
            rgb, al = rgb[:, ::-1], al[:, ::-1]
        gcy, gcx = (np.mean(ys) - y0) * scale, (np.mean(xs) - x0) * scale
        if mirror:
            gcx = nw - 1 - gcx
        oy, ox = int(round(cy - gcy)), int(round(cx - gcx))
        reg = out[oy:oy + nh, ox:ox + nw]
        al = al[:reg.shape[0], :reg.shape[1]][..., None]
        reg[..., :3] = reg[..., :3] * (1 - al) + rgb[:reg.shape[0], :reg.shape[1]] * al
    return out




def eyes_only(idle_c, blink_c, row=0, mid=None):
    """idle cell + the pixels where the (registered) blink cell differs a lot from it: the closed eyes."""
    from scipy import ndimage
    from PIL import Image as _I
    ia = idle_c[..., 3] > 0.5
    if not ia.any():
        return idle_c
    best = (-1, 0, 0, 1.0, None)
    h, w = ia.shape
    for s in (0.97, 0.98, 0.99, 1.0, 1.01, 1.02, 1.03):
        if s != 1.0:
            sc = np.asarray(_I.fromarray((blink_c[..., 3] * 255).astype(np.uint8)).resize((round(w * s), round(h * s)), _I.BILINEAR)) > 127
            pad = np.zeros_like(ia); y0 = (h - sc.shape[0]) // 2; x0 = (w - sc.shape[1]) // 2
            ys, xs = max(0, y0), max(0, x0); ye, xe = min(h, y0 + sc.shape[0]), min(w, x0 + sc.shape[1])
            pad[ys:ye, xs:xe] = sc[ys - y0:ye - y0, xs - x0:xe - x0]; ba = pad
        else:
            ba = blink_c[..., 3] > 0.5
        for dy in range(-14, 15, 2):
            for dx in range(-14, 15, 2):
                sh = np.roll(np.roll(ba, dy, 0), dx, 1)
                iou = (sh & ia).sum() / max(1, (sh | ia).sum())
                if iou > best[0]:
                    best = (iou, dy, dx, s, ba)
    _, dy0, dx0, s, ba = best
    for dy in range(dy0 - 1, dy0 + 2):          # refine to 1 px
        for dx in range(dx0 - 1, dx0 + 2):
            sh = np.roll(np.roll(ba, dy, 0), dx, 1)
            iou = (sh & ia).sum() / max(1, (sh | ia).sum())
            if iou > best[0]:
                best = (iou, dy, dx, s, ba)
    _, dy, dx, s, _ = best
    b = blink_c
    if s != 1.0:
        chans = [np.asarray(_I.fromarray(np.ascontiguousarray(b[..., k])).resize((round(w * s), round(h * s)), _I.BILINEAR)) for k in range(4)]
        sc = np.dstack(chans); out = np.zeros_like(b); y0 = (h - sc.shape[0]) // 2; x0 = (w - sc.shape[1]) // 2
        ys, xs = max(0, y0), max(0, x0); ye, xe = min(h, y0 + sc.shape[0]), min(w, x0 + sc.shape[1])
        out[ys:ye, xs:xe] = sc[ys - y0:ye - y0, xs - x0:xe - x0]; b = out
    b = shift0(b, dy, dx)
    box = EYE_BOX.get(mid, {}).get(row)
    if box is not None:    # hand-set eye box (fraction of the figure bbox): only the eyes change, the rest stays idle
        fy, fx = np.where(ia)
        y0, x0, fh, fw = fy.min(), fx.min(), fy.max() - fy.min() + 1, fx.max() - fx.min() + 1
        m = np.zeros_like(ia)
        ys, ye = int(y0 + box[1] * fh), int(y0 + box[3] * fh)
        xs, xe = int(x0 + box[0] * fw), int(x0 + box[2] * fw)
        # local re-registration on the face: the whole-figure fit can be a few px off at the head of a tall figure
        pad = 18
        Y0, Y1, X0, X1 = max(0, ys - pad), min(h, ye + pad), max(0, xs - pad), min(w, xe + pad)
        ref = idle_c[Y0:Y1, X0:X1]
        best_l = (1e9, 0, 0)
        for ddy in range(-14, 15):
            for ddx in range(-14, 15):
                cand = shift0(b, ddy, ddx)[Y0:Y1, X0:X1]
                err = float(np.abs(cand[..., :3] - ref[..., :3]).mean() + np.abs(cand[..., 3] - ref[..., 3]).mean())
                if err < best_l[0]:
                    best_l = (err, ddy, ddx)
        b = shift0(b, best_l[1], best_l[2])
        m[ys:ye, xs:xe] = True
        m &= ia & (b[..., 3] > 0.5)
        if mid in DARK_FACE:   # glowing eyes in a shadowed face: only the dark face patch (eyes = holes in it), no seam on hat / hood
            from scipy import ndimage as _nd
            lum = idle_c[..., :3] @ np.array([0.3, 0.59, 0.11])
            rgb = idle_c[..., :3]
            glow = (rgb[..., 0] > 0.75) & (rgb[..., 1] > 0.5) & (rgb[..., 2] < 0.6)   # the open glowing eyes
            face = _nd.binary_fill_holes(_nd.binary_opening(m & ((lum < 0.3) | glow), iterations=1))
            m &= _nd.binary_dilation(face, iterations=1)
        out = idle_c.copy()
        out[m] = b[m]
        return out
    if FULL_BLINK_FRAME:   # the whole registered blink frame (eye masks proved unreliable: goggles / shell highlights read as eyes)
        return b
    # changed blobs that are eye-sized AND hold an open eye's catch-light (white) or glow (yellow) in the idle frame
    rgb = idle_c[..., :3]
    white = rgb.min(2) > 0.85
    glow = (rgb[..., 0] > 0.9) & (rgb[..., 1] > 0.55) & (rgb[..., 2] < 0.45)
    d = (np.abs(b[..., :3] - rgb).sum(2) > 0.45) & ia & (b[..., 3] > 0.5)
    d = ndimage.binary_opening(d, iterations=1)
    lab, n = ndimage.label(ndimage.binary_dilation(d, iterations=2))
    fy, fx = np.where(ia)
    fh, fw = fy.max() - fy.min() + 1, fx.max() - fx.min() + 1
    inner = ndimage.binary_erosion(ia, iterations=6)   # eyes sit inside the body; pose / outline changes touch the silhouette edge
    keep = []
    for k, sl in enumerate(ndimage.find_objects(lab), start=1):
        hh, ww = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
        comp = lab[sl] == k
        dk = d[sl] & comp
        if hh <= 0.25 * fh and ww <= 0.25 * fw and dk.sum() >= 20 and (dk & ~inner[sl]).sum() <= 0.1 * dk.sum():
            keep.append(k)
    if keep and row == 0:
        # facing the camera the two eyes are mirror images about the face centre: add the twin of a lone eye
        m0 = np.isin(lab, keep)
        cxs = [ndimage.center_of_mass(lab == k)[1] for k in keep]
        mid = (fx.min() + fx.max()) / 2
        if len(keep) == 1 or max(cxs) - min(cxs) < 0.1 * fw:
            mirror = m0[:, ::-1]
            off = int(round(2 * mid - (a_w := m0.shape[1]) + 1))
            m0 = m0 | shift0(mirror.astype(np.uint8)[..., None], 0, off)[..., 0].astype(bool)
        keep_mask = m0
    elif keep:
        keep_mask = np.isin(lab, keep)
    elif row in (2, 3):
        return b            # side face: no clean eye blob found, the registered blink frame as a whole
    if keep:
        m = ndimage.binary_dilation(keep_mask, iterations=3) & ia
        out = idle_c.copy()
        out[m] = b[m]
        return out
    disks = eye_disks(idle_c)
    if disks is not None:   # paste the blink pixels only round the detected eyes of the idle frame
        out = idle_c.copy()
        m = disks & ia & (b[..., 3] > 0.3)
        out[m] = b[m]
        return out
    diff = np.abs(b[..., :3] - idle_c[..., :3]).sum(2)
    m = (diff > 0.55) & ia & (b[..., 3] > 0.5)
    m = ndimage.binary_opening(m, iterations=1)
    lab, n = ndimage.label(ndimage.binary_dilation(m, iterations=3))
    if n:
        # eyes are small compact blobs; a registration error shows as long thin bands along outlines (or a whole claw): drop those
        fy, fx = np.where(ia)
        fh, fw = fy.max() - fy.min() + 1, fx.max() - fx.min() + 1
        keep = []
        for k, sl in enumerate(ndimage.find_objects(lab), start=1):
            hh, ww = sl[0].stop - sl[0].start, sl[1].stop - sl[1].start
            area = int((m & (lab == k)).sum())
            if area >= 25 and hh < 0.22 * fh and ww < 0.22 * fw and area > 0.25 * hh * ww * 0.3:
                keep.append(k)
        m = np.isin(lab, keep)
    m = ndimage.binary_dilation(m, iterations=2) & ia
    out = idle_c.copy()
    out[m] = b[m]
    return out


def build_blink(mid, s_idle, idle, wc, lift):
    """Eyes-closed twin of the idle sheet (`<id>-idle-blink.png`, same layout and scale; Monster.Visuals swaps in its frame 2 every
    2nd idle loop). Source `<id>-blink-chatgpt-N.png` = ChatGPT's edit of the approved idle with only the eyes closed. The back row
    (up) has no face: it reuses the idle frames, so nothing moves there."""
    if mid not in BLINK_ACTIVE:   # parked: the user tests the blink on Sandy Puffle first (13/12); others sit in ArtLibrary/<id>/blink-parked/
        return
    try:
        blink = frames(mid, "blink")
    except SystemExit:
        return
    if mid in HOVER:
        align_on_mass(blink)
    for i in range(4, 8):
        blink[i] = idle[i]
    # body size must not jump between the open-eye and closed-eye frame: match each blink frame's height to its idle frame
    rows = []
    for i, (b, o) in enumerate(zip(blink, idle)):
        rows.append(o["main_h"] / b["main_h"])
    kb = float(np.median(rows))
    bcan = mm.place(blink, s_idle * kb, wc, wc - lift)
    ican = mm.place(idle, s_idle, wc, wc - lift)
    # ChatGPT's edit redraws the whole figure a few px off: register each blink frame on its idle frame and take ONLY the changed
    # pixels (the eyes) onto the idle frame, so body, outline and size cannot jump between the open- and closed-eye frame
    res = []
    for j, (i_c, b_c) in enumerate(zip(ican, bcan)):
        g = glyph_patch(mid, i_c, j // 4, s_idle * kb, b_c) if mid in GLYPH_PATCH else None
        res.append(g if g is not None else (i_c.copy() if mid in GLYPH_PATCH and j // 4 == 1 else eyes_only(i_c, b_c, j // 4, mid)))
    bcan = res
    sheet = mm.sheet_from(bcan, wc)
    mm.to_image(sheet).save(f"{OUT}/{mid}/{mid}-idle-blink.png")
    print(f"  blink: scale {s_idle * kb:.3f} (x{kb:.3f} of idle)")


def build(mid):
    rs.SRC = f"{SRC}/{mid}"
    os.makedirs(f"{OUT}/{mid}", exist_ok=True)
    wc = 192 * MUL
    walk, idle = frames(mid, "walk"), frames(mid, "idle")
    mm.WALK_CELL, mm.ATK_CELL, mm.ATK_FEET = wc, wc, wc
    if mid in HOVER:
        for frs in (walk, idle):
            align_on_mass(frs)
    lift = HOVER.get(mid, 0) * MUL
    target = round(SIZE_H[mid] * HERO_H) * MUL
    out = {}
    # the IDLE sheet sets the size (body height = target); the walk sheet is matched by painted AREA, not height: a crawl / stride
    # pose is taller or flatter than standing (Coral Hopper's walk came out 15 % smaller when matched by height)
    area = lambda frs: float(np.median([np.sqrt((f["img"][..., 3] > 0.5).sum()) for f in frs]))
    s_idle = target / float(np.median([f["main_h"] for f in idle]))
    for kind, frs in (("walk", walk), ("idle", idle)):
        s = s_idle if kind == "idle" else s_idle * area(idle) / area(walk)
        cap = min(min((wc - 2 * mm.MARGIN) / f["w"], (wc - lift - mm.MARGIN) / max(f["h"], f["bottom"] - f["oy"])) for f in frs)
        out[kind] = (s, cap, frs)
    # one scale for both sheets would let a breathing idle drift in size; each sheet is fitted to the same body height,
    # then both take the smaller cell cap so neither is cropped
    cap = min(out["walk"][1], out["idle"][1]) / max(out["walk"][0], out["idle"][0])   # as a fraction of the wanted scale
    k = min(1.0, cap)
    for kind, (s, _, frs) in out.items():
        sheet = mm.sheet_from(mm.place(frs, s * k, wc, wc - lift), wc)
        name = f"{mid}.png" if kind == "walk" else f"{mid}-idle.png"
        mm.to_image(sheet).save(f"{OUT}/{mid}/{name}")
        print(f"  {kind}: scale {s * k:.3f} (wanted {s:.3f}); halo {mm.halo_count(sheet)}")
    build_blink(mid, out["idle"][0] * k, idle, wc, lift)
    mm.ATK_CELL, mm.ATK_FEET = 256 * MUL, 224 * MUL
    build_attack(mid, out["walk"][0] * k, walk, lift)
    nh = int(np.median([rs.body_h(f) for row in rs.grid_frames(f"{OUT}/{mid}/{mid}.png", wc) for f in row]))
    print(f"{mid}: body {nh} px (target {target} = {SIZE_H[mid]}H)" + (f"; RenderScale needed {target / nh:.2f}" if nh < target * 0.97 else ""))


def check(mid):
    """Walk (left) + idle (right), 4 rows (down, up, left, right) x 4 frames, on sand (top) and dark (bottom); hero beside each row."""
    wc = 192 * MUL
    walk = rs.grid_frames(f"{OUT}/{mid}/{mid}.png", wc)
    idle = rs.grid_frames(f"{OUT}/{mid}/{mid}-idle.png", wc)
    hero = rs.hero_ref(wc)
    pad, top = 6, 18
    bw = (wc + pad) * 9 + pad * 3
    bh = top + 4 * (wc + pad)
    sheet = Image.new("RGBA", (bw, 2 * bh), (0, 0, 0, 255))
    d = ImageDraw.Draw(sheet)
    for bi, (bg, ink) in enumerate((((248, 211, 141, 255), (60, 40, 30, 255)), ((46, 52, 60, 255), (230, 230, 210, 255)))):
        y0 = bi * bh
        d.rectangle([0, y0, bw, y0 + bh - 1], fill=bg)
        d.text((4, y0 + 3), f"{mid}  walk (cols 2-5) | idle (cols 6-9)   rows: down, up, left, right   red = feet line", fill=ink)
        for r in range(4):
            ry = y0 + top + r * (wc + pad)
            sheet.alpha_composite(hero, (0, ry))
            for c in range(8):
                fr = walk if c < 4 else idle
                cx = (wc + pad) * (c + 1) + (pad * 3 if c >= 4 else 0)
                d.rectangle([cx, ry, cx + wc - 1, ry + wc - 1], outline=(120, 110, 90, 255))
                d.line([(cx, ry + wc - 1), (cx + wc - 1, ry + wc - 1)], fill=(200, 60, 50, 255))
                sheet.alpha_composite(fr[r][c % 4], (cx, ry))
    os.makedirs(f"{SRC}/{mid}/check", exist_ok=True)
    out = f"{SRC}/{mid}/check/{mid}-frames.png"
    sheet.convert("RGB").save(out)
    print(out)
    if os.path.exists(f"{OUT}/{mid}/{mid}-attack.png"):
        check_attack(mid)
    if os.path.exists(f"{OUT}/{mid}/{mid}-idle-blink.png"):
        check_blink(mid)


def check_blink(mid):
    """Per row: idle F1, idle F2, BLINK F2, idle F3, then idle F2 and blink F2 overlaid at 50 % (a jump shows as a double outline)."""
    wc = 192 * MUL
    idle = rs.grid_frames(f"{OUT}/{mid}/{mid}-idle.png", wc)
    blink = rs.grid_frames(f"{OUT}/{mid}/{mid}-idle-blink.png", wc)
    pad = 6
    sheet = Image.new("RGBA", ((wc + pad) * 5, (wc + pad) * 4 + 18), (248, 211, 141, 255))
    d = ImageDraw.Draw(sheet)
    d.text((4, 3), f"{mid}  idle F1 | idle F2 | BLINK F2 | idle F3 | F2 open+closed 50% overlay   rows: down, up, left, right", fill=(60, 40, 30))
    for r in range(4):
        y = 18 + r * (wc + pad)
        cells = [idle[r][0], idle[r][1], blink[r][1], idle[r][2]]
        ov = Image.blend(idle[r][1], blink[r][1], 0.5)
        for c, im in enumerate(cells + [ov]):
            x = c * (wc + pad)
            d.rectangle([x, y, x + wc - 1, y + wc - 1], outline=(120, 110, 90, 255))
            sheet.alpha_composite(im, (x, y))
    out = f"{SRC}/{mid}/check/{mid}-blink-strip.png"
    sheet.convert("RGB").save(out)
    print(out)


def check_attack(mid):
    """Idle frame 1 + the 4 attack frames per row, all in 512 cells on the attack feet line (448), sand background: same body size?"""
    ac, feet, wc = 256 * MUL, 224 * MUL, 192 * MUL
    atk = rs.grid_frames(f"{OUT}/{mid}/{mid}-attack.png", ac)
    idle = rs.grid_frames(f"{OUT}/{mid}/{mid}-idle.png", wc)
    pad = 6
    sheet = Image.new("RGBA", ((ac + pad) * 5, (ac + pad) * 4 + 18), (248, 211, 141, 255))
    d = ImageDraw.Draw(sheet)
    d.text((4, 3), f"{mid}  idle F1 | attack F1 wind-up, F2 wind-up, F3 STRIKE, F4 recovery   rows: down, up, left, right", fill=(60, 40, 30))
    for r in range(4):
        y = 18 + r * (ac + pad)
        for c in range(5):
            x = c * (ac + pad)
            d.rectangle([x, y, x + ac - 1, y + ac - 1], outline=(120, 110, 90, 255))
            d.line([(x, y + feet), (x + ac - 1, y + feet)], fill=(200, 60, 50, 255))
            if c == 0:
                sheet.alpha_composite(idle[r][0], (x + (ac - wc) // 2, y + feet - wc))
            else:
                sheet.alpha_composite(atk[r][c - 1], (x, y))
    out = f"{SRC}/{mid}/check/{mid}-attack-frames.png"
    sheet.convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    cmd, ids = sys.argv[1], sys.argv[2:]
    for m in ids:
        build(m) if cmd == "build" else check(m)
