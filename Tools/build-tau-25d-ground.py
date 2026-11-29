"""Taurus V4 phase 04: 2.5D ground of Willowbrook Village (V5 160x80) and Clover Meadows (96x64) from the map ROWS + ChatGPT material swatches.

    python Tools/build-tau-25d-ground.py village|meadows [--preview]      # ground chunks (+ preview)
    python Tools/build-tau-25d-ground.py village|meadows border           # <ground>-border.png (forest apron past the map edges)

Why rows and not a mask from an old painting (Tools/build-map-25d-ground.py): the Taurus maps were greyboxed, so the rows ARE the layout. Every tile
char picks a material (MATERIALS below, swatches drawn by ChatGPT in the Taurus production chat, Assets/ArtLibrary/maps/taurus/ground/<material>.png,
seamless square, top-down, no standing objects, no cast shadows). Per material: the swatch is made tileable (4-way roll blend), graded to its target colour,
tiled at TEX_TILE px per repeat; the material masks are feathered (~0.35 m) with a little noise so road / plaza / grass edges are soft and organic,
not tile steps. Under solid tiles (buildings, trees) the material of the tile beneath the prop is used (UNDER). Macro patches + low-frequency tone hide the
repeat (docs/map-design-rules.md "Map 2.5D" 13). 1 tile = 64 px of ground art; written as chunks <GroundTexture>-r{r}c{c}.png (each <= 2048 px).
The minimap (with props) is baked by Tools/preview-tau-25d-composite.py --minimap after this.
"""
import os, re, sys
import numpy as np, cv2
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
LIB = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "ground")
T = 64
TEX_TILE = 192        # default px of map one swatch repeat covers (3 tiles)
REPEAT = {"plaza": 6.0, "water": 4.0, "ancient": 4.0, "dirt": 3.5, "bank": 2.5}   # tiles per swatch repeat (paving stones ~0.4-0.6 m, roots ~1 m)
FEATHER = 22          # px: material transition width (~0.35 m)

# plaza.png = the cobbles of the V2 lake concept since 25/11/2026 (wv2-paving-tile-chatgpt-1.png, ~9 stones per repeat -> 6 tiles).
# char -> material swatch key; target colours = BIBLE part1 III palette / the design chat's ground list. Solid chars draw what lies under their prop.
MAPS = {
    # V6 (27/11/2026) 116x66, 3 rows x 4 cols of 1856x1408 chunks (64 px / tile); solid T / t tiles take the material round them (under_solid)
    "village": dict(cls="TauWillowbrookVillageMap.cs", size=(116, 66), chunks=(3, 4), px=64, ground="tau-willowbrook-village-ground",
                    chars={"g": "grass", "d": "dirt", "p": "plaza", "w": "water", "B": "water", "T": "grass", "t": "grass", "x": "grass"}, post="terrace",
                    under_solid=True),
    "meadows": dict(cls="TauCloverMeadowsMap.cs", size=(96, 64), chunks=(4, 4), ground="tau-clover-meadows-ground",
                    chars={"g": "grass", "d": "dirt", "w": "water", "B": "water", "T": "grassShade", "t": "grassShade", "x": "grass",
                           "h": "grassLight", "m": "forest", "b": "forest", "e": "grass", "r": "ancient", "n": "forest"},
                    tint={"e": 0.94}, post="clover_v3", zone_sigma=0.55, water_sigma=30, road_erode=0.25, road_feather=9),   # zones follow the tier edges, the diagonal stream is smoothed out of its tile steps   # V3.1 Layered Meadow (27/11/2026): tier faces / stream banks painted by Tools/tau_clover_v3_ground_faces.py
}
# The design chat's material library T-MAT01..09 (docs/reference/taurus-v4-art/taurus-environment-production-brief-chatgpt.txt), cut from the 3x3 sheet by `cut`.
SHEET_ORDER = ["grass", "grassLight", "grassShade", "dirt", "plaza", "water", "bank", "forest", "ancient"]
# Taurus Color & Lighting V2.0 "Golden Adventure Daylight" (ChatGPT design chat 24/11/2026, docs/reference/taurus-v4-art/palette/taurus-palette-spec-chatgpt.txt):
# mean render colour per material T-MAT01..09. Grass family: offset grade (keeps the painted contrast); the others: per-channel gain toward the mean (no flat fill).
PALETTE = {"grass": (0x88, 0xB6, 0x5A), "grassLight": (0xAB, 0xD3, 0x6C), "grassShade": (0x64, 0x8C, 0x49)}   # V2.1 (ChatGPT review of the in-game shots)
GAIN_PALETTE = {"dirt": (0xCF, 0xA8, 0x72), "plaza": (0xD5, 0xBE, 0x98), "water": (0x4B, 0xA8, 0xCC), "bank": (0x8B, 0x9D, 0x67), "forest": (0x8B, 0x86, 0x57), "ancient": (0xA6, 0x9C, 0x73)}
# zone tints over the same material (meadows): multiplier per char (BIBLE brightness ladder is feel, not exposure: keep it gentle)
TINT = {"b": 0.97, "n": 0.98, "e": 0.98}
ZONE_SOFT = {"grass", "grassLight", "grassShade", "forest", "ancient"}   # grass-family zone grounds blend wide; road / plaza / water keep a crisp ~0.35 m edge
BANK_PX = 26          # wet-bank band (T-MAT07) on the land side of every water edge (~0.4 m)


def rows_of(cfg):
    w, h = cfg["size"]
    s = open(os.path.join(ROOT, "Assets", "Scripts", "Maps", cfg["cls"]), encoding="utf-8").read()
    s = s[s.index("// BEGIN ROWS"):s.index("// END ROWS")]
    rows = re.findall(r'"([A-Za-z]{%d})"' % w, s)
    assert len(rows) == h, (len(rows), h)
    return rows


def seamless(tex):
    """Tileable swatch: blend of the swatch and its x / y / xy half-rolls, each weighted to zero exactly on its own seam (map-design-rules Sổ lỗi 21/11)."""
    h, w = tex.shape[:2]
    yy, xx = np.mgrid[0:h, 0:w].astype(np.float32)
    wx = np.sin(np.pi * (xx + 0.5) / w) ** 2; wy = np.sin(np.pi * (yy + 0.5) / h) ** 2   # 1 mid, 0 at the edges
    parts = [(tex, wx * wy), (np.roll(tex, w // 2, 1), (1 - wx) * wy), (np.roll(tex, h // 2, 0), wx * (1 - wy)), (np.roll(np.roll(tex, h // 2, 0), w // 2, 1), (1 - wx) * (1 - wy))]
    num = sum(p * wt[..., None] for p, wt in parts); den = sum(wt for _, wt in parts)[..., None]
    return num / den


def swatch(key):
    p = os.path.join(LIB, key + ".png")
    if not os.path.exists(p): raise SystemExit("missing swatch " + p)
    tex = seamless(np.asarray(Image.open(p).convert("RGB")).astype(np.float32))
    tgt = PALETTE.get(key)
    if tgt is not None:
        m = tex.reshape(-1, 3).mean(0)
        tex = np.clip((tex - m) * 0.95 + np.array(tgt, float), 0, 255)
    g = GAIN_PALETTE.get(key)
    if key == "plaza": tex = np.clip((tex - tex.reshape(-1, 3).mean(0)) * 1.12 + tex.reshape(-1, 3).mean(0), 0, 255)   # V2.1: grout 10-15 % clearer
    if key == "dirt": tex = np.clip((tex - tex.reshape(-1, 3).mean(0)) * 1.09 + tex.reshape(-1, 3).mean(0), 0, 255)    # V2.1: light / dark of the road +8-10 %
    if g is not None:
        m = tex.reshape(-1, 3).mean(0)
        tex = np.clip(tex * (np.array(g, float) / np.maximum(m, 1.0)), 0, 255)
    n = int(round(REPEAT.get(key, TEX_TILE / T) * T))
    return cv2.resize(tex, (n, n), interpolation=cv2.INTER_AREA if n < tex.shape[0] else cv2.INTER_CUBIC)


def tiled(tex, W, H, ox=0, oy=0):
    n = tex.shape[0]; ox %= n; oy %= n
    big = np.tile(tex, (H // n + 2, W // n + 2, 1))
    return big[oy:oy + H, ox:ox + W]


def value_noise(W, H, cell, seed):
    rng = np.random.RandomState(seed)
    g = rng.rand(H // cell + 3, W // cell + 3).astype(np.float32)
    return cv2.resize(g, ((W // cell + 3) * cell, (H // cell + 3) * cell), interpolation=cv2.INTER_CUBIC)[cell:cell + H, cell:cell + W]


def raised_terrace_ground(out, rows):
    """Willowbrook's raised terraces (26/11, Guild first, then V3 "terraced village": forge, west terrace, the ring over the south tier; list in
    Tools/tau_village_greybox_layout.TERRACES). ChatGPT review "chưa liền mạch": the court up there read as the same plane as the plaza below. So a
    plateau's ground is a little darker and less saturated (`darken`, formal court above the bright plaza), a pale coping strip of dressed stone runs
    along the inside of every retaining wall, and soft contact shadows lie at the foot of the wall (16 %) and of the stairs (20 %) on the lower ground."""
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    import tau_village_greybox_layout as VL
    H, W = out.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32) / T            # tile coords of every pixel
    def foot(y_edge, mask_x, depth, alpha):
        d = (yy - y_edge) / depth
        return np.where(mask_x & (d >= 0) & (d <= 1), alpha * (1 - d) ** 1.6, 0).astype(np.float32)
    shade = np.zeros((H, W), np.float32)
    stone = np.array([0xDA, 0xCB, 0xB2], np.float32) * (0.94 + 0.06 * np.sin(xx * 6.283 / 1.1))[..., None]   # slabs ~1.1 m
    for t in VL.TERRACES:
        wy0, wy1 = t["wall_rows"]; x0, x1 = t["x"]
        if t["plateau"] is not None and t["darken"] < 1.0:
            px0, py0, px1, _ = t["plateau"]
            inside = ((xx >= px0) & (xx < px1 + 1) & (yy >= py0) & (yy < wy0)).astype(np.float32)
            inside = cv2.GaussianBlur(inside, (0, 0), 0.15 * T)
            k = t["darken"]; grey = out.mean(axis=2, keepdims=True)
            court = (out * k) * 0.92 + grey * k * 0.08                 # darker, 8 % toward grey
            out = out * (1 - inside[..., None]) + court * inside[..., None]
        stairs = np.zeros((H, W), bool)
        for s0, s1 in t["stairs"]: stairs |= (xx >= s0) & (xx < s1 + 1)
        along = (xx >= x0) & (xx < x1 + 1) & ~stairs
        # coping strip: 0.55 tile of pale dressed stone just inside the wall top, a thin dark joint on its inner edge
        strip = (along & (yy >= wy0 - 0.75) & (yy < wy0 - 0.2)).astype(np.float32)
        strip = cv2.GaussianBlur(strip, (0, 0), 0.04 * T)
        out = out * (1 - 0.85 * strip[..., None]) + stone * 0.85 * strip[..., None]
        joint = (along & (np.abs(yy - (wy0 - 0.75)) < 0.035)).astype(np.float32)
        out *= (1 - 0.35 * joint)[..., None]
        # contact shadows on the lower ground: wall foot (bottom edge of the wall rows), stairs foot (one row further south)
        sx = np.zeros((H, W), bool)
        for s0, s1 in t["stairs"]: sx |= (xx >= s0 - 0.3) & (xx < s1 + 1.3)
        shade = np.maximum(shade, foot(wy1 + 1, along, 0.45, 0.21) + foot(wy1 + 2, sx, 0.45, 0.20))   # round 2: ChatGPT 0.16-0.22 over 0.3-0.45 tile
    shade = cv2.GaussianBlur(shade, (0, 0), 0.06 * T)
    return out * (1 - shade)[..., None]


def town_ground(out):
    """V5 / V6 village (ChatGPT review round 1, 27/11/2026): the avenue is told apart from the plaza (6-8 % darker, warmer grey, a kerb of small pale
    stones along both edges outside the plaza), a paler dressed-stone path leads from the grand stairs to the Guild Hall door, and every building
    block gets a soft contact shadow (0.2) along its foot on the ground south of it. Layout: Tools/tau_village_greybox_layout.py."""
    sys.path.insert(0, os.path.join(ROOT, "Tools"))
    import tau_village_greybox_layout as VL
    H, W = out.shape[:2]
    yy, xx = np.mgrid[0:H, 0:W].astype(np.float32) / T
    def box(r, pad=0.0): return (xx >= r[0] - pad) & (xx < r[2] + 1 + pad) & (yy >= r[1] - pad) & (yy < r[3] + 1 + pad)
    ax0, ay0, ax1, ay1 = VL.AVENUE
    outside_plaza = ~(box(VL.PLAZA_N) | box(VL.PLAZA_S))
    road = cv2.GaussianBlur((box(VL.AVENUE) & outside_plaza).astype(np.float32), (0, 0), 1.2 * T)   # wide fade into the plaza, no seam
    warm = np.array([1.0, 0.97, 0.93], np.float32)                 # a touch greyer / warmer than the plaza cobbles
    out = out * (1 - road[..., None]) + out * 0.93 * warm * road[..., None]
    kerb = ((np.abs(yy - (ay0 + 0.2)) < 0.2) | (np.abs(yy - (ay1 + 0.8)) < 0.2)) & (xx >= ax0) & (xx < ax1 + 1) & outside_plaza
    stone = np.array([0xE0, 0xD2, 0xB8], np.float32) * (0.9 + 0.1 * (np.sin(xx * 6.283 / 0.45) > 0))[..., None]   # small setts ~0.45 m
    k = cv2.GaussianBlur(kerb.astype(np.float32), (0, 0), 0.03 * T)
    out = out * (1 - 0.8 * k[..., None]) + stone * 0.8 * k[..., None]
    t = VL.TERRACES[0]; s0, s1 = t["stairs"][0]; mid = (s0 + s1 + 1) / 2.0
    path = cv2.GaussianBlur(((np.abs(xx - mid) < 2.6) & (yy >= VL.GUILD_FORECOURT[1]) & (yy < t["wall_rows"][0])).astype(np.float32), (0, 0), 0.08 * T)
    pale = np.array([0xE6, 0xDA, 0xC4], np.float32) * (0.93 + 0.07 * (np.sin(xx * 6.283 / 1.2) * np.sin(yy * 6.283 / 0.8) > 0))[..., None]
    out = out * (1 - 0.7 * path[..., None]) + pale * 0.7 * path[..., None]
    shade = np.zeros((H, W), np.float32)
    for tiles in VL.HOUSE_TILES.values():          # V6: under the foot of every column of a house (a turned house's foot is a V)
        foot = {}
        for x, y in tiles: foot[x] = max(foot.get(x, -1), y)
        for x, y1 in foot.items():
            d = np.clip((yy - (y1 + 1)) / 0.5, 0, None)
            shade = np.maximum(shade, np.where((xx >= x) & (xx < x + 1) & (yy >= y1 + 1) & (d <= 1), 0.2 * (1 - np.minimum(d, 1)) ** 1.5, 0).astype(np.float32))
    shade = cv2.GaussianBlur(shade, (0, 0), 0.08 * T)
    return out * (1 - shade)[..., None]


def under_solid(rows):
    """V4 village: a solid building / wall / small-prop tile shows the ground round it (paving inside the districts, grass outside), so no grass square
    peeks out under a house standing on paving. Trees ('t') and the outside meadow stay grass."""
    H, W = len(rows), len(rows[0]); out = [list(r) for r in rows]
    for y in range(H):
        for x in range(W):
            if rows[y][x] != "T": continue
            cnt = {}
            for r in (1, 2, 3, 4):
                for dy in range(-r, r + 1):
                    for dx in range(-r, r + 1):
                        c = rows[y + dy][x + dx] if 0 <= y + dy < H and 0 <= x + dx < W else "t"
                        if c in "gpd": cnt[c] = cnt.get(c, 0) + 1
                if cnt: break
            out[y][x] = max(cnt, key=cnt.get) if cnt else "g"
    return ["".join(r) for r in out]


def build(key, cfg):
    rows = rows_of(cfg); tw, th = cfg["size"]; W, H = tw * T, th * T
    if cfg.get("under_solid"): rows = under_solid(rows)
    k = T / 64.0          # the px constants below were tuned at 64 px / tile
    chars = cfg["chars"]
    mats = sorted(set(chars.values()), key=lambda m: list(chars.values()).index(m))
    # per-material tile masks -> feathered px masks with noisy edges
    edge_noise = (value_noise(W, H, max(2, int(10 * k)), 11) - 0.5) * 0.30 + (value_noise(W, H, max(2, int(4 * k)), 12) - 0.5) * 0.12 + (value_noise(W, H, int(28 * k), 7) - 0.5) * 0.35
    zone_noise = (value_noise(W, H, 2 * T, 21) - 0.5) * 0.45 + (value_noise(W, H, T // 2, 22) - 0.5) * 0.15
    weights = {}
    for m in mats:
        under = cfg.get("under", {})   # chars that also lay this material UNDER their own (village `k`: dirt slot on plaza, no grass halo round it)
        tm = np.array([[chars.get(c) == m or under.get(c) == m for c in r] for r in rows], np.float32)
        big = cv2.resize(tm, (W, H), interpolation=cv2.INTER_NEAREST)
        if m in ZONE_SOFT:   # zone grounds (rows give them as rectangles): wide noisy blend over ~3 tiles so no zone reads as a box
            soft = np.clip(cv2.GaussianBlur(big, (0, 0), cfg.get("zone_sigma", 1.6) * T) + zone_noise, 0, None)
            weights[m] = soft ** 3 + (1e-4 if m == "grass" else 0)   # normalised among the zone grounds below; grass is the fallback where none reaches
            continue
        soft = cv2.GaussianBlur(big, (0, 0), (28 if m != "water" else cfg.get("water_sigma", 14)) * k) + (edge_noise if m != "water" else edge_noise * 0.3)  # ~0.45 tile: tile steps become rounded organic edges
        hard = (soft > 0.5).astype(np.float32)
        if m == "dirt" and cfg.get("road_erode"):   # Clover V3.2 (ChatGPT review 1): the visible road ~0.5 tile narrower than its tiles, crisper edge
            e = int(cfg["road_erode"] * T); hard = cv2.erode(hard, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * e + 1,) * 2))
            if cfg.get("post") == "clover_v3":       # V3.5 (user: polygonal path edges): the path is painted from the layout polylines, not the tile steps
                import tau_clover_v3_ground_faces as CF
                hard = CF.road_mask(W, H, T, edge_noise)
            weights[m] = cv2.GaussianBlur(hard, (0, 0), cfg.get("road_feather", 8) * k); continue
        weights[m] = cv2.GaussianBlur(hard, (0, 0), (FEATHER / 2.6 if m != "water" else 4) * k)
    if "water" in weights:  # T-MAT07 wet bank: a soft band on the land just outside the water
        wh = (weights["water"] > 0.5).astype(np.uint8)
        bp = int(round(BANK_PX * k)); band = cv2.dilate(wh, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (2 * bp + 1,) * 2)).astype(np.float32) - wh
        band = cv2.GaussianBlur(np.clip(band + edge_noise * 0.6, 0, 1), (0, 0), 6 * k)
        for bx0, by0, bx1, by1 in cfg.get("no_bank", ()):   # V3 village: the walled lake has a stone rim over its edge, no wet bank outside it
            band[int(by0 * T):int((by1 + 1) * T), int(bx0 * T):int((bx1 + 1) * T)] = 0
        for m in list(weights):
            if m != "water": weights[m] = weights[m] * (1 - band)
        weights["bank"] = band; mats.append("bank")
    if cfg.get("under") and "dirt" in weights and "plaza" in weights: weights["plaza"] = weights["plaza"] * (1 - weights["dirt"])   # dirt sits on top
    # two layers: the grass-family zone grounds blended among themselves (wide), then road / plaza / water / bank laid over them with their crisp alpha
    zone = [m for m in mats if m in ZONE_SOFT]; crisp = [m for m in mats if m not in ZONE_SOFT]
    ztot = sum(weights[m] for m in zone) + 1e-6
    out = np.zeros((H, W, 3), np.float32)
    for i, m in enumerate(mats):
        if m in zone: out += tiled(swatch(m), W, H, i * 197, i * 331) * (weights[m] / ztot)[..., None]
    ctot = sum(weights[m] for m in crisp) + 1e-6
    ca = np.clip(ctot, 0, 1)
    over = np.zeros((H, W, 3), np.float32)
    for i, m in enumerate(mats):
        if m in crisp: over += tiled(swatch(m), W, H, i * 197, i * 331) * (weights[m] / ctot)[..., None]
    out = out * (1 - ca[..., None]) + over * ca[..., None]
    tot = ztot + ctot
    # zone tint (meadows), feathered like the materials
    tint = np.ones((th, tw), np.float32)
    for y, r in enumerate(rows):
        for x, c in enumerate(r): tint[y, x] = cfg.get("tint", TINT).get(c, 1.0)
    tint = cv2.GaussianBlur(cv2.resize(tint, (W, H), interpolation=cv2.INTER_LINEAR), (0, 0), 1.5 * T)
    water = np.clip(weights.get("water", np.zeros((H, W), np.float32)), 0, 1)
    land = 1 - water
    # low-frequency tone (+-5 % over ~6 tiles) and macro patches (1.5-3 m, +-5 %) on land only: the swatch repeat never shows
    tone = 1 + ((value_noise(W, H, 6 * T, 3) - 0.5) * 0.10 + (value_noise(W, H, 2 * T, 5) - 0.5) * 0.06 + (value_noise(W, H, 3 * T, 6) - 0.5) * 0.04)
    out *= (1 + (tone * tint - 1) * land)[..., None]
    if cfg.get("post") == "terrace": out = raised_terrace_ground(town_ground(out), rows)
    if cfg.get("post") == "clover_v3":
        import tau_clover_v3_ground_faces as CF
        out = CF.apply(out, rows, T)   # V5: one raised court (the V3 lake and the V4 canal went)
    img = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))
    rn, cn = cfg["chunks"]; cw, ch = W // cn, H // rn
    for r in range(rn):
        for c in range(cn):
            p = os.path.join(TILES, "%s-r%dc%d.png" % (cfg["ground"], r, c))
            img.crop((c * cw, r * ch, (c + 1) * cw, (r + 1) * ch)).save(p, optimize=True); print(p)
    full = os.path.join(LIB, "%s-full.jpg" % cfg["ground"])
    img.resize((W // 2, H // 2), Image.LANCZOS).save(full, quality=90); print(full)
    return img


def border(key, cfg):
    """Seamless forest-floor tile for View25DGroundApron (past every map edge), graded to the map's outer 2 tiles."""
    n = 1024
    tex = cv2.resize(seamless(np.asarray(Image.open(os.path.join(LIB, "forest.png")).convert("RGB")).astype(np.float32)), (n, n), interpolation=cv2.INTER_AREA)
    rn, cn = cfg["chunks"]
    ring = []
    for r in range(rn):
        for c in range(cn):
            im = np.asarray(Image.open(os.path.join(TILES, "%s-r%dc%d.png" % (cfg["ground"], r, c))).convert("RGB")).astype(np.float32)
            b = 2 * T
            if r == 0: ring.append(im[:b].reshape(-1, 3))
            if r == rn - 1: ring.append(im[-b:].reshape(-1, 3))
            if c == 0: ring.append(im[:, :b].reshape(-1, 3))
            if c == cn - 1: ring.append(im[:, -b:].reshape(-1, 3))
    ring = np.concatenate(ring)
    grassy = ring[(ring[:, 1] > ring[:, 2] + 20) & (ring[:, 1] >= ring[:, 0])]
    mean = np.median(grassy, 0) * 0.96; print("outer ground", mean.round())
    tex = np.clip((tex - tex.reshape(-1, 3).mean(0)) * 0.9 + mean, 0, 255)
    out = os.path.join(TILES, cfg["ground"] + "-border.png")
    Image.fromarray(tex.astype(np.uint8)).save(out, optimize=True); print(out)


def cut(sheet):
    """Split the 3x3 material sheet (cells separated by #FF00FF gaps) into Assets/ArtLibrary/maps/taurus/ground/<material>.png."""
    im = np.asarray(Image.open(sheet).convert("RGB")).astype(np.int32)
    mag = (im[..., 0] > 200) & (im[..., 2] > 200) & (im[..., 1] < 80)
    cols = np.nonzero(mag.mean(0) < 0.5)[0]; rows = np.nonzero(mag.mean(1) < 0.5)[0]
    def runs(ix):
        out, a = [], ix[0]
        for i, j in zip(ix, ix[1:]):
            if j != i + 1: out.append((a, i)); a = j
        out.append((a, ix[-1])); return [r for r in out if r[1] - r[0] > 100]
    rr, cc = runs(rows), runs(cols)
    assert len(rr) == 3 and len(cc) == 3, (rr, cc)
    for k, name in enumerate(SHEET_ORDER):
        (y0, y1), (x0, x1) = rr[k // 3], cc[k % 3]
        cell = Image.fromarray(im[y0 + 6:y1 - 5, x0 + 6:x1 - 5].astype(np.uint8))
        cell.save(os.path.join(LIB, name + ".png")); print(name, cell.size)


def main():
    key = sys.argv[1]
    if key == "cut": cut(sys.argv[2]); return
    cfg = MAPS[key]
    global T
    T = cfg.get("px", T)   # px per tile of this map's ground (village V2: 40)
    if "border" in sys.argv[2:]: border(key, cfg); return
    img = build(key, cfg)
    if "--preview" in sys.argv:
        img.resize((1536, 1024), Image.LANCZOS).save(os.path.join(LIB, key + "-ground-preview.jpg"), quality=88)


if __name__ == "__main__":
    main()
