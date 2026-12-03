"""Archer V6.2: neck stub trimmed out of the shared male heads (01/12/2026, user: "the neck must ALWAYS sit inside the scarf").

Why: the shared male heads (Sprites/heroes/heads/male-v62, owned by Tools/build-male-v62-skins.py, NOT edited here) end in a drawn neck
stub (a short outlined skin cylinder under the jaw / nape). The Archer body edit has its scarf hole and its own neck HIGHER than where
the heads' stubs land, so the stub (skin + its dark outline) lay OVER the scarf front. A shared collar layer cannot fix it for all 4
styles: the union of 4 different stubs cut other styles' chins / hair tips flat and left outline seams (tried 01/12, see sprite-rules).
Fix: the Archer lists its OWN copies of the 4 heads (class.json hair[] sheet), each with its neck stub removed in every dir; the head
then ends at the jaw / hair and the body's scarf (drawn under the head) shows right below the chin. Hair is never cut, so hair still
falls over the scarf. The Archer collar layer is empty.

Stub detection (per head cell, normalised: neck point at (203, 257)):
  - the skin blob reaching lowest; its run tracked upward row by row from the bottom while the row stays as narrow as the stub
    (max width of its first 8 rows + 5) and centred on it => stops where it widens into the jaw / cheek / nape;
  - removed: the stub, its outline ring (4 px), its own thick outline / light rim inside its box (9 px), and any px under the stub's
    top row that is no longer joined to the head; NEVER hair (hair-mask > 100 connected to the hair above the stub, dilated 2 px);
  - where removed skin met kept skin with no drawn line (side views: jaw / cheek), the kept edge gets 2 px of the head's outline colour.
"""
import numpy as np
from scipy import ndimage


def stub_skin(h, skin_fn, tol=5):
    """(stub mask, top row) of the drawn neck stub of one head cell (RGBA uint8)."""
    a = h[..., 3] > 100
    sk = a & skin_fn(h)
    lab, n = ndimage.label(sk)
    best, kl = -1, 0
    for k in range(1, n + 1):
        cm = lab == k
        if cm.sum() < 25:
            continue
        yb = np.nonzero(cm.any(1))[0].max()
        if yb > best:
            best, kl = yb, k
    st = np.zeros(a.shape, bool)
    if not kl:
        return st, None
    comp = lab == kl
    yb = best

    def runs(y):
        xs = np.nonzero(comp[y])[0]
        if not len(xs):
            return []
        cut = np.nonzero(np.diff(xs) > 1)[0]
        return [(s[0], s[-1]) for s in np.split(xs, cut + 1)]
    r = max(runs(yb), key=lambda t: t[1] - t[0])
    seg, widths, top = {yb: r}, [], yb
    c0 = (r[0] + r[1]) / 2.0
    for y in range(yb - 1, -1, -1):
        cand = [t for t in runs(y) if t[0] <= r[1] + 1 and t[1] >= r[0] - 1]
        if not cand:
            break
        t = max(cand, key=lambda q: q[1] - q[0])
        w = t[1] - t[0] + 1
        if len(widths) >= 8:
            w0 = max(widths[:8])
            if w > w0 + tol or abs((t[0] + t[1]) / 2.0 - c0) > w0 / 2.0:
                break
        widths.append(w)
        seg[y], r, top = t, t, y
    for y, (x0, x1) in seg.items():
        st[y, x0:x1 + 1] = True
    return st, top


def trim_head(h, m, skin_fn, ring=4, band_pad=8, rim_px=9):
    """(trimmed head, removed mask): head cell h (RGBA) with its neck stub removed; m = its hair mask (R = hair weight)."""
    st, top = stub_skin(h, skin_fn)
    if top is None:
        return h.copy(), np.zeros(h.shape[:2], bool)
    a = h[..., 3] > 0
    xs = np.nonzero(st.any(0))[0]
    ys = np.nonzero(st.any(1))[0]
    band = np.zeros(st.shape, bool)
    band[top:, max(0, xs.min() - band_pad):xs.max() + band_pad + 1] = True
    rg = ndimage.binary_dilation(st, iterations=ring) & band
    # what stays: every head px joined (without the stub and its outline ring) to the head above the stub's top row
    lab, _ = ndimage.label((h[..., 3] > 60) & ~st & ~rg)
    kept = np.isin(lab, list(set(lab[:top].ravel()) - {0}))
    # the stub's own thick outline / light rim inside its box, even where it touches the jaw outline
    box = np.zeros(st.shape, bool)
    box[top:ys.max() + rim_px, max(0, xs.min() - rim_px):xs.max() + rim_px + 1] = True
    rim = box & ~skin_fn(h) & ndimage.binary_dilation(st, iterations=rim_px)
    cut = (st | rg | rim | (band & a & ~kept)) & a
    hl, _ = ndimage.label((m[..., 0] > 100) & a)
    hair = np.isin(hl, list(set(hl[:top].ravel()) - {0}))
    cut &= ~ndimage.binary_dilation(hair, iterations=2)  # hair (+ its outline) falling over the neck / scarf stays
    out = h.copy()
    out[cut] = 0
    # leftovers under the stub's top row no longer joined to the head (outline / highlight specks)
    ol, _ = ndimage.label(out[..., 3] > 0)
    loose = (out[..., 3] > 0) & ~np.isin(ol, list(set(ol[:top].ravel()) - {0})) & band
    out[loose] = 0
    cut |= loose
    # kept skin right above a removed SKIN px (skin-to-skin join, no drawn line) gets the outline colour, 2 px
    sk0 = (h[..., 3] > 60) & skin_fn(h)
    keep_sk = (out[..., 3] > 60) & skin_fn(out)
    e1 = np.zeros_like(cut)
    e1[:-1] = (cut & sk0)[1:]
    e1 &= keep_sk
    e2 = np.zeros_like(e1)
    e2[:-1] = e1[1:]
    e2 &= keep_sk
    dark = (h[..., 3] > 200) & (h[..., :3].astype(int).max(-1) < 90)
    col = np.median(h[dark][:, :3], 0).astype(np.uint8) if dark.sum() > 20 else np.array([45, 25, 35], np.uint8)
    for e in (e1, e2):
        out[e, :3] = col
        out[e, 3] = 255
    return out, cut


def trimmed_styles(styles, skin_fn):
    """{style: {dir: (trimmed head, mask)}} for every style / dir of the shared set (masks unchanged)."""
    return {si: {d: (trim_head(h, m, skin_fn)[0], m) for d, (h, m) in dd.items()} for si, dd in styles.items()}
