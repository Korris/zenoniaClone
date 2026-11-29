"""ChatGPT "RO Soft Fantasy" redraws of map grounds, drawn window by window on the CURRENT layout (20/11/2026), so rows, props, portals and spawns
stay valid. Generalises Tools/install-map-ro-redraws.py (Oakhaven / Sunken, 19/11) to every map, including the 48x32 and 72x48 ones.

    python Tools/install-map-ro-redraw-windows.py layout  <map>   # write the layout image of each window (send it to ChatGPT, one image per window)
    python Tools/install-map-ro-redraw-windows.py install <map>   # paste the redraws back into the ground chunks
    python Tools/install-map-ro-redraw-windows.py check   <map>   # 50 % blend of each redraw over its layout (accept only when it matches tile by tile)
    python Tools/install-map-ro-redraw-windows.py sheet   <map>   # before / after contact sheet in docs/reference/maps-ro-soft-redraw/

Windows are tile rects with a 3:2 aspect (ChatGPT draws 1536x1024). Overlapping windows are colour-matched to what is already placed (mean / std per
channel on the overlap) and cross-faded with a linear ramp over the overlap, so there is no hard seam.
Sources: Assets/ArtLibrary/maps/<map>/ro-soft-redraw/<map>-w<i>-layout.png + <map>-w<i>-chatgpt-<N>.png (highest N wins).
"Before" = the graded ground the layouts were cut from, saved once as <map>-before-ground.jpg in the same folder (the sheet uses it).
The minimap keeps its old art (it has props baked in). Redrawn grounds are listed in REDRAWN of Tools/bake-map-ro-soft-tone.py (no second grade).
"""
import os, re, sys, glob
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
LIB = os.path.join(ROOT, "Assets", "ArtLibrary", "maps")
RES = os.path.join(ROOT, "Assets", "Resources", "Sprites")
REF = os.path.join(ROOT, "docs", "reference", "maps-ro-soft-redraw")
T = 64
V = "village/tiles/"
# map -> (tiles W, H), chunk grid (rows, cols) and file pattern, windows (x0, y0, w, h) in tiles
FULL36 = [(0, 0, 36, 24)]
MAPS = {
    "willowbrook-meadows": ((72, 48), (2, 2), V + "willowbrook-large-ground-r{r}c{c}.png", [(0, 0, 39, 26), (33, 0, 39, 26), (0, 22, 39, 26), (33, 22, 39, 26)]),
    "frost-hollow":        ((72, 48), (2, 2), "tiles/frost-hollow-large-ground-r{r}c{c}.png", [(0, 0, 39, 26), (33, 0, 39, 26), (0, 22, 39, 26), (33, 22, 39, 26)]),
    "sunbreak-foothills":  ((48, 32), (2, 2), V + "sunbreak-foothills-ground-r{r}c{c}.png", [(0, 0, 27, 18), (21, 0, 27, 18), (0, 14, 27, 18), (21, 14, 27, 18)]),
    "scorpion-gorge":      ((48, 32), (2, 2), V + "scorpion-gorge-ground-r{r}c{c}.png", [(0, 0, 27, 18), (21, 0, 27, 18), (0, 14, 27, 18), (21, 14, 27, 18)]),
    "thatch-village":      ((36, 24), (1, 1), V + "thatch-village-ground.png", FULL36),
    "bramblewood-forest":  ((36, 24), (1, 1), V + "bramblewood-forest-ground.png", FULL36),
    "rootburrow":          ((36, 24), (1, 1), V + "rootburrow-ground.png", FULL36),
    "sunspire-oasis":      ((36, 24), (1, 1), V + "sunspire-oasis-ground.png", FULL36),
    "amber-dunes":         ((36, 24), (1, 1), V + "amber-dunes-ground.png", FULL36),
    "emberfen-marsh":      ((36, 24), (1, 1), V + "emberfen-marsh-ground.png", FULL36),
    "frostfang-den":       ((36, 24), (1, 1), V + "frostfang-den-ground.png", FULL36),
    "thornheart-chamber":  ((24, 16), (1, 1), V + "thornheart-chamber-ground.png", [(0, 0, 24, 16)]),
    # Clover Meadows V5 painted ground (27/11/2026, Tools/clover-painted-ground.py): 3 x 3 windows of 36 x 24 tiles, 6-tile overlaps
    "clover-meadows":      ((96, 64), (4, 4), V + "tau-clover-meadows-ground-r{r}c{c}.png",
                            [(x, y, 36, 24) for y in (0, 20, 40) for x in (0, 30, 60)]),
}
LAYOUT_SIZE = (1536, 1024)
NARROW_SEAM = {"clover-meadows": 0.35}
FLOW_CAP = {"clover-meadows": 0.0}   # 90 px smeared cliffs / paths into swirls; the rows are fitted to the painting instead   # Clover V5: ChatGPT drew streams / cliffs up to ~2 tiles off: let the smooth flow pull them onto the rows
CUR_KEY = [None]   # share of the overlap the cross-fade uses
MAX_FLOW = 24.0     # px at layout size; more than that = ChatGPT moved something, redraw instead


def cfg(key):
    (tw, th), (rows, cols), pat, wins = MAPS[key]
    return tw, th, rows, cols, pat, wins


def src_dir(key):
    d = os.path.join(LIB, key, "ro-soft-redraw"); os.makedirs(d, exist_ok=True); return d


def chunk_paths(key):
    tw, th, rows, cols, pat, _ = cfg(key)
    return [[os.path.join(RES, pat.format(r=r, c=c)) for c in range(cols)] for r in range(rows)]


def read_ground(key):
    tw, th, *_ = cfg(key)
    out = Image.new("RGB", (tw * T, th * T))
    y = 0
    for row in chunk_paths(key):
        x = 0
        for p in row:
            im = Image.open(p).convert("RGB"); out.paste(im, (x, y)); x += im.width
        y += im.height
    if out.size != (tw * T, th * T): raise SystemExit("ground size %s != %s" % (out.size, (tw * T, th * T)))
    return out


def write_ground(key, img):
    paths = chunk_paths(key); rows, cols = len(paths), len(paths[0])
    cw, ch = img.width // cols, img.height // rows
    for r in range(rows):
        for c in range(cols):
            img.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)).save(paths[r][c], optimize=True); print(paths[r][c])


def before_path(key): return os.path.join(src_dir(key), "%s-before-ground.jpg" % key)


def layout(key):
    d = src_dir(key)
    if not os.path.exists(before_path(key)): read_ground(key).save(before_path(key), quality=93)
    g = Image.open(before_path(key)).convert("RGB")
    for i, (x0, y0, w, h) in enumerate(cfg(key)[5]):
        p = os.path.join(d, "%s-w%d-layout.png" % (key, i))
        g.crop((x0 * T, y0 * T, (x0 + w) * T, (y0 + h) * T)).resize(LAYOUT_SIZE, Image.LANCZOS).save(p); print(p)


def redraw_path(key, i):
    fs = glob.glob(os.path.join(src_dir(key), "%s-w%d-chatgpt-*.png" % (key, i)))
    if not fs: return None
    return max(fs, key=lambda f: int(re.search(r"-(\d+)\.png$", f).group(1)))


def align(red, lay):
    """Warp a redraw (1536x1024 RGB uint8) onto its layout: affine ECC, then a heavily smoothed DIS optical flow (<= MAX_FLOW px) so roads,
    streams and cliff edges land on the same tiles. Returns (aligned image, mean |flow| px)."""
    import cv2
    from scipy.ndimage import gaussian_filter
    g = lambda a: cv2.GaussianBlur(cv2.cvtColor(a, cv2.COLOR_RGB2GRAY), (0, 0), 3)
    A, B = g(lay), g(red)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        _, M = cv2.findTransformECC(A.astype(np.float32), B.astype(np.float32), M, cv2.MOTION_AFFINE,
                                    (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), None, 5)
    except cv2.error:
        M = np.eye(2, 3, dtype=np.float32)
    # Clover V5 (27/11/2026): on plain meadow windows ECC can lock onto nothing and return a wild fit (y scale 1.5, shear 0.25):
    # accept the affine only when it stays a small correction, else keep the painting as drawn (identity)
    if abs(M[0, 0] - 1) > 0.08 or abs(M[1, 1] - 1) > 0.08 or abs(M[0, 1]) > 0.06 or abs(M[1, 0]) > 0.06 or abs(M[0, 2]) > 60 or abs(M[1, 2]) > 60:
        print("  affine rejected (too large):", np.round(M, 3).tolist())
        M = np.eye(2, 3, dtype=np.float32)
        try:   # fall back to a pure shift (ChatGPT often draws a whole window 1-2 tiles off)
            _, M = cv2.findTransformECC(A.astype(np.float32), B.astype(np.float32), M, cv2.MOTION_TRANSLATION,
                                        (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), None, 5)
            if abs(M[0, 2]) > 140 or abs(M[1, 2]) > 140: M = np.eye(2, 3, dtype=np.float32)
        except cv2.error:
            M = np.eye(2, 3, dtype=np.float32)
        print("  shift used:", np.round(M[:, 2], 1).tolist())
    h, w = A.shape
    red1 = cv2.warpAffine(red, M, (w, h), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    dis = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM)
    f = dis.calc(A, g(red1), None)
    for k in range(2): f[..., k] = gaussian_filter(f[..., k], 28)
    mf = FLOW_CAP.get(CUR_KEY[0], MAX_FLOW)
    mag = np.sqrt((f ** 2).sum(-1)); f *= np.minimum(1, mf / np.maximum(mag, 1e-3))[..., None]
    xs, ys = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32))
    out = cv2.remap(red1, xs + f[..., 0], ys + f[..., 1], cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    return out, float(np.sqrt((f ** 2).sum(-1)).mean()), M


def load_aligned(key, i):
    d = src_dir(key)
    lay = np.asarray(Image.open(os.path.join(d, "%s-w%d-layout.png" % (key, i))).convert("RGB"))
    red = np.asarray(Image.open(redraw_path(key, i)).convert("RGB").resize(LAYOUT_SIZE, Image.LANCZOS))
    out, mf, M = align(red, lay)
    print("window %d: affine %s, mean flow %.1f px" % (i, np.round(M, 3).tolist(), mf))
    return Image.fromarray(out)


def ramp(n, lo_fade, hi_fade):
    """1-D weight over n px: rises over lo_fade px at the start, falls over hi_fade px at the end."""
    x = np.arange(n, dtype=np.float32) + 0.5
    a = np.ones(n, np.float32)
    if lo_fade: a = np.minimum(a, x / lo_fade)
    if hi_fade: a = np.minimum(a, (n - x) / hi_fade)
    return np.clip(a, 0, 1)


def install(key):
    CUR_KEY[0] = key
    tw, th, _, _, _, wins = cfg(key)
    W, H = tw * T, th * T
    acc = np.zeros((H, W, 3), np.float32); wsum = np.zeros((H, W), np.float32)
    base = np.asarray(Image.open(before_path(key)).convert("RGB")).astype(np.float32)
    for i, (x0, y0, w, h) in enumerate(wins):
        p = redraw_path(key, i)
        if not p: raise SystemExit("missing redraw for window %d" % i)
        print("window", i, os.path.basename(p))
        im = np.asarray(load_aligned(key, i).resize((w * T, h * T), Image.LANCZOS)).astype(np.float32)
        if key in NARROW_SEAM: im = class_match(key, i, im, wins)
        X0, Y0 = x0 * T, y0 * T
        # fade only on sides that overlap another window: width = the overlap with that neighbour
        def ov(side):
            best = 0
            for j, (a, b, c, d) in enumerate(wins):
                if j == i: continue
                if side in "lr" and not (b < y0 + h and b + d > y0): continue
                if side in "tb" and not (a < x0 + w and a + c > x0): continue
                if side == "l" and a < x0 < a + c: best = max(best, a + c - x0)
                if side == "r" and a < x0 + w < a + c: best = max(best, x0 + w - a)
                if side == "t" and b < y0 < b + d: best = max(best, b + d - y0)
                if side == "b" and b < y0 + h < b + d: best = max(best, y0 + h - b)
            return best * T
        wx = ramp(w * T, ov("l"), ov("r")); wy = ramp(h * T, ov("t"), ov("b"))
        if key in NARROW_SEAM:   # Clover V5: fade only over a ~2-tile band in the middle of each overlap (a 6-tile cross-fade ghosted mismatched cliffs / stairs)
            band = NARROW_SEAM[key]
            wx = np.clip((wx - 0.5) / band + 0.5, 0, 1); wy = np.clip((wy - 0.5) / band + 0.5, 0, 1)
        wgt = (wy[:, None] * wx[None, :]); wgt = wgt * wgt * (3 - 2 * wgt)
        sl = (slice(Y0, Y0 + h * T), slice(X0, X0 + w * T))
        placed = wsum[sl] > 0.05
        if placed.sum() > 1000:     # colour-match to what earlier windows already put there
            cur = acc[sl][placed] / wsum[sl][placed][:, None]; new = im[placed]
            if key in NARROW_SEAM:   # tone handled below (global gain + seam smoothing): the std match turned plain-meadow windows pink
                pass
            else:
                im = (im - new.mean(0)) / (new.std(0) + 1e-3) * cur.std(0) + cur.mean(0)
        acc[sl] += im * wgt[..., None]; wsum[sl] += wgt
    hole = wsum < 1e-4
    out = np.where(hole[..., None], base, acc / np.maximum(wsum, 1e-4)[..., None])
    if key in NARROW_SEAM: out = smooth_seams(out, wins)
    write_ground(key, Image.fromarray(np.clip(out, 0, 255).astype(np.uint8)))


REF_MEAN = {}
CLASS_STATS = {}


def class_masks(key, x0, y0, w, h):
    """Soft per-class pixel masks of a window from the map rows: water (w / B), grass (g h m b e n), stone terraces (r), road (d)."""
    import cv2
    cs = open(os.path.join(ROOT, "Assets", "Scripts", "Maps", CS[key]), encoding="utf-8").read()
    i = cs.index("string[] Rows"); rows = re.findall(r'"([^"]+)"', cs[i:cs.index("};", i)])
    out = {}
    for name, chars in (("water", "w"), ("grass", "ghmben"), ("stone", "r"), ("road", "d")):
        m = np.array([[1.0 if rows[y][x] in chars else 0.0 for x in range(x0, x0 + w)] for y in range(y0, y0 + h)], np.float32)
        out[name] = cv2.erode(cv2.resize(m, (w * T, h * T), interpolation=cv2.INTER_NEAREST), np.ones((T // 2, T // 2), np.uint8))
    return out


def class_match(key, i, im, wins):
    """Clover V5 seams: the same material looked different window to window (water cyan / blue / pale, grass yellow / green). Per material class,
    per channel, the window's mean / std is mapped to the median over all windows; the transforms are blended with soft class masks."""
    import cv2
    if key not in CLASS_STATS:
        st = []
        for j, (x0, y0, w, h) in enumerate(wins):
            img = np.asarray(load_aligned(key, j).resize((w * T, h * T), Image.LANCZOS)).astype(np.float32)
            ms = class_masks(key, x0, y0, w, h)
            st.append({c: (img[m > 0.5].mean(0), img[m > 0.5].std(0)) if (m > 0.5).sum() > 2000 else None for c, m in ms.items()})
        tgt = {}
        for c in ("water", "grass", "stone", "road"):
            v = [x[c] for x in st if x[c] is not None]
            if v: tgt[c] = (np.median([a for a, b in v], 0), np.median([b for a, b in v], 0))
        CLASS_STATS[key] = (st, tgt)
    st, tgt = CLASS_STATS[key]
    x0, y0, w, h = wins[i]
    ms = class_masks(key, x0, y0, w, h)
    acc = np.zeros_like(im); wsum = np.zeros(im.shape[:2], np.float32)
    for c, m in ms.items():
        if st[i][c] is None or c not in tgt: continue
        (mu, sd), (tm, ts) = st[i][c], tgt[c]
        k = np.clip(ts / (sd + 1e-3), 0.8, 1.25)
        mapped = (im - mu) * k + tm
        sm = cv2.GaussianBlur(m, (0, 0), 0.6 * T)
        acc += mapped * sm[..., None]; wsum += sm
    rest = np.clip(1 - wsum, 0, 1)
    g = st[i].get("grass"); gt = tgt.get("grass")
    other = im + (gt[0] - g[0]) * 0.7 if g is not None and gt is not None else im   # cliffs / unknown: follow the grass shift
    return (acc + other * rest[..., None]) / (wsum + rest + 1e-6)[..., None]


def smooth_seams(out, wins):
    """Clover V5: remaining tone steps along window seams. Low-frequency part only: near every seam (centre line of each overlap, +-4 tiles)
    the 1.5-tile blur of the image is replaced by its 6-tile blur, detail (image - 1.5-tile blur) is kept, so lines and texture stay sharp."""
    import cv2
    H, W = out.shape[:2]
    m = np.zeros((H, W), np.float32)
    xs = sorted(set(x for x, _, _, _ in wins)); ys = sorted(set(y for _, y, _, _ in wins))
    for a, b in zip(xs, xs[1:]):
        c = (b + (xs[0] + wins[0][2]) - xs[0] + a) / 2.0 if False else (b + a + wins[0][2]) / 2.0   # centre of the overlap [b, a + w]
        m[:, int((c - 0.5) * T):int((c + 0.5) * T)] = 1
    for a, b in zip(ys, ys[1:]):
        c = (b + a + wins[0][3]) / 2.0
        m[int((c - 0.5) * T):int((c + 0.5) * T), :] = 1
    m = np.clip(cv2.GaussianBlur(m, (0, 0), 3.0 * T) * 2.6, 0, 1)
    low = cv2.GaussianBlur(out, (0, 0), 2.5 * T)
    wide = cv2.GaussianBlur(out, (0, 0), 10 * T)
    return out - low + low * (1 - m[..., None]) + wide * m[..., None]


def check(key):
    CUR_KEY[0] = key
    os.makedirs(REF, exist_ok=True); d = src_dir(key)
    for i in range(len(cfg(key)[5])):
        p = redraw_path(key, i)
        if not p: continue
        a = Image.open(os.path.join(d, "%s-w%d-layout.png" % (key, i))).convert("RGB"); b = load_aligned(key, i)
        o = os.path.join(REF, "%s-w%d-blend50-over-layout.jpg" % (key, i)); Image.blend(a, b, 0.5).save(o, quality=85); print(o)


def sheet(key):
    os.makedirs(REF, exist_ok=True)
    a = Image.open(before_path(key)).convert("RGB"); b = read_ground(key)
    for im in (a, b): im.thumbnail((1100, 1100))
    S = Image.new("RGB", (a.width * 2 + 12, a.height + 28), (24, 24, 30)); dr = ImageDraw.Draw(S)
    S.paste(a, (0, 28)); S.paste(b, (a.width + 12, 28))
    dr.text((8, 8), "TRUOC (chinh mau 19/11)  " + key, fill=(255, 255, 255)); dr.text((a.width + 20, 8), "SAU (ChatGPT ve lai RO Soft Fantasy 20/11)", fill=(255, 255, 255))
    o = os.path.join(REF, "%s-before-after.jpg" % key); S.save(o, quality=86); print(o)


CS = {"willowbrook-meadows": "WillowbrookMeadowsMap.cs", "frost-hollow": "FrostHollowLayout.cs", "sunbreak-foothills": "SunbreakFoothillsMap.cs",
      "scorpion-gorge": "ScorpionGorgeMap.cs", "thatch-village": "ThatchVillageMap.cs", "bramblewood-forest": "BramblewoodForestMap.cs",
      "rootburrow": "RootburrowMap.cs", "sunspire-oasis": "SunspireOasisMap.cs", "amber-dunes": "AmberDunesMap.cs", "emberfen-marsh": "EmberfenMarshMap.cs",
      "frostfang-den": "FrostfangDenMap.cs", "thornheart-chamber": "ThornheartChamberMap.cs", "clover-meadows": "TauCloverMeadowsMap.cs"}


def solids(key):
    """Red = blocked row tile (the map's solid chars) over the NEW ground, grid every tile, numbers every 5: check stairs, bridges, portals."""
    cs = open(os.path.join(ROOT, "Assets", "Scripts", "Maps", CS[key]), encoding="utf-8").read()
    i = cs.index("string[] Rows"); body = cs[i:cs.index("};", i)]
    rows = re.findall(r'"([^"]+)"', body)
    solid = set(re.search(r'base\(Rows, "(\w+)"\)', cs).group(1))
    g = read_ground(key).convert("RGBA")
    ov = Image.new("RGBA", g.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in solid: d.rectangle((x * T, y * T, x * T + T - 1, y * T + T - 1), fill=(255, 0, 0, 90))
    for x in range(0, g.width, T): d.line((x, 0, x, g.height), fill=(0, 0, 0, 50))
    for y in range(0, g.height, T): d.line((0, y, g.width, y), fill=(0, 0, 0, 50))
    for x in range(0, len(rows[0]), 5):
        for y in range(0, len(rows), 5): d.text((x * T + 3, y * T + 3), "%d,%d" % (x, y), fill=(255, 255, 255, 255))
    out = Image.alpha_composite(g, ov).convert("RGB")
    if out.width > 3000: out = out.resize((out.width // 2, out.height // 2), Image.LANCZOS)
    os.makedirs(REF, exist_ok=True); o = os.path.join(REF, "%s-solids.jpg" % key); out.save(o, quality=85); print(o, len(rows[0]), "x", len(rows))


if __name__ == "__main__":
    if len(sys.argv) < 3 or sys.argv[2] not in MAPS: raise SystemExit(__doc__ + "\nmaps: " + ", ".join(MAPS))
    {"layout": layout, "install": install, "check": check, "sheet": sheet, "solids": solids}[sys.argv[1]](sys.argv[2])
