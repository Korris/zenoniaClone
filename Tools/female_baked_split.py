"""Female `trickster-baked` layers from whole ChatGPT drawings (01/12/2026; docs/sprite-rules.md item 10 "Đầu dùng chung").

Per class, all drawings are edits of the approved WHOLE figure (Tools/female_baked_figures.py puts each whole figure in the shared cell with
its chin on the Warrior neck point, so every class body and every head share one frame):
  whole/  approved design (own hairstyle + class accessories)
  head/   edit: ONLY the head (hair in front of the body, face, neck skin; back views: + the hair over the back), no body, no
          accessory, on the key                                                                            -> HEAD of this hairstyle
  body/   edit: hair tied short above the chin, accessories removed                                       -> BODY + collar of the class
  back/   edit: ONLY the hair behind the body, painted whole                                               -> HAIR BACK of this hairstyle
Nothing is subtracted between drawings and nothing is classified by colour to cut a layer: the head is the whole head-only picture (its own
painted outline all round); the body is the body drawing below the cut + its own collar; the back hair is its own picture. Colour is used
only for the dye masks (grey hair weight) and to register the edits on the whole drawing.
"""
import numpy as np
from scipy import ndimage

import baked_face_swap as fs
import baked_hair_dye as dye
import baked_shared_head as sh
import baked_template_head as bth
import female_baked_figures as F

BACK = (3, 4, 5)
HEAD_KIND, BACK_KIND = "head", "back"  # art folders of the hairstyle being built (a class can source 2 styles)
NECK_KEEP = 16  # rows of the head's drawn neck kept below the chin cut (over the body's own neck)


def register_edit(ref_cell, fig, info, band=0.42, search=30):
    """Edit figure (same image scale as the whole) -> cell aligned on the whole cell by the lower body (legs, shoes): translation only."""
    f = F.resize(fig, info["k"])
    ch, cw = ref_cell.shape[:2]
    a0 = ref_cell[..., 3] > 128
    ys = np.where(a0.any(1))[0]
    y1 = ys.max() + 1
    yb = int(y1 - (y1 - ys.min()) * band)
    ref = ref_cell[yb:y1].astype(np.int32)
    fa = f[..., 3] > 128
    fys = np.where(fa.any(1))[0]
    base_y = y1 - (fys.max() + 1)
    fxs = np.where(fa.any(0))[0]
    rxs = np.where(a0[yb:y1].any(0))[0]
    fxl = np.where(fa[max(0, fys.max() + 1 - (y1 - yb)):].any(0))[0]
    base_x = int(round((rxs.min() + rxs.max()) / 2.0 - (fxl.min() + fxl.max()) / 2.0))
    best = None
    for dy in range(-6, 7):
        for dx in range(-search, search + 1, 2):
            c = _paste(f, (ch, cw), base_x + dx, base_y + dy)
            s = c[yb:y1].astype(np.int32)
            both = (s[..., 3] > 128) & (ref[..., 3] > 128)
            if both.sum() < 200:
                continue
            e = np.abs(s[..., :3] - ref[..., :3]).sum(-1)[both].mean() + 300.0 * ((s[..., 3] > 128) ^ (ref[..., 3] > 128)).mean()
            if best is None or e < best[0]:
                best = (e, dx, dy)
    e, dx, dy = best
    for ddx in (-1, 1):  # refine odd px
        c = _paste(f, (ch, cw), base_x + dx + ddx, base_y + dy)
        s = c[yb:y1].astype(np.int32)
        both = (s[..., 3] > 128) & (ref[..., 3] > 128)
        e2 = np.abs(s[..., :3] - ref[..., :3]).sum(-1)[both].mean() + 300.0 * ((s[..., 3] > 128) ^ (ref[..., 3] > 128)).mean()
        if e2 < e:
            e, best = e2, (e2, dx + ddx, dy)
    return _paste(f, (ch, cw), base_x + best[1], base_y + best[2]), float(e)


def _paste(f, shape, x0, y0):
    ch, cw = shape
    cell = np.zeros((ch, cw, 4), np.uint8)
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(ch, y0 + f.shape[0]), min(cw, x0 + f.shape[1])
    if ys1 > ys0 and xs1 > xs0:
        cell[ys0:ys1, xs0:xs1] = f[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return cell


def _face_skin(a, cut=None):
    """Face skin of a cell / figure: the largest skin blob (above `cut` when given), holes (eyes, brows, mouth) filled."""
    sk = F.skin(a)
    if cut is not None:
        sk[cut + 2:] = False
    lab, n = ndimage.label(sk)
    if not n:
        return sk
    sizes = ndimage.sum(sk, lab, range(1, n + 1))
    return ndimage.binary_fill_holes(lab == (int(np.argmax(sizes)) + 1))


def eye_chin(a, cut=None):
    """Eye -> chin distance (px) of a drawing: iris centroid row (key-blue blobs) to the bottom of the face skin, or None."""
    face = _face_skin(a, cut)
    if face.sum() < 150:
        return None
    iw = fs.iris_weight(a) > 0.5
    iw &= ndimage.binary_dilation(face, iterations=6)
    if iw.sum() < 10:
        return None
    ys = np.nonzero(iw)[0]
    chin = np.nonzero(face.any(1))[0].max()
    return float(chin - ys.mean())


def eye_size(a, cut=None):
    """Iris height (px) of a drawing: vertical extent of the largest key-blue iris blob near the face, or None. Used as THE head scale
    reference (01/12): unlike eye -> chin it does not depend on whether a bare neck continues the face skin (head-only pictures)."""
    face = _face_skin(a, cut)
    iw = fs.iris_weight(a) > 0.5
    if face.sum() > 150:
        iw &= ndimage.binary_dilation(face, iterations=6)
    lab, n = ndimage.label(iw)
    if not n:
        return None
    sizes = ndimage.sum(iw, lab, range(1, n + 1))
    if sizes.max() < 12:
        return None
    ys = np.nonzero(lab == (int(np.argmax(sizes)) + 1))[0]
    return float(ys.max() - ys.min() + 1)


def register_head_by_face(ref_cell, fig, info, cut, lock=None):
    """Head-only picture -> cell by its FACE: the face skin (filled) of the picture matched to the face skin of the whole drawing, scale
    from the area ratio then a search (scale +-6 %, +-8 px) on the IoU of the two face masks. 01/12: the colour match put the Assassin
    profile head 8 % too big and ~10 px forward (face out past the chest, neck under the ponytail)."""
    rf = _face_skin(ref_cell, cut)
    if rf.sum() < 150:
        return None
    ff0 = _face_skin(fig)
    if ff0.sum() < 150:
        return None
    k0 = info["k"] * np.sqrt(rf.sum() / float(ff0.sum() * info["k"] ** 2))
    scales = np.arange(0.94, 1.061, 0.02)
    if lock is not None:
        # fixed absolute scale (01/12, user: idle right head bigger than idle left): only the position is searched
        k0, scales = lock, np.array([1.0])
    ch, cw = ref_cell.shape[:2]
    ry, rx = np.nonzero(rf)
    best = None
    for s_ in scales:
        f = F.resize(fig, k0 * s_)
        ff = _face_skin(f)
        fy, fx = np.nonzero(ff)
        if fy.size == 0:
            continue
        x0 = int(round(rx.mean() - fx.mean()))
        y0 = int(round(ry.mean() - fy.mean()))
        for dy in range(-8, 9):
            for dx in range(-8, 9):
                yy, xx = fy + y0 + dy, fx + x0 + dx
                ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
                inter = rf[yy[ok], xx[ok]].sum()
                iou = inter / float(rf.sum() + fy.size - inter)
                if best is None or iou > best[0]:
                    best = (iou, s_, x0 + dx, y0 + dy)
    iou, s_, x0, y0 = best
    f = F.resize(fig, k0 * s_)
    return _paste(f, (ch, cw), x0, y0), float(100 * (1 - iou))


def register_head(ref_cell, fig, info, cut, search=16):
    """Head-only picture -> cell aligned on the whole drawing's face. ChatGPT redraws the head a little bigger / smaller than in the whole,
    so scales 0.80-1.20 x the image scale of the whole are tried (coarse 0.04, then 0.01 around the best); per scale the start is the skin
    centroid of the face (above the cut), then a translation search on the colour of the head's face px (skin, eyes, brows; back views:
    the whole head) against the whole (40th percentile of the RGB difference)."""
    def run(scales, step):
        best = None
        for s_ in scales:
            r = _register_head_at(ref_cell, fig, info["k"] * s_, cut, search, step)
            if r is not None and (best is None or r[0] < best[0]):
                best = (r[0], s_, r[1], r[2])
        return best
    b = run(np.arange(0.80, 1.201, 0.04), 2)
    b = run(np.arange(b[1] - 0.03, b[1] + 0.031, 0.01), 1)
    f = F.resize(fig, info["k"] * b[1])
    return _paste(f, ref_cell.shape[:2], b[2], b[3]), float(b[0])


def _register_head_at(ref_cell, fig, k, cut, search, step):
    """(error, x0, y0) of the best placement at one scale, or None."""
    f = F.resize(fig, k)
    ch, cw = ref_cell.shape[:2]
    sk_f = F.skin(f)
    sk_r = F.skin(ref_cell)
    sk_r[cut + 4:] = False
    if sk_f.sum() < 50 or sk_r.sum() < 50:  # back view: no face; match the whole head, starting from the hair silhouette top
        fa, ra = f[..., 3] > 128, ref_cell[..., 3] > 128
        fys, fxs = np.nonzero(fa)
        rys, rxs = np.nonzero(ra[:cut])
        x0 = int(round((rxs.min() + rxs.max()) / 2.0 - (fxs.min() + fxs.max()) / 2.0))
        y0 = int(rys.min() - fys.min())
        use = fa
    else:
        fy, fx = np.nonzero(sk_f)
        ry, rx = np.nonzero(sk_r)
        x0 = int(round(rx.mean() - fx.mean()))
        y0 = int(round(ry.mean() - fy.mean()))
        use = ndimage.binary_dilation(sk_f, iterations=3) & (f[..., 3] > 128)
    uy, ux = np.nonzero(use)
    col = f[uy, ux, :3].astype(np.int32)
    ref = ref_cell.astype(np.int32)
    best = None
    for dy in range(-search, search + 1, step):
        for dx in range(-search, search + 1, step):
            yy, xx = uy + y0 + dy, ux + x0 + dx
            ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
            yy, xx = yy[ok], xx[ok]
            on = ref[yy, xx, 3] > 128
            if on.sum() < 0.5 * len(uy) + 1:
                continue
            d = np.abs(col[ok][on] - ref[yy[on], xx[on], :3]).sum(-1)
            e = float(np.partition(d, int(len(d) * 0.4))[int(len(d) * 0.4)])
            e += 60.0 * (1.0 - on.sum() / float(len(uy)))
            if best is None or e < best[0]:
                best = (e, x0 + dx, y0 + dy)
    return best


OFFSET = {}  # v6: (cls, dir) -> (dx, dy) total px offset of the head edit from the canvas mapping (search + neck roll); back hair follows


def canvas_cell(fig, forig, info, ch, cw, dx=0, dy=0):
    """v6: an EDIT figure placed with the whole figure's mapping (same picture canvas, same scale k): picture px p -> (p - whole origin)
    * k + whole cell origin."""
    k, (wx, wy) = info["k"], info["orig"]
    f = F.resize(fig, k)
    return _paste(f, (ch, cw), int(round(info["x0"] + (forig[0] - wx) * k)) + dx, int(round(info["y0"] + (forig[1] - wy) * k)) + dy)


def head_cells_v6(cls, whole, infos, frame):
    """v6 head-only edits on the whole cells by the shared canvas: front dirs then a +-14 px search on the face skin IoU (ChatGPT edits drift
    a few px), back dirs take the mean shift of the front dirs of the same picture; one scale = the whole figure's (head size as drawn)."""
    import os
    src = F.art_dir(cls, HEAD_KIND)
    ch, cw = whole[0].shape[:2]
    cells, errs = [None] * 8, [0.0] * 8
    for g, ids in F.GROUPS.items():
        p = os.path.join(src, g + ".png")
        figs = F.figures(p, len(ids))
        origs = F.ORIGINS[os.path.abspath(p)]
        # ChatGPT keeps the scale of an edit but shifts it (01/12: up to ~60 px); the upper face differs between the coloured whole and the
        # grey edit (bangs split the skin), so the shift is searched on the JAW (face skin from its widest row down, neck dropped)
        shifts = []
        for f, o, d in zip(figs, origs, ids):
            if d in BACK:
                continue
            rj = _jaw(_face_skin(whole[d], frame["cut"][d]))
            if rj.sum() < 80:
                continue
            ry, rx = np.nonzero(rj)
            best = None
            for s_ in np.arange(0.80, 1.201, 0.02):
                inf2 = dict(infos[d], k=infos[d]["k"] * s_)
                fj0 = _jaw(_face_skin(canvas_cell(f, o, inf2, ch, cw)))
                if fj0.sum() < 60:
                    continue
                fy, fx = np.nonzero(fj0)
                for dy in range(-8, 9):
                    for dx in range(-8, 9):
                        sx, sy = int(round(rx.mean() - fx.mean())) + dx, int(round(ry.mean() - fy.mean())) + dy
                        yy, xx = fy + sy, fx + sx
                        ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
                        inter = rj[yy[ok], xx[ok]].sum()
                        v = inter / float(rj.sum() + fy.size - inter)
                        if best is None or v > best[0]:
                            best = (v, s_, sx, sy)
            if best is None:
                continue
            v, s_, sx, sy = best
            cells[d], errs[d] = canvas_cell(f, o, dict(infos[d], k=infos[d]["k"] * s_), ch, cw, sx, sy), 100 * (1 - v)
            shifts.append((s_, sx, sy))
        # the picture's scale = median of its front dirs (one size per picture); front dirs placed again at that scale
        ms = float(np.median([s[0] for s in shifts])) if shifts else 1.0
        SIM[(cls, g)] = ms
        for f, o, d in zip(figs, origs, ids):
            if cells[d] is not None and d not in BACK:
                rj = _jaw(_face_skin(whole[d], frame["cut"][d]))
                inf2 = dict(infos[d], k=infos[d]["k"] * ms)
                c0 = canvas_cell(f, o, inf2, ch, cw)
                fj = _jaw(_face_skin(c0))
                ry, rx = np.nonzero(rj)
                fy, fx = np.nonzero(fj)
                best = None
                for dy in range(-10, 11):
                    for dx in range(-10, 11):
                        sx, sy = int(round(rx.mean() - fx.mean())) + dx, int(round(ry.mean() - fy.mean())) + dy
                        yy, xx = fy + sy, fx + sx
                        ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
                        inter = rj[yy[ok], xx[ok]].sum()
                        v = inter / float(rj.sum() + fy.size - inter)
                        if best is None or v > best[0]:
                            best = (v, sx, sy)
                cells[d], errs[d] = canvas_cell(f, o, inf2, ch, cw, best[1], best[2]), 100 * (1 - best[0])
                OFFSET[(cls, d)] = (best[1], best[2])
        fr_off = [OFFSET[(cls, d)] for d in ids if d not in BACK and (cls, d) in OFFSET]
        mo = tuple(int(round(np.median([q[i] for q in fr_off]))) for i in (0, 1)) if fr_off else (0, 0)
        for f, o, d in zip(figs, origs, ids):
            if d in BACK or cells[d] is None:
                cells[d] = canvas_cell(f, o, dict(infos[d], k=infos[d]["k"] * ms), ch, cw, *mo)
                # each figure of an edit drifts on its own (01/12 neck check: Cleric up-right 13 / 16 px, up 7 px, Wizard up-left 16 px off):
                # back views have no face, so the head is moved onto the whole idle by its LINE ART (dark outline / strand px, the same
                # drawing in grey and in colour), kept only when the match clearly improves
                if LINE_REFINE:
                    cells[d], LINE_FIX[(cls, d)] = line_refine(cells[d], whole[d], frame["cut"][d])
    for d in range(8):
        OFFSET[(cls, d)] = (0, 0)
        # roll by the WHOLE drawing's anchor (the body is rolled by the same amount): head and body stay as drawn together (01/12: rolled
        # by their own anchors, the right-view head floated in front of the body)
        nx = anchor_x(whole[d], frame["cut"][d], d)
        if nx is not None:
            r = int(round(frame["neck"][d][0] - nx))
            cells[d] = np.roll(cells[d], r, 1)
            OFFSET[(cls, d)] = (r, 0)
    return cells, errs


def _jaw(face):
    """Lower face: the face skin from its widest row down to where the neck starts."""
    f = _no_neck(face)
    w = f.sum(1)
    if not w.any():
        return f
    out = f.copy()
    out[:int(np.argmax(w))] = False
    return out


def _no_neck(face):
    """Face skin without the neck below it (head-only pictures end in a bare neck joined to the face): rows below the widest row are
    dropped from the first one narrower than 55 % of the widest."""
    w = face.sum(1)
    if not w.any():
        return face
    i = int(np.argmax(w))
    out = face.copy()
    for y in range(i, len(w)):
        if w[y] < 0.55 * w[i]:
            out[y:] = False
            break
    return out


# OFF (01/12 neck check): on the redrawn hair the line match also moved heads that were right (Cleric up-right raised 15 px = the long-neck
# bug); kept for reference
LINE_REFINE = False
LINE_FIX = {}  # (cls, dir) -> (dx, dy, match before, match after) applied by line_refine


def _lines(c):
    return (c[..., 3] > 128) & (c[..., :3].max(-1) < 70)


def line_refine(head, whole, cut, rng=20, gain=1.3, floor=0.35):
    """head moved by the (dx, dy) in +-rng whose dark line px land best on the whole idle's (dilated) dark lines, rows above cut + 10;
    applied only if the match ratio rises by gain x and reaches floor (else the head is kept: weak evidence)."""
    wl = ndimage.binary_dilation(_lines(whole), iterations=1)
    hl = _lines(head)
    hl[cut + 10:] = False
    n = float(hl.sum() + 1)
    v0 = (hl & wl).sum() / n
    best = (v0, 0, 0)
    # sideways only +-6 px: the head is centred on the shared neck x anyway, and the class accessories (Wizard ribbon) pull the line
    # match sideways; the long-neck error is vertical
    for step in (3, 1):
        cy, r = (0, rng) if step == 3 else (best[2], 3)
        for dy in range(cy - r, cy + r + 1, step):
            for dx in range(-6, 7, step):
                v = (np.roll(np.roll(hl, dy, 0), dx, 1) & wl).sum() / n
                if v > best[0]:
                    best = (v, dx, dy)
    v, dx, dy = best
    if v >= floor and v >= gain * v0:
        return np.roll(np.roll(head, dy, 0), dx, 1), (dx, dy, round(v0, 2), round(v, 2))
    return head, (0, 0, round(v0, 2), round(v, 2))


SIM = {}  # v6: (cls, group) -> similarity of the head edit picture vs the whole picture (back hair edits of that picture use it too)


def sim_cell(fig, forig, info, sim, ch, cw, dx=0, dy=0):
    """Edit figure -> cell through the picture similarity: cell = (k / a) * q + B0 - k * t / a."""
    a, tx, ty = sim
    k, (wx, wy) = info["k"], info["orig"]
    A = k / a
    bx = info["x0"] - k * wx - k * tx / a
    by = info["y0"] - k * wy - k * ty / a
    return _paste(F.resize(fig, A), (ch, cw), int(round(bx + A * forig[0])) + dx, int(round(by + A * forig[1])) + dy)


def face_fit(ref_cell, fig, cut, k):
    """(A, x0, y0, err): scale A (figure px -> cell px) and top-left of the resized figure matching its filled face skin to ref_cell's
    (scale from the area ratio, then +-10 % x +-10 px on the IoU)."""
    rf = _no_neck(_face_skin(ref_cell, cut))
    ff0 = _no_neck(_face_skin(fig))
    if rf.sum() < 150 or ff0.sum() < 150:
        return None
    k0 = np.sqrt(rf.sum() / float(ff0.sum()))
    ch, cw = ref_cell.shape[:2]
    ry, rx = np.nonzero(rf)
    best = None
    for s_ in np.arange(0.90, 1.101, 0.02):
        f = F.resize(fig, k0 * s_)
        fy, fx = np.nonzero(_no_neck(_face_skin(f)))
        if fy.size == 0:
            continue
        x0, y0 = int(round(rx.mean() - fx.mean())), int(round(ry.mean() - fy.mean()))
        for dy in range(-10, 11):
            for dx in range(-10, 11):
                yy, xx = fy + y0 + dy, fx + x0 + dx
                ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
                inter = rf[yy[ok], xx[ok]].sum()
                iou = inter / float(rf.sum() + fy.size - inter)
                if best is None or iou > best[0]:
                    best = (iou, k0 * s_, x0 + dx, y0 + dy)
    iou, A, x0, y0 = best
    return A, x0, y0, float(100 * (1 - iou))


def back_cells_v6(cls, whole, infos, back_groups):
    """v6 back hair edits by the canvas, moved like the head of the same dir (OFFSET)."""
    import os
    out = [None] * 8
    ch, cw = whole[0].shape[:2]
    for g, ids in back_groups.items():
        p = os.path.join(F.art_dir(cls, BACK_KIND), g + ".png")
        if not os.path.exists(p):
            continue
        figs = F.figures(p, len(ids))
        # own edit, own drift: scale of the head edit of the same picture, shift searched so the back hair lies inside the whole drawing's
        # silhouette (it shows beside / below the body there) as much as possible, never sticking out of it
        s_ = SIM.get((cls, g), 1.0)
        for f, o, d in zip(figs, F.ORIGINS[os.path.abspath(p)], ids):
            inf2 = dict(infos[d], k=infos[d]["k"] * s_)
            c0 = canvas_cell(f, o, inf2, ch, cw)
            wa = whole[d][..., 3] > 128
            best = None
            for dy in range(-60, 61, 4):
                for dx in range(-60, 61, 4):
                    b = np.roll(np.roll(c0[..., 3] > 128, dy, 0), dx, 1)
                    v = (b & wa).sum() - 3.0 * (b & ~wa).sum()
                    if best is None or v > best[0]:
                        best = (v, dx, dy)
            v, bx, by = best
            for dy in range(by - 3, by + 4):
                for dx in range(bx - 3, bx + 4):
                    b = np.roll(np.roll(c0[..., 3] > 128, dy, 0), dx, 1)
                    vv = (b & wa).sum() - 3.0 * (b & ~wa).sum()
                    if vv > best[0]:
                        best = (vv, dx, dy)
            out[d] = canvas_cell(f, o, inf2, ch, cw, best[1], best[2])
            r = OFFSET.get((cls, d), (0, 0))[0]  # + the head's neck roll (heads and their back hair move together)
            out[d] = np.roll(out[d], r, 1)
    return out


def head_cells(cls, whole, infos, frame):
    """8 head-only cells registered on the whole cells (head/ folder)."""
    import os
    if F.V6:
        return head_cells_v6(cls, whole, infos, frame)
    src = F.art_dir(cls, HEAD_KIND)
    cells, errs = [None] * 8, [None] * 8
    names = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
    figs_by_dir = {}
    for g, ids in F.GROUPS.items():
        figs = F.figures(os.path.join(src, g + ".png"), len(ids))
        for f, d in zip(figs, ids):
            r = register_head_by_face(whole[d], f, infos[d], frame["cut"][d]) if d not in (3, 4, 5) else None
            cells[d], errs[d] = r if r is not None else register_head(whole[d], f, infos[d], frame["cut"][d])
            one = os.path.join(src, names[d] + ".png")  # a dir redrawn alone (e.g. ponytail kept in a back view) replaces the strip's
            if d and os.path.exists(one):
                f1 = F.figures(one, 1)[0]
                r1 = register_head_by_face(whole[d], f1, infos[d], frame["cut"][d]) if d not in (3, 4, 5) else None
                cells[d], errs[d] = r1 if r1 is not None else register_on_head(cells[d], f1)
            figs_by_dir[d] = f1 if (d and os.path.exists(one)) else f
    # ONE head size per hairstyle for a dir and its mirror (01/12, user: "idle right ... dau to hon idle trai", all 3 classes): the right
    # and down-right heads are rescaled so their head height (crown -> chin) equals their left mirror's, then placed again on the face
    for r, l in ((2, 6), (1, 7)):
        hr, hl = head_height(cells[r], frame["cut"][r]), head_height(cells[l], frame["cut"][l])
        if not hr or not hl:
            continue
        f = figs_by_dir[r]
        k_now = cells[r][..., 3].any(1).sum() / float(f.shape[0])  # current scale (picture rows -> cell rows)
        res = register_head_by_face(whole[r], f, infos[r], frame["cut"][r], k_now * hl / hr)
        if res is not None:
            cells[r], errs[r] = res
    # every head's drawn neck centred on the shared neck point x (heads.json neck[d][0]): the 3 hairstyles are worn by 3 different bodies,
    # so a head left where it sat on its own class drawing was 5-25 px off the other classes' necks (01/12, user: "idle down assasin toc
    # đang bị hơi lệch ko thẳng với cổ")
    for d in range(8):
        nx = anchor_x(cells[d], frame["cut"][d], d)
        if nx is not None:
            cells[d] = np.roll(cells[d], int(round(frame["neck"][d][0] - nx)), 1)
    return cells, errs


def anchor_x(cell, cut, d):
    """Horizontal anchor of a head (on a head-only cell, or the body drawing's own head): front / side dirs = centre of the JAW half of the
    face skin (symmetric about the chin; bangs cut the upper half unevenly); back dirs = the neck skin, else the head silhouette just above
    the cut. Heads and bodies are both put with this anchor on heads.json neck[d][0], so they line up as in the drawings."""
    if d not in (3, 4, 5):
        face = _face_skin(cell, cut)
        rows = np.nonzero(face.any(1))[0]
        if rows.size:
            y0 = rows.min() + (rows.max() - rows.min()) // 2
            xs = np.nonzero(face[y0:cut + 2].any(0))[0]
            if xs.size:
                return float((xs.min() + xs.max()) / 2.0)
    nx = neck_x(cell, cut, (-4, 4))
    if nx is not None:
        return nx
    a = cell[max(0, cut - 30):cut, :, 3] > 128
    xs = np.nonzero(a.any(0))[0]
    return float((xs.min() + xs.max()) / 2.0) if xs.size else None


def neck_x(cell, cut, rows=(2, 10)):
    """Centre x of the skin of a cell's neck (rows cut+2 .. cut+10, median of the per-row skin run centres), or None."""
    sk = F.skin(cell)
    cs = []
    for y in range(cut + rows[0], cut + rows[1]):
        xs = np.nonzero(sk[y])[0]
        if xs.size >= 4:
            cs.append((xs.min() + xs.max()) / 2.0)
    return float(np.median(cs)) if cs else None


def head_height(cell, cut):
    """Crown -> chin (bottom of the face skin) of a registered head cell, px, or None."""
    face = _face_skin(cell, cut)
    if face.sum() < 100:
        return None
    a = cell[..., 3] > 100
    return float(np.nonzero(face.any(1))[0].max() - np.nonzero(a.any(1))[0].min())


def register_on_head(strip_cell, fig):
    """A head redrawn alone at another size (its own picture) -> cell: scaled / moved so it covers the strip version of the same head
    (registered already) best: (strip px it misses) + 0.15 x (its px outside the strip version, e.g. the ponytail)."""
    S = strip_cell[..., 3] > 128
    ys, xs = np.nonzero(S)
    sh_h = ys.max() - ys.min()
    ch, cw = S.shape
    best = None
    fa0 = fig[..., 3] > 128
    for s_ in np.linspace(0.25, 1.4, 47):
        k = s_ * sh_h / float(fa0.shape[0])
        f = F.resize(fig, k)
        fa = f[..., 3] > 128
        fy, fx = np.nonzero(fa)
        if fy.size == 0:
            continue
        x0 = int(round(xs.mean() - fx.mean()))
        y0 = int(round(ys.mean() - fy.mean()))
        for dy in range(-40, 41, 4):
            for dx in range(-40, 41, 4):
                yy, xx = fy + y0 + dy, fx + x0 + dx
                ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
                O = np.zeros_like(S)
                O[yy[ok], xx[ok]] = True
                e = (S & ~O).sum() + 0.15 * (O & ~S).sum()
                if best is None or e < best[0]:
                    best = (e, k, x0 + dx, y0 + dy)
    e, k, x0, y0 = best
    f = F.resize(fig, k)
    fine = None
    for dy in range(-3, 4):
        for dx in range(-3, 4):
            O = _paste(f, (ch, cw), x0 + dx, y0 + dy)[..., 3] > 128
            e2 = (S & ~O).sum() + 0.15 * (O & ~S).sum()
            if fine is None or e2 < fine[0]:
                fine = (e2, dx, dy)
    return _paste(f, (ch, cw), x0 + fine[1], y0 + fine[2]), float(fine[0])


def edit_cells(cls, kind, whole, infos):
    """8 cells of an edit kind registered on the whole cells."""
    import os
    src = F.art_dir(cls, kind)
    cells, errs = [None] * 8, [None] * 8
    for g, ids in F.GROUPS.items():
        p = os.path.join(src, g + ".png")
        figs = F.figures(p, len(ids))
        origs = F.ORIGINS.get(os.path.abspath(p), [None] * len(ids))
        for f, o, d in zip(figs, origs, ids):
            # (whole-body registration with cls tried 01/12: pink Assassin cloth read as hair, Cleric body slid sideways -> legs band kept)
            if F.V6:
                # rule 11: an edit keeps the source picture's frame -> place it by that frame (same scale as the whole) + a small shift;
                # the wide scale search only when the frame fit is poor (01/12: the scale search put the Cleric left body ~20 px high)
                r = register_by_frame(whole[d], f, o, infos[d]) if o is not None and infos[d].get("orig") else None
                cells[d], errs[d] = r if r is not None else register_edit_v6(whole[d], f, infos[d])
            else:
                cells[d], errs[d] = register_edit(whole[d], f, infos[d])
    return cells, errs


FRAME_FIT = {}  # (id(whole cell)) -> (iou, dx, dy) of register_by_frame, for reports


def register_by_frame(ref_cell, fig, forig, info, rng=12, min_iou=0.75):
    """Edit figure placed with the whole figure's mapping (canvas_cell) + the (dx, dy) in +-rng maximising the alpha IoU of the legs band
    (lower 40 %); None if that IoU stays under min_iou (the edit was redrawn at another size: caller falls back to the scale search)."""
    ch, cw = ref_cell.shape[:2]
    a0 = ref_cell[..., 3] > 128
    ys = np.where(a0.any(1))[0]
    y1 = ys.max() + 1
    yb = int(y1 - (y1 - ys.min()) * 0.40)
    ref = a0[yb:y1]
    base = canvas_cell(fig, forig, info, ch, cw)
    b = base[..., 3] > 128
    best = (-1.0, 0, 0)
    for dy in range(-rng, rng + 1):
        for dx in range(-rng, rng + 1):
            c = np.roll(np.roll(b, dy, 0), dx, 1)[yb:y1]
            u = (c | ref).sum()
            v = (c & ref).sum() / float(u) if u else 0.0
            if v > best[0]:
                best = (v, dx, dy)
    if best[0] < min_iou:
        return None
    return np.roll(np.roll(base, best[2], 0), best[1], 1), float(100 * (1 - best[0]))


def register_edit_v6(ref_cell, fig, info, cls=None):
    """v6 body edit -> cell: ChatGPT redraws edits up to ~20 % bigger / smaller AND with another torso length, so scale 0.80-1.20 x the
    whole's, feet kept on the ground (+-4 px), scored by the alpha IoU from just under the chin to the feet against the whole's NON-hair px
    (01/12: on the legs band alone the Cleric left-view shoulders came out 12 px high and the head sank into the collar)."""
    ch, cw = ref_cell.shape[:2]
    a0 = ref_cell[..., 3] > 128
    if cls is not None:
        import female_baked_body_offset as BO
        a0 = BO.non_hair(ref_cell, cls)
    ys = np.where((ref_cell[..., 3] > 128).any(1))[0]
    y1 = ys.max() + 1
    yb = F.male_frame()["cut"][0] + 12 if cls is not None else int(y1 - (y1 - ys.min()) * 0.40)
    ref = a0[yb:y1]
    best = None
    for s_ in np.arange(0.80, 1.201, 0.02):
        f = F.resize(fig, info["k"] * s_)
        fa = f[..., 3] > 128
        fys = np.where(fa.any(1))[0]
        base_y = y1 - (fys.max() + 1)
        rx = np.nonzero(ref.any(0))[0]
        fx = np.nonzero(fa[max(0, fys.max() + 1 - (y1 - yb)):].any(0))[0]
        base_x = int(round((rx.min() + rx.max()) / 2.0 - (fx.min() + fx.max()) / 2.0))
        for dy in range(-4, 5, 2):
            for dx in range(-24, 25, 3):
                c = _paste(f, (ch, cw), base_x + dx, base_y + dy)[yb:y1, :, 3] > 128
                u = (c | ref).sum()
                v = (c & ref).sum() / float(u) if u else 0
                if best is None or v > best[0]:
                    best = (v, s_, base_x + dx, base_y + dy)
    v, s_, x0, y0 = best
    f = F.resize(fig, info["k"] * s_)
    fine = best
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            c = _paste(f, (ch, cw), x0 + dx, y0 + dy)[yb:y1, :, 3] > 128
            u = (c | ref).sum()
            vv = (c & ref).sum() / float(u) if u else 0
            if vv > fine[0]:
                fine = (vv, s_, x0 + dx, y0 + dy)
    return _paste(f, (ch, cw), fine[2], fine[3]), float(100 * (1 - fine[0]))


def hair_masks(cells, frame):
    """(grey-matched cells, hair weight 0..1 per cell) on the front drawings: Tools/baked_hair_dye with the hair allowed down to the waist."""
    ch = frame["cellH"]
    sheet = np.concatenate(cells, 0)
    keep = dye.HEAD_FRAC
    dye.HEAD_FRAC = 0.80  # long hair reaches the waist (male heads: 0.55)
    try:
        g, m = dye.dye_grey_sheet(sheet, ch, 8)
    finally:
        dye.HEAD_FRAC = keep
    return [g[d * ch:(d + 1) * ch] for d in range(8)], [m[d * ch:(d + 1) * ch][..., 0].astype(np.float32) / 255.0 for d in range(8)]


def head_layer(grey, full, w, cut, d):
    """Head cell from a HEAD-ONLY picture (full; grey = its grey-matched copy): every opaque px above the cut stays (the painted head, its
    own outline); below the cut the picture's hair stays (long front locks; back views: the hair over the back) and its OWN painted neck
    (the head-only drawings end in a bare neck), each neck column continued straight down to cut + NECK_EXT with its lowest colour so the
    body's collar overlay always covers the joint. No made-up neck wider than the drawn one (the jaw-wide strip showed beside collars)."""
    hair = w >= 0.5
    a = full[..., 3] > 0
    H = full.shape[0]
    above = a.copy()
    above[cut + 1:] = False
    below = a & ~above
    lab, n = ndimage.label(a, np.ones((3, 3)))
    ids = np.unique(lab[hair & below])
    locks = below & np.isin(lab, ids[ids > 0]) & (hair | ~F.skin(full))
    # drawn neck: skin (+ its outline) below the cut in the columns under the face, down to cut + NECK_EXT
    sk = F.skin(full)
    neck = below & ~locks  # a head-only picture has nothing else below the chin: its drawn neck (any shade: profile necks are shadowed)
    neck[cut + NECK_KEEP:] = False  # the class body has its own drawn neck below the cut: the head only overlaps it a few rows
    lab2, n2 = ndimage.label(neck)
    if n2:
        top_ids = np.unique(lab2[cut + 1:cut + 4][neck[cut + 1:cut + 4]])
        neck = np.isin(lab2, top_ids[top_ids > 0])
    out = np.zeros_like(grey)
    keep = above | locks | neck
    for k in range(4):
        out[..., k] = np.where(keep, grey[..., k], 0)
    return out


def iris_and_brows(head, hm, region_top, cut, d, q):
    """(head with grey iris, hair mask with brows, iris plate, plate mask, eyeRamp) like baked_template_head.whole_heads."""
    pm = np.zeros_like(head)
    pm[..., 3] = 255
    region = head[..., 3] > 100
    region[cut:] = False
    if F.V6:  # irises only inside the face: a navy hair bow is "saturated blue" too and became iris (eye-dyed, 02/12 Wizard style 9)
        region &= ndimage.binary_dilation(_face_skin(head, cut), iterations=4)
    iw = fs.iris_weight(head) * region if d != 4 else np.zeros(region.shape, np.float32)
    pm[..., 0] = (iw * 255 + 0.5).astype(np.uint8)
    brows = fs.brow_mask(head, iw > 0.5, region) & (hm[..., 0] < 128)
    if brows.sum() > 10:
        hl = dye.luma(head[..., :3].astype(np.float32) / 255.0)
        hp = (hm[..., 0] >= 255) & (head[..., 3] > 200)
        if hp.sum() > 100:
            v = np.clip((hl[brows] + np.percentile(hl[hp], 35) - hl[brows].mean()) * 255 + 0.5, 0, 255).astype(np.uint8)
            for k in range(3):
                head[..., k][brows] = v
    hm[..., 0] = np.maximum(hm[..., 0], np.where(brows, 255, 0).astype(np.uint8))
    return head, hm, pm


def back_layer(back_fig, whole, head_cell, body_cell, info, frame, search=36):
    """Back hair picture -> cell. ChatGPT draws it a little bigger / smaller than in the whole drawing, so scales 0.80-1.20 x the image
    scale are tried; placed where it best covers the whole drawing's hair (hair_weight) that shows outside the head (miss), while
    sticking out of the whole silhouette least (out: back hair over the background of the whole drawing)."""
    ch, cw = whole.shape[:2]
    hw = hair_weight(whole, frame["cut"][info.get("dir", 0)] if "dir" in info else int(np.mean(frame["cut"])), frame["feetY"]) > 0.5
    vis = hw & ~(head_cell[..., 3] > 100)
    # allowed area = the whole drawing's hair + the head + the body (NOT the whole silhouette: the class accessory, e.g. the Wizard's big
    # ribbon, would let the back hair crown stick out above the head where other classes have no ribbon)
    wa = ndimage.binary_dilation(hw | (head_cell[..., 3] > 100), iterations=2)
    if body_cell is not None:
        vis &= ~(body_cell[..., 3] > 100)
        wa |= body_cell[..., 3] > 100
    # never above the crown of the head: back hair poking up over the head reads as a second bun (Cleric 01/12)
    hrows = np.where((head_cell[..., 3] > 100).any(1))[0]
    crown = np.zeros(wa.shape, bool)
    if hrows.size:
        crown[:hrows.min() + 12] = True
        crown &= ~(head_cell[..., 3] > 100)
    wa &= ~crown
    vys, vxs = np.nonzero(vis)
    best = None
    for s_ in np.arange(0.80, 1.201, 0.04):
        f = F.resize(back_fig, info["k"] * s_)
        fa = f[..., 3] > 128
        fys, fxs = np.nonzero(fa)
        if vys.size < 50:
            hys, hxs = np.nonzero(head_cell[..., 3] > 100)
            x0, y0 = int(round(hxs.mean() - fxs.mean())), int(hys.min() - fys.min())
        else:
            x0 = int(round(vxs.mean() - fxs.mean()))
            y0 = int(round(vys.max() - fys.max()))
        for dy in range(-search, search + 1, 3):
            for dx in range(-search, search + 1, 3):
                yy, xx = fys + y0 + dy, fxs + x0 + dx
                ok = (yy >= 0) & (yy < ch) & (xx >= 0) & (xx < cw)
                c = np.zeros((ch, cw), bool)
                c[yy[ok], xx[ok]] = True
                e = (vis & ~c).sum() + 4.0 * (c & ~wa).sum() + 30.0 * (c & crown).sum()
                if best is None or e < best[0]:
                    best = (e, s_, x0 + dx, y0 + dy)
    e, s_, x0, y0 = best
    f = F.resize(back_fig, info["k"] * s_)
    fine = None
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            c = _paste(f, (ch, cw), x0 + dx, y0 + dy)[..., 3] > 128
            e2 = (vis & ~c).sum() + 4.0 * (c & ~wa).sum() + 30.0 * (c & crown).sum()
            if fine is None or e2 < fine[0]:
                fine = (e2, dx, dy)
    return _paste(f, (ch, cw), x0 + fine[1], y0 + fine[2]), float(fine[0])


def hair_weight(cell, cut, feet, head_only=False):
    """Hair weight 0..1 of a female drawing with grey hair. Long hair is split into many strand pieces by its dark lines, and the male
    grey_hair_weight drops pieces that do not reach the top: here grey mid tones grow piece by piece from the top of the head across
    3 px gaps, only above the hips; near-white shine enclosed by / hugging the hair; the dark outline next to it; soft edge."""
    a = cell[..., 3] > 128
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = dye.hsv(rgb)
    # ChatGPT's grey hair here carries a faint magenta / lilac cast (chroma 0.06-0.15, hue 285-345, from the key): grey too; lilac CLOTH
    # shading is bluer (hue < 285)
    chroma = rgb.max(-1) - rgb.min(-1)
    tint = (chroma < 0.17) & (hue >= 298) & (hue <= 348)
    if F.V6:  # v6 grey hair edits come out cool lilac grey (hue 230-300, chroma up to ~0.15)
        tint = (chroma < 0.19) & (hue >= 220) & (hue <= 348)
    gw = np.maximum(dye.grey_weight(rgb), np.where(tint, np.clip((0.17 - chroma) / 0.06, 0, 1), 0)) * a
    region = np.zeros(a.shape, bool)
    region[:int(cut + 0.62 * (feet - cut))] = True
    iris = a & (hue >= 185) & (hue <= 255) & (sat > 0.3)
    near_eye = ndimage.binary_dilation(iris, iterations=1)  # mid-grey hair strands touch the eye corners: only the iris rim is off
    # the white of the eye (bright) beside / under the iris is never hair; bright hair shine above the eyes (bangs) is
    eye_white = ndimage.binary_dilation(iris, iterations=7)
    iys = np.where(iris.any(1))[0]
    if iys.size:
        eye_white[:max(0, iys.min() - 2)] = False
    core = region & (gw > 0.55) & (val > 0.36) & (val < 0.9) & ~near_eye  # not black cloth (Assassin ribbon, jacket: val < 0.36)
    lab, n = ndimage.label(core)
    if not n:
        return np.zeros(a.shape, np.float32)
    sizes = ndimage.sum(core, lab, range(1, n + 1))
    ys = np.where(a.any(1))[0]
    top = ys.min()
    reach = top + int((cut - top) * 0.8)
    hair = np.zeros(a.shape, bool)
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is not None and sl[0].start <= reach and sizes[i - 1] >= 30:
            hair |= lab == i
    # white shine streaks split the strands too: a bright piece joins only when it TOUCHES the hair (gap <= 1 px; white cloth is behind a
    # 2-3 px dark outline), mid-grey pieces across gaps of up to 5 px (strand lines)
    bright = region & a & (gw > 0.5) & (val >= 0.9) & ~eye_white
    blab, bn = ndimage.label(bright)
    for _ in range(60):
        near = ndimage.binary_dilation(hair, iterations=8)
        ids = np.unique(lab[near & core & ~hair])
        ids = [i for i in ids if i > 0 and sizes[i - 1] >= 6]
        near1 = ndimage.binary_dilation(hair, iterations=4 if head_only else 2)  # head-only pictures: no white cloth to leak into
        bids = np.unique(blab[near1 & bright & ~hair])
        bids = bids[bids > 0]
        if not ids and not len(bids):
            break
        hair |= np.isin(lab, ids) | np.isin(blab, bids)
    enclosed = ndimage.binary_fill_holes(ndimage.binary_closing(hair, iterations=2)) & ~hair
    nb = ndimage.uniform_filter(hair.astype(np.float32), 7)
    hair |= bright & (enclosed | (nb > 0.45))
    dark = region & a & (val < 0.3) & (sat < 0.45) & ~ndimage.binary_dilation(iris, iterations=4)  # not the lashes
    hair |= dark & ndimage.binary_dilation(hair, iterations=2)
    if head_only:
        # a head-only picture has no clothes: every grey (or lilac-tinted grey) px that is not skin and not the eye (white, lashes) is
        # hair, wherever it is (locks cut off from the mass by the face, 01/12: Assassin down-right lock stayed grey on every dye)
        eye_zone = ndimage.binary_dilation(iris, iterations=7)
        if iys.size:
            eye_zone[:max(0, iys.min() - 2)] = False
        hair |= a & (gw > 0.55) & (val > 0.3) & ~eye_zone & ~F.skin(cell)
        hair |= dark & ndimage.binary_dilation(hair, iterations=2)
    holes = ndimage.binary_fill_holes(hair) & ~hair & a & ~near_eye
    hl, hn = ndimage.label(holes)
    if hn:
        hs_ = ndimage.sum(holes, hl, range(1, hn + 1))
        hair |= np.isin(hl, np.where(hs_ < 40)[0] + 1)
    out = hair.astype(np.float32)
    edge = ndimage.binary_dilation(hair, iterations=2) & ~hair & region & a & ~near_eye
    out[edge] = gw[edge]
    return out
