"""Willowbrook Village V7 "painted" (27/11/2026): the whole village is ONE ChatGPT painting, houses / well / stalls / fences / trees painted in,
like the old Oakhaven / Thatchwick Village (commit 3400013d, Tools/build-map-backdrop.py). The map is 48 x 32 tiles; a single 1536x1024 painting
is only 32 px / tile at 48 x 32 (the map size where the painted ~70 px doors are ~1.3x the 1.64-tile hero), so the approved MASTER painting
is the layout and ChatGPT redraws it in 2 x 2 windows of 56.25 % x 56.25 % of the picture (27 x 18 tiles, 12.5 % overlaps, ~57 px / tile ~ 1:1 on screen).
Collision rows are classified by eye from the painting (grid + solids images).

    python Tools/build-willowbrook-village-painted.py master          # master -> layout ground (64 px / tile) + 4 window layouts to send to ChatGPT
    python Tools/build-willowbrook-village-painted.py install         # align each redraw onto its window layout, blend, write ground chunks + minimap
    python Tools/build-willowbrook-village-painted.py check           # 50 % blend of each aligned redraw over its layout
    python Tools/build-willowbrook-village-painted.py grid            # numbered tile grid of the installed ground (4 zoomed quadrants) for the rows
    python Tools/build-willowbrook-village-painted.py solids          # red = solid tile of the rows in TauWillowbrookVillageMap.cs, NPC / portal / start marks

V8 capital (78 x 52, 3 x 3 windows): sources in Assets/ArtLibrary/maps/taurus/village-v8-capital/: village-v8-master-chatgpt-<N>.png,
village-v8-w<i>-chatgpt-<N>.png (highest N wins;
a window without a redraw falls back to the master crop). Alignment = affine ECC + smoothed DIS optical flow (same method as
Tools/install-map-ro-redraw-windows.py, copied so the shared tool can change under the Clover work without breaking this one).
"""
import glob, os, re, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
V = "village-v8"                          # V8 "capital" (27/11/2026, user: "thành 1 cái kinh thành"); V7 sources stay in village-v7-painted/
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", V + "-capital")
TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
FULL = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "ground", "tau-willowbrook-village-ground-full.jpg")
REF = os.path.join(ROOT, "docs", "reference", "world-design", V + "-capital")
CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "TauWillowbrookVillageMap.cs")
NAME = "tau-willowbrook-village-ground"
ROWS_MODULE = "willowbrook_village_v8_rows"
# Second painted map on the same pipeline (28/11/2026): Aurelith Capital (96 x 64, approved master aurelith-capital-v6-city-gates, user: "ok duyệt
# aurelith bản có cổng, dựng vào game đi"). Pick it with a trailing "aurelith" argument: python Tools/build-willowbrook-village-painted.py <cmd> aurelith
MAP_KEY = sys.argv[2] if len(sys.argv) > 2 and sys.argv[2] in ("aurelith", "clockwork", "judgement", "galecrest", "archery", "reef", "nacreveil", "nameless", "ruins", "nullstar", "solara", "dunes") else "willowbrook"
if MAP_KEY == "aurelith":
    V = "aurelith-capital"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aurelith", "capital")
    FULL = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aurelith", "ground", "aurelith-capital-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "aurelith-capital")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "AurelithCapitalMap.cs")
    NAME = "aurelith-capital-ground"
    ROWS_MODULE = "aurelith_capital_rows"
W, H, T = 96, 64, 64                      # tiles, px per tile in the game texture (user: "cho nó to lên, hiện tại nhỏ quá")
CHUNKS = (4, 4)                           # (rows, cols) of ground chunks: 1536 x 1024 each
# windows as (x0, y0, w, h) in px of the 3072 x 2048 ground (27 x 18 tiles = 56.25 % of the picture each, the crops sent to ChatGPT)
# 3 x 3 windows of 36 x 24 tiles (6 / 4-tile overlaps, ChatGPT redraws each at 1536 x 1024 = 42.7 px / tile; districts V8.2, 96 x 64)
WINDOWS = [(x * 64, y * 64, 36 * 64, 24 * 64) for y in (0, 20, 40) for x in (0, 30, 60)]
# Third painted map (05/12/2026): Clockwork Outskirts, the Libra hunting map north of Aurelith (72 x 48, Lv 43-50; ChatGPT design
# docs/reference/world-design/clockwork-outskirts/). 2 x 2 windows of 39 x 26 tiles (6 / 4-tile overlaps, ~39 px / tile in the redraws).
if MAP_KEY == "clockwork":
    V = "clockwork-outskirts"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "libra", "clockwork-outskirts")
    FULL = os.path.join(SRC, "ground", "clockwork-outskirts-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "clockwork-outskirts")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "ClockworkOutskirtsMap.cs")
    NAME = "clockwork-outskirts-ground"
    ROWS_MODULE = "clockwork_outskirts_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Fourth painted map (05/12/2026): Hall of Judgement, the Libra dungeon (Lv 50) behind Clockwork Outskirts' NW stone arch; same pipeline / windows
# as Clockwork (ChatGPT design docs/reference/world-design/hall-of-judgement/).
if MAP_KEY == "judgement":
    V = "hall-of-judgement"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "libra", "hall-of-judgement")
    FULL = os.path.join(SRC, "ground", "hall-of-judgement-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "hall-of-judgement")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "HallOfJudgementMap.cs")
    NAME = "hall-of-judgement-ground"
    ROWS_MODULE = "hall_of_judgement_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Fifth painted map (05/12/2026): Galecrest Frontier, the first Sagittarius hunting map (Lv 51-56) east of Clockwork Outskirts; same pipeline / windows
# as Clockwork (ChatGPT design docs/reference/world-design/galecrest-frontier/).
if MAP_KEY == "galecrest":
    V = "galecrest-frontier"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "sagittarius", "galecrest-frontier")
    FULL = os.path.join(SRC, "ground", "galecrest-frontier-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "galecrest-frontier")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "GalecrestFrontierMap.cs")
    NAME = "galecrest-frontier-ground"
    ROWS_MODULE = "galecrest_frontier_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Sixth painted map (05/12/2026): Celestial Archery Grounds, the Sagittarius dungeon (Lv 54-57) behind Galecrest Frontier's east gate: a FLAT horizontal
# circuit (west gate -> arrow corridor with north / south range loops -> rectangular boss court, no stairs; ChatGPT design docs/reference/world-design/celestial-archery-grounds/).
if MAP_KEY == "archery":
    V = "celestial-archery-grounds"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "sagittarius", "celestial-archery-grounds")
    FULL = os.path.join(SRC, "ground", "celestial-archery-grounds-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "celestial-archery-grounds")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "CelestialArcheryGroundsMap.cs")
    NAME = "celestial-archery-grounds-ground"
    ROWS_MODULE = "celestial_archery_grounds_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Seventh painted map (05/12/2026): Lunar Reef Temple, the Cancer dungeon (Lv 24-27), a sunken coral sanctuary on the sea floor: "zones linked by narrow ways"
# (Pearl Reef -> Tidal Chamber -> Moonlit Trench -> Lunar Sanctum boss court on a ledge over the abyss; ChatGPT design docs/reference/world-design/lunar-reef-temple/).
if MAP_KEY == "reef":
    V = "lunar-reef-temple"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "cancer", "lunar-reef-temple")
    FULL = os.path.join(SRC, "ground", "lunar-reef-temple-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "lunar-reef-temple")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "LunarReefTempleMap.cs")
    NAME = "lunar-reef-temple-ground"
    ROWS_MODULE = "lunar_reef_temple_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Eighth painted map (05/12/2026): Nacreveil Palace, the Cancer mermaid palace village on the sea floor (no monsters), user: "design nó thành 1 mermaid palace";
# ChatGPT placed it below Pearlharbor's harbour (tidal barrier gate, south) with a royal shell gate east toward Lunar Reef Temple, layout "closed loop"
# (docs/reference/world-design/nacreveil-palace/).
if MAP_KEY == "nacreveil":
    V = "nacreveil-palace"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "cancer", "nacreveil-palace")
    FULL = os.path.join(SRC, "ground", "nacreveil-palace-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "nacreveil-palace")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "NacreveilPalaceMap.cs")
    NAME = "nacreveil-palace-ground"
    ROWS_MODULE = "nacreveil_palace_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# XIII Ophiuchus "The Forgotten Realm" (06/12/2026, endgame Lv90; user: "thêm 1 agent làm các map cuối tinh vệ 13 và cả quái", town + 2 hunting maps only; ChatGPT design
# docs/reference/world-design/xiii-forgotten-realm/xiii-region-design-chatgpt.txt): Nameless Sanctuary (town), Ruins of the First World (field A), Nullstar Wastes (field B + Worldbreaker).
XIII = {"nameless": ("nameless-sanctuary", "NamelessSanctuaryMap", "nameless_sanctuary_rows"),
        "ruins": ("ruins-of-the-first-world", "RuinsOfTheFirstWorldMap", "ruins_of_the_first_world_rows"),
        "nullstar": ("nullstar-wastes", "NullstarWastesMap", "nullstar_wastes_rows")}
if MAP_KEY in XIII:
    V, _cls, ROWS_MODULE = XIII[MAP_KEY]
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "ophiuchus", V)
    FULL = os.path.join(SRC, "ground", V + "-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "xiii-forgotten-realm", V)
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", _cls + ".cs")
    NAME = V + "-ground"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Leo "Solara Desert" (07/12/2026, Lv72-78; ChatGPT design docs/reference/world-design/leo-solara-desert/leo-region-design-chatgpt.txt, user approved the
# concepts and asked for them to be built): Solara Oasis, the safe oasis trade city (approved master solara-oasis-master-chatgpt-3, 72 x 48).
if MAP_KEY == "solara":
    V = "solara-oasis"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "leo", V)
    FULL = os.path.join(SRC, "ground", V + "-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "leo-solara-desert", V)
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "SolaraOasisMap.cs")
    NAME = V + "-ground"
    ROWS_MODULE = "solara_oasis_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Leo hunting map (07/12/2026, Lv72-78): Gilded Dunes, the open desert battlefield south of Solara Oasis (approved master gilded-dunes-master-chatgpt-3, 72 x 48).
if MAP_KEY == "dunes":
    V = "gilded-dunes"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "leo", V)
    FULL = os.path.join(SRC, "ground", V + "-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "leo-solara-desert", V)
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "GildedDunesMap.cs")
    NAME = V + "-ground"
    ROWS_MODULE = "gilded_dunes_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
# Aries hunting map (07/12/2026, Lv68-71): Embermaw Caldera, basalt islands in a magma lake west of Solara Oasis (ChatGPT design
# docs/reference/world-design/aries-embermaw-caldera/). Picked with a trailing "embermaw" argument (own check, so the shared tuple above stays untouched).
if len(sys.argv) > 2 and sys.argv[2] == "embermaw":
    MAP_KEY = "embermaw"
    V = "embermaw-caldera"
    SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aries", V)
    FULL = os.path.join(SRC, "ground", V + "-ground-full.jpg")
    REF = os.path.join(ROOT, "docs", "reference", "world-design", "aries-embermaw-caldera")
    CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "EmbermawCalderaMap.cs")
    NAME = V + "-ground"
    ROWS_MODULE = "embermaw_caldera_rows"
    W, H = 72, 48
    CHUNKS = (2, 3)
    WINDOWS = [(x * 64, y * 64, 39 * 64, 26 * 64) for y in (0, 22) for x in (0, 33)]
GW, GH = W * T, H * T
LAYOUT = (1536, 1024)
SEAM_BAND = 0.2                          # share of each overlap the cross-fade uses (houses ghost on a wide fade)
MAX_FLOW = 24.0
# Aurelith (04/12/2026, user: "có 1 số chỗ trên map bị biến dạng méo mó"): the DIS flow bent lamp posts / curbs and made the flat paving grid wavy
# (it reads false motion on uniform paving and drags objects ChatGPT moved, up to the 24 px cap). Aurelith = affine ECC only (rigid, ~identity);
# where a redraw moved things the rows follow the redraw instead (Tools/aurelith_capital_rows.py), never a non-rigid warp.
NO_FLOW = MAP_KEY in ("aurelith", "clockwork", "judgement", "galecrest", "archery", "reef", "nacreveil", "nameless", "ruins", "nullstar", "solara", "dunes")   # Clockwork: rigid too (same lesson)
NO_FLOW = NO_FLOW or MAP_KEY == "embermaw"
MINIMAP_PX = 12


def latest(pattern):
    fs = glob.glob(os.path.join(SRC, pattern))
    return max(fs, key=lambda f: int(re.search(r"-(\d+)\.png$", f).group(1))) if fs else None


def layout_ground_path(): return os.path.join(SRC, V + "-layout-ground.png")


def window_layout_path(i): return os.path.join(SRC, (V + "-w%d-layout.png") % i)


def cmd_master():
    p = latest(V + "-master-chatgpt-*.png")
    if not p: raise SystemExit("no master in " + SRC)
    m = Image.open(p).convert("RGB")
    print("master", os.path.basename(p), m.size)
    g = m.resize((W * T, H * T), Image.LANCZOS); g.save(layout_ground_path())
    for i, (x0, y0, w, h) in enumerate(WINDOWS):
        g.crop((x0, y0, x0 + w, y0 + h)).resize(LAYOUT, Image.LANCZOS).save(window_layout_path(i)); print(window_layout_path(i))


def align(red, lay):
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
    if abs(M[0, 0] - 1) > 0.08 or abs(M[1, 1] - 1) > 0.08 or abs(M[0, 1]) > 0.06 or abs(M[1, 0]) > 0.06 or abs(M[0, 2]) > 60 or abs(M[1, 2]) > 60:
        print("  affine rejected:", np.round(M, 3).tolist()); M = np.eye(2, 3, dtype=np.float32)
    h, w = A.shape
    red1 = cv2.warpAffine(red, M, (w, h), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    if NO_FLOW:
        return red1, 0.0, M, np.zeros((h, w, 2), np.float32)
    f = cv2.DISOpticalFlow_create(cv2.DISOPTICAL_FLOW_PRESET_MEDIUM).calc(A, g(red1), None)
    for k in range(2): f[..., k] = gaussian_filter(f[..., k], 28)
    mag = np.sqrt((f ** 2).sum(-1)); f *= np.minimum(1, MAX_FLOW / np.maximum(mag, 1e-3))[..., None]
    xs, ys = np.meshgrid(np.arange(w, dtype=np.float32), np.arange(h, dtype=np.float32))
    out = cv2.remap(red1, xs + f[..., 0], ys + f[..., 1], cv2.INTER_LINEAR, borderMode=cv2.BORDER_REFLECT)
    return out, float(np.sqrt((f ** 2).sum(-1)).mean()), M, f


def warp_sharp(src, M, f, size):
    """The same affine + flow as align(), applied ONCE to the native ChatGPT redraw at the final size with Lanczos (27/11/2026, user:
    "sao cũng xài hình mà bên frost hollow nét, còn bên cái làng nhìn mờ"): the old path resampled 3-4 times (redraw -> layout size ->
    warpAffine linear -> remap linear -> Lanczos up 1.5x) and lost ~2/3 of the edge contrast (edge variance 1541 -> 400)."""
    import cv2
    W2, H2 = size; h, w = f.shape[:2]; s = W2 / w
    xs, ys = np.meshgrid(np.arange(W2, dtype=np.float32), np.arange(H2, dtype=np.float32))
    px = xs + cv2.resize(f[..., 0], (W2, H2)) * s; py = ys + cv2.resize(f[..., 1], (W2, H2)) * s   # flow: final px -> affine-warped px
    qx = M[0, 0] * px + M[0, 1] * py + M[0, 2] * s; qy = M[1, 0] * px + M[1, 1] * py + M[1, 2] * s   # inverse affine (translation in final px)
    k = src.shape[1] / W2
    return cv2.remap(src, qx * k, qy * k, cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT)


def window_image(i):
    """Aligned redraw of window i at layout size, or the layout itself when there is no redraw yet."""
    lay = np.asarray(Image.open(window_layout_path(i)).convert("RGB"))
    p = latest((V + "-w%d-chatgpt-*.png") % i)
    if not p:
        print("window %d: no redraw, master crop used" % i); return lay
    red = np.asarray(Image.open(p).convert("RGB").resize(LAYOUT, Image.LANCZOS))
    out, mf, M, f = align(red, lay)
    print("window %d: %s affine %s mean flow %.1f px" % (i, os.path.basename(p), np.round(M, 3).tolist(), mf))
    return out


def window_image_sharp(i, size):
    """Window i aligned like window_image() but warped once from the native redraw straight to `size` (the game px of the window)."""
    p = latest((V + "-w%d-chatgpt-*.png") % i)
    if not p:
        lay = Image.open(window_layout_path(i)).convert("RGB"); print("window %d: no redraw, master crop used" % i)
        return np.asarray(lay.resize(size, Image.LANCZOS))
    src = Image.open(p).convert("RGB")
    lay = np.asarray(Image.open(window_layout_path(i)).convert("RGB"))
    _, mf, M, f = align(np.asarray(src.resize(LAYOUT, Image.LANCZOS)), lay)
    print("window %d: %s affine %s mean flow %.1f px (sharp warp)" % (i, os.path.basename(p), np.round(M, 3).tolist(), mf))
    return warp_sharp(np.asarray(src), M, f, size)


def ramp(n, lo, hi):
    x = np.arange(n, dtype=np.float32) + 0.5
    a = np.ones(n, np.float32)
    if lo: a = np.minimum(a, x / lo)
    if hi: a = np.minimum(a, (n - x) / hi)
    return np.clip(a, 0, 1)


def overlap(i, side):
    x0, y0, w, h = WINDOWS[i]; best = 0
    for j, (a, b, c, d) in enumerate(WINDOWS):
        if j == i: continue
        if side in "lr" and not (b < y0 + h and b + d > y0): continue
        if side in "tb" and not (a < x0 + w and a + c > x0): continue
        if side == "l" and a < x0 < a + c: best = max(best, a + c - x0)
        if side == "r" and a < x0 + w < a + c: best = max(best, x0 + w - a)
        if side == "t" and b < y0 < b + d: best = max(best, b + d - y0)
        if side == "b" and b < y0 + h < b + d: best = max(best, y0 + h - b)
    return best


# Aurelith (04/12/2026): where one redraw moved / invented things (w5 top-left: ChatGPT drew its own plaza curb, lamps, a tree + bench group and
# dropped the Guild front stairs; neighbours w1 / w2 / w4 follow the master), the plain seam blend half-showed both versions (ghost tree, lamps cut
# in half). OWN = (source, x0, y0, x1, y1) in tiles, applied in order over the blend with a FEATHER-tile soft edge: source = a window index (that
# window's aligned redraw, must cover the rect) or "m<k>" (master layout crop: right shapes, so the rows stay valid, but 16 px / tile upscaled 4x;
# on plain paving it borrows the crisp grout / texture of window k's redraw at the same spot, elsewhere a light unsharp mask).
OWN = []
FEATHER = 0.5
if MAP_KEY == "aurelith":
    OWN = [
        (4, 60, 22, 66, 37.2),        # w4 (= master) keeps the plaza edge west of the station instead of w5's moved curb / tree + bench group
        (2, 60, 20, 79, 23.8),        # w2 (= master) keeps the Guild front sidewalk + front stairs down to the street
        ("m5", 64.5, 23.8, 78, 27.6),  # street in front of the Guild + plaza corner: only w5 covers it and w5 diverges there
        ("m5", 64.5, 27.6, 71.1, 28.6),  # plaza curb corner (hides w5's own curb stub) ...
        ("m5", 64.5, 28.6, 70.4, 37.2),  # ... the curb + lamp down to the canopy (w5 has no curb there; the master lamp at x 70.9 is left out)
    ]


def own_mask(x0, y0, x1, y1):
    """Feathered 0..1 mask of a tile rect at ground px."""
    f = FEATHER * T
    xs = np.arange(GW, dtype=np.float32) + 0.5; ys = np.arange(GH, dtype=np.float32) + 0.5
    mx = np.clip(np.minimum(xs - (x0 * T - f / 2), (x1 * T + f / 2) - xs) / f, 0, 1)
    my = np.clip(np.minimum(ys - (y0 * T - f / 2), (y1 * T + f / 2) - ys) / f, 0, 1)
    m = my[:, None] * mx[None, :]
    return m * m * (3 - 2 * m)


def cmd_install():
    import cv2
    acc = np.zeros((GH, GW, 3), np.float32); wsum = np.zeros((GH, GW), np.float32)
    ref = np.asarray(Image.open(layout_ground_path()).convert("RGB")).astype(np.float32)
    toned = {}
    for i, (x0, y0, w, h) in enumerate(WINDOWS):
        im = window_image_sharp(i, (w, h)).astype(np.float32)
        sl = (slice(y0, y0 + h), slice(x0, x0 + w))
        # tone: match each window's mean / std per channel to the master crop (all windows share the master's light and palette)
        lay = ref[sl]
        im = (im - im.mean((0, 1))) / (im.std((0, 1)) + 1e-3) * lay.std((0, 1)) + lay.mean((0, 1))
        if any(o[0] in (i, "m%d" % i) for o in OWN): toned[i] = im
        wx = ramp(w, overlap(i, "l"), overlap(i, "r")); wy = ramp(h, overlap(i, "t"), overlap(i, "b"))
        wx = np.clip((wx - 0.5) / SEAM_BAND + 0.5, 0, 1); wy = np.clip((wy - 0.5) / SEAM_BAND + 0.5, 0, 1)
        wgt = wy[:, None] * wx[None, :]; wgt = wgt * wgt * (3 - 2 * wgt)
        acc[sl] += im * wgt[..., None]; wsum[sl] += wgt
    out = acc / np.maximum(wsum, 1e-4)[..., None]
    for src, x0, y0, x1, y1 in OWN:
        m = own_mask(x0, y0, x1, y1)[..., None]
        if isinstance(src, str):
            k = int(src[1:]); wx0, wy0, w, h = WINDOWS[k]
            full = ref + 0.6 * (ref - cv2.GaussianBlur(ref, (0, 0), 2.0))   # light unsharp mask
            red = out.copy(); red[wy0:wy0 + h, wx0:wx0 + w] = toned[k]
            hf = red - cv2.GaussianBlur(red, (0, 0), 4.0)                     # crisp paving grout of the redraw
            lum = lambda a: cv2.GaussianBlur(a.mean(-1), (0, 0), 1.5)
            sd = lambda a: np.sqrt(np.maximum(cv2.GaussianBlur(lum(a) ** 2, (0, 0), 10) - cv2.GaussianBlur(lum(a), (0, 0), 10) ** 2, 0))
            flat = np.clip((14 - sd(ref)) / 6, 0, 1) * np.clip((22 - sd(red)) / 8, 0, 1)   # plain paving in BOTH (no curb / lamp / planter)
            flat = cv2.GaussianBlur(flat.astype(np.float32), (0, 0), 6)[..., None]
            full = full * (1 - flat) + (cv2.GaussianBlur(ref, (0, 0), 4.0) + hf) * flat
        else:
            wx0, wy0, w, h = WINDOWS[src]; full = out.copy(); full[wy0:wy0 + h, wx0:wx0 + w] = toned[src]
            assert wx0 <= x0 * T and x1 * T <= wx0 + w and wy0 <= y0 * T and y1 * T <= wy0 + h, "OWN rect outside window %d" % src   # feather past the edge blends the blend with itself
        out = out * (1 - m) + full * m
    out = np.clip(out, 0, 255).astype(np.uint8)
    Image.fromarray(out).save(UNGRADED)
    write_ground(Image.fromarray(grade(out)))


UNGRADED = os.path.join(SRC, V + "-blended-ungraded.png")
# "Thatchwick Soft Pastoral" grade (user 27/11: "màu rực quá... quá nhiều chi tiết... tui vẫn thích tông màu của làng Thatchwick hơn";
# ChatGPT's color grading V2, docs/reference/world-design/village-v7-painted/palette-too-saturated-chatgpt.txt). Tuned so the walkable
# picture lands near the old Thatchwick painting's numbers (mean HSV saturation ~0.38, luminance ~0.65, luminance std ~0.17);
# V2.1 after ChatGPT's 9,0/10: brightness -2 %, contrast +3 %, grout / fine detail -10 %, pink and yellow -5 %.
GRADE = dict(sat=0.75, green=0.80, orange=0.90, pink=0.80, yellow=0.95, blue=0.78, contrast=0.85, bright=0.055, highlights=0.18, shadows=0.15,
             fine=0.65, mid=0.82, warm=(1.02, 1.0, 0.965), sand_hue=9.0, sand_dim=0.05)
# V8 capital: ChatGPT painted it already calm (ungraded sat 0.36 / lum 0.63 / std 0.17 = Thatchwick numbers), so only a light pass:
# a little less green / detail glare, no global desaturation, no sand hue shift (the paving is already beige). V7 used GRADE above.
GRADE = dict(sat=0.97, green=0.92, orange=1.0, pink=0.92, yellow=0.97, blue=0.92, contrast=0.96, bright=0.015, highlights=0.10, shadows=0.08,
             fine=1.0, mid=1.0, warm=(1.01, 1.0, 0.985), sand_hue=0.0, sand_dim=0.0)   # detail damping off 27/11: crisp like Frost Hollow 2D


def grade(rgb8):
    import cv2
    g = GRADE
    a = rgb8.astype(np.float32) / 255.0
    # fewer competing tiny details (grout lines, petals, pebbles): damp fine (< ~1.5 px) and mid (~1.5-7 px) detail, keep the large forms
    b1 = cv2.GaussianBlur(a, (0, 0), 1.3); b2 = cv2.GaussianBlur(a, (0, 0), 7.0)
    a = b2 + (b1 - b2) * g["mid"] + (a - b1) * g["fine"]
    a = np.clip(a, 0, 1)
    hsv = cv2.cvtColor(a, cv2.COLOR_RGB2HSV)   # H in degrees 0-360, S / V 0-1 for float input
    h = hsv[..., 0]
    def band(lo, hi, soft=15.0):
        return np.clip(np.minimum(h - lo + soft, hi - h + soft) / soft, 0, 1)
    k = g["sat"] * (1 - (1 - g["green"]) * band(60, 170)) * (1 - (1 - g["orange"]) * band(15, 45)) * (1 - (1 - g["pink"]) * band(270, 345)) * (1 - (1 - g["blue"]) * band(200, 250)) * (1 - (1 - g["yellow"]) * band(45, 62, 8.0))
    hsv[..., 1] *= k
    # pink-orange paving / dirt (ChatGPT: plaza #E8AF8D -> beige #E5CBA8): turn the hue ~9 deg toward sand and take the glare off
    sand = band(2, 30, 8.0) * np.clip((hsv[..., 2] - 0.55) / 0.2, 0, 1)
    hsv[..., 0] = h + g["sand_hue"] * sand
    hsv[..., 2] *= 1 - g["sand_dim"] * sand
    a = cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB)
    lum = (a * np.array([0.299, 0.587, 0.114], np.float32)).sum(-1, keepdims=True)
    new = 0.5 + (lum - 0.5) * g["contrast"] + g["bright"]
    new = new - g["highlights"] * np.clip((new - 0.68) / 0.32, 0, 1) ** 2 * 0.25 + g["shadows"] * np.clip((0.35 - new) / 0.35, 0, 1) * 0.35
    a = a * (new / np.maximum(lum, 1e-3)) * np.array(g["warm"], np.float32)
    return (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)


def cmd_grade():
    """Re-grade the last blended ground (no re-alignment) and print its colour numbers next to the old Thatchwick painting's."""
    out = grade(np.asarray(Image.open(UNGRADED).convert("RGB")))
    write_ground(Image.fromarray(out))
    for name, img in (("thatchwick", Image.open(os.path.join(ROOT, "docs", "reference", "world-design", "village-v7-painted", "ref-old-thatch-village-full-painting.jpg"))), ("willowbrook", Image.fromarray(out))):
        sm = img.convert("RGB").resize((768, 512)); a = np.asarray(sm).astype(np.float32) / 255; hsv = np.asarray(sm.convert("HSV")).astype(np.float32) / 255
        l = a.mean(2); print("%-12s sat %.3f lum %.3f lum-std %.3f" % (name, hsv[..., 1].mean(), l.mean(), l.std()))


def write_ground(g):
    rows, cols = CHUNKS; cw, ch = g.width // cols, g.height // rows
    for r in range(rows):
        for c in range(cols):
            p = os.path.join(TILES, "%s-r%dc%d.png" % (NAME, r, c)); g.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)).save(p, optimize=True); print(p)
    g.resize((W * MINIMAP_PX, H * MINIMAP_PX), Image.LANCZOS).save(os.path.join(TILES, NAME + "-minimap.png"), optimize=True)
    os.makedirs(os.path.dirname(FULL), exist_ok=True); g.save(FULL, quality=92); print(FULL)
    os.makedirs(REF, exist_ok=True); g.resize((1536, 1024), Image.LANCZOS).save(os.path.join(REF, V + "-installed-ground.jpg"), quality=88)


def read_ground():
    return Image.open(FULL).convert("RGB")


def font(size):
    for n in ("arial.ttf", "DejaVuSans.ttf"):
        try: return ImageFont.truetype(n, size)
        except OSError: pass
    return ImageFont.load_default()


def cmd_check():
    for i in range(len(WINDOWS)):
        a = Image.open(window_layout_path(i)).convert("RGB"); b = Image.fromarray(window_image(i))
        o = os.path.join(REF, (V + "-w%d-blend50.jpg") % i); Image.blend(a, b, 0.5).save(o, quality=85); print(o)


def cmd_grid():
    g = read_ground().convert("RGBA"); d = ImageDraw.Draw(g); f = font(13)
    for x in range(W + 1): d.line((x * T, 0, x * T, g.height), fill=(255, 255, 0, 200) if x % 6 == 0 else (255, 255, 255, 110))
    for y in range(H + 1): d.line((0, y * T, g.width, y * T), fill=(255, 255, 0, 200) if y % 6 == 0 else (255, 255, 255, 110))
    for y in range(H):
        for x in range(W): d.text((x * T + 3, y * T + 2), "%d,%d" % (x, y), fill=(255, 255, 255), font=f, stroke_width=2, stroke_fill=(0, 0, 0))
    g = g.convert("RGB"); os.makedirs(REF, exist_ok=True)
    for n, (cx, cy) in {"%d%d" % (r, c): (c * 32, r * 21) for r in range(3) for c in range(3)}.items():
        o = os.path.join(REF, "grid-%s.jpg" % n); g.crop((cx * T, cy * T, min(W, cx + 32) * T, min(H, cy + 22) * T)).save(o, quality=85); print(o)


def rows_and_marks():
    cs = open(CS, encoding="utf-8").read()
    i = cs.index("string[] Rows"); rows = re.findall(r'"([^"]+)"', cs[i:cs.index("};", i)])
    solid = set(re.search(r'base\(Rows, "(\w+)"\)', cs).group(1))
    npcs = [(m.group(1), int(m.group(2)), int(m.group(3))) for m in re.finditer(r'new MapNpc\("(\w+)", (\d+), (\d+)\)', cs)]
    portals = [(int(m.group(1)), int(m.group(2))) for m in re.finditer(r'new MapPortal\((\d+), (\d+),', cs)]
    st = re.search(r"TileFeet\((\d+), (\d+)", cs)
    arr = re.search(r"\w*ArrivalTx = (\d+), \w*ArrivalTy = (\d+)", cs)
    arrival = (int(arr.group(1)), int(arr.group(2)))
    return rows, solid, npcs, portals, ((int(st.group(1)), int(st.group(2))) if st else arrival), arrival   # Aurelith starts on its arrival const


def cmd_solids():
    rows, solid, npcs, portals, start, arrival = rows_and_marks()
    if len(rows) != H or any(len(r) != W for r in rows): print("WARNING rows are %d x %s" % (len(rows), set(len(r) for r in rows)))
    g = read_ground().convert("RGBA"); ov = Image.new("RGBA", g.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov); f = font(16)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in solid: d.rectangle((x * T, y * T, x * T + T - 1, y * T + T - 1), fill=(255, 0, 0, 95) if ch != "w" else (0, 60, 255, 95))
    for x in range(W + 1): d.line((x * T, 0, x * T, g.height), fill=(0, 0, 0, 60))
    for y in range(H + 1): d.line((0, y * T, g.width, y * T), fill=(0, 0, 0, 60))
    for x in range(0, W, 4):
        for y in range(0, H, 4): d.text((x * T + 3, y * T + 3), "%d,%d" % (x, y), fill=(255, 255, 255, 255), font=f, stroke_width=2, stroke_fill=(0, 0, 0))
    for n, x, y in npcs: d.rectangle((x * T + 8, y * T + 8, x * T + T - 8, y * T + T - 8), outline=(255, 255, 0, 255), width=4); d.text((x * T, y * T - 18), n, fill=(255, 255, 0, 255), font=f, stroke_width=2, stroke_fill=(0, 0, 0))
    for x, y in portals: d.rectangle((x * T + 4, y * T + 4, x * T + T - 4, y * T + T - 4), outline=(0, 255, 255, 255), width=4)
    for (x, y), c in ((start, (0, 255, 0, 255)), (arrival, (255, 0, 255, 255))): d.ellipse((x * T + 12, y * T + 12, x * T + T - 12, y * T + T - 12), fill=c)
    out = Image.alpha_composite(g, ov).convert("RGB")
    o = os.path.join(REF, V + "-solids.jpg"); out.resize((out.width // 2, out.height // 2), Image.LANCZOS).save(o, quality=88); print(o)
    o2 = os.path.join(REF, V + "-solids-full.jpg"); out.save(o2, quality=85); print(o2)


def build_rows():
    """Rows from Tools/willowbrook_village_v8_rows.py: start all 'T', paint its PAINT list of (char, x0, y0, x1, y1) inclusive rects in order
    (open ground first, then the painted houses / walls / trees cut back in), then force the 3 HUD rows and the map border (except portals) solid."""
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import importlib
    spec = importlib.import_module(ROWS_MODULE); importlib.reload(spec)
    g = [["T"] * W for _ in range(H)]
    for ch, x0, y0, x1, y1 in spec.PAINT:
        for y in range(max(0, y0), min(H - 1, y1) + 1):
            for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    for y in range(H - 3, H): g[y] = ["T"] * W
    keep = set(spec.EDGE_OPEN)
    for y in range(H):
        for x in range(W):
            if (x in (0, W - 1) or y == 0) and (x, y) not in keep: g[y][x] = "T"
    return ["".join(r) for r in g]


def cmd_rows():
    """Write the rows into TauWillowbrookVillageMap.cs (between BEGIN ROWS / END ROWS) and flood-fill them from the start tile."""
    rows = build_rows()
    cs = open(CS, encoding="utf-8").read()
    a = cs.index("// BEGIN PAINTED ROWS"); b = cs.index("// END PAINTED ROWS")   # own markers: Tools/build-tau-greybox-rows.py patches "// BEGIN ROWS"
    body = "// BEGIN PAINTED ROWS (generated by Tools/build-willowbrook-village-painted.py rows from Tools/%s.py)\n" % ROWS_MODULE + \
           "        static readonly string[] Rows =\n        {\n" + "".join('            "%s",\n' % r for r in rows) + "        };\n        "
    cs = cs[:a] + body + cs[b:]
    open(CS, "w", encoding="utf-8", newline="\n").write(cs)
    _, solid, npcs, portals, start, arrival = rows_and_marks()
    blocked = {(x, y) for n, x, y in npcs}
    open_t = lambda x, y: 0 <= x < W and 0 <= y < H and rows[y][x] not in solid and (x, y) not in blocked
    seen, st = set(), [start]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not open_t(x, y): continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    bad = [(x, y) for y in range(H) for x in range(W) if open_t(x, y) and (x, y) not in seen]
    print("rows written; open tiles %d, unreachable %s" % (len(seen), bad[:40]))
    for p in portals + [arrival]: print("  ", p, "open" if p in seen else "NOT REACHABLE")
    for n, x, y in npcs:
        nb = sum(1 for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (dx or dy) and open_t(x + dx, y + dy))
        print("   npc %-10s %d,%d open neighbours %d" % (n, x, y, nb))


if __name__ == "__main__":
    cmds = {"master": cmd_master, "install": cmd_install, "grade": cmd_grade, "check": cmd_check, "grid": cmd_grid, "solids": cmd_solids, "rows": cmd_rows}
    if len(sys.argv) < 2 or sys.argv[1] not in cmds: raise SystemExit(__doc__)
    os.makedirs(SRC, exist_ok=True)
    cmds[sys.argv[1]]()
