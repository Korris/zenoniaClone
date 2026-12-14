"""Sunshore Beach: thin + recolour the heavy dark ink outlines painted into the ground (rocks, cliffs, stairs, pier) to the line weight of
the palm / bush props and the units (13/12/2026, user: "đá đang vẽ viền quá dày, trong khi cây dừa và nhân vật viền mỏng").

Measured at the default camera (200 world units tall on a 900 px screen = 72 px / tile; ground 40 px / tile so x1.8): rock / cliff ink
p75 5-9 screen px, palms / heroes / monsters p75 1-3 px (plans/261213-1120-sunshore-rock-line-weight/).
ChatGPT verdict "B+" (docs/reference/art-direction/vivid-chibi/sunshore-map/v2/line-weight-verdict-chatgpt.txt), screen px:
  rock outer 2.0-2.8 #57404B | rock block gaps 1.2-1.8 #705047 | cracks 0.8-1.2 #89604F | wood outer 2.0-2.5 #50332D | wood inner 1.0-1.5 #865135

How (pure image processing on the ONE joined picture, so the 4x4 chunk seams stay invisible and no shape moves -> collision unchanged):
  1. ink = very dark WARM pixels (max channel < INK_V, red >= green, not water: grass edges keep their own green line); dark MASSES (ink deeper
     than MASS_HALF, grown back by MASS_PAD: wreck hull holes, skull mouth, deep crevices) are not lines and stay (recoloured to rock shadow);
  2. rebuild zone = ink + its anti-alias halo; each zone pixel first takes the colour of the nearest pixel outside the zone (3x3 median),
     so the rock / sand / grass grows in to the middle of the old line and cel edges stay hard;
  3. a new line of the class width is drawn along the old ink's centreline (Zhang-Suen skeleton: connected, so joints never break;
     soft 1 px edge) in its class colour:
       outer  = the line touches open ground (sand / grass / water) within a few px, else inner;
       wood   = inside WOOD_RECTS (temple stairs, river bridge, pier); inner lines thinner than CRACK_HALF are cracks.

Reads  docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v2-joined-5760.png (after Tools/patch-sunshore-v2-joined.py)
Writes docs/reference/art-direction/vivid-chibi/sunshore-map/v2/sunshore-v2-joined-5760-thin.png (read by Tools/build-sunshore-beach-ground.py)

Then (round 3, --no-tone skips it) tone(): grass lime -> natural green, rock / timber faces -12 % contrast and a little less orange.

Usage: python Tools/thin-sunshore-ground-outlines.py [--crop x0,y0,x1,y1 --out file.png] [--stats] [--no-tone]
"""
import argparse
import os
import numpy as np
from PIL import Image
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2')
SRC = os.path.join(DIR, 'sunshore-v2-joined-5760.png')
OUT = os.path.join(DIR, 'sunshore-v2-joined-5760-thin.png')
PX = 40
INK_V = 0.27        # round 4: only the near-black ink (0.42 also took the dark purple shadow faces of the rocks: they were flattened = "soft" interiors)
MASS_HALF = 5.5     # ink deeper than this (EDT px, = wider than ~11 px) is a painted dark mass (hull hole, skull mouth), not a line: kept
MASS_PAD = 7         # = MASS_HALF + ~1.5: grows the deep core back over the whole dark mass
# tile rects with a lower mass threshold: the wreck's dark hull planks / holes and the skull's mouth + teeth are painted dark shapes
MASS_RECTS = [((19, 6, 39, 20), 3.6)]
SKIP_RECTS = [(0, 73, 33, 90)]   # coral reef (south-west sea)
# temple stairs: the plank gaps are only partly 'very dark', so with INK_V they came out as blotches (ChatGPT round 2): one higher threshold
STAIR_RECTS = [(106, 16, 110, 24)]
STAIR_INK_V = 0.40   # round 4: with INK_V 0.27 the stair plank gaps need only a little more
# dark pockets kept as masses (deep crevices) are recoloured towards this rock-shadow tone so they read as shadow, not as ink (round 3);
# not inside MASS_RECTS (wreck hull holes, skull mouth stay as painted)
MASS_SHADOW = (0x5A, 0x42, 0x50)
MASS_SHADOW_MIX = 0.65
MODE = 'centreline'   # 'erode' (round 4, variant dplus): shave the painted line instead of redrawing it on the skeleton
OUTER_SHAVE = 0.25  # V5: share of the outer silhouette line width removed (ChatGPT: -20..30 %, test -25 %)
SD_SMOOTH = 0.0     # erode mode: gaussian sigma on the signed distance (1.0 tried: smooth but a grey halo and weak lines; 0 = crisp)
MAX_SHAVE = 3.0     # erode mode: at most this many px shaved per side
SMOOTH = 0.5        # gaussian sigma (px) on the new stroke's alpha (round 3: sharper core, narrower transition)
HALO = 2            # anti-alias halo (px) rebuilt around the ink
CRACK_HALF = 1.6    # inner lines whose local half width (EDT, px) is below this are cracks
OUTER_REACH = 3     # px from the ink edge within which open ground makes the line an outer outline
# class -> (line width on the source texture px, colour). Screen px = source x 1.8 (+ bilinear soft edge).
CLASSES = {
    'rock_outer': (1.75, (0x57, 0x40, 0x4B)),
    'rock_gap':   (1.4, (0x70, 0x50, 0x47)),
    'rock_crack': (0.9, (0x89, 0x60, 0x4F)),
    'wood_outer': (1.65, (0x50, 0x33, 0x2D)),
    'wood_inner': (1.0, (0x86, 0x51, 0x35)),
}
# tile rects (x0, y0, x1, y1) whose lines are timber / dressed stone of a structure (read on the v2/v3 review zooms)
STATS = None   # dict when --stats
GRASS_HUE, GRASS_SAT, GRASS_VAL = 9.0, 0.85, 0.935   # round 3: lime -> natural green (#9DD43F / #53AE3D), sat -15 %, value -6.5 %
ROCK_CONTRAST, ROCK_SAT = 0.12, 0.93                 # round 3: rock light / dark contrast -12 %, less glowing orange
WOOD_RECTS = [(104, 15, 112, 25), (63, 41, 75, 48), (108, 70, 130, 85)]


def zhang_suen(mask):
    """Zhang-Suen thinning (vectorised): connected 1 px centreline of every ink line."""
    img = np.pad(mask.astype(np.uint8), 1)
    while True:
        changed = False
        for step in (0, 1):
            p = img
            P2, P3, P4 = p[:-2, 1:-1], p[:-2, 2:], p[1:-1, 2:]
            P5, P6, P7 = p[2:, 2:], p[2:, 1:-1], p[2:, :-2]
            P8, P9 = p[1:-1, :-2], p[:-2, :-2]
            nb = [P2, P3, P4, P5, P6, P7, P8, P9]
            B = sum(n.astype(np.int32) for n in nb)
            A = sum(((nb[i] == 0) & (nb[(i + 1) % 8] == 1)).astype(np.int32) for i in range(8))
            c = p[1:-1, 1:-1] == 1
            if step == 0: cond = (P2 * P4 * P6 == 0) & (P4 * P6 * P8 == 0)
            else:         cond = (P2 * P4 * P8 == 0) & (P2 * P6 * P8 == 0)
            rm = c & (B >= 2) & (B <= 6) & (A == 1) & cond
            if rm.any():
                img = img.copy(); img[1:-1, 1:-1][rm] = 0; changed = True
        if not changed: break
    return img[1:-1, 1:-1].astype(bool)


def open_ground(a):
    """Open ground = the rows tool's outline pass (Tools/build-sunshore-beach-rows.py classify): every non-water region between very dark
    outlines that is bigger than GROUND_MIN_AREA px is sand / grass / a plateau top; water and foam count too. Rock, cliff, timber faces
    are the small outline-closed faces. Run once on the whole picture."""
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    mx, mn = a.max(axis=2), a.min(axis=2)
    s = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    water = (b > r + 0.16) & (b >= g - 0.02) & (s > 0.28)
    foam = (s < 0.16) & (mx > 0.86)
    dark = ndimage.binary_dilation(mx < INK_V, iterations=3)
    free = ~dark & ~water & ~foam
    lab, n = ndimage.label(free)
    sizes = ndimage.sum(free, lab, index=np.arange(1, n + 1))
    big = np.zeros(n + 1, bool); big[1:] = sizes >= 60000
    return big[lab] | water | foam


def rgb_to_hsv(a):
    mx, mn = a.max(axis=2), a.min(axis=2); d = mx - mn
    h = np.zeros_like(mx); r, g, b = a[..., 0], a[..., 1], a[..., 2]
    m = d > 1e-6
    rr = m & (mx == r); gg = m & (mx == g) & ~rr; bb = m & ~rr & ~gg
    h[rr] = ((g - b)[rr] / d[rr]) % 6; h[gg] = (b - r)[gg] / d[gg] + 2; h[bb] = (r - g)[bb] / d[bb] + 4
    return np.stack([h / 6, np.where(mx > 0, d / np.maximum(mx, 1e-6), 0), mx], axis=2)


def hsv_to_rgb(hsv):
    h, s, v = hsv[..., 0] * 6, hsv[..., 1], hsv[..., 2]
    i = np.floor(h).astype(int) % 6; f = h - np.floor(h)
    p, q, t = v * (1 - s), v * (1 - s * f), v * (1 - s * (1 - f))
    out = np.zeros(hsv.shape, np.float32)
    for k, (R, G, B) in enumerate([(v, t, p), (q, v, p), (p, v, t), (p, q, v), (t, p, v), (v, p, q)]):
        m = i == k; out[m] = np.stack([R[m], G[m], B[m]], axis=1)
    return out


def tone(rgb, ground):
    """Round 3 (ChatGPT, for 'matches tong-mau' 9): grass lime -> natural green (hue +GRASS_HUE, sat x GRASS_SAT, value x GRASS_VAL);
    rock / timber faces (everything that is not open ground or water) lose RockContrast of their light / dark contrast around a 6 px local
    mean and a little of the glowing orange (sat x ROCK_SAT)."""
    a = rgb.astype(np.float32) / 255
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    water = (b > r + 0.16) & (b >= g - 0.02)
    hsv = rgb_to_hsv(a)
    grass = ndimage.gaussian_filter(((g > r + 0.02) & (g > b + 0.15) & ~water).astype(np.float32), 1.0)
    gh = hsv.copy()
    gh[..., 0] = np.clip(gh[..., 0] + GRASS_HUE / 360, 0, 1); gh[..., 1] *= GRASS_SAT; gh[..., 2] *= GRASS_VAL
    out = a * (1 - grass[..., None]) + hsv_to_rgb(gh) * grass[..., None]
    faces = ndimage.gaussian_filter((~ground & ~water).astype(np.float32), 1.5)
    mean = np.stack([ndimage.gaussian_filter(out[..., k], 6) for k in range(3)], axis=2)
    rk = mean + (out - mean) * (1 - ROCK_CONTRAST)
    rh = rgb_to_hsv(np.clip(rk, 0, 1)); rh[..., 1] *= ROCK_SAT; rk = hsv_to_rgb(rh)
    out = out * (1 - faces[..., None]) + rk * faces[..., None]
    return (np.clip(out, 0, 1) * 255 + 0.5).astype(np.uint8)


def thin(rgb, ground, origin=(0, 0)):
    a = rgb.astype(np.float32) / 255
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    water = (b > r + 0.16) & (b >= g - 0.02)
    ink_v = np.full(r.shape, INK_V, np.float32)
    ox, oy = origin
    for x0, y0, x1, y1 in STAIR_RECTS:
        xa, ya, xb, yb = max(0, x0 * PX - ox), max(0, y0 * PX - oy), min(r.shape[1], (x1 + 1) * PX - ox), min(r.shape[0], (y1 + 1) * PX - oy)
        if xa < xb and ya < yb: ink_v[ya:yb, xa:xb] = STAIR_INK_V
    ink = (a.max(axis=2) < ink_v) & ~water & (r >= g - 0.01)
    if not ink.any(): return rgb
    # dark MASSES joined to the outlines (wreck hull hole, skull mouth, deep crevices) stay as painted: every ink pixel deeper than
    # MASS_HALF and a few px around it is left out (the lines leaving a mass are thinned from MASS_PAD px away)
    deep = ndimage.distance_transform_edt(ink)
    mass_half = np.full(ink.shape, MASS_HALF, np.float32)
    in_mass_rect = np.zeros(ink.shape, bool); skip = np.zeros(ink.shape, bool)
    for (x0, y0, x1, y1), mh in MASS_RECTS:
        xa, ya, xb, yb = max(0, x0 * PX - ox), max(0, y0 * PX - oy), min(ink.shape[1], (x1 + 1) * PX - ox), min(ink.shape[0], (y1 + 1) * PX - oy)
        if xa < xb and ya < yb: mass_half[ya:yb, xa:xb] = mh; in_mass_rect[ya:yb, xa:xb] = True
    mass = ndimage.binary_dilation(deep > mass_half, iterations=MASS_PAD) & ink
    keep_dark = mass.copy()
    ink &= ~mass
    for x0, y0, x1, y1 in SKIP_RECTS:   # areas whose lines are already soft and coloured (the coral reef in the sea): untouched
        xa, ya, xb, yb = max(0, x0 * PX - ox), max(0, y0 * PX - oy), min(ink.shape[1], (x1 + 1) * PX - ox), min(ink.shape[0], (y1 + 1) * PX - oy)
        if xa < xb and ya < yb: ink[ya:yb, xa:xb] = False; keep_dark[ya:yb, xa:xb] = True; skip[ya:yb, xa:xb] = True
    if not ink.any(): return rgb
    d_in = ndimage.distance_transform_edt(ink)
    half = ndimage.grey_dilation(d_in, size=(7, 7))            # local half width of the line through each pixel
    zone = ndimage.binary_dilation(ink, iterations=HALO) & ~water & ~keep_dark
    # 2. grow the neighbouring fills in
    _, (iy, ix) = ndimage.distance_transform_edt(zone, return_indices=True)
    out = a[iy, ix]
    if MODE == 'erode':
        # round 4: nearest-pixel fill + median left a speckled pale fringe along the shaved lines (in game): inpaint the zone instead,
        # from a ring 1 px further out (skips the original anti-alias / light rim pixels); the new line covers the middle where fills meet
        import cv2
        ring = ndimage.binary_dilation(zone, iterations=1)
        src8 = (np.clip(a, 0, 1) * 255).astype(np.uint8)
        out = cv2.inpaint(src8, ring.astype(np.uint8), 3, cv2.INPAINT_TELEA).astype(np.float32) / 255
        out = np.where(zone[..., None], out, a)
    else:
        med = np.stack([ndimage.median_filter(out[..., k], size=3) for k in range(3)], axis=2)
        out = np.where(zone[..., None], med, out)
    # 3. classify each ink pixel
    near_ground = ndimage.binary_dilation(ground, iterations=int(3 + OUTER_REACH))   # the outline pass grew the ink by 3 px
    outer = ndimage.binary_dilation(ink & near_ground, iterations=4) & ink        # the whole width of a line touching ground
    wood = np.zeros(ink.shape, bool)
    ox, oy = origin
    for x0, y0, x1, y1 in WOOD_RECTS:
        xa, ya, xb, yb = x0 * PX - ox, y0 * PX - oy, (x1 + 1) * PX - ox, (y1 + 1) * PX - oy
        xa, ya, xb, yb = max(0, xa), max(0, ya), min(ink.shape[1], xb), min(ink.shape[0], yb)
        if xa < xb and ya < yb: wood[ya:yb, xa:xb] = True
    crack = half < CRACK_HALF
    cls = {
        'rock_outer': ink & outer & ~wood,
        'rock_gap':   ink & ~outer & ~wood & ~crack,
        'rock_crack': ink & ~outer & ~wood & crack,
        'wood_outer': ink & outer & wood,
        'wood_inner': ink & ~outer & wood,
    }
    width = np.zeros(ink.shape, np.float32); colour = np.zeros(a.shape, np.float32)
    for k, m in cls.items():
        w, c = CLASSES[k]; width[m] = w; colour[m] = np.array(c, np.float32) / 255
    # spread class width / colour over the zone (halo pixels) from the nearest ink pixel
    _, (ky, kx) = ndimage.distance_transform_edt(~ink, return_indices=True)
    width = width[ky, kx]; colour = colour[ky, kx]
    # new line = TARGET width around the centreline of the old ink (Zhang-Suen skeleton: connected, 1 px), soft 1 px edge
    sk = zhang_suen(ink)
    if MODE == 'erode':
        # round 4 "D+" (ChatGPT on in-game shots): keep the painted line's own contour and anti-aliasing, only shave it evenly from both
        # sides down to its class width: r = local half width - (W + 1) / 2 (pixel-centre EDT), a pixel keeps alpha clip(d_in - r);
        # 5x5 local max so joints stay whole. No blur. Colour = the class colour (near-black ink lifted to a warm dark, ChatGPT hex).
        # smoothed signed distance (EDT is stair-stepped: a plain threshold gave grey, jagged, dotted edges in game)
        sd = ndimage.gaussian_filter(d_in - ndimage.distance_transform_edt(~ink), SD_SMOOTH) if SD_SMOOTH > 0 else d_in - 0.5
        half5 = ndimage.gaussian_filter(ndimage.grey_dilation(d_in, size=(5, 5)), 1.5)
        r = np.clip(half5 - (width + 1) / 2, 0, MAX_SHAVE)
        alpha = np.clip(sd - r + 0.5, 0, 1)
    else:
        dist = ndimage.distance_transform_edt(~sk)
        alpha = np.clip(width / 2 + 0.5 - dist, 0, 1) * np.minimum(width, 1.0)   # thin classes (< 1 px) also lighter
    if SMOOTH > 0:
        alpha = ndimage.gaussian_filter(alpha, SMOOTH)   # the skeleton is a stair-stepped 1 px path: soften it into an anti-aliased stroke
        alpha = np.clip(alpha * 1.15, 0, 1)
    alpha *= zone
    if STATS is not None:   # mean line width = area / centreline length, before (old ink mask) and after (sum of new alpha), per class
        for k, m in cls.items():
            L = (sk & m).sum()
            if L: STATS.setdefault(k, [0, 0, 0]); STATS[k][0] += m.sum(); STATS[k][1] += alpha[m | (zone & (np.abs(width - CLASSES[k][0]) < 1e-6))].sum(); STATS[k][2] += L
    res = a.copy()
    res[zone] = (out * (1 - alpha[..., None]) + colour * alpha[..., None])[zone]
    sh = mass & ~in_mass_rect & ~skip
    if sh.any():
        soft = ndimage.gaussian_filter(sh.astype(np.float32), 0.8) * MASS_SHADOW_MIX
        soft *= ndimage.binary_dilation(sh, iterations=1)
        res = res * (1 - soft[..., None]) + (np.array(MASS_SHADOW, np.float32) / 255) * soft[..., None]
    return (np.clip(res, 0, 1) * 255 + 0.5).astype(np.uint8)


VARIANTS = {
    # in-game round 4 candidate: crisp (no blur), dark ink like the palms' outline (luma ~45-55), hue of the round 1 colours
    'crisp': dict(SMOOTH=0.0, CLASSES={
        'rock_outer': (2.0, (0x3A, 0x2A, 0x33)), 'rock_gap': (1.4, (0x4C, 0x36, 0x32)), 'rock_crack': (1.0, (0x66, 0x47, 0x3B)),
        'wood_outer': (2.0, (0x3A, 0x25, 0x20)), 'wood_inner': (1.2, (0x5E, 0x3A, 0x26))}, ROCK_CONTRAST=0.0, ROCK_SAT=1.0),
    'erode': dict(MODE='erode', SMOOTH=0.0, ROCK_CONTRAST=0.0, ROCK_SAT=1.0),
    'v5': dict(MODE='outer_shave'),
    # round 5 (ChatGPT, in-game, 13/12): all outline thinning REJECTED; ground = original + round-3 grass colour only (no rock contrast change)
    'rollback': dict(MODE='tone_only', ROCK_CONTRAST=0.0, ROCK_SAT=1.0),
    # round 4 accepted direction (ChatGPT 'D+', in-game): screen px incl. soft edge = source x 1.8: outer 3.8-4.4 (core 2.4-3.0),
    # gaps 2.4-2.8, cracks 1.6-2.0; outer #4F3B42..#57404B, inner #6A5257; rock contrast only -5 %
    'dplus': dict(MODE='erode', SMOOTH=0.0, ROCK_CONTRAST=0.05, ROCK_SAT=0.97, CLASSES={
        'rock_outer': (2.3, (0x4F, 0x3B, 0x42)), 'rock_gap': (1.5, (0x6A, 0x52, 0x57)), 'rock_crack': (1.0, (0x6A, 0x52, 0x57)),
        'wood_outer': (2.2, (0x50, 0x33, 0x2D)), 'wood_inner': (1.3, (0x6A, 0x44, 0x34))}),
}


def apply_variant(name):
    for k, v in VARIANTS[name].items(): globals()[k] = v


def outer_shave(rgb, ground, origin=(0, 0)):
    """V5 "Crisp Ink Restoration" (ChatGPT, new chat, in-game review; docs/.../v2/line-weight-v5-verdict-chatgpt.txt): only the OUTER silhouette outline
    (near-black ink touching open ground: sand / grass / plateau top / water) loses OUTER_SHAVE of its width, from the ground side, with a 1 px
    anti-aliased edge moved along with it. Inner division lines, cracks, shadow faces, colours, line-core opacity: untouched. No blur.
    Shaved pixels take the colour of the nearest ground pixel beyond the old anti-alias band (no averaging of both sides)."""
    a = rgb.astype(np.float32) / 255
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    water = (b > r + 0.16) & (b >= g - 0.02)
    ink = (a.max(axis=2) < INK_V) & ~water & (r >= g - 0.01)
    ox, oy = origin
    for x0, y0, x1, y1 in SKIP_RECTS:
        xa, ya, xb, yb = max(0, x0 * PX - ox), max(0, y0 * PX - oy), min(ink.shape[1], (x1 + 1) * PX - ox), min(ink.shape[0], (y1 + 1) * PX - oy)
        if xa < xb and ya < yb: ink[ya:yb, xa:xb] = False
    d_in = ndimage.distance_transform_edt(ink)
    deep = ndimage.binary_dilation(d_in > MASS_HALF, iterations=MASS_PAD) & ink          # dark masses (hull holes, mouths): not outlines
    ink &= ~deep
    mxc, mnc = a.max(axis=2), a.min(axis=2); satc = (mxc - mnc) / np.maximum(mxc, 1e-6)
    cream = (satc < 0.36) & (mxc > 0.80)                                                 # pale rock tops / stone merged into 'ground': never the shave side
    gcore = ground & ~cream & ~ndimage.binary_dilation(ink, iterations=1)                # open ground beyond the 1 px anti-alias band
    near = ndimage.binary_dilation(gcore, iterations=3) & ink                            # outline pixels on the ground side
    lab, n = ndimage.label(ink)
    if n == 0: return rgb
    # outer line = the ink blob parts within the line width of the ground: take ink pixels reachable from 'near' within the local width
    half = ndimage.grey_dilation(d_in, size=(5, 5))
    dg, (iy, ix) = ndimage.distance_transform_edt(~gcore, return_indices=True)          # distance to the open ground core + nearest ground pixel
    width = 2 * half - 1                                                                 # local line width (src px)
    outer = ink & (dg <= 1 + width + 0.5) & ndimage.binary_dilation(near, iterations=int(2 * MASS_HALF))
    shave = OUTER_SHAVE * width                                                          # px removed from the ground side
    band = (outer | (ndimage.binary_dilation(outer, iterations=1) & ~gcore & ~ink))       # the line + its outer anti-alias pixel
    edge = 1.0 + shave                                                                   # old line started at dg ~ 1 (after the AA pixel)
    # ground colour = gcore pixels smoothed (normalised gaussian, sigma 1.5) then taken at the nearest gcore pixel: a single nearest pixel
    # gave white specks where the nearest 'ground' was a cream highlight
    wgt = ndimage.gaussian_filter(gcore.astype(np.float32), 1.5)
    sm = np.stack([ndimage.gaussian_filter(a[..., k] * gcore, 1.5) for k in range(3)], axis=2) / np.maximum(wgt, 1e-4)[..., None]
    gcol = sm[iy, ix]
    t = np.clip(dg - edge, 0, 1)                                                         # 0 = ground, 1 = original (1 px AA, = 0.55 display px)
    # the pixel that becomes the new anti-alias edge takes the colour of the old AA pixel profile: ground -> original ink
    res = a.copy()
    m = band & (dg < edge + 1)
    res[m] = (gcol * (1 - t[..., None]) + a * t[..., None])[m]
    if STATS is not None:
        L = zhang_suen(outer).sum()
        if L: STATS.setdefault('v5_outer', [0, 0, 0]); STATS['v5_outer'][0] += outer.sum(); STATS['v5_outer'][1] += (outer & (dg >= edge)).sum(); STATS['v5_outer'][2] += L
    return (np.clip(res, 0, 1) * 255 + 0.5).astype(np.uint8)


def main():
    ap = argparse.ArgumentParser()
    ap.add_argument('--crop'); ap.add_argument('--out'); ap.add_argument('--src', default=SRC); ap.add_argument('--stats', action='store_true'); ap.add_argument('--no-tone', action='store_true')
    ap.add_argument('--variant', default='rollback')   # round 5 decision: original lines + grass tone only; v5 / dplus / '' = rejected experiments
    o = ap.parse_args()
    global STATS
    if o.variant: apply_variant(o.variant)
    if o.stats: STATS = {}
    im = Image.open(o.src).convert('RGB')
    arr = np.asarray(im)
    ground = open_ground(arr.astype(np.float32) / 255)
    if MODE == 'tone_only':     # round 5: no line processing at all, only the grass tone (tone() with rock contrast 0 / sat 1)
        if o.crop:
            x0, y0, x1, y1 = (int(v) for v in o.crop.split(','))
            res = tone(arr[y0:y1, x0:x1], ground[y0:y1, x0:x1])
        else:
            res = tone(arr, ground)
    elif MODE == 'outer_shave':   # V5: outer silhouette only, no tone pass (ChatGPT: isolate the cause, no colour change this round)
        if o.crop:
            x0, y0, x1, y1 = (int(v) for v in o.crop.split(','))
            res = outer_shave(arr[y0:y1, x0:x1], ground[y0:y1, x0:x1], (x0, y0))
        else:
            res = outer_shave(arr, ground, (0, 0))
    elif o.crop:
        x0, y0, x1, y1 = (int(v) for v in o.crop.split(','))
        res = thin(arr[y0:y1, x0:x1], ground[y0:y1, x0:x1], (x0, y0))
        if not o.no_tone: res = tone(res, ground[y0:y1, x0:x1])
    else:   # the whole picture in one pass: blob-level decisions (line / mass, skeleton) taken on cut blobs made seams at tile edges
        res = thin(arr, ground, (0, 0))
        if not o.no_tone: res = tone(res, ground)
    out = o.out or OUT
    Image.fromarray(res).save(out, optimize=True)
    print('->', out, res.shape[1], 'x', res.shape[0])
    if STATS:
        print('class        mean width before -> after (source px; screen px = x1.8)')
        for k, (area, asum, L) in STATS.items():
            print('  %-11s %.2f -> %.2f   (screen %.1f -> %.1f, centreline %d px)' % (k, area / L, asum / L, 1.8 * area / L, 1.8 * asum / L, L))


if __name__ == '__main__':
    main()
