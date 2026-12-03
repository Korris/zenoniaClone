"""Body of a baked class skin (Mechanic / Archer `trickster-baked`, 30/11/2026; Tools/build-class-baked-skins.py).

Source: ChatGPT drew the class outfit ON the Warrior weaponless bald template body (`ArtLibrary/classes/<class>/trickster-baked/body/`:
down.png, left4.png, right3.png, magenta key, same pose and bald head as the Warrior template). Each Dir8 figure is registered onto the
Warrior's bald body cell `Bd` (head top -> sole scale, head centre, as the Warrior did with its own template body), then the remaining
bald-head offset is measured (`head_offset`) and goes into body.json head x / y, so the shared Warrior head sits on THIS body's neck.
Split at the Warrior neck cut (the head strips are cut there): body = below the cut + the class's own collar above it (drawn under the
head); collar overlay = the collar px in front of the head's neck skin (drawn over the head), never over hair / face.
"""
import numpy as np
from scipy import ndimage

import baked_template_head as bth

BAND_UP = 60   # the collar / scarf / hood may rise this many rows above the cut
SEARCH = 14    # px searched for the bald head offset


def skin(cell):
    """Bald head skin + ears (warm, light, moderately saturated) of a cell."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-3)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    return (cell[..., 3] > 128) & (r >= g) & (g >= b - 0.02) & (sat > 0.10) & (sat < 0.45) & (mx > 0.70)


def skin_wide(cell):
    """Any skin tone incl. the pink / salmon shading of the drawn bald skull (hue red-orange, val > 0.5)."""
    rgb = cell[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-3)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    d = np.maximum(mx - mn, 1e-3)
    hue = np.where(mx == r, ((g - b) / d) % 6, np.where(mx == g, (b - r) / d + 2, (r - g) / d + 4)) * 60
    return (cell[..., 3] > 20) & ((hue <= 36) | (hue >= 340)) & (sat > 0.06) & (sat < 0.72) & (mx > 0.5)


def fit(Bd, fig):
    """Class figure (cropped RGBA) -> cell registered on the Warrior bald body cell Bd."""
    return bth.register_head_feet(Bd, fig)


def fit_with_head(Wcell, fig, head, cut, search=(25, 20)):
    """Class figure drawn WITH the shared head (ChatGPT kept the in-game head, body-head/ sources; 30/11 v2) -> (cell, (dx, dy), error):
    the figure registered on the in-game Warrior cell Wcell by head top -> sole (one body size in every dir), then the shared head moved by
    (dx, dy) onto the DRAWN face (colour match of the head's face / jaw rows, cut-70 .. cut-4): ChatGPT redraws the head a little off, and
    the collar was drawn under ITS chin, so the shared head must sit on that chin."""
    cell = bth.register_head_feet(Wcell, fig)
    w = head[..., 3] > 200
    w[:max(0, cut - 70)] = False
    w[cut - 4:] = False
    ref = head[..., :3].astype(np.int32)
    ha = head[:cut - 20, :, 3] > 128
    best = None
    for dy in range(-search[0], search[0] + 1):
        for dx in range(-search[1], search[1] + 1):
            c = np.roll(np.roll(cell, -dy, 0), -dx, 1)
            m = w & (c[..., 3] > 200)
            if m.sum() < 0.6 * w.sum():
                continue
            e = np.abs(c[..., :3].astype(np.int32) - ref).sum(-1)[m].mean()
            # + silhouette of the whole head above the jaw (a drawn head turned a little more than the shared one: colour alone slides
            # the shared head sideways onto the drawn cheek, archer up-right 30/11)
            ca = c[:cut - 20, :, 3] > 128
            e += 300.0 * (ca ^ ha).sum() / float((ca | ha).sum() + 1)
            if best is None or e < best[0]:
                best = (e, dx, dy)
    return cell, (best[1], best[2]), best[0]


def head_mask(cell, cut):
    """The bald head: the skin blob above the cut (largest component) filled, grown 2 px for its outline."""
    s = skin(cell)
    s[cut + 1:] = False
    lab, n = ndimage.label(s)
    if n == 0:
        return s
    big = lab == (1 + int(np.argmax(ndimage.sum(s, lab, range(1, n + 1)))))
    return ndimage.binary_dilation(ndimage.binary_fill_holes(big), iterations=2)


def head_offset(cell, Bd, cut):
    """(dx, dy) moving the Warrior bald head onto this cell's bald head (alpha IoU above the cut), and the IoU."""
    # skull top + skull centre of the upper half (a scarf / hood covering the jaw makes the drawn head look smaller: an IoU search then
    # slides the Warrior head off the skull, 30/11)
    def skull(m):
        ys = np.where(m.any(1))[0]
        top = ys.min()
        half = m[top:top + max(4, (cut - top) // 2)]
        xs = np.where(half.any(0))[0]
        return top, (xs.min() + xs.max()) / 2.0
    a = head_mask(cell, cut)
    b = head_mask(Bd, cut)
    ta, ca = skull(a)
    tb, cb = skull(b)
    dx, dy = int(round(ca - cb)), int(ta - tb)
    dx, dy = max(-SEARCH, min(SEARCH, dx)), max(-SEARCH, min(SEARCH, dy))
    m = np.roll(np.roll(b, dy, 0), dx, 1)
    return dx, dy, (m & a).sum() / float((m | a).sum() + 1)


def collar(cell, cut, head_alpha=None):
    """Clothing px above the cut connected to the clothing below it (hood, collar, scarf, quiver top), never the bald head or its outline."""
    a = cell[..., 3] > 20
    head = head_mask(cell, cut)
    sk = skin_wide(cell)
    sk[cut + 1:] = False
    lab, n = ndimage.label(sk)
    if n:
        # skin blobs near the skull (ears, shaded skull parts), not warm cloth further away
        near = ndimage.binary_dilation(head, iterations=25)
        keep = [i + 1 for i in range(n) if (near & (lab == i + 1)).any()]
        sk = np.isin(lab, keep)
    # every skin px above the cut (skull, ears, neck) and the dark outline around it is head: the shared head replaces it
    rgb = cell[..., :3].astype(np.float32) / 255.0
    dark = rgb.max(-1) < 0.42
    # grey hair of a head drawn into the source (body-head/): neutral grey, not the white shirt / trim (brighter)
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-3)
    # (not the dark outline of a coloured collar / scarf: grey px within 2 px of saturated cloth stay)
    coloured = ndimage.binary_dilation(a & (sat > 0.3) & (mx > 0.4) & ~sk, iterations=2)  # dark brown outlines are saturated too: not cloth
    grey = (sat < 0.12) & (mx < 0.88) & (mx > 0.18) & ~coloured
    if head_alpha is not None:
        # source drawn WITH the shared head (body-head/): the drawn head lies on the shared head (+ a ring of a few px where ChatGPT drew
        # it a little bigger); only skin / grey hair / their outline in that zone is head, cloth there (scarf, hood edge) stays
        zone = ndimage.binary_dilation(head_alpha, iterations=8)
        drawn = sk | grey | (dark & ~coloured & ndimage.binary_dilation(sk | grey, iterations=3))
        cloth = a & ~(drawn & zone) & ~(head_alpha & ~coloured & ~(sat > 0.3))
    else:
        head |= grey
        head |= ndimage.binary_dilation(sk, iterations=2) | (dark & ndimage.binary_dilation(sk, iterations=5) & ~coloured)
        cloth = a & ~head
    band = np.zeros(a.shape, bool)
    band[max(0, cut - BAND_UP):] = True
    seed = cloth & band
    seed[:cut + 1] = False
    grown = ndimage.binary_propagation(seed, mask=cloth & band)
    grown[cut + 1:] = False
    return grown


def split(cell, cut, heads_alpha, heads_hair, with_head=False, front_view=True):
    """(body cell, collar overlay cell). heads_alpha / heads_hair: union over the shared heads (placed on this cell) of opaque / hair px.
    Overlay = collar px where no head is drawn above the cut (face / ears / hair stay on top) and away from hair; under the cut it covers
    the head's neck skin extension."""
    c = collar(cell, cut, heads_alpha if with_head else None)
    body = cell.copy()
    keep = np.zeros(c.shape, bool)
    keep[cut + 1:] = True
    keep |= c
    body[..., 3] = np.where(keep, body[..., 3], 0)
    above = np.zeros(c.shape, bool)
    above[:cut + 1] = True
    body = fill_gaps(body, heads_alpha, above)
    # overlay (drawn OVER the head): the body's cloth in the head's NECK zone (at / below the chin row = cut), so the shared head's neck
    # skin + its NECK_EXT strip never shows over a scarf / hood; never over nape hair (back views: hair hangs over the collar)
    # front views (no hair below the chin): every body px of the zone (cloth AND the drawn neck skin, cleaner than the head's neck strip);
    # back views: not over the nape hair
    neck = np.zeros(c.shape, bool)
    neck[cut + 1:cut + 40] = True
    if front_view:  # the shared chin sits a few px over the cut: the drawn scarf / hood edge right under it goes on top too
        sk_src = skin_wide(cell) & (cell[..., :3].max(-1) > 140)
        up = np.zeros(c.shape, bool)
        up[cut - 10:cut + 1] = True
        neck |= up & ~sk_src & ~ndimage.binary_dilation(sk_src, iterations=1)
    src = cell if front_view else body  # front views: the drawn chin / neck of the source itself (clean, drawn on this head)
    front = (src[..., 3] > 20) & neck & ndimage.binary_dilation(heads_alpha, iterations=3)
    if not front_view:
        front &= ~ndimage.binary_dilation(ndimage.binary_opening(heads_hair, iterations=3), iterations=1)  # thin neck strip lines are not hair
        # back views: the shared head's thin neck-skin sliver (a few px wide, above and below the cut) shows through the hood: body on top
        nonhair = heads_alpha & ~heads_hair
        sliver = nonhair & ~ndimage.binary_opening(nonhair, iterations=4)
        zone = np.zeros(c.shape, bool)
        zone[max(0, cut - 40):cut + 40] = True
        front |= (body[..., 3] > 20) & ndimage.binary_dilation(sliver & zone, iterations=1)
    ov = src.copy()
    ov[..., 3] = np.where(front, ov[..., 3], 0)
    return body, ov


def fill_gaps(body, heads_alpha, above):
    """Pockets left between the collar and the shared head once the drawn head's px are dropped (the drawn nape hair lay over the hood
    a little lower than the shared head's, back views): px above the cut enclosed by body + head get the colour of the nearby collar
    (normalised Gaussian of the body px), opaque."""
    solid = (body[..., 3] > 128) | heads_alpha
    closed = ndimage.binary_fill_holes(ndimage.binary_closing(solid, iterations=3))
    gap = closed & ~solid & above
    if not gap.any():
        return body
    w = (body[..., 3] > 128).astype(np.float32)
    rgb = body[..., :3].astype(np.float32) * w[..., None]
    sw = ndimage.gaussian_filter(w, 3.0)
    fill = np.stack([ndimage.gaussian_filter(rgb[..., k], 3.0) for k in range(3)], -1) / np.maximum(sw[..., None], 1e-4)
    out = body.copy()
    ok = gap & (sw > 0.02)
    out[ok, :3] = np.clip(fill[ok], 0, 255).astype(np.uint8)
    out[ok, 3] = 255
    return out


def heads_alpha_or_neck(heads_alpha, cut):
    """Overlay px are needed only where a head is drawn (its neck skin below the cut) or right beside it above."""
    m = ndimage.binary_dilation(heads_alpha, iterations=3)
    return m
