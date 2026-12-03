"""Hairstyles for a fully drawn sprite (Warrior test skin "trickster-baked", 29/11): swap only the hair region, keep one shared body + face.

Every hairstyle is the SAME approved frame edited by ChatGPT ("only change the hair", Recolor Standard V2: grey hair). Per direction:
  1. register(): the style-s figure is scaled / shifted onto the style-0 cell by matching the body below the head (ChatGPT edits keep
     the body, but redraw the image at another size), so its face / collar land on the same pixels;
  2. the swap region R = hair of ANY style (mask weight > 0), grown HEAD_GROW px: the body sheet loses R, each head sheet keeps only R.
     Body + head 0 rebuild the style-0 frame exactly (the pixels are partitioned); a shorter style shows the background where the old hair
     was, a longer one covers more. The face stays the body's own pixels, identical for every style;
  3. heads are hair-layer strips (8 cells, same size as the body cell) on a head anchor at the same point in every direction, so the
     game draws them exactly over the body (HeroLayeredView.PlaceOnHead, k = w / refW = 1); each strip has its own mask (R = hair weight).
"""
import numpy as np
from PIL import Image
from scipy import ndimage

HEAD_GROW = 3        # px the swap region extends past the union of the hair masks (soft edges, small registration error)
CHIN_K = 2.0         # the neck cut is at least this many iris heights below the eyes
COLLAR_SPAN = 0.25   # red share of the figure width that marks the collar row
COLLAR_DOWN = 3      # cut this many px below the collar's top edge (the seam sits inside the collar)
HEAD_OVERLAP = 3     # px a head sprite overlaps the body past the cut (no filtered seam line)
SEAM_RING = 4        # px band inside the swap region compared with the body's own pixels
SEAM_SHIFT = 6       # max px an extra style's head piece is moved to fit the seam
SPECK_PX = 300       # body pieces smaller than this, detached from the body, are dropped
BODY_FRAC = 0.55     # registration compares the lowest 55 % of the figure (body, legs, sword, shield: unchanged by a hair edit)


def _bbox(a):
    ys, xs = np.where(a)
    return ys.min(), ys.max() + 1, xs.min(), xs.max() + 1


def _resize(fig, s):
    return np.array(Image.fromarray(fig, "RGBA").resize((max(1, round(fig.shape[1] * s)), max(1, round(fig.shape[0] * s))), Image.LANCZOS))


def _paste(shape, fig, x, y):
    """fig RGBA pasted with its top-left at (x, y) into an empty array of `shape` (clipped)."""
    out = np.zeros(shape, np.uint8)
    h, w = fig.shape[:2]
    x0, y0, x1, y1 = max(0, x), max(0, y), min(shape[1], x + w), min(shape[0], y + h)
    if x1 > x0 and y1 > y0:
        out[y0:y1, x0:x1] = fig[y0 - y:y1 - y, x0 - x:x1 - x]
    return out


def register(cell0, fig):
    """fig (cropped RGBA figure of another hairstyle) -> RGBA array of cell0's shape with fig scaled / shifted onto cell0's body.
    Coarse: alpha overlap (IoU) of the body band over scales 0.80-1.25 with the soles on cell0's feet line; fine: colour error +-2 px."""
    a0 = cell0[..., 3] > 128
    y0, y1, x0, x1 = _bbox(a0)
    band = int((y1 - y0) * BODY_FRAC)
    ref = cell0[y1 - band:y1]
    ref_a = ref[..., 3] > 128
    fy0, fy1, fx0, fx1 = _bbox(fig[..., 3] > 128)
    fig = fig[fy0:fy1, fx0:fx1]
    base = (y1 - y0) / float(fig.shape[0])  # same height: the hair edit changes the top a little, the scale search covers it
    coarse = []
    for s in np.arange(0.80, 1.251, 0.01) * base:
        f = _resize(fig, s)
        for dx in range(-24, 25, 3):
            cx = int(round((x0 + x1) / 2.0 - f.shape[1] / 2.0)) + dx
            cell = _paste(cell0.shape, f, cx, y1 - f.shape[0])
            ca = cell[y1 - band:y1, :, 3] > 128
            iou = (ca & ref_a).sum() / float((ca | ref_a).sum() + 1)
            coarse.append((iou, s, cx))
    coarse.sort(reverse=True)
    best = None
    for _, s0, cx0 in coarse[:3]:
        for s in (s0 - 0.006, s0 - 0.003, s0, s0 + 0.003, s0 + 0.006):
            f = _resize(fig, s)
            for dy in range(-2, 3):
                for dx in range(-3, 4):
                    cell = _paste(cell0.shape, f, cx0 + dx, y1 - f.shape[0] + dy)
                    c = cell[y1 - band:y1].astype(np.float32)
                    r = ref.astype(np.float32)
                    err = (np.abs(c - r) * (r[..., 3:4] + c[..., 3:4]) / 510.0).mean()
                    if best is None or err < best[0]:
                        best = (err, cell)
    return best[1]


def collar_row(cell):
    """Neck cut row, never above the chin: the skin scan below can stop at an eye white / ear in 3/4 views (the face then stayed in the
    body sheet and a face plate could not replace it, 29/11), so the cut is at least CHIN_K iris heights below the irises."""
    y = _collar_row(cell)
    rgb = cell[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    hue = np.degrees(np.arctan2(np.sqrt(3) * (rgb[..., 1] - rgb[..., 2]), 2 * rgb[..., 0] - rgb[..., 1] - rgb[..., 2])) % 360
    iris = (cell[..., 3] > 128) & (hue >= 195) & (hue <= 255) & (sat > 0.35) & (mx > 0.25)
    a = cell[..., 3] > 128
    ys = np.where(a.any(1))[0]
    iris[ys.min() + int((ys.max() - ys.min()) * 0.45):] = False  # the eyes, not the blue sword gem / shield
    rows = np.where(iris.sum(1) >= 2)[0]
    if rows.size >= 3:
        y = max(y, int(rows.max() + CHIN_K * (rows.max() - rows.min() + 1)))
    return y


def _collar_row(cell):
    """First row below the eyes where the red hood / collar spans COLLAR_SPAN of the figure width: the head is cut there (seam on the collar)."""
    a = cell[..., 3] > 128
    rgb = cell[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    hue = np.degrees(np.arctan2(np.sqrt(3) * (rgb[..., 1] - rgb[..., 2]), 2 * rgb[..., 0] - rgb[..., 1] - rgb[..., 2])) % 360
    red = a & ((hue < 14) | (hue > 345)) & (sat > 0.5) & (mx > 0.45)
    ys = np.where(a.any(1))[0]
    top, h = ys.min(), ys.max() - ys.min() + 1
    # head centre = centre of the top 25 % (hair / head); walk down its central band: skin (face / nape) then the first rows that are not
    # skin any more = chin / neck bottom: the shirt collar or hood starts there (the hood's red sides beside the face do not count)
    xs = np.where(a[top:top + int(h * 0.25)].any(0))[0]
    cx = int((xs.min() + xs.max()) / 2)
    half = max(4, int((xs.max() - xs.min()) * 0.06))
    skin = a & (hue >= 10) & (hue <= 40) & (sat > 0.12) & (sat < 0.55) & (mx > 0.7)
    seen_skin = False
    for y in range(top + int(h * 0.15), top + int(h * 0.50)):
        share = skin[y, cx - half:cx + half + 1].mean()
        if share > 0.6:
            seen_skin = True
        elif seen_skin and share < 0.2 and not skin[y + 1:y + 3, cx - half:cx + half + 1].mean() > 0.4:
            return y + COLLAR_DOWN
    width = np.ptp(np.where(a.any(0))[0]) + 1
    for y in range(top + int(h * 0.25), top + int(h * 0.55)):
        if red[y].sum() > COLLAR_SPAN * width:
            return y + COLLAR_DOWN
    return top + int(h * 0.36)


def swap_sheets(grey0, mask0, others, cell_h, rows=8):
    """grey0 / mask0: style-0 sheet + mask (rows x cell_h, from baked_hair_dye.dye_grey_sheet); others: [(grey_s, mask_s)] registered the
    same way. The swap region of a cell = everything above the collar row + the hair of every style (grown HEAD_GROW px): each style's head
    strip keeps its own pixels there (its own face too: ChatGPT kept the face, so no ghosting), the body keeps the rest; stray specks
    detached from the body are dropped. Returns (body RGBA, [head strip RGBA per style], [head mask strip per style], swap region bool)."""
    hair = mask0[..., 0] > 0
    for _, ms in others:
        hair |= ms[..., 0] > 0
    region = np.zeros_like(hair)
    for r in range(rows):
        sl = slice(r * cell_h, (r + 1) * cell_h)
        reg = ndimage.binary_dilation(hair[sl], iterations=HEAD_GROW)
        reg[:collar_row(grey0[sl])] = True
        region[sl] = reg
    body = grey0.copy()
    body[..., 3] = np.where(region, 0, body[..., 3])
    for r in range(rows):  # specks of the style-0 hair outline left outside the region
        sl = slice(r * cell_h, (r + 1) * cell_h)
        lab, n = ndimage.label(body[sl][..., 3] > 0, np.ones((3, 3)))
        if n > 1:
            sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1))
            drop = np.isin(lab, np.where(sizes < SPECK_PX)[0] + 1)
            body[sl][..., 3][drop] = 0
    # seam fit (user 29/11: "2 lớp cổ chồng lên nhau"): the global registration matches the legs, but ChatGPT moved the head / neck of a
    # style a few px; shift each extra style's cell so its pixels just INSIDE the swap region match the body's just OUTSIDE it (ring along the
    # cut line and the hair patch edges), so its neck / collar continue the body's: one neck, no double edge. Style 0 is untouched.
    fitted = []
    for g, m in others:
        g2, m2 = g.copy(), m.copy()
        for r in range(rows):
            sl = slice(r * cell_h, (r + 1) * cell_h)
            reg = region[sl]
            inner = reg & ~ndimage.binary_erosion(reg, iterations=SEAM_RING)
            ref = grey0[sl].astype(np.float32)
            best = (None, 0, 0)
            for dy in range(-SEAM_SHIFT, SEAM_SHIFT + 1):
                for dx in range(-SEAM_SHIFT, SEAM_SHIFT + 1):
                    sh = np.roll(np.roll(g[sl], dy, 0), dx, 1).astype(np.float32)
                    w = inner & (ref[..., 3] > 128) & (sh[..., 3] > 128) & (m[sl][..., 0] == 0) & (mask0[sl][..., 0] == 0)
                    if w.sum() < 50:
                        continue
                    err = np.abs(sh[..., :3] - ref[..., :3]).sum(-1)[w].mean()
                    if best[0] is None or err < best[0]:
                        best = (err, dy, dx)
            _, dy, dx = best
            g2[sl] = np.roll(np.roll(g[sl], dy, 0), dx, 1)
            m2[sl] = np.roll(np.roll(m[sl], dy, 0), dx, 1)
        fitted.append((g2, m2))
    # overlap (user 29/11: "kiểu tóc 1 thì cũng có 1 đường cắt ngang cổ"): with an exact cut both sprites are half transparent on the cut row
    # once the GPU filters / scales them (breath), so a light line shows. Each head keeps HEAD_OVERLAP px more than the body lost: it covers the
    # body's cut edge with its own (seam-fitted, matching) pixels.
    head_region = np.zeros_like(region)
    for r in range(rows):
        sl = slice(r * cell_h, (r + 1) * cell_h)
        head_region[sl] = ndimage.binary_dilation(region[sl], iterations=HEAD_OVERLAP)
    heads, masks = [], []
    for g, m in [(grey0, mask0)] + fitted:
        h = g.copy()
        h[..., 3] = np.where(head_region, h[..., 3], 0)
        mm = m.copy()
        mm[..., 0] = np.where(head_region, mm[..., 0], 0)
        heads.append(to_strip(h, cell_h, rows))
        masks.append(to_strip(mm, cell_h, rows))
    swap_sheets.fitted = [(grey0, mask0)] + fitted  # full seam-fitted sheets per style (faces: Tools/baked_face_swap.py)
    swap_sheets.head_region = head_region
    return body, heads, masks, region


def to_strip(sheet, cell_h, rows=8):
    """Vertical sheet (one cell per row) -> horizontal strip (the hair-layer cells, HeroLayeredSet.Cell reads row 0)."""
    return np.concatenate([sheet[r * cell_h:(r + 1) * cell_h] for r in range(rows)], 1)
