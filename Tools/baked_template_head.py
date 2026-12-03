"""Template-first head layers for a fully drawn sprite (Warrior test skin "trickster-baked", 29/11; user: "100% clean combos").

Every head layer is DRAWN by ChatGPT on one shared bald, featureless template head (8 dirs) instead of being cut from finished images:
  template/        bald head, blank face (ears, skull, neck)            -> the head base under everything (hairBack slot)
  <face>/          the template + one face (eyes, brows, nose, mouth)   -> face layer = what differs from the template (face slot)
  <hair>/          the template + one hairstyle in neutral grey         -> hair layer = grey hair pixels that differ (hair slot)
Each folder: down.png, left4.png, right3.png (+ up-right.png, up-left.png), the approved frames edited by ChatGPT (the body never changes).
Per direction: every drawing is registered on the style-0 body (baked_head_swap.register), then shifted (+-SHIFT px) so its head matches
the template where they agree (low percentile of the difference: a hair / face layer covers part of the head, the rest is template).
Neck cut under the chin of the template (baked_head_swap.collar_row); the body keeps everything below it, the template HEAD_OVERLAP px more.
Masks: hair R = grey weight (Tools/baked_hair_dye.dye_grey_sheet: per-direction lightness match, white shine kept); face R = iris (key blue
-> grey, own eyeRamp), G = brows (dyed with the hair colour in HeroLayeredView). The template has an all-zero mask (nothing dyed).
"""
import numpy as np
from PIL import Image
from scipy import ndimage

import baked_face_swap as fs
import baked_hair_dye as dye
import baked_head_swap as hs
import baked_head_face_match as fm
import baked_shared_head as sh

SHIFT = 6           # px a drawing may move to fit the template head
DIFF_T = 60         # summed RGB difference marking a drawn layer pixel
HEAD_OVERLAP = 3    # template rows kept below the cut (behind the body's cut edge)
NAPE = 40           # hair may hang this many px below the cut (over the collar)


def _shift(cell, dy, dx):
    return np.roll(np.roll(cell, dy, 0), dx, 1)


def align_to_template(T, D, cut):
    """Shift D (registered drawing) so its head pixels that agree with the template agree best (30th percentile of the difference)."""
    head = (T[..., 3] > 128)
    head[cut:] = False
    best = (None, 0, 0)
    t = T.astype(np.int32)
    for dy in range(-SHIFT, SHIFT + 1):
        for dx in range(-SHIFT, SHIFT + 1):
            s = _shift(D, dy, dx).astype(np.int32)
            w = head & (s[..., 3] > 128)
            if w.sum() < 100:
                continue
            e = np.percentile(np.abs(s[..., :3] - t[..., :3]).sum(-1)[w], 30)
            if best[0] is None or e < best[0]:
                best = (e, dy, dx)
    return _shift(D, best[1], best[2]), best[0]


def register_feet(cell0, fig, band_frac=0.12):
    """Weaponless body onto the painted frame: the lower body (pants, shoes) and the figure height match; the sword / shield of the
    painted frame are ignored (hs.register compares the band that holds them and drifts, 29/11)."""
    a0 = cell0[..., 3] > 128
    ys, xs = np.where(a0)
    y0, y1 = ys.min(), ys.max() + 1
    fy = np.where((fig[..., 3] > 128).any(1))[0]
    fig = fig[fy.min():fy.max() + 1]
    # body pixels of the painted frame in the band: not the bright steel / gold of sword and shield (both alpha-only IoU and colour)
    band = int((y1 - y0) * band_frac)
    ref = cell0[y1 - band:y1].astype(np.int32)
    refa = ref[..., 3] > 128
    best = None
    base = (y1 - y0) / float(fig.shape[0])
    cx0 = (xs.min() + xs.max()) / 2.0
    for s_ in np.arange(0.88, 1.121, 0.01) * base:
        f = hs._resize(fig, s_)
        for dx in range(-40, 41, 2):
            cell = hs._paste(cell0.shape, f, int(round(cx0 - f.shape[1] / 2.0)) + dx, y1 - f.shape[0])
            c = cell[y1 - band:y1].astype(np.int32)
            ca = c[..., 3] > 128
            both = ca & refa
            if both.sum() < 50:
                continue
            err = np.abs(c[..., :3] - ref[..., :3]).sum(-1)[both].mean() + 300.0 * (ca ^ refa).sum() / float((ca | refa).sum())
            if best is None or err < best[0]:
                best = (err, s_, int(round(cx0 - f.shape[1] / 2.0)) + dx)
    _, s_, x = best
    f = hs._resize(fig, s_)
    out, bestc = None, None
    for dy in range(-3, 4):
        for ddx in range(-2, 3):
            cell = hs._paste(cell0.shape, f, x + ddx, y1 - f.shape[0] + dy)
            c = cell[y1 - band:y1].astype(np.int32)
            both = (c[..., 3] > 128) & refa
            e = np.abs(c[..., :3] - ref[..., :3]).sum(-1)[both].mean() if both.sum() else 1e9
            if bestc is None or e < bestc:
                bestc, out = e, cell
    return out


def register_head_feet(cell0, fig):
    """Weaponless bald body onto the bald template (same ChatGPT lineage): scale = head top -> sole, x = head centre, then a +-3 px colour
    search on the head + shoes (the sword / shield of the template are not compared)."""
    def metrics(a):
        ys = np.where(a.any(1))[0]
        top, bot = ys.min(), ys.max()
        xs = np.where(a[top:top + int((bot - top) * 0.15)].any(0))[0]
        return top, bot, (xs.min() + xs.max()) / 2.0
    a0 = cell0[..., 3] > 128
    t0, b0, c0 = metrics(a0)
    fy = np.where((fig[..., 3] > 128).any(1))[0]
    fig = fig[fy.min():fy.max() + 1]
    f = hs._resize(fig, (b0 - t0 + 1) / float(fig.shape[0]))
    _, _, cf = metrics(f[..., 3] > 128)
    x = int(round(c0 - cf))
    head = np.zeros(a0.shape, bool)
    head[t0:t0 + int((b0 - t0) * 0.3)] = True
    head[b0 - int((b0 - t0) * 0.1):] = True
    ref = cell0.astype(np.int32)
    best = None
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            cell = hs._paste(cell0.shape, f, x + dx, b0 + 1 - f.shape[0] + dy)
            w = head & a0 & (cell[..., 3] > 128)
            e = np.abs(cell[..., :3].astype(np.int32) - ref[..., :3]).sum(-1)[w].mean() if w.sum() else 1e9
            e += 200.0 * ((cell[..., 3] > 128) ^ a0)[head].mean()
            if best is None or e < best[0]:
                best = (e, cell)
    return best[1]


def template_cells(sheet0, cell_h, trows, brows=None):
    """T = the bald template WITH the sword / shield (same ChatGPT lineage as every hair / face drawing) registered on the style-0 frames;
    B = the weaponless body registered on T by its lower legs / shoes (None without brows)."""
    T, B, cuts = [], [], []
    for i in range(8):
        c0 = sheet0[i * cell_h:(i + 1) * cell_h]
        t = hs.register(c0, trows[i])
        T.append(t)
        B.append(register_head_feet(t, brows[i]) if brows is not None else t)
        cuts.append(max(hs.collar_row(t), hs.collar_row(c0)))  # the template has no eyes: the chin guard reads the style-0 frame
    return T, B, cuts


MIRROR = {7: 1, 6: 2, 5: 3}  # left dirs: head template + faces = mirror of the right dirs (29/11: ChatGPT drew the left 3/4 head as a near
                             # profile and the faces on it with one eye; the bald head and both faces are symmetric, so a mirror is exact)


def mirror_tf(T, cuts, i, j, search=30):
    """(dx, dy) placing the flipped head of dir j onto dir i: best alpha IoU with dir i's own head above its cut."""
    W = T[i].shape[1]
    hj = T[j].copy()
    hj[cuts[j] + HEAD_OVERLAP:, :, 3] = 0
    fj = hj[:, ::-1]
    ai = T[i][..., 3] > 128
    ai[cuts[i]:] = False
    best = None
    for dy in range(-search, search + 1, 2):
        for dx in range(-search, search + 1, 2):
            a = np.roll(np.roll(fj[..., 3] > 128, dy, 0), dx, 1)
            iou = (a & ai).sum() / float((a | ai).sum() + 1)
            if best is None or iou > best[0]:
                best = (iou, dx, dy)
    _, dx0, dy0 = best
    for dy in range(dy0 - 2, dy0 + 3):
        for dx in range(dx0 - 2, dx0 + 3):
            a = np.roll(np.roll(fj[..., 3] > 128, dy, 0), dx, 1)
            iou = (a & ai).sum() / float((a | ai).sum() + 1)
            if iou > best[0]:
                best = (iou, dx, dy)
    return best[1], best[2], best[0]


def apply_tf(cell, dx, dy):
    return np.roll(np.roll(cell[:, ::-1], dy, 0), dx, 1)


def mirrored_heads(T, cuts):
    """{i: (head RGBA of dir i built from dir j, dx, dy, iou)} for MIRROR dirs."""
    out = {}
    for i, j in MIRROR.items():
        dx, dy, iou = mirror_tf(T, cuts, i, j)
        hj = T[j].copy()
        hj[cuts[j] + HEAD_OVERLAP:, :, 3] = 0
        out[i] = (apply_tf(hj, dx, dy), dx, dy, iou)
    return out


def body_and_template(sheet0, T, cuts, cell_h, B=None, MH=None):
    """Body sheet = B (weaponless body) below the cut; head template = T above the cut (+ HEAD_OVERLAP rows)."""
    body = np.zeros_like(sheet0)
    for i in range(8):
        body[i * cell_h:(i + 1) * cell_h] = (B or T)[i]
    tmpl = np.zeros_like(sheet0)
    for i in range(8):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        b = body[sl]
        b[:cuts[i], :, 3] = 0
        body[sl] = b
        t = T[i].copy()
        t[cuts[i] + HEAD_OVERLAP:, :, 3] = 0
        if MH is not None and i in MH:  # mirrored head over the dir's own head (its own neck fills any gap down to the body)
            mh = MH[i][0]
            a = mh[..., 3:4].astype(np.float32) / 255.0
            own = t.copy()
            rows = np.where((mh[..., 3] > 100).any(1))[0]
            own[:rows.max() - 3, :, 3] = 0  # the dir's own head only as neck filler below the mirrored head (else its jaw outline shows)
            t = mh.copy()
            t[..., :3] = (mh[..., :3] * a + own[..., :3] * (1 - a)).astype(np.uint8)
            t[..., 3] = np.maximum(mh[..., 3], own[..., 3])
        tmpl[sl] = t
    return body, tmpl


def iris_to_grey(out, m, cell_h, q_target, rows=8):
    """Key-blue iris (m R = iris weight) -> grey matched to the modular irises, in place; every weighted pixel and blue pixels near the iris
    too (a partial weight keeps the source colour in the blend: a blue rim showed cyan on amber / red eyes, 30/11). Returns the own eyeRamp
    read back from the drawn blue (Ramp5 csv) or None."""
    rgb = out[..., :3].astype(np.float32) / 255.0
    full = m[..., 0] >= 255
    y = dye.luma(rgb)
    tones = []
    if full.sum() > 20:
        src = np.sort(y[full])
        qs = np.searchsorted(src, y[full], side="left") / max(1, len(src) - 1) * 100.0
        g = np.interp(qs, np.linspace(0, 100, 101), q_target)
        gm = np.zeros_like(y)
        gm[full] = g
        for k in dye.KNOTS:
            sel = full & (np.abs(gm - k) < 0.04)
            if sel.sum() < 6:
                sel = full & (np.abs(gm - k) < 0.12)
            tones.append(rgb[sel].mean(0) if sel.sum() else rgb[full].mean(0))
        gv = (g * 255 + 0.5).astype(np.uint8)
        for ch in range(3):
            out[..., ch][full] = gv
    rgb2 = out[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb2)
    near = np.zeros(full.shape, bool)
    for i in range(rows):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        near[sl] = ndimage.binary_dilation(m[sl][..., 0] > 0, iterations=6)
    cand = (out[..., 3] > 0) & (hue >= 180) & (hue <= 265) & (sat > 0.12)
    blue = ndimage.binary_propagation(near & cand, mask=cand)  # the whole blue glow touching the iris (ChatGPT's cyan lower iris)
    m[..., 0] = np.where(blue & (m[..., 0] < 255), np.maximum(m[..., 0], (np.clip(sat / 0.4, 0.4, 1.0) * 255).astype(np.uint8)), m[..., 0])
    partial = ((m[..., 0] > 0) & ~full) | blue
    yl = (dye.luma(rgb2) * 255 + 0.5).astype(np.uint8)
    for ch in range(3):
        out[..., ch][partial & ~full] = yl[partial & ~full]
    return ",".join("#%02X%02X%02X" % tuple(int(round(c * 255)) for c in tones[j]) for j in (1, 2, 3, 4, 0)) if tones else None


SEAM_UP, SEAM_DOWN = 35, 25  # rows above / below the chin cut where the head picture may hand over to the body picture


def neck_seam(H, Bc, cut):
    """Row per column where the head picture hands over to the body picture: the cheapest left-to-right path (steps of +-1 row) through
    the SEAM_UP / SEAM_DOWN window around the cut, cost = colour difference where both are opaque, 250 where only one is, a small pull
    to the cut. Both pictures are ChatGPT drawings of the same lineage, so the path runs where they agree (no line across the hood)."""
    r0, r1 = max(0, cut - SEAM_UP), min(H.shape[0], cut + SEAM_DOWN)
    h, b = H[r0:r1].astype(np.int32), Bc[r0:r1].astype(np.int32)
    ha, ba = h[..., 3] > 128, b[..., 3] > 128
    cost = np.where(ha & ba, np.abs(h[..., :3] - b[..., :3]).sum(-1) / 3.0, np.where(ha ^ ba, 250.0, 0.0))
    cost += 0.8 * np.abs(np.arange(r0, r1) - cut)[:, None]
    n, w = cost.shape
    acc = cost.copy()
    back = np.zeros((n, w), np.int8)
    for x in range(1, w):
        prev = acc[:, x - 1]
        up = np.r_[np.inf, prev[:-1]]
        dn = np.r_[prev[1:], np.inf]
        st = np.stack([up, prev, dn])
        k = np.argmin(st, 0)
        acc[:, x] += st[k, np.arange(n)]
        back[:, x] = k - 1
    y = int(np.argmin(acc[:, -1]))
    seam = np.zeros(w, np.int32)
    for x in range(w - 1, -1, -1):
        seam[x] = y + r0
        if x:
            y = y + int(back[y, x])
    return seam


def whole_heads(sheet0, T, cuts, cell_h, hrows, q_target, MH=None, mirror=False, B=None, ref=None):
    """WHOLE heads (30/11, user: never extract a layer by subtracting the template; the diff edges came out torn): one ChatGPT drawing of
    hair + face together per (face, hairstyle) pair. Per dir: registered on the style-0 frame + shifted onto the template head, cut under
    the chin (HEAD_OVERLAP rows below the cut), only the pixel islands touching the template head (no sword / shield tip). mirror: left
    dirs = the right dirs flipped with the template's transform (symmetric designs only), the dir's own neck below.
    Returns head RGBA (hair grey-matched, iris grey), head mask (R = hair + brows), face plate RGBA (iris: the SAME pixels, drawn on top
    for the eye ramp), plate mask (R = iris), eyeRamp, align errors."""
    full = np.zeros_like(sheet0)
    errs, feats, fits = [], [], []
    for i in range(8):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        D = hs.register(sheet0[sl], hrows[i])
        D, e = align_to_template(T[i], D, cuts[i])
        errs.append(e)
        if ref is not None:  # same face size / place as the reference combo (eyes + face skin, one uniform scale; baked_head_face_match)
            D, tf, sc = fm.match(D, cuts[i], ref[i])
            fits.append({"dir": i, "scale": tf[0], "dx": tf[1], "dy": tf[2], "face_cost": sc})
            # same FACE on every hairstyle (user 30/11): the reference drawing's face px (eyes, nose, mouth, skin) where BOTH show face;
            # this head's hair and hair outline stay, 1 px feather on the skin-to-skin border
            both = fm.face_region(ref[i], cuts[i]) & fm.face_region(D, cuts[i])
            both = ndimage.binary_opening(both, iterations=1)
            inner = ndimage.binary_erosion(both, iterations=1)
            for ch in range(3):
                c0 = D[..., ch].astype(np.float32)
                r0 = ref[i][..., ch].astype(np.float32)
                c0 = np.where(inner, r0, np.where(both, 0.5 * (r0 + c0), c0))
                D[..., ch] = c0.astype(np.uint8)
        feats.append(D.copy())
        full[sl] = D
    # hair mask + grey match on the WHOLE figure (grey_hair_weight finds the hair from the figure's top / height), then the head is cut out
    gfull, mfull = dye.dye_grey_sheet(full, cell_h, 8)
    whole_heads.full = full.copy()  # the colour drawings + their hair mask: the Warrior body takes its hood from them (baked_shared_head)
    whole_heads.hair = mfull[..., 0] >= 128
    head, hm = np.zeros_like(sheet0), np.zeros_like(sheet0)
    hm[..., 3] = 255
    seams = []
    for i in range(8):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        D = gfull[sl].copy()
        # shared head standard (30/11): head + hair + neck skin only, the collar comes from the body (baked_shared_head)
        D[cuts[i] + sh.NECK_EXT:, :, 3] = 0
        seams.append(np.full(cell_h if False else D.shape[1], cuts[i], np.int32))
        a = D[..., 3] > 0
        lab, n = ndimage.label(a, np.ones((3, 3)))
        th = (T[i][..., 3] > 128)
        th[cuts[i]:] = False
        ids = np.unique(lab[th & a])
        D[..., 3] = np.where(np.isin(lab, ids[ids > 0]), D[..., 3], 0)
        D = sh.strip_head(D, full[sl], cuts[i], mfull[sl][..., 0] >= 128, B[i] if B is not None else None)
        head[sl] = D
        mm = mfull[sl].copy()
        mm[..., 0] = np.where(D[..., 3] > 0, mm[..., 0], 0)
        hm[sl] = mm
    if mirror and MH is not None:
        for i, j in MIRROR.items():
            _, dx, dy, _ = MH[i]
            si, sj = slice(i * cell_h, (i + 1) * cell_h), slice(j * cell_h, (j + 1) * cell_h)
            mh, mmh = apply_tf(head[sj], dx, dy), apply_tf(hm[sj], dx, dy)
            # mirrored hair + face above the chin; the dir's OWN chin, neck and hood collar below (the flipped hood of the right dir does
            # not fit the left body: strips stuck out of the neck, 30/11); hanging hair of the mirror stays on top
            y0 = cuts[i] - 25
            own, omm = head[si].copy(), hm[si].copy()
            mh[y0:, :, 3] = np.where(mmh[y0:, :, 0] >= 128, mh[y0:, :, 3], 0)
            a = mh[..., 3:4].astype(np.float32) / 255.0
            t = own.copy()
            t[:y0] = 0
            t[..., :3] = (mh[..., :3] * a + t[..., :3] * (1 - a)).astype(np.uint8)
            t[..., 3] = np.maximum(mh[..., 3], t[..., 3])
            head[si] = t
            mm2 = omm.copy()
            mm2[:y0, :, 0] = 0
            mm2[..., 0] = np.where(mh[..., 3] > 0, mmh[..., 0], mm2[..., 0])
            hm[si] = mm2
    # light grey sheen INSIDE the hair (0.86-0.93) faded out of the mask stayed grey on every dye (grey patches on blond, 30/11): only the
    # near-white specular keeps its white; enclosed grey px of the hair mass get full weight (never near the eyes)
    for i in range(8):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        c, mm = head[sl], hm[sl]
        rgb = c[..., :3].astype(np.float32) / 255.0
        hair = ndimage.binary_fill_holes(ndimage.binary_closing(mm[..., 0] > 128, iterations=2))
        eyes = ndimage.binary_dilation(fs.iris_weight(c) > 0, iterations=10)
        sheen = hair & ~eyes & (c[..., 3] > 0) & ((rgb.max(-1) - rgb.min(-1)) < 0.08) & (dye.luma(rgb) < 0.93)
        # warm dark shading / outline px on the hair edge (ChatGPT's grey art leaves them slightly brown): dark, dull, touching the hair,
        # not next to skin (the face outline stays black) -> full weight, the ramp turns them into the dye's line tone
        hue, sat, val = dye.hsv(rgb)
        skin = (hue >= 5) & (hue <= 45) & (sat > 0.15) & (sat < 0.55) & (val > 0.7) & (c[..., 3] > 128)
        dark = (ndimage.binary_dilation(mm[..., 0] > 128, iterations=2) & ~eyes & (c[..., 3] > 0) & (val < 0.5) & (sat < 0.45)
                & ~ndimage.binary_dilation(skin, iterations=2))
        # dark grey nape / under-layer hair (ChatGPT shades it below 0.22, outside grey_hair_weight's fill): grey px grown from the hair,
        # black lines excluded so the face outline is not dyed
        greyish = (c[..., 3] > 0) & ((rgb.max(-1) - rgb.min(-1)) < 0.10) & (val > 0.12) & (val < 0.6) & ~eyes
        nape = ndimage.binary_propagation((mm[..., 0] > 128) & greyish, mask=greyish)
        # dark brown-grey shadow behind the ear / at the nape (coordinator 30/11: stayed dirty brown on blond / silver): every dull px
        # (sat < 0.4) connected to the hair, never skin / ear (warm, light), the red hood, the eyes; pure black lines only away from skin
        skin2 = (c[..., 3] > 0) & (hue >= 0) & (hue <= 50) & (sat > 0.12) & (val > 0.55)
        nskin = ndimage.binary_dilation(skin2, iterations=2)
        dull = (c[..., 3] > 0) & (sat < 0.4) & (val > 0.06) & (val < 0.6) & ~eyes & ~skin2 & ~((sat > 0.5) & (val > 0.3))
        dull &= ~(nskin & (val < 0.2))
        body_rows = np.zeros(dull.shape, bool)
        body_rows[int(np.where(c[..., 3].any(1))[0].max()) - 10:] = True
        dull &= ~body_rows
        shadow = ndimage.binary_propagation((mm[..., 0] >= 128) & dull, mask=dull | (mm[..., 0] >= 128)) & dull
        mm[..., 0] = np.where(sheen | dark | nape | shadow, 255, mm[..., 0])
        hm[sl] = mm
    grey = head
    pm = np.zeros_like(head)
    pm[..., 3] = 255
    for i in range(8):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        c = grey[sl]
        ta = T[i][..., 3] > 100
        ta[cuts[i]:] = False
        region = ndimage.binary_dilation(ta, iterations=4)  # whole drawing: the eye of a near-profile view may sit on the template edge
        region[cuts[i]:] = False
        iw = fs.iris_weight(c) * region if i != 4 else np.zeros(region.shape, np.float32)
        brows = fs.brow_mask(c, iw > 0.5, region) & (hm[sl][..., 0] < 128)
        mm = pm[sl]
        mm[..., 0] = (iw * 255 + 0.5).astype(np.uint8)
        pm[sl] = mm
        # brows are drawn grey like the hair: they join the hair mask (same ramp), soft 1 px rim by greyness (coordinator 30/11)
        if brows.sum() > 10:  # ChatGPT draws some brows lighter than the hair: same mean tone as the darker hair (35th pct) per dir
            hl = dye.luma(c[..., :3].astype(np.float32) / 255.0)
            hair_px = (hm[sl][..., 0] >= 255) & (c[..., 3] > 200)
            if hair_px.sum() > 100:
                shift = np.percentile(hl[hair_px], 35) - hl[brows].mean()
                v = np.clip((hl[brows] + shift) * 255 + 0.5, 0, 255).astype(np.uint8)
                for ch in range(3):
                    c[..., ch][brows] = v
                grey[sl] = c
        rim = ndimage.binary_dilation(brows, iterations=1) & ~brows & (c[..., 3] > 128)
        bw = np.where(brows, 1.0, 0.0) + np.where(rim, dye.grey_weight(c[..., :3].astype(np.float32) / 255.0), 0.0)
        h0 = hm[sl]
        h0[..., 0] = np.maximum(h0[..., 0], (bw * 255 + 0.5).astype(np.uint8))
        hm[sl] = h0
    ramp = iris_to_grey(grey, pm, cell_h, q_target)
    hm[..., 0] = np.where(pm[..., 0] > 0, 0, hm[..., 0])
    plate = grey.copy()
    for i in range(8):
        sl = slice(i * cell_h, (i + 1) * cell_h)
        on = ndimage.binary_dilation(pm[sl][..., 0] > 0, iterations=1)
        p0 = plate[sl]
        p0[..., 3] = np.where(on, p0[..., 3], 0)
        plate[sl] = p0
    whole_heads.features, whole_heads.fits = feats, fits  # face features (reference for the other combos) / applied fits
    whole_heads.seams = seams  # per dir: hand-over row per column (the body below it)
    return grey, hm, plate, pm, ramp, errs
