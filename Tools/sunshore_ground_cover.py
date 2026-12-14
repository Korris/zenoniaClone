"""Sunshore Beach ground cover + grass-edge pieces (13/12/2026 depth pass, ChatGPT art director, chat https://chatgpt.com/c/6b1e46c7-df58-83ec-919a-aa567897762b).

Used by Tools/cut-sunshore-beach-props.py (not run on its own).
  cut_blue_sheet  : ChatGPT sheet on flat #0000FF -> trimmed RGBA sprites (colour-to-alpha against the key, blue spill pulled out of the rim),
                    labels / banners outside `crop` ignored, rows split by band, sprites sorted left to right, scaled to their height (64 px / tile).
  place_cover     : clusters of 3-7 plants on the painted grass (ChatGPT "Ground Cover V1.0" rules: +100 % plant density, mix 35 % blade grass /
                    30 % roundleaf / 15 % wildflowers / 20 % creeping greens, scale 0.65-1.25, 10-25 % overlap inside a cluster, low plants in front,
                    tall at the back, 25-35 % of the grass left open). Every plant: foot point + >= 60 % of its footprint on grass (user rule 13/12).
  place_edges     : grass-edge pieces just inside the grass boundary (ChatGPT's own placement rules, EDGE_RULES), foot + footprint on grass too.
Positions are fractional tiles (x right, y down), foot point = bottom centre of the sprite.
"""
import numpy as np
from PIL import Image
from scipy import ndimage

PX = 40.0                     # geometry picture: 40 px per tile
TILE_PX = 64                  # sprite resolution: 64 px per tile (MapScenery 4 px / world unit)


def cut_blue_sheet(path, crop, rows, premul_resize, join=3):
    """rows: [(y0, y1, [(name, height_tiles), ...]), ...] in sheet pixels; crop = (x0, y0, x1, y1) area holding the sprites.
    Returns {name: (w_tiles, h_tiles, rgba Image)}."""
    im = np.asarray(Image.open(path).convert('RGB'), np.float32) / 255
    key = np.median(np.concatenate([im[:6, :6].reshape(-1, 3), im[-6:, -6:].reshape(-1, 3), im[:6, -6:].reshape(-1, 3)]), axis=0)
    dist = np.sqrt(((im - key[None, None, :]) ** 2).sum(axis=2))
    core = dist > 0.45                                        # clearly paint (the darkest outline is ~1.0 away from pure blue)
    core = ndimage.binary_opening(core, iterations=1)
    keep = ndimage.binary_dilation(core, iterations=2)
    edge = keep & ~core
    # edge ring: minimal alpha against the key (rgb = a F + (1 - a) key), colour un-mixed
    k = key[None, None, :]
    with np.errstate(divide='ignore', invalid='ignore'):
        ratio = np.where(im > k, (im - k) / np.maximum(1 - k, 1e-6), np.where(im < k, (k - im) / np.maximum(k, 1e-6), 0.0))
    a = np.clip(ratio.max(axis=2), 0, 1)
    f = np.where(a[..., None] > 1e-3, (im - (1 - a[..., None]) * k) / np.maximum(a[..., None], 1e-3), 0)
    a = np.where(core, 1.0, np.where(edge, a, 0.0))
    f = np.where(core[..., None], im, np.clip(f, 0, 1))
    # blue spill on the outer 3 px of the paint: blue never above the brighter of red / green (plants, white petals unaffected)
    ring = keep & ~ndimage.binary_erosion(core, iterations=3)
    f = f.copy()
    f[..., 2] = np.where(ring, np.minimum(f[..., 2], np.maximum(f[..., 0], f[..., 1])), f[..., 2])
    x0, y0, x1, y1 = crop
    mask = np.zeros(core.shape, bool); mask[y0:y1, x0:x1] = True
    lab, _ = ndimage.label(ndimage.binary_dilation(core & mask, iterations=join))   # join = px gap still one sprite (loose leaf dots of an edge piece)
    boxes = [s for s in ndimage.find_objects(lab) if s is not None and (s[0].stop - s[0].start) * (s[1].stop - s[1].start) > 900]
    out = {}
    for ry0, ry1, items in rows:
        row = sorted([b for b in boxes if ry0 <= (b[0].start + b[0].stop) / 2 < ry1], key=lambda b: b[1].start)
        merged = []
        for b in row:                                         # loose pieces of one plant (a seed head, a petal) overlap it in x
            if merged and b[1].start < merged[-1][1].stop - 4:
                m = merged[-1]
                merged[-1] = (slice(min(m[0].start, b[0].start), max(m[0].stop, b[0].stop)), slice(m[1].start, max(m[1].stop, b[1].stop)))
            else:
                merged.append(b)
        if len(merged) != len(items):
            raise SystemExit('%s band %d-%d: %d sprites, expected %d' % (path, ry0, ry1, len(merged), len(items)))
        for b, (name, h_tiles) in zip(merged, items):
            sa, sf = a[b], f[b]
            ys, xs = np.nonzero(sa > 0.02)
            sa, sf = sa[ys.min():ys.max() + 1, xs.min():xs.max() + 1], sf[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
            img = Image.fromarray((np.dstack([sf, sa]) * 255 + 0.5).astype(np.uint8), 'RGBA')
            th = max(8, int(round(h_tiles * TILE_PX))); tw = max(8, int(round(img.width * th / img.height)))
            img = premul_resize(img, tw, th)
            out[name] = (tw / float(TILE_PX), th / float(TILE_PX), img)
    return out


def footprint_ok(gm, x, y, w_tiles, depth_tiles=0.3, min_share=0.6):
    """Foot point (x, y in fractional tiles) on grass and >= min_share of the base box (w x depth above the foot) on grass."""
    fx, fy = int(x * PX), int(y * PX) - 1
    if fy < 2 or fx < 2 or fy >= gm.shape[0] - 2 or fx >= gm.shape[1] - 2: return False
    if gm[fy - 2:fy + 2, fx - 2:fx + 3].mean() < 0.5: return False
    hw = max(2, int(w_tiles * PX / 2)); dh = max(2, int(depth_tiles * PX))
    box = gm[max(0, fy - dh):fy + 1, max(0, fx - hw):fx + hw + 1]
    return box.size > 0 and box.mean() >= min_share


def in_rects(x, y, rects):
    return any(a <= x <= c + 1 and b <= y <= d + 1 for a, b, c, d in rects)


# ChatGPT Ground Cover V1.0 mix (35 / 30 / 15 / 20 %), cluster order back -> front: blade grass, roundleaf, flowers between, creepers in front
# Preview review (13/12): flowers -20 % (0.15 -> 0.12, the rest keeps its ratio), blade grass scale -13 %.
GROUPS = [('sscBladeGrass', 0.35 / 0.97, 0), ('sscRoundleaf', 0.30 / 0.97, 1), ('sscWildflower', 0.12 / 0.97, 1), ('sscCreeper', 0.20 / 0.97, 2)]
# In-game review V2.0 (13/12) "Ground Cover V1.1": scale range per kind (replaces 0.65-1.25 x 0.87 for blade grass)
SCALE_RANGE = {'sscBladeGrass': (0.88, 1.15), 'sscRoundleaf': (0.82, 1.12), 'sscWildflower': (0.82, 1.05), 'sscCreeper': (0.75, 1.10)}


def place_cover(gm, sizes, clear, taken_feet, n_target, rng, gap=1.6):
    """Clusters of 3-7 plants until n_target plants are placed. taken_feet: [(x, y)] of existing plants (bushes etc.) to interleave with, not stack on.
    Returns (plants, patches): plant = (name, x, y, scale, flip, rot, shade, warm) with a per-cluster brightness (+-4 %) and warmth (~ hue +-2 deg);
    patch = (x, y, rx, ry) of the shared dark area under the cluster (85 % of its width, 25-35 % as tall)."""
    grass_pts = np.argwhere(ndimage.binary_erosion(gm, iterations=5))   # cluster centres inside the grass
    out = []
    patches = []
    centres = []
    tries = 0
    while len(out) < n_target and tries < 80000:
        tries += 1
        py, px = grass_pts[rng.randint(len(grass_pts))]
        cx, cy = (px + 0.5) / PX, (py + 0.5) / PX
        if in_rects(cx, cy, clear): continue
        sep = gap + rng.uniform(0.25, 0.60)                                                 # ChatGPT: 0.25-0.60 tile of open grass between clusters, uneven
        if any((cx - a) ** 2 + (cy - b) ** 2 < sep ** 2 for a, b in centres): continue     # open grass between clusters (25-35 % stays empty)
        if any((cx - a) ** 2 + (cy - b) ** 2 < 0.7 ** 2 for a, b in taken_feet): continue   # not on top of an existing bush
        n = rng.randint(3, 8)
        members = []
        shade = round(1.0 + rng.uniform(-0.04, 0.04), 3)     # V1.1: brightness +-4 % per cluster
        warm = round(rng.uniform(-0.02, 0.02), 3)            # ~ hue / saturation +-2-3 % (vertex colour cannot rotate hue)
        for _ in range(n):
            r = rng.rand()
            acc = 0.0
            for stem, share, layer in GROUPS:
                acc += share
                if r <= acc: break
            var = rng.randint(5)
            name = stem + 'ABCDE'[var]
            s0, s1 = SCALE_RANGE[stem]
            scale = round(rng.uniform(s0, s1), 2)
            w = sizes[name][0] * scale
            # back layer (tall grass) sits a little north, front layer (creepers) a little south: depth inside the clump
            dy = (layer - 1) * 0.22 + rng.choice([-1, 1]) * rng.uniform(0.15, 0.30)   # ChatGPT: +-0.15-0.30 tile in y, no rows of grass
            dx = rng.uniform(-0.75, 0.75)
            x, y = cx + dx, cy + dy
            # 10-25 % overlap: centre distance >= 0.75-0.9 of the mean half widths
            if any(abs(x - mx) < 0.4 * (w + mw) and abs(y - my) < 0.18 for mx, my, mw in members): continue
            if in_rects(x, y, clear) or not footprint_ok(gm, x, y, w * 0.6): continue
            members.append((x, y, w))
            out.append((name, round(x, 2), round(y, 2), scale, bool(rng.rand() < 0.5), 0.0, shade, warm))
        if members:
            centres.append((cx, cy))
            xs = [m[0] for m in members]; ys = [m[1] for m in members]; mw = np.mean([m[2] for m in members])
            cw = (max(xs) - min(xs)) + mw                          # cluster width (tiles)
            patches.append((round(float(np.mean(xs)) + rng.uniform(-0.05, 0.05), 2), round(float(max(ys)) - 0.04, 2),
                            round(0.425 * cw, 2), round(rng.uniform(0.125, 0.175) * cw, 2)))
    return out, patches


EDGE_SPACING = 0.5            # min distance between edge pieces as a share of the mean step (tuned to ChatGPT's 5200-5600 pieces)


def place_edges(gm, sizes, sprites, clear, rules, rng, bare=0.405, deep_share=0.6, deep=(0.08, 0.20)):
    """Grass-edge pieces (ChatGPT "Grass Edge Transition V1.0"). rules: [(stem, per_tile, (s0, s1), lean_share, (in0, in1))]: pieces per tile of
    edge length, scale range, share leaning toward the sand, foot inset into the grass (tiles). Clusters of 2-4, 20-30 % of the edge left bare,
    random mirror except the lean rule, never rotated. Foot + >= 60 % of a thin footprint on grass (user rule)."""
    edge = gm & ~ndimage.binary_erosion(gm, iterations=1)
    sm = ndimage.gaussian_filter(gm.astype(np.float32), 3)
    gy, gx = np.gradient(sm)                                   # points into the grass
    pts = np.argwhere(edge)
    total = sum(r[1] for r in rules)
    step = PX / total                                          # one piece per `step` px of edge on average
    rng.shuffle(pts)
    taken = np.zeros((gm.shape[0] // 2 + 1, gm.shape[1] // 2 + 1), bool)
    gap_cells = {}
    bias = {}
    for n, img in sprites.items():                             # horizontal lean of the art: + = leaves reach right of the foot
        a = np.asarray(img, np.float32)[..., 3]
        xs = np.arange(a.shape[1]) - (a.shape[1] - 1) / 2.0
        bias[n] = float((a.sum(axis=0) * xs).sum() / max(1.0, a.sum()))
    out = []
    r_min = int(max(2, step * EDGE_SPACING) // 2)
    for py, px in pts:
        cy, cx = py // 2, px // 2
        if taken[max(0, cy - r_min):cy + r_min + 1, max(0, cx - r_min):cx + r_min + 1].any(): continue
        cell = (int(py // (PX * 1.2)), int(px // (PX * 1.2)))
        if cell not in gap_cells: gap_cells[cell] = rng.rand() < bare        # bare stretches of edge (ChatGPT preview review: 35-40 %)
        if gap_cells[cell]: continue
        taken[cy, cx] = True
        sx, sy = -gx[py, px], -gy[py, px]                      # toward the sand
        nrm = np.hypot(sx, sy)
        if nrm < 1e-4: continue
        sx, sy = sx / nrm, sy / nrm
        r = rng.rand() * total
        for stem, per_tile, (s0, s1), lean, (in0, in1) in rules:
            r -= per_tile
            if r <= 0: break
        cands = [k for k in sizes if k.startswith(stem)]
        name = cands[rng.randint(len(cands))]
        scale = round(rng.uniform(s0, s1), 2)
        w = sizes[name][0] * scale
        ok = False
        extra = rng.uniform(*deep) if rng.rand() < deep_share else 0.0     # V1.1: 60 % inside the grass, 40 % on the border (the 15 % "onto the sand" breaks the user grass-only rule: kept on the border)
        for inset in (rng.uniform(in0, in1) + extra, in1 + extra, in1 * 1.6 + extra, in1 * 2.4 + extra):
            x, y = (px + 0.5) / PX - sx * inset, (py + 0.5) / PX - sy * inset
            if footprint_ok(gm, x, y, max(0.08, w * 0.5), depth_tiles=0.1): ok = True; break
        if not ok or in_rects(x, y, clear): continue
        toward = rng.rand() < lean
        art_right = bias[name] >= 0
        flip = (art_right != (sx > 0)) if toward else bool(rng.rand() < 0.5)
        out.append((name, round(x, 2), round(y, 2), scale, bool(flip)))
    return out


# ---- palm foot clumps (in-game review V2.0 P1.1) -------------------------------------------------------------------------------------------------

def place_palm_foot(gm, sizes, palms, rng, share=0.73):
    """1-2 small clumps just in front (south) of the trunk foot of ~73 % of the palms, covering 4-8 px of the trunk bottom at 720p (~0.07-0.14 tile).
    palms: [(tile_x, tile_y)] (MapProp anchor: foot at x + 0.5, y + 1). Returns (name, x, y, scale, flip, rot, shade, warm, sort_row)."""
    stems = [k for k in sizes if k.startswith('sscEdgeTips') or k.startswith('sscEdgeTufts') or k.startswith('sscCreeper')]
    out = []
    for tx, ty in palms:
        if rng.rand() > share: continue
        for _ in range(rng.randint(1, 3)):
            name = stems[rng.randint(len(stems))]
            scale = round(rng.uniform(0.8, 1.05), 2)
            h = sizes[name][1] * scale
            cover = rng.uniform(0.07, 0.14)                           # how much of the trunk bottom it hides
            x = tx + 0.5 + rng.uniform(-0.28, 0.28)
            y = ty + 1.0 + max(0.02, h - cover)                      # foot south of the trunk so only `cover` overlaps it
            if not footprint_ok(gm, x, y, sizes[name][0] * scale * 0.5, depth_tiles=0.1): continue
            out.append((name, round(x, 2), round(y, 2), scale, bool(rng.rand() < 0.5), 0.0, 1.0, 0.0, ty))
    return out


# ---- sand micro detail (in-game review V2.0 P1.4) ------------------------------------------------------------------------------------------------

GRAIN_COLOURS = [(0xB7, 0x7C, 0x47), (0xD9, 0x9C, 0x59), (0xFF, 0xE4, 0xA6), (0xFF, 0xF1, 0xC5), (0xA6, 0x6F, 0x58)]   # ChatGPT palette


def make_grains(n=10, seed=21):
    """n tiny sand-grain clump sprites (2-5 grains of 1-4 px, ChatGPT palette, alpha 0.4-0.7, no outline) at 64 px / tile."""
    rng = np.random.RandomState(seed)
    out = {}
    for i in range(n):
        size = 12 if i < 7 else 18
        a = np.zeros((size, size, 4), np.uint8)
        for _ in range(rng.randint(2, 6)):
            kind = rng.rand()
            col = GRAIN_COLOURS[0 if kind < 0.30 else 2 if kind < 0.55 else 4 if kind < 0.80 else 3 if kind < 0.9 else 1]
            r = 1 if kind < 0.55 else rng.randint(1, 3)
            cx, cy = rng.randint(r, size - r), rng.randint(r, size - r)
            al = int(255 * rng.uniform(0.4, 0.7))
            a[cy - r // 2:cy + (r + 1) // 2 + (1 if r == 1 else 0), cx - r // 2:cx + (r + 1) // 2 + (1 if r == 1 else 0)] = (*col, al)
        ys, xs = np.nonzero(a[..., 3])
        a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
        out['sscGrain%02d' % i] = Image.fromarray(a, 'RGBA')
    return out


def place_grains(sand, near, names, rng, per_tile=0.75):
    """sand: bool [H, W] tile mask of open sand; near: bool mask of sand tiles next to rocks / shells / grass rims (60 % of the clumps go there)."""
    tiles = np.argwhere(sand)
    n = int(len(tiles) * per_tile)
    near_t = np.argwhere(sand & near); far_t = np.argwhere(sand & ~near)
    out = []
    for i in range(n):
        pool = near_t if (rng.rand() < 0.6 and len(near_t)) else far_t
        if not len(pool): continue
        ty, tx = pool[rng.randint(len(pool))]
        out.append((names[rng.randint(len(names))], round(tx + rng.rand(), 2), round(ty + rng.rand(), 2), round(rng.uniform(0.8, 1.2), 2), bool(rng.rand() < 0.5)))
    return out
