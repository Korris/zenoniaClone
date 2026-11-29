"""Asteria Paper Doll V3 (29/11/2026): importer of isolated ChatGPT hair / face sheets into Warrior Trickster modular layer cells.

  import_sheet(kind, name, raw_png)  key (trickster_paperdoll_key) -> figures per slot -> fit + manual alignment (trickster_paperdoll_align)
                                     -> 8 layer cells (HCW x HCH, head anchor at HAX, HAY; hair 5 drawn dirs + 3 mirrored, face 3 drawn
                                     + 2 mirrored, back dirs empty) + a validator report.
  ASSETS                             every installed paper-doll asset: (kind, name, raw file under src/paperdoll/raw/)
Hair cells are neutral grey for HeroRecolor Ramp5 (trickster_modular_hair.to_grey, one mapping per style). Face assets: "eyes" (eyes +
brows, iris Sapphire Blue -> grey + mask R = iris, brows near-black) and "mouth"; trickster_paperdoll_faces turns them into game strips.
"""
import os

import numpy as np
from PIL import Image

import trickster_modular_hair as hairmod
import trickster_paperdoll_align as al
import trickster_paperdoll_key as pkey
import trickster_paperdoll_refs as refs

RAW = os.path.join(refs.PD, "raw")
DRAWN = {"hair": [0, 1, 2, 3, 4], "face": [0, 1, 2], "long": [0, 1, 2, 3, 4], "left": [7, 6, 5], "left-long": [7, 6, 5]}
# face dir 5 (up-left) shows no face, like 3 / 4; "left" / "left-long" sheets (gender hair, asymmetric styles) draw the left dirs themselves
LEFT = {"hair": {5: 3, 6: 2, 7: 1}, "face": {6: 2, 7: 1}, "long": {5: 3, 6: 2, 7: 1}, "left": {}, "left-long": {}}


def import_sheet(kind, name, raw_png, cells_master=None, log=None, row=0, cell=None, align_path=None, cover=False):
    """Dict dir -> RGBA layer cell (missing dirs = empty), plus report list. `kind` hair | face | long | left | left-long (gender hair,
    trickster_paperdoll_refs.CROP); `name` = alignment key; face `row` 0 = the FaceEyes heads (top row of the sheet), 1 = the FaceMouth heads
    (bottom row). `cell` = (cellW, cellH, ax, ay) of the output cells (default the Warrior strips' HCW x HCH); `align_path` = the alignment
    json (default src/paperdoll/alignment.json of the Warrior skin); `cover` = the master head must sit inside art | placeholder (a HairFront
    wig that hides the head outline, trickster_paperdoll_align.fit `covered`)."""
    cw_, ch_, cax_, cay_ = cell or (hairmod.HCW, hairmod.HCH, hairmod.HAX, hairmod.HAY)
    cells, anchors = cells_master or refs.master()
    rgb = load_raw(raw_png)
    if rgb.shape[1] != refs.CANVAS[0] or rgb.shape[0] != refs.CANVAS[1]:  # ChatGPT used another canvas: scale to ours first
        rgb = np.array(Image.fromarray(rgb).resize(refs.CANVAS, Image.LANCZOS))
    alpha, col, green, krep = pkey.key_layers(rgb)
    art = pkey.to_rgba(alpha, col)
    dm = pkey.key_distance(rgb, pkey.MAGENTA)
    dg = pkey.key_distance(rgb, pkey.GREEN)
    magenta_bg = (alpha == 0) & (dm <= dg)
    # the anti-aliased seam between the flat magenta and the flat green placeholder can survive keying as thin grey crumbs: faces are drawn ON
    # the placeholder, so any art hugging the magenta is seam; hair touches both keys, so only small pieces hugging BOTH are seam
    from scipy import ndimage
    lab, n = ndimage.label(alpha > 0, structure=np.ones((3, 3)))
    if n:
        idx = range(1, n + 1)
        fm = np.asarray(ndimage.mean(ndimage.binary_dilation(magenta_bg, iterations=1), lab, idx))
        fg = np.asarray(ndimage.mean(ndimage.binary_dilation(green, iterations=1), lab, idx))
        size = np.asarray(ndimage.sum(np.ones(lab.shape), lab, idx))
        bad = (fm > 0.3) if kind == "face" else ((fm > 0.3) & (fg > 0.3) & (size < 600))
        seam = np.isin(lab, np.where(bad)[0] + 1)
        alpha = np.where(seam, 0, alpha)
        art[seam] = 0
        krep["seam_pieces_dropped"] = int(bad.sum())
    owner = al.figures((alpha > 0) | green, kind)
    sheet_tf = redraw_front_transform(raw_png, kind, row, refs.SCALE[kind], refs.slots(kind))
    k = refs.SCALE[kind]
    slots = refs.slots(kind)
    alignment = al.load_alignment(align_path)
    entry = alignment.setdefault(name, {})
    fits = {}
    blind = {}  # dir -> (slot, mirror) of a drawn dir with no placeholder visible (gender hair only)
    out = {}
    report = [dict(krep, asset=name)]
    for d in DRAWN[kind] + sorted(LEFT[kind]):
        src = LEFT[kind].get(d, d)
        slot = DRAWN[kind].index(src) + row * len(DRAWN[kind])
        mirror = d in LEFT[kind]
        sil = al.master_silhouette(cells[d], anchors[d], kind)
        g = green & (owner == slot)
        if kind == "face":  # features: landmark fit (iris centres / mouth centre onto the approved face's), silhouette fit only as fallback
            if sheet_tf is not None and LEFT[kind].get(d, d) != 0:  # v2 3/4 / side: the redraw's front SCALE, near eye / mouth pinned
                pin_ms = entry.get(str(d), {}).get("ms", 1.0)  # manual scale about the PINNED point (iris / mouth centre stays put)
                lf = landmark_fit(art, owner, d, row, k, slots, s_fixed=sheet_tf[0] * pin_ms, near_only=True)
                if lf is not None:
                    lf = (lf[0] / pin_ms,) + tuple(lf[1:])  # S = s * ms below gives back the pinned scale
            else:
                lf = landmark_fit(art, owner, d, row, k, slots)
        if kind == "face" and lf is not None:
            s, dx, dy, c = lf
        elif g.sum() < 50:
            report.append({"dir": d, "error": "no placeholder visible"})
            if align_path is not None:  # gender hair: a wig that hides the whole head (long hair, back view) takes the sheet median below
                blind[d] = (slot, mirror)
            continue
        else:
            cov = ((alpha > 0) | green) & (owner == slot) if cover else None
            s, dx, dy, c = al.fit(g, magenta_bg, sil, kind, slots[slot], k, mirror, covered=cov)
        fits[d] = (s, dx, dy, c, slot, mirror)
    if kind in al.HEAD_ONLY and len(fits) >= 3:
        # head + shoulders sheets: in the back views the hair hides the whole head placeholder, only the shoulder blob (which ChatGPT
        # redraws freely) is left, and the fit can lock onto it (29/11: M06 "up" moved 97 px). ChatGPT draws one sheet at one scale and the
        # heads on one baseline: a fit far from the other dirs' median takes the median.
        ms_, mdx_, mdy_ = (float(np.median([f[i] for f in fits.values()])) for i in range(3))
        for d, f in list(fits.items()):
            if abs(f[2] - mdy_) > 25 or abs(f[0] - ms_) > 0.1:
                fits[d] = (ms_, mdx_ if d not in (0, 4) else 0.0, mdy_, -1.0, f[4], f[5])
                report.append({"dir": d, "fit_outlier_replaced_by_median": [round(v, 2) for v in f[:3]]})
    if blind and len(fits) >= 2:  # 29/11 F04 Long Waves "up": the hair hides the head, ChatGPT keeps one scale / baseline per sheet
        ms_, mdx_, mdy_ = (float(np.median([f[i] for f in fits.values()])) for i in range(3))
        for d, (slot, mirror) in blind.items():
            fits[d] = (ms_, mdx_ if d not in (0, 4) else 0.0, mdy_, -1.0, slot, mirror)
            report.append({"dir": d, "no_placeholder_took_median": [round(ms_, 3), round(mdy_, 2)]})
    for d in sorted(fits):
        s, dx, dy, c, slot, mirror = fits[d]
        e = entry.setdefault(str(d), {})
        e.update(auto_s=round(s, 4), auto_dx=round(dx, 2), auto_dy=round(dy, 2), fit_cost=round(c, 3))
        if "lock" in e:  # a fit judged wrong by eye: absolute s, dx, dy (then mdx / mdy / ms still apply)
            s, dx, dy = e["lock"]
        S = s * e.get("ms", 1.0)
        DX = dx + e.get("mdx", 0.0)
        DY = dy + e.get("mdy", 0.0)
        cell = al.place(art, owner, slot, kind, slots[slot], k, S, DX, DY, mirror, cw_, ch_, cax_, cay_, e.get("ex", 1.0), e.get("ey", 1.0))
        cell, dropped = pkey.drop_small(cell)
        if kind == "face":
            cell, nudge = keep_inside_head(cell, cells[d], anchors[d])
            e["inside_nudge"] = nudge
        rep = pkey.validate(cell, "%s/%d" % (name, d))
        rep.update(fit=(round(S, 3), round(DX, 1), round(DY, 1), round(c, 2)), dropped_crumbs=dropped)
        report.append(rep)
        out[d] = cell
    al.save_alignment(alignment, align_path)
    if log is not None:
        log.extend(report)
    return out, report


def load_raw(raw_png):
    """RGB array of a raw sheet. `raw_png` = a path, or (front_path, side_path): 29/11 v2 side redraws keep the APPROVED front column (both
    rows, canvas x < 512) of the v1 sheet and take the 3/4 + side columns from the redraw -- whole slots of two flat-key sheets, nothing cut
    out of a figure."""
    if isinstance(raw_png, (tuple, list)) and len(raw_png) == 3:  # (base, redraw, (x0, y0, x1, y1)): one slot redrawn (hair 0 3/4, 29/11 v2)
        base, redo = load_raw(raw_png[0]), load_raw(raw_png[1])
        x0, y0, x1, y1 = raw_png[2]
        base[y0:y1, x0:x1] = redo[y0:y1, x0:x1]
        return base
    if isinstance(raw_png, (tuple, list)):
        front, side = (load_raw(p) for p in raw_png)
        out = side.copy()
        out[:, :refs.CANVAS[0] // 3] = front[:, :refs.CANVAS[0] // 3]
        return out
    rgb = np.array(Image.open(raw_png).convert("RGB"))
    if rgb.shape[1] != refs.CANVAS[0] or rgb.shape[0] != refs.CANVAS[1]:
        rgb = np.array(Image.fromarray(rgb).resize(refs.CANVAS, Image.LANCZOS))
    return rgb


def keep_inside_head(cell, body, anchor, max_px=14):
    """A side-view mouth / eye a few px past the face profile (ChatGPT's half mouth is centred differently from the approved one) -> slid
    horizontally towards the head centre until >= 95 % of it sits on the master face's SKIN (body pixels of skin colour: a validator, the
    body is never changed), at most max_px. Returns (cell, px moved)."""
    H, W = cell.shape[:2]
    x0, y0 = int(round(anchor[0] - hairmod.HAX)), int(round(anchor[1] - hairmod.HAY))
    sk = np.zeros((H, W), bool)
    bh, bw = body.shape[:2]
    sx0, sy0, sx1, sy1 = max(0, x0), max(0, y0), min(bw, x0 + W), min(bh, y0 + H)
    b = body[sy0:sy1, sx0:sx1].astype(int)
    r, g, bl, a = b[..., 0], b[..., 1], b[..., 2], b[..., 3]
    sk[sy0 - y0:sy1 - y0, sx0 - x0:sx1 - x0] = (a > 200) & (r > 190) & (g > 0.68 * r) & (g < 0.92 * r) & (bl > 0.5 * r) & (bl < 0.86 * r)  # peach skin, not the pale hood
    from scipy import ndimage
    sk = ndimage.binary_closing(sk, iterations=2)  # blush / highlight specks inside the face stay "skin"
    feat = cell[..., 3] > 60
    n = feat.sum()
    if not n or (feat & ~sk).sum() <= 0.05 * n:
        return cell, 0
    xs = np.where(feat.any(0))[0]
    step = -1 if xs.mean() > hairmod.HAX else 1
    for k in range(1, max_px + 1):
        if (np.roll(feat, step * k, axis=1) & ~sk).sum() <= 0.05 * n:
            return np.roll(cell, step * k, axis=1), step * k
    return cell, 0


LANDMARKS = os.path.join(refs.PD, "face-landmarks.json")


def iris_centres(art, owner, slot, slot_c, mirror):
    """Canvas centres (x, y) of the irises (Sapphire Blue blobs) of a FaceEyes figure, left to right after mirroring."""
    import trickster_modular_face_eyes as eyes
    from scipy import ndimage
    sel = (owner == slot) & (art[..., 3] > 128)
    m = sel & eyes.BLUE_IRIS(art[..., :3])
    if m.sum() < 80:  # ChatGPT sometimes keeps the design's red iris (Mischievous): the importer takes either
        m = sel & eyes.RED_IRIS(art[..., :3])
    m = ndimage.binary_closing(m, iterations=2)
    lab, n = ndimage.label(m)
    if not n:
        return []
    sizes = ndimage.sum(m, lab, range(1, n + 1))
    keep = [i + 1 for i in np.argsort(sizes)[::-1][:2] if sizes[i] >= 0.25 * sizes.max() and sizes[i] > 40]
    pts = []
    for i in keep:
        y, x = ndimage.center_of_mass(m, lab, i)
        pts.append((2 * slot_c[0] - x if mirror else x, y))
    return sorted(pts)


def redraw_front_transform(raw_png, kind, row, k, slots):
    """(front, side) pair only -> (s, dx, dy) that puts the REDRAW's own front on the approved face 0 landmarks. The 3/4 + side heads of the
    redraw take this scale s (so they keep their size relative to the redraw's front) and are pinned by the NEAR eye (3/4) / the eye (side) /
    the mouth centre on the approved face 0 landmarks. 29/11 v2: fitting the mean of both 3/4 irises onto the approved face's (+ a scale from
    the 3/4 iris distance) undid ChatGPT's construction: a 3/4 drawn with the far eye inside the cheek was pushed back onto the approved
    far-eye-on-the-edge spot and shrunk."""
    if kind != "face" or not isinstance(raw_png, (tuple, list)):
        return None
    rgb2 = load_raw(raw_png[1])
    a2, c2, g2, _ = pkey.key_layers(rgb2)
    from scipy import ndimage
    mbg = (a2 == 0) & (pkey.key_distance(rgb2, pkey.MAGENTA) <= pkey.key_distance(rgb2, pkey.GREEN))
    lab, n = ndimage.label(a2 > 0, structure=np.ones((3, 3)))
    if n:  # the same seam crumbs import_sheet drops (art hugging the magenta)
        fm = np.asarray(ndimage.mean(ndimage.binary_dilation(mbg, iterations=1), lab, range(1, n + 1)))
        a2 = np.where(np.isin(lab, np.where(fm > 0.3)[0] + 1), 0, a2)
    art2 = pkey.to_rgba(a2, c2)
    own2 = al.figures((a2 > 0) | g2, kind)
    lf = landmark_fit(art2, own2, 0, row, k, slots)
    return None if lf is None else lf[:3]


def landmark_fit(art, owner, d, row, k, slots, s_fixed=None, near_only=False):
    """(s, dx, dy, residual) placing a face figure so its iris centres (row 0) / mouth centre (row 1) land on the approved face 0's
    (face-landmarks.json). Scale = iris distance ratio (down / down-right; the 1-eye side views take their mean); the mouth uses its dir's eye
    scale. dx, dy in the crop frame of trickster_paperdoll_align (crop = (P - slot) / k * s + crop_centre + d)."""
    import json
    with open(LANDMARKS, encoding="utf-8") as fh:
        lm = json.load(fh)["dirs"]
    x0, y0, x1, y1 = refs.CROP["face"]
    cw, ch = x1 - x0, y1 - y0
    src = LEFT["face"].get(d, d)
    mirror = d in LEFT["face"]

    def eye_scale(dd):
        sr = LEFT["face"].get(dd, dd)
        sl = DRAWN["face"].index(sr)
        pts = iris_centres(art, owner, sl, slots[sl], dd in LEFT["face"])
        ref = lm[str(dd)]["eyes"]
        if len(pts) == 2 and len(ref) == 2:
            return np.hypot(ref[1][0] - ref[0][0], ref[1][1] - ref[0][1]) / (np.hypot(pts[1][0] - pts[0][0], pts[1][1] - pts[0][1]) / k)
        return None

    # 29/11 v2: ONE scale per sheet = the front's iris-distance scale. ChatGPT draws all heads of a sheet at the same scale; a per-dir scale
    # from the 3/4 iris distance shrank the 3/4 / side features whenever ChatGPT drew a less-turned 3/4 (wider eye spacing than the approved
    # face 0's 41 px) -> small, squeezed eyes that no longer matched the front. Fallback: the dir's own scale, then the 3/4 one.
    s = s_fixed if s_fixed is not None else eye_scale(0)
    if s is None:
        s = eye_scale(d)
    if s is None:
        both = [v for v in (eye_scale(1 if d < 5 else 7),) if v is not None]
        if not both:
            return None
        s = float(np.mean(both))
    slot = DRAWN["face"].index(src) + row * len(DRAWN["face"])
    sc = slots[slot]
    ref = lm[str(d)]
    if row == 0:
        pts = iris_centres(art, owner, slot, sc, mirror)
        tgt = ref["eyes"]
        if near_only and len(pts) == 2 and len(tgt) == 2:  # 3/4 redraw: only the NEAR eye (away from the facing side) is pinned
            i = -1 if mirror else 0
            pts, tgt = [pts[i]], [tgt[i]]
        if len(pts) != len(tgt):
            if len(pts) == 2 and len(tgt) == 1:
                pts = [pts[-1] if not mirror else pts[0]]
            else:
                return None
    else:
        from scipy import ndimage
        m = (owner == slot) & (art[..., 3] > 100)
        if not m.any():
            return None
        y, x = ndimage.center_of_mass(m)
        pts = [(2 * sc[0] - x if mirror else x, y)]
        tgt = [ref["mouth"]]
    # cell = crop + (x0 + HAX, y0 + HAY)
    px = np.mean([p[0] for p in pts]); py = np.mean([p[1] for p in pts])
    tx = np.mean([t[0] for t in tgt]) - hairmod.HAX - x0; ty = np.mean([t[1] for t in tgt]) - hairmod.HAY - y0
    dx = tx - ((px - sc[0]) / k * s + cw / 2.0)
    dy = ty - ((py - sc[1]) / k * s + ch / 2.0)
    res = 0.0
    if len(pts) == 2:  # how far the two eyes miss after the fit (tilt / spacing difference)
        res = float(np.mean([np.hypot((p[0] - sc[0]) / k * s + cw / 2.0 + dx - (t[0] - hairmod.HAX - x0),
                                      (p[1] - sc[1]) / k * s + ch / 2.0 + dy - (t[1] - hairmod.HAY - y0)) for p, t in zip(pts, tgt)]))
    return float(s), float(dx), float(dy), res


def grey_hair(cells_by_dir):
    """Neutral grey for the ramp shader, one lightness mapping for the whole style; returns 8 cells (empty where missing)."""
    ds = sorted(cells_by_dir)
    grey, _ = hairmod.to_grey([cells_by_dir[d] for d in ds])
    out = [np.zeros((hairmod.HCH, hairmod.HCW, 4), np.uint8) for _ in range(8)]
    for d, g in zip(ds, grey):
        out[d] = g
    return out
