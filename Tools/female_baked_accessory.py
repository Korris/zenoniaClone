"""Class hair accessory layer of the female `trickster-baked` skins (01/12/2026; docs/sprite-rules.md item 9: an accessory is its OWN asset
drawn on a flat key over the flat #00FF00 silhouette of the head, never cut out of a finished sprite).

ref:  the class's own shared head (+ its HairBack) of each Dir8 dir as a flat #00FF00 silhouette, 4 x 2 cells of 384 x 512 on #FF00FF
      (1536 x 1024, the ChatGPT landscape size), CROP / SCALE below.
cut:  ChatGPT paints ONLY the accessory (ribbon, clip, flower) where it sits on the approved drawing, visible parts only, over the green
      silhouettes; per cell the green that is left + the accessory give the silhouette back, it is matched to the reference silhouette
      (scale + offset), and the accessory px (not magenta, not green) go to the game cell. Out: Sprites/classes/<cls>/body/trickster-baked/
      acc.png (8 cells in a row, not dyed), referenced by every hair entry of the class (accSheet).
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RES = os.path.join(ROOT, "Assets/Resources")
CROP = (20, 340, 43, 363)  # y0, y1, x0, x1 of the 406 x 510 cell (head + upper back hair)
GRID_W, GRID_H = 384, 512
SCALE = min(GRID_W / float(CROP[3] - CROP[2]), GRID_H / float(CROP[1] - CROP[0])) * 0.95


def _strip_cell(a, d, cw=406, ch=510):
    return a[:, d * cw:(d + 1) * cw]


def silhouettes(style):
    """8 bool silhouettes (cell size) of shared female head `style` + its HairBack."""
    hd = os.path.join(RES, "Sprites/heroes/heads/female-v1")
    h = np.array(Image.open(os.path.join(hd, "head-%d.png" % style)).convert("RGBA"))
    b = np.array(Image.open(os.path.join(hd, "back-%d.png" % style)).convert("RGBA"))
    return [(_strip_cell(h, d)[..., 3] > 100) | (_strip_cell(b, d)[..., 3] > 100) for d in range(8)]


def cell_origin(d):
    """Top-left px of dir d's reference cell in the 1536 x 1024 sheet (row 0: dirs 0-3, row 1: dirs 4-7)."""
    return (d % 4) * GRID_W, (d // 4) * GRID_H


def to_sheet(m):
    """Cell-size bool -> (sheet-cell bool 384 x 512, paste offset)."""
    y0, y1, x0, x1 = CROP
    c = m[y0:y1, x0:x1].astype(np.uint8) * 255
    im = Image.fromarray(c).resize((int(round(c.shape[1] * SCALE)), int(round(c.shape[0] * SCALE))), Image.NEAREST)
    out = np.zeros((GRID_H, GRID_W), bool)
    ox, oy = (GRID_W - im.width) // 2, (GRID_H - im.height) // 2
    a = np.array(im) > 128
    out[oy:oy + a.shape[0], ox:ox + a.shape[1]] = a
    return out, (ox, oy)


def face_masks(style):
    """8 bool masks of the face / skin (head px that are not hair: mask R < 128) of shared female head `style`."""
    hd = os.path.join(RES, "Sprites/heroes/heads/female-v1")
    h = np.array(Image.open(os.path.join(hd, "head-%d.png" % style)).convert("RGBA"))
    m = np.array(Image.open(os.path.join(hd, "head-%d-mask.png" % style)).convert("RGBA"))
    return [(_strip_cell(h, d)[..., 3] > 100) & (_strip_cell(m, d)[..., 0] < 128) for d in range(8)]


def make_ref(style, out_png):
    """Flat silhouettes: hair #00FF00, face / skin #00FFFF (so ChatGPT sees where the face is and never paints over it), on #FF00FF."""
    sheet = np.zeros((1024, 1536, 3), np.uint8)
    sheet[:] = (255, 0, 255)
    faces = face_masks(style)
    for d, m in enumerate(silhouettes(style)):
        s, _ = to_sheet(m)
        f, _ = to_sheet(faces[d])
        x, y = cell_origin(d)
        reg = sheet[y:y + GRID_H, x:x + GRID_W]
        reg[s] = (0, 255, 0)
        reg[f] = (0, 255, 255)
    Image.fromarray(sheet).save(out_png)
    return out_png


def make_ref_heads(style, out_png):
    """Same layout with the real grey heads (+ HairBack): tells ChatGPT which way each silhouette faces."""
    hd = os.path.join(RES, "Sprites/heroes/heads/female-v1")
    h = np.array(Image.open(os.path.join(hd, "head-%d.png" % style)).convert("RGBA"))
    b = np.array(Image.open(os.path.join(hd, "back-%d.png" % style)).convert("RGBA"))
    sheet = Image.new("RGBA", (1536, 1024), (255, 0, 255, 255))
    y0, y1, x0, x1 = CROP
    for d in range(8):
        c = Image.new("RGBA", (406, 510))
        c.alpha_composite(Image.fromarray(_strip_cell(b, d)))
        c.alpha_composite(Image.fromarray(_strip_cell(h, d)))
        c = c.crop((x0, y0, x1, y1))
        c = c.resize((int(round(c.width * SCALE)), int(round(c.height * SCALE))), Image.LANCZOS)
        x, y = cell_origin(d)
        sheet.alpha_composite(c, (x + (GRID_W - c.width) // 2, y + (GRID_H - c.height) // 2))
    sheet.convert("RGB").save(out_png)
    return out_png


# accessories came out larger than in lineup 2 (ChatGPT review 01/12: Wizard bows -30-35 %, Assassin bow -20-25 %): each piece shrinks
# about the point where it touches the head
ACC_SCALE = {0: 0.68, 1: 0.78, 2: 0.85}


def shrink_pieces(cell, head, k):
    if k >= 0.999:
        return cell
    a = cell[..., 3] > 0
    lab, n = ndimage.label(a, np.ones((3, 3)))
    out = Image.new("RGBA", (cell.shape[1], cell.shape[0]))
    hd = ndimage.binary_dilation(head, iterations=4)
    for i in range(1, n + 1):
        comp = lab == i
        on = comp & hd
        ys, xs = np.nonzero(on if on.sum() > 10 else comp)
        cy, cx = ys.mean(), xs.mean()
        rows, cols = np.where(comp.any(1))[0], np.where(comp.any(0))[0]
        y0, y1, x0, x1 = rows[0], rows[-1], cols[0], cols[-1]
        piece = cell[y0:y1 + 1, x0:x1 + 1].copy()
        piece[~comp[y0:y1 + 1, x0:x1 + 1]] = 0
        im = Image.fromarray(piece).resize((max(1, round(piece.shape[1] * k)), max(1, round(piece.shape[0] * k))), Image.LANCZOS)
        layer = Image.new("RGBA", out.size)
        layer.paste(im, (int(round(cx + (x0 - cx) * k)), int(round(cy + (y0 - cy) * k))))
        out.alpha_composite(layer)
    return np.array(out)


def cut(style, drawn_png):
    """ChatGPT sheet -> 8 accessory cells (406 x 510 RGBA)."""
    img = np.array(Image.open(drawn_png).convert("RGB")).astype(np.int32)
    if img.shape[:2] != (1024, 1536):
        img = np.array(Image.open(drawn_png).convert("RGB").resize((1536, 1024), Image.LANCZOS)).astype(np.int32)
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    magenta = (r > 170) & (b > 170) & (g < 110)
    green = (g > 170) & (r < 120) & ((b < 120) | (b > 170))  # hair #00FF00 or face #00FFFF
    sil = silhouettes(style)
    hd = os.path.join(RES, "Sprites/heroes/heads/female-v1")
    hs_ = np.array(Image.open(os.path.join(hd, "head-%d.png" % style)).convert("RGBA"))
    heads = [_strip_cell(hs_, d)[..., 3] > 100 for d in range(8)]
    out = []
    for d in range(8):
        x, y = cell_origin(d)
        sl = (slice(y, y + GRID_H), slice(x, x + GRID_W))
        mg, gr = magenta[sl], green[sl]
        raw = ~mg & ~gr
        # ChatGPT may outline the green silhouettes with thin dark lines: an opening keeps only the solid accessory blobs, which then
        # grow back 3 px into the non-key px (their own outline)
        acc = ndimage.binary_opening(raw, iterations=3)
        lab, n = ndimage.label(acc)
        if n:
            sizes = ndimage.sum(acc, lab, range(1, n + 1))
            acc = np.isin(lab, np.where(sizes >= 150)[0] + 1)
        acc = ndimage.binary_dilation(acc, iterations=3) & raw
        drawn_sil = gr | acc
        ref, _ = to_sheet(sil[d])
        # match the drawn silhouette (green + accessory) to the reference: scale 0.9-1.1, offset +-24 px (sheet px)
        best = None
        ys, xs = np.nonzero(ref)
        cy, cx = ys.mean(), xs.mean()
        for s_ in np.arange(0.90, 1.101, 0.02):
            for dy in range(-24, 25, 2):
                for dx in range(-24, 25, 2):
                    yy = np.round((ys - cy) * s_ + cy + dy).astype(int)
                    xx = np.round((xs - cx) * s_ + cx + dx).astype(int)
                    ok = (yy >= 0) & (yy < GRID_H) & (xx >= 0) & (xx < GRID_W)
                    hit = gr[yy[ok], xx[ok]].sum() + acc[yy[ok], xx[ok]].sum()
                    e = -hit + 0.5 * (drawn_sil.sum() - hit)
                    if best is None or e < best[0]:
                        best = (e, s_, dy, dx)
        _, s_, dy, dx = best
        # accessory px of the sheet cell -> reference sheet coords -> game cell coords
        cell = np.zeros((510, 406, 4), np.uint8)
        ay, ax = np.nonzero(acc)
        ry = (ay - cy - dy) / s_ + cy
        rx = (ax - cx - dx) / s_ + cx
        _, (ox, oy) = to_sheet(sil[d])
        gy = np.round((ry - oy) / SCALE + CROP[0]).astype(int)
        gx = np.round((rx - ox) / SCALE + CROP[2]).astype(int)
        ok = (gy >= 0) & (gy < 510) & (gx >= 0) & (gx < 406)
        src = img[sl][ay[ok], ax[ok]]
        # SCALE > 1: several sheet px fall on one cell px; average them (box downsample)
        acc_sum = np.zeros((510, 406, 3), np.float64)
        cnt = np.zeros((510, 406), np.float64)
        np.add.at(acc_sum, (gy[ok], gx[ok]), src)
        np.add.at(cnt, (gy[ok], gx[ok]), 1)
        m = cnt > 0
        cell[m, :3] = (acc_sum[m] / cnt[m, None]).astype(np.uint8)
        cell[m, 3] = 255
        # soft edge where only part of the cell px was covered at the sheet scale
        cov = cnt / max(1.0, SCALE * SCALE)
        cell[..., 3] = np.where(m, np.clip(cov * 255 * 1.4, 0, 255), 0).astype(np.uint8)
        # drop pieces floating off the head: the far bow's tip peeking over a head ChatGPT drew a little bigger than the shared one
        # (thin bridges to the main bow cut by an opening first)
        a = cell[..., 3] > 0
        op = ndimage.binary_opening(a, iterations=2)
        lab, n = ndimage.label(op, np.ones((3, 3)))
        near = ndimage.binary_dilation(sil[d], iterations=3)
        top = np.where(sil[d].any(1))[0].min()
        drop = np.zeros(a.shape, bool)
        for i in range(1, n + 1):
            comp = lab == i
            floating = not (near & comp).any() and comp.sum() < 600
            above = np.where(comp.any(1))[0].max() < top + 25 and comp.sum() < 2500
            # a small clip / pin must sit ON the hair of the head (ChatGPT's silhouette offsets put the X clip beside the face, 01/12)
            off_head = comp.sum() < 2500 and (comp & heads[d]).sum() < 0.6 * comp.sum()
            if floating or above or off_head:
                drop |= comp
        if drop.any():
            keep = op & ~drop
            drop = ndimage.binary_dilation(drop, iterations=3) & a & ~ndimage.binary_dilation(keep, iterations=2)
            cell[drop] = 0
        out.append(shrink_pieces(cell, heads[d], ACC_SCALE.get(style, 1.0)))
    return out
