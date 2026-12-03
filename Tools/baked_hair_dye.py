"""Hair colour for a sprite whose hair is PAINTED IN (Warrior test skin "trickster-baked", 29/11), without cutting the image.

The idle sheet stays one picture per direction. Only the hair pixels change:
  1. hair_mask(): hair pixels of one frame = warm hair colours (yellow fill, orange lines, warm-white highlights) grown from the top of the
     head, plus the dark outline touching them; skin (peach), eyes (blue + their lashes), red hood, gold sword / shield accents stay out
     (only components reaching the top of the head count, and nothing below HEAD_FRAC of the figure).
  2. The masked pixels are repainted in neutral grey, lightness histogram-matched to the grey modular wigs (Sprites/hair/male/*/front.png),
     so HeroRecolor's Ramp5 knots (line 0.12 / deep 0.28 / shadow 0.41 / base 0.65 / light 0.86) land on the same painted tones as on
     the other hair, and any palettes.json colour dyes it the same way.
  3. own_ramp(): the 5 tones of the ORIGINAL blond read back at those knots -> class.json "hairRamp", so the default (no dye) look is the drawing.
  4. A 1 px band around the mask keeps its painted colour with half weight (soft edge, no gold fringe on dyed hair).
Output: the greyed sheet + "<anim>-mask.png" (R = hair weight), which HeroLayeredSet.Mask / HeroLayeredView feed to HeroRecolor.
Mirror of the shader: hero_recolor_core.recolour (Ramp5 here in ramp5()).
"""
import glob
import os

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
HEAD_FRAC = 0.55   # hair never reaches below this share of the figure height (hood, shield star, sword hilt are lower)
ENCLOSED = 0.60   # share of a red / orange stroke's edge that must touch hair
NAPE_BAND = 0.80  # back views: nape locks are grown only inside this central share of the hair width
EYE_GAP = 28      # back diagonals: no nape growth closer than this to the visible eye (px, sheet scale)
LOCK_SAT = 0.44   # orange hair locks are more saturated than this; skin and its shadows stay under it
RED_GROW = 12     # px a red lock tip may extend from the hair mass
HOLE_PX = 40      # enclosed holes smaller than this inside the hair are hair
TOP_FRAC = 0.30    # a hair component must reach into the top 30 % of the figure
BACK_ROWS = (3, 4, 5)  # Dir8 rows up-right, up, up-left
KNOTS = [0.12, 0.28, 0.41, 0.65, 0.86]  # HeroRecolor.shader Ramp5: line, deep, shadow, base, light


def hsv(rgb):
    """rgb float 0..1 (..., 3) -> hue degrees, saturation, value."""
    mx, mn = rgb.max(-1), rgb.min(-1)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    hue = np.degrees(np.arctan2(np.sqrt(3) * (g - b), 2 * r - g - b)) % 360
    sat = np.where(mx > 1e-6, (mx - mn) / np.maximum(mx, 1e-6), 0)
    return hue, sat, mx


def hair_mask(cell, back=False):
    """Bool hair mask of one RGBA uint8 frame (one figure in the cell). back = a view from behind (up-right, up, up-left): the nape locks
    shade from yellow to pink like the ears, so they are grown from the hair mass inside its central band (ears sit at the sides)."""
    a = cell[..., 3] > 128
    if not a.any():
        return np.zeros(a.shape, bool)
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = hsv(rgb)
    ys = np.where(a.any(1))[0]
    top, h = ys.min(), ys.max() - ys.min() + 1
    region = np.zeros_like(a)
    region[top:top + int(h * HEAD_FRAC)] = True
    # yellow fill + warm-white highlights (hue above skin), orange shading / lines (more saturated than any skin)
    # (skin: hue 28-34, saturation ~0.30, value ~0.99; skin shadow / ear: more red, still under 0.52 saturation or hue < 10)
    fill = a & region & (((hue >= 36) & (hue <= 62) & (sat > 0.16) & (val > 0.50)) |
                         ((hue >= 31) & (hue < 36) & (sat > 0.40) & (val > 0.50)) |
                         ((hue >= 10) & (hue < 31) & (sat > 0.52) & (val > 0.38)))
    lab, n = ndimage.label(fill, np.ones((3, 3)))
    keep = np.zeros(n + 1, bool)
    reach = top + int(h * TOP_FRAC)
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is not None and sl[0].start <= reach and (lab[sl] == i).sum() >= 30:
            keep[i] = True
    core = keep[lab]
    # close pin holes between strands (highlight specks, thin lines)
    core = ndimage.binary_closing(core, np.ones((3, 3)), iterations=1) & a & region
    # red-orange shading strokes inside the hair (hue < 10, like the ear): taken only when the hair surrounds them
    # (taking the skin-like orange-pink 10-31 too grabbed the cheek next to the fringe in up-left: the nape locks are grown below instead)
    red = a & region & ~core & ((hue < 10) | (hue > 345)) & (sat > 0.45) & (val > 0.35)
    rl, rn = ndimage.label(red, np.ones((3, 3)))
    ring_core = ndimage.binary_dilation(core, iterations=1)
    for i, sl in enumerate(ndimage.find_objects(rl), 1):
        if sl is None:
            continue
        sl2 = tuple(slice(max(0, q.start - 2), q.stop + 2) for q in sl)
        comp = rl[sl2] == i
        edge = ndimage.binary_dilation(comp, iterations=1) & ~comp
        ok = a[sl2] & edge
        if ok.sum() and (ring_core[sl2] & ok).sum() / float(ok.sum()) >= ENCLOSED:
            core[sl2] |= comp
    # pale peach strands at the silhouette (painted in skin colours, down-left / side views): a peach patch ABOVE the eyes that touches the
    # outside of the figure is hair; forehead pockets between the bangs never touch the outside, cheeks / ears sit at or below the eyes
    eyes = a & (hue >= 185) & (hue <= 250) & (sat > 0.35) & (val > 0.5)
    eyes[top + int(h * 0.42):] = False
    if eyes.sum() > 15:
        eye_top = np.where(eyes.any(1))[0].min()
        outside = ~a
        peach = a & region & ~core & (hue >= 8) & (hue < 40) & (sat > 0.12) & (val > 0.6)
        pl, pn = ndimage.label(peach)  # 4-connected: thin dark lines split strands
        for i, sl in enumerate(ndimage.find_objects(pl), 1):
            if sl is None:
                continue
            sl2 = tuple(slice(max(0, q.start - 3), q.stop + 3) for q in sl)
            comp = pl[sl2] == i
            ys_c = np.where(comp.any(1))[0] + sl2[0].start
            if ys_c.mean() >= eye_top - 4 or comp.sum() < 12:
                continue
            ring = ndimage.binary_dilation(comp, iterations=3) & ~comp
            if (outside[sl2] & ring).sum() >= 3 and (ndimage.binary_dilation(core[sl2], iterations=1) & ring).sum() >= 3:
                core[sl2] |= comp
    if back:
        xs = np.where(core.any(0))[0]
        cx, half = (xs.min() + xs.max()) / 2.0, (xs.max() - xs.min()) * NAPE_BAND / 2.0
        band = np.zeros_like(a)
        band[:, int(cx - half):int(cx + half) + 1] = True
        eye = a & (hue >= 185) & (hue <= 250) & (sat > 0.35) & (val > 0.5)  # bright iris blue, not the dark navy outline
        eye[top + int(h * 0.42):] = False  # the eyes, not the purple-blue collar shadow
        if eye.sum() > 15:  # back diagonal: the cheek / ear / eye show on one side, grow only on the far side of the eye
            ex = np.where(eye.any(0))[0].mean()
            if ex > cx:
                band[:, int(ex - EYE_GAP):] = False
            else:
                band[:, :int(ex + EYE_GAP)] = False
        skin = (hue >= 22) & (hue <= 36) & (sat < 0.42) & (val > 0.85)
        warm = a & region & band & ((hue < 62) | (hue > 330)) & (sat > 0.2) & (val > 0.4) & ~skin
        core = ndimage.binary_propagation(core, mask=warm | core)
    # dark outline / line pixels touching the hair, but not the eyes: iris blue grown 4 px, and nothing bluish
    iris = a & (hue >= 185) & (hue <= 250) & (sat > 0.35)
    near_eye = ndimage.binary_dilation(iris, iterations=4)
    # orange locks by the ears / under the mass / at the nape (ChatGPT check 29/11: left orange on silver / charcoal): more saturated than
    # skin (<= 0.42) and not pink like the ear; grown from the hair so only locks connected to it
    lock = a & region & ((hue >= 15) & (hue < 40)) & (sat > LOCK_SAT) & (val > 0.55) & ~ndimage.binary_dilation(iris, iterations=6)
    core = ndimage.binary_propagation(core, mask=lock | core)
    # red lock tips by the ears / under the mass (hue 0-12 like the hood and the ear): grown at most RED_GROW px from the hair, only above
    # the hood (first row where red spans 20 % of the figure) and darker than the ear (value < 0.9)
    redish = a & ((hue < 12) | (hue > 345)) & (sat > 0.5)
    wide = np.where(redish.sum(1) > 0.2 * (np.ptp(np.where(a.any(0))[0]) + 1))[0]
    hood_top = wide[wide > top + int(h * 0.3)].min() if (wide > top + int(h * 0.3)).any() else top + int(h * HEAD_FRAC)
    redlock = redish & region & (val > 0.45) & (val < 0.9) & ~near_eye
    redlock[hood_top - 2:] = False
    core |= ndimage.binary_dilation(core, iterations=RED_GROW, mask=redlock | core)
    # red-brown line strokes along the strands and the fringe edge (saturated, mid-dark, warm), touching the hair
    line = a & region & ((hue < 31) | (hue > 340)) & (sat > 0.5) & (val > 0.25) & (val < 0.85) & ~near_eye
    core |= line & ndimage.binary_dilation(core, iterations=2)
    dark = a & region & (val < 0.55) & (rgb[..., 0] >= rgb[..., 2] - 0.02) & ~near_eye
    outline = dark & ndimage.binary_dilation(core, iterations=2)
    hair = core | outline
    # small enclosed holes inside the strands (peach / red specks between lines): hair; larger holes (forehead between the bangs) stay
    holes = ndimage.binary_fill_holes(hair) & ~hair & a & ~near_eye
    hl, hn = ndimage.label(holes)
    if hn:
        sizes = ndimage.sum(holes, hl, range(1, hn + 1))
        hair |= np.isin(hl, np.where(sizes < HOLE_PX)[0] + 1)
    return hair


def ramp5(l, tones):
    """HeroRecolor Ramp5: grey lightness (array) + 5 tones [line, deep, shadow, base, light] (rgb 0..1) -> rgb."""
    xs = [0.0] + KNOTS + [1.0]
    ks = [tones[0]] + list(tones) + [tones[4]]
    return np.stack([np.interp(l, xs, [k[i] for k in ks]) for i in range(3)], -1)


def wig_quantiles():
    """Lightness quantiles (0..100 %) of the grey modular wigs: the target distribution of the greyed hair."""
    ys = []
    for p in glob.glob(os.path.join(ROOT, "Assets/Resources/Sprites/hair/male/*/front.png")):
        im = np.array(Image.open(p).convert("RGBA")).astype(np.float32)
        ys.append((im[..., :3] @ np.array([0.299, 0.587, 0.114], np.float32))[im[..., 3] > 200] / 255.0)
    return np.percentile(np.concatenate(ys), np.linspace(0, 100, 101))


def luma(rgb):
    return rgb @ np.array([0.299, 0.587, 0.114], np.float32)


def dye_sheet(sheet, cell_h, rows):
    """sheet RGBA uint8 (rows x cell_h tall). Returns (greyed sheet, mask RGBA, own ramp hex "line..." order deep,shadow,base,light,line)."""
    rgb = sheet[..., :3].astype(np.float32) / 255.0
    mask = np.zeros(sheet.shape[:2], bool)
    for r in range(rows):
        mask[r * cell_h:(r + 1) * cell_h] = hair_mask(sheet[r * cell_h:(r + 1) * cell_h], back=r in BACK_ROWS)
    y = luma(rgb)
    src = np.sort(y[mask])
    # histogram match: the q-th lightness of the painted hair becomes the q-th lightness of the grey wigs
    qs = np.searchsorted(src, y[mask], side="left") / max(1, len(src) - 1) * 100.0
    grey = np.interp(qs, np.linspace(0, 100, 101), wig_quantiles())
    g = np.zeros_like(y)
    g[mask] = grey
    # own ramp: mean painted colour of the pixels whose grey lands near each knot
    tones = []
    for k in KNOTS:
        sel = mask & (np.abs(g - k) < 0.035)
        if sel.sum() < 20:
            sel = mask & (np.abs(g - k) < 0.08)
        tones.append(rgb[sel].mean(0))
    out = sheet.copy()
    out[..., :3] = np.where(mask[..., None], (np.repeat(g[..., None], 3, -1) * 255 + 0.5).astype(np.uint8), sheet[..., :3])
    band = ndimage.binary_dilation(mask, iterations=1) & ~mask & (sheet[..., 3] > 8)
    hue, sat, val = hsv(rgb)
    band &= (rgb[..., 0] >= rgb[..., 2]) & ((hue < 70) | (hue > 340))  # warm edge pixels only (not the blue eye, not grey steel)
    m = np.zeros_like(sheet)
    m[..., 0] = np.where(mask, 255, np.where(band, 128, 0))
    m[..., 3] = 255
    order = [1, 2, 3, 4, 0]  # class.json hairRamp = deep, shadow, base, light, line
    hexes = ["#%02X%02X%02X" % tuple(int(round(c * 255)) for c in tones[i]) for i in order]
    return out, m, ",".join(hexes), tones


def recolour(sheet, mask, tones):
    """What HeroRecolor draws with _HairRamp = 1: sheet + mask R weight -> RGBA uint8 (tones = [line, deep, shadow, base, light] 0..1)."""
    rgb = sheet[..., :3].astype(np.float32) / 255.0
    w = mask[..., 0:1].astype(np.float32) / 255.0
    rgb = rgb * (1 - w) + ramp5(luma(rgb), tones) * w
    out = sheet.copy()
    out[..., :3] = (rgb.clip(0, 1) * 255 + 0.5).astype(np.uint8)
    return out


def palette_tones(i):
    """palettes.json hairRamps[i] ("deep,shadow,base,light,line") -> [line, deep, shadow, base, light] rgb 0..1."""
    import json
    with open(os.path.join(ROOT, "Assets/Resources/Data/hero-layered/palettes.json"), encoding="utf-8") as fh:
        hx = json.load(fh)["hairRamps"][i].split(",")
    c = [[int(h.strip().lstrip("#")[j:j + 2], 16) / 255.0 for j in (0, 2, 4)] for h in hx]
    return [c[4], c[0], c[1], c[2], c[3]]


# ---------------------------------------------------------------------------------------------------------------------------------------
# ROOT FIX (29/11, user: "làm sao giải quyết triệt để"): the source art itself has GREY hair (ChatGPT repainted only the hair of each
# approved frame in neutral grey, trickster-baked/grey/). The mask is then "near-grey pixels of the hair region", soft by greyness, so no
# painted orange can be left out by construction (the guessed blond mask above always missed warm edges or ate skin).

GREY_FULL, GREY_ZERO = 0.05, 0.11
SHINE_LO, SHINE_HI = 0.86, 0.95  # grey-art lightness: above LO the hair weight fades, above HI the pixel keeps its painted white
DULL_SAT, DULL_VAL = 0.32, 0.72  # brownish-grey shadow hair: saturation below / value below (skin is lighter, ear and hood more saturated)   # chroma (max - min channel, 0..1): <= full = hair weight 1, >= zero = weight 0 (shader _HairAll idea)


def grey_weight(rgb):
    chroma = rgb.max(-1) - rgb.min(-1)
    return np.clip((GREY_ZERO - chroma) / (GREY_ZERO - GREY_FULL), 0.0, 1.0)


def grey_hair_weight(cell, back=False):
    """Float hair weight 0..1 of one frame whose hair is painted grey: grey pixels of the hair mass (4-connected light / mid greys reaching
    the top of the head; dark lines split it from the white hood trim, eye whites, band-aid), its dark outline, and soft anti-aliased edges."""
    a = cell[..., 3] > 128
    out = np.zeros(a.shape, np.float32)
    if not a.any():
        return out
    rgb = cell[..., :3].astype(np.float32) / 255.0
    hue, sat, val = hsv(rgb)
    gw = grey_weight(rgb) * a
    ys = np.where(a.any(1))[0]
    top, h = ys.min(), ys.max() - ys.min() + 1
    region = np.zeros_like(a)
    region[top:top + int(h * HEAD_FRAC)] = True
    fill = region & (gw > 0.5) & (val > 0.22)
    lab, n = ndimage.label(fill)
    reach = top + int(h * TOP_FRAC)
    keep = np.zeros(n + 1, bool)
    for i, sl in enumerate(ndimage.find_objects(lab), 1):
        if sl is not None and sl[0].start <= reach and (lab[sl] == i).sum() >= 30:
            keep[i] = True
    hair = keep[lab]
    iris = a & (hue >= 185) & (hue <= 250) & (sat > 0.35)
    near_eye = ndimage.binary_dilation(iris, iterations=4)
    # shadowed back / nape hair that ChatGPT left as a brownish dark grey: dull (low saturation) and darker than skin, grown from the hair
    dull = region & a & (sat < DULL_SAT) & (val < DULL_VAL) & (val > 0.15) & ~near_eye
    hair = ndimage.binary_propagation(hair, mask=hair | dull)
    # dark grey outline / strand lines touching the hair, and enclosed specks
    dark = region & (gw > 0.3) & (val <= 0.22) & ~near_eye
    hair |= dark & ndimage.binary_dilation(hair, iterations=2)
    # enclosed specks inside the hair (ChatGPT leaves a few warm flecks in the grey repaint): small holes are hair whatever their colour
    holes = ndimage.binary_fill_holes(hair) & ~hair & a & ~near_eye
    hl, hn = ndimage.label(holes)
    if hn:
        sizes = ndimage.sum(holes, hl, range(1, hn + 1))
        hair |= np.isin(hl, np.where(sizes < HOLE_PX)[0] + 1)
    # warm flecks on the hair edge (not enclosed): non-skin warm pixels touching the hair on most sides
    fleck = region & a & ~hair & ~near_eye & (sat > 0.15) & ((hue < 62) | (hue > 340))
    nb = ndimage.uniform_filter(hair.astype(np.float32), 5)
    hair |= fleck & (nb > 0.62)
    out[hair] = 1.0
    # anti-aliased edge (hair blended with skin / outline): weight = its greyness, 2 px around the hair, never the eyes
    edge = ndimage.binary_dilation(hair, iterations=2) & ~hair & region & a & ~near_eye
    out[edge] = gw[edge]
    return out


def dye_grey_sheet(sheet, cell_h, rows):
    """Grey-haired sheet -> (sheet with the hair lightness histogram-matched to the grey wigs, mask RGBA with R = soft weight)."""
    rgb = sheet[..., :3].astype(np.float32) / 255.0
    w = np.zeros(sheet.shape[:2], np.float32)
    for r in range(rows):
        w[r * cell_h:(r + 1) * cell_h] = grey_hair_weight(sheet[r * cell_h:(r + 1) * cell_h], back=r in BACK_ROWS)
    y = luma(rgb)
    # specular shine (near-white streaks of the grey hair) stays white on every dye: Ramp5 would flatten it to the light tone (ChatGPT
    # check 29/11: default blond lost the white shine of the approved art); fades out of the mask between SHINE_LO and SHINE_HI
    shine = np.clip((SHINE_HI - y) / (SHINE_HI - SHINE_LO), 0.0, 1.0)
    w = np.where(w > 0, np.minimum(w, shine), 0.0)
    full = w >= 0.999
    out = sheet.copy()
    wq = wig_quantiles()
    # per direction (29/11: ChatGPT drew the spiky up-left lighter; one match over the whole sheet kept it lighter in game)
    for r in range(rows):
        sl = slice(r * cell_h, (r + 1) * cell_h)
        f = full[sl]
        if f.sum() < 50:
            continue
        yy = y[sl][f]
        src = np.sort(yy)
        qs = np.searchsorted(src, yy, side="left") / max(1, len(src) - 1) * 100.0
        g = (np.interp(qs, np.linspace(0, 100, 101), wq) * 255 + 0.5).astype(np.uint8)
        for ch in range(3):
            o = out[sl][..., ch]
            o[f] = g
            out[sl][..., ch] = o
    m = np.zeros_like(sheet)
    m[..., 0] = (w * 255 + 0.5).astype(np.uint8)
    m[..., 3] = 255
    return out, m


def ramp_tones(csv):
    """class.json hairRamp "deep,shadow,base,light,line" -> [line, deep, shadow, base, light] rgb 0..1."""
    c = [[int(x.strip().lstrip("#")[j:j + 2], 16) / 255.0 for j in (0, 2, 4)] for x in csv.split(",")]
    return [c[4], c[0], c[1], c[2], c[3]]
