"""Asteria world route map, Trickster-region-map style: every map is a rectangle on the terrain, connected maps share a border,
a portal marker sits on the shared border where the real portal is. Links between regions without a shared border are dotted
travel lines (planned) or edge arrows (train / special gates).

Built maps / portals: docs/reference/world-design/region-route-maps/map-connections.txt (read from the game code).
Planned maps / region links: World Master Plan (asteria-world-layout-v2-table-chatgpt.txt).
Text is drawn here (not by the image AI) so every name and level is spelled right; the terrain is ChatGPT's text-free painting.

Usage:
  python Tools/build-world-route-map-rectangles.py sketch <out.png>            layout sketch to send to ChatGPT (1536x1024)
  python Tools/build-world-route-map-rectangles.py final <background.png> <out.png>
"""
import sys
from PIL import Image, ImageDraw, ImageFont

K = 1.25  # layout below is written in 4096-wide units; everything is scaled by K at load (scale_layout)
W, H = 5120, 3414
S = 5  # px per tile on the final canvas: a 72x48 map is 360x240, a 96x64 map 480x320
FD = "Assets/Resources/Fonts/Nunito/"
font = lambda name, size: ImageFont.truetype(FD + name, size)
F_NAME, F_LV, F_TAG = font("Nunito-ExtraBold.ttf", 36), font("Nunito-Bold.ttf", 29), font("Nunito-ExtraBold.ttf", 22)
F_REGION, F_REGION_LV = font("Nunito-ExtraBold.ttf", 42), font("Nunito-Bold.ttf", 30)
F_TITLE, F_LEG_H, F_LEG, F_LINK = font("Nunito-ExtraBold.ttf", 72), font("Nunito-ExtraBold.ttf", 38), font("Nunito-Bold.ttf", 31), font("Nunito-ExtraBold.ttf", 28)

NAVY, CREAM, FADED = (50, 70, 90), (255, 250, 236), (104, 122, 133)
PORTAL, PORTAL_PLANNED = (40, 170, 230), (150, 170, 185)
REGION_TINT = {  # rectangle fill per region (also the sketch colours sent to ChatGPT)
    "TAURUS": (150, 200, 110), "GEMINI": (190, 175, 225), "CANCER": (110, 175, 215), "CAPRICORN": (220, 232, 242),
    "VIRGO": (95, 165, 95), "LIBRA": (235, 215, 150), "SAGITTARIUS": (215, 205, 120), "SCORPIO": (140, 110, 160),
    "ARIES": (205, 105, 80), "LEO": (235, 200, 120), "AQUARIUS": (175, 215, 240), "PISCES": (120, 120, 200), "XIII": (150, 120, 190),
}

MAPS = {}  # id -> dict(name, region, x, y, w, h, built, kind, lv)


def m(mid, name, region, kind, lv, x, y, tiles=(72, 48), built=False, boss=None, new=False):
    """boss = (tile x, tile y, 'Boss Lv N') for a built map's boss marker."""
    MAPS[mid] = dict(name=name, region=region, kind=kind, lv=lv, x=x * K, y=y * K, w=tiles[0] * S, h=tiles[1] * S, tw=tiles[0], th=tiles[1], built=built, boss=boss, new=new)


BIG = (96, 64)
# World structure V3 (53 maps + Nacreveil, user "ok" 05/12/2026): docs/reference/world-design/asteria-world-structure-v3-53-maps-chatgpt.txt.
# Coordinates in 4096-wide units (scaled by K). Built maps sit where their REAL portals put them (map-connections.txt); new / planned maps on the
# edges ChatGPT gave them. Maps touch only where a portal joins them; unlinked neighbours keep a gap (check_layout warns otherwise).
# Levels of built fields: the new band (ChatGPT made all three Field B) with the current code band in brackets.
# ---- Libra (Clockwork at x 1500, y 700; Aurelith N gate x53% -> Clockwork S gate x48%; Clockwork NW arch x14% -> Hall; E road y29% -> Galecrest W y69%)
m("aurelith", "Aurelith Capital", "LIBRA", "village", "Capital", 1434.5, 892, BIG, True)
m("clockwork", "Clockwork Outskirts", "LIBRA", "fieldB", "Lv 46-48 (now 44-48)", 1500, 700, built=True, boss=(59, 8, "Boss Lv 49"))
m("judgement", "Hall of Judgement", "LIBRA", "dungeon", "Lv 47-49", 1485, 508, built=True, boss=(55, 11, "Boss Lv 50"))
m("brasswater", "Brasswater Terrace", "LIBRA", "fieldA", "Lv 43-46", 1212, 700, new=True)
# ---- Sagittarius (Galecrest E gate y22% -> Archery W gate y48%; painted N gate -> Windrunner)
m("galecrest", "Galecrest Frontier", "SAGITTARIUS", "fieldB", "Lv 54-56 (now 51-55)", 1788, 623.5, built=True, boss=(59, 7, "Boss Lv 56"))
m("archery", "Celestial Archery Grounds", "SAGITTARIUS", "dungeon", "Lv 54-56", 2076, 573, built=True, boss=(62, 23, "Boss Lv 57"))
m("windrunner", "Windrunner Camp", "SAGITTARIUS", "village", "Lv 51-57", 1780, 431.5)
m("kestrel", "Kestrelgrass Plains", "SAGITTARIUS", "fieldA", "Lv 51-54", 1830, 815.5, new=True)
# ---- Virgo / Capricorn (one walking chain west of Brasswater)
m("bloomveil", "Bloomveil Basin", "VIRGO", "fieldB", "Lv 38-42", 924, 700, new=True)
m("everroot", "Everroot Wilds", "VIRGO", "fieldA", "Lv 35-38", 636, 700)
m("sylvan", "Sylvan Sanctuary", "VIRGO", "village", "Lv 35-42", 626, 508)
m("renewal", "Sanctuary of Renewal", "VIRGO", "dungeon", "Lv 40-42", 924, 508)
m("whitefang", "Whitefang Traverse", "CAPRICORN", "fieldB", "Lv 30-34", 348, 700, new=True)
m("rimepine", "Rimepine Highlands", "CAPRICORN", "fieldA", "Lv 27-30", 348, 892)
m("glacial", "Glacial Crown Cavern", "CAPRICORN", "dungeon", "Lv 32-34", 318, 508)
m("snowrest", "Snowrest Village", "CAPRICORN", "village", "Lv 27-34", 60, 912)
# ---- Scorpio / Aries / Leo (walking chain down the east side)
m("venomfen", "Venomfen Expanse", "SCORPIO", "fieldA", "Lv 58-61", 2118, 965)
m("duskmire", "Duskmire Refuge", "SCORPIO", "village", "Lv 58-64", 2128, 773)
m("nightsting", "Nightsting Hollow", "SCORPIO", "fieldB", "Lv 61-64", 2406, 965, new=True)
m("drowned", "Drowned Reliquary", "SCORPIO", "dungeon", "Lv 62-64", 2694, 965)
m("cinderfall", "Cinderfall Highlands", "ARIES", "fieldA", "Lv 65-68", 2406, 1157)
m("ashenhold", "Ashenhold Fortress", "ARIES", "village", "Lv 65-71", 2118, 1177)
m("embermaw", "Embermaw Caldera", "ARIES", "fieldB", "Lv 68-71", 2694, 1177, new=True)
m("infernal", "Infernal Forge", "ARIES", "dungeon", "Lv 69-71", 2982, 1177)
m("gilded", "Gilded Dunes", "LEO", "fieldA", "Lv 72-75", 2694, 1369)
m("solara", "Solara Oasis", "LEO", "village", "Lv 72-78", 2674, 1561)
m("sunscar", "Sunscar Necropolis", "LEO", "fieldB", "Lv 75-78", 2982, 1389, new=True)
m("eclipse", "Eclipse Palace", "LEO", "dungeon", "Lv 76-78", 3270, 1389)
# ---- Aquarius / Pisces (south)
m("aetherhaven", "Aetherhaven", "AQUARIUS", "village", "Lv 79-84", 2792, 1950)
m("skydrift", "Skydrift Archipelago", "AQUARIUS", "fieldA", "Lv 79-81", 2504, 1950)
m("thunderwell", "Thunderwell Heights", "AQUARIUS", "fieldB", "Lv 81-84", 2504, 2142, new=True)
m("starfall", "Starfall Observatory", "AQUARIUS", "dungeon", "Lv 82-84", 2792, 2162)
m("starlit", "Starlit Tides", "PISCES", "fieldA", "Lv 85-87", 2016, 2142)
m("moontide", "Moontide Haven", "PISCES", "village", "Lv 85-90", 2016, 1950)
m("reverie", "Reverie Shoals", "PISCES", "fieldB", "Lv 87-90", 1728, 2142, new=True)
m("abyss", "Abyss of Remembrance", "PISCES", "dungeon", "Lv 88-90", 1440, 2142)
# ---- XIII (top right)
m("nameless", "Nameless Sanctuary", "XIII", "village", "Lv 90", 3212, 120)
m("firstworld", "Ruins of the First World", "XIII", "fieldA", "Lv 90", 3500, 120)
m("nullstar", "Nullstar Wastes", "XIII", "fieldB", "Lv 90", 3500, 312, new=True)
m("genesis", "Echoes of Genesis", "XIII", "dungeon", "Lv 90", 3212, 332, new=True)
m("oblivion", "Throne of Oblivion", "XIII", "dungeon", "Lv 90", 3788, 312)
# ---- Taurus (Willowbrook S gate x51% -> Clover S gate x49%; Clover top door x60% -> Shrine)
m("willowbrook", "Willowbrook Village", "TAURUS", "village", "Start town", 400, 2400, BIG, True)
m("clover", "Clover Meadows", "TAURUS", "fieldB", "Lv 5-10 (now 1-10)", 408, 2144, BIG, True, (8, 5, "Boss Lv 9"))
m("rootshrine", "Ancient Root Shrine", "TAURUS", "dungeon", "Lv 8-10", 408, 1888, BIG, True, (75, 10, "Boss Lv 10"))
m("honeybrook", "Honeybrook Pastures", "TAURUS", "fieldA", "Lv 1-5", 120, 2176, new=True)
# ---- Gemini (east of Clover)
m("whispermirror", "Whispermirror Forest", "GEMINI", "fieldA", "Lv 11-14", 792, 2176)
m("twinleaf", "Twinleaf Haven", "GEMINI", "village", "Lv 11-18", 800, 1984)
m("shardveil", "Shardveil Thicket", "GEMINI", "fieldB", "Lv 14-18", 1080, 2176, new=True)
m("reflections", "Hall of Reflections", "GEMINI", "dungeon", "Lv 16-18", 1140, 1984)
# ---- Cancer (Nacreveil E gate y60% -> Lunar Reef SW gate y69%; Nacreveil S tidal gate -> Pearlharbor; new W dive gate -> Tideglass)
m("nacreveil", "Nacreveil Palace", "CANCER", "village", "Sea-floor town", 500, 1258, built=True)
m("lunarreef", "Lunar Reef Temple", "CANCER", "dungeon", "Lv 24-26", 788, 1240.5, built=True, boss=(59, 22, "Boss Lv 27"))
m("pearlharbor", "Pearlharbor", "CANCER", "village", "Lv 19-26, port", 500, 1450)
m("silvermoon", "Silvermoon Shores", "CANCER", "fieldA", "Lv 19-22", 212, 1450)
m("tideglass", "Tideglass Atoll", "CANCER", "fieldB", "Lv 22-26", 212, 1258, new=True)
MAPS["nacreveil"]["unlinked"] = MAPS["lunarreef"]["unlinked"] = True  # MapRegistry.UnlinkedTestMaps: no way in until Pearlharbor exists

# Portals on shared borders: (map a, map b, 'h' horizontal / 'v' vertical border, position along it in 4096 units or None = middle of the overlap,
# True built / False planned / "closed" painted in a built map but closed)
PORTALS = [
    ("willowbrook", "clover", "h", 596, True), ("clover", "rootshrine", "h", 638, True),
    ("aurelith", "clockwork", "h", 1638, True), ("clockwork", "judgement", "h", 1540, True),
    ("clockwork", "galecrest", "v", 756, True), ("galecrest", "archery", "v", 666, True),
    ("galecrest", "windrunner", "h", 1918, "closed"), ("nacreveil", "lunarreef", "v", 1373, True), ("nacreveil", "pearlharbor", "h", 644, "closed"),
    # new edges on built maps (no portal in code yet)
    ("clover", "honeybrook", "v", None, False), ("clover", "whispermirror", "v", None, False), ("clockwork", "brasswater", "v", None, False),
    ("galecrest", "kestrel", "h", None, False), ("nacreveil", "tideglass", "v", None, False),
    # planned
    ("whispermirror", "twinleaf", "h", None, False), ("whispermirror", "shardveil", "v", None, False), ("shardveil", "reflections", "h", None, False),
    ("pearlharbor", "silvermoon", "v", None, False), ("silvermoon", "tideglass", "h", None, False),
    ("snowrest", "rimepine", "v", None, False), ("rimepine", "whitefang", "h", None, False), ("whitefang", "glacial", "h", None, False),
    ("whitefang", "everroot", "v", None, False), ("everroot", "sylvan", "h", None, False), ("everroot", "bloomveil", "v", None, False),
    ("bloomveil", "renewal", "h", None, False), ("bloomveil", "brasswater", "v", None, False),
    ("kestrel", "venomfen", "v", None, False), ("venomfen", "duskmire", "h", None, False), ("venomfen", "nightsting", "v", None, False),
    ("nightsting", "drowned", "v", None, False), ("nightsting", "cinderfall", "h", None, False),
    ("cinderfall", "ashenhold", "v", None, False), ("cinderfall", "embermaw", "v", None, False), ("embermaw", "infernal", "v", None, False),
    ("embermaw", "gilded", "h", None, False), ("gilded", "solara", "h", None, False), ("gilded", "sunscar", "v", None, False), ("sunscar", "eclipse", "v", None, False),
    ("aetherhaven", "skydrift", "v", None, False), ("skydrift", "thunderwell", "h", None, False), ("thunderwell", "starfall", "v", None, False),
    ("starlit", "moontide", "h", None, False), ("starlit", "reverie", "v", None, False), ("reverie", "abyss", "v", None, False),
    ("nameless", "firstworld", "v", None, False), ("firstworld", "nullstar", "h", None, False), ("nullstar", "genesis", "v", None, False), ("nullstar", "oblivion", "v", None, False),
]

# Travel between regions without a shared border: polyline points (4096 units), style, label
TRAVEL = [
    ([(944, 1984), (644, 1642)], "ship", "Ship (planned)"),                                         # Twinleaf -> Pearlharbor
    ([(560, 1642), (560, 1720), (30, 1720), (30, 1008), (60, 1008)], "ship", "Ship (planned)"),     # Pearlharbor -> Snowrest
    ([(2818, 1753), (2936, 1950)], "air", "Airship (planned)"),                                       # Solara -> Aetherhaven
    ([(2504, 2238), (2304, 2238)], "current", "Sky current (planned)"),                               # Thunderwell -> Starlit Tides
]
TRAVEL_STYLE = {"walk": (120, 95, 70), "ship": (40, 120, 205), "air": (225, 140, 40), "gate": (140, 75, 210), "current": (20, 185, 200)}

# Edge arrows: (map, side L/R/B, position along that side in 4096 units, label, colour)
ARROWS = [
    ("willowbrook", "L", 2554, "Train to Aurelith Capital", (214, 110, 30)),
    ("aurelith", "B", 1700, "Train to Willowbrook Village (station, east side)", (214, 110, 30)),
    ("aurelith", "L", 1033, "West gate to Willowbrook (temporary)", (120, 95, 70)),
    ("reverie", "B", 1872, "Memory gate to XIII (planned, after the Pisces story)", (140, 75, 210)),
    ("nameless", "L", 216, "Memory gate from Reverie Shoals (planned)", (140, 75, 210)),
]

REGION_LABELS = [  # (name, lv, x, y) top-left of the plaque, 4096 units
    ("TAURUS", "Lv 1-10", 820, 2560), ("GEMINI", "Lv 11-18", 830, 1914), ("CANCER", "Lv 19-26", 212, 1186), ("CAPRICORN", "Lv 27-34", 60, 838),
    ("VIRGO", "Lv 35-42", 640, 436), ("LIBRA", "Lv 43-50", 1150, 925), ("SAGITTARIUS", "Lv 51-57", 2110, 498), ("SCORPIO", "Lv 58-64", 2440, 896),
    ("ARIES", "Lv 65-71", 2990, 1108), ("LEO", "Lv 72-78", 3000, 1610), ("AQUARIUS", "Lv 79-84", 2510, 2350), ("PISCES", "Lv 85-90", 1450, 2350),
    ("XIII", "Lv 90+", 3212, 40),
]

def scale_layout():
    """PORTALS / TRAVEL / ARROWS / REGION_LABELS / LEGEND are written in 4096-wide units: scale them to the canvas."""
    global LEGEND
    for i, (a, b, o, pos, built) in enumerate(PORTALS):
        PORTALS[i] = (a, b, o, None if pos is None else pos * K, built)
    for i, (pts, st, lab) in enumerate(TRAVEL):
        TRAVEL[i] = ([(x * K, y * K) for x, y in pts], st, lab)
    for i, (mid, side, pos, lab, col) in enumerate(ARROWS):
        ARROWS[i] = (mid, side, pos * K, lab, col)
    for i, (n, lv, x, y) in enumerate(REGION_LABELS):
        REGION_LABELS[i] = (n, lv, x * K, y * K)
    LEGEND = (LEGEND[0] * K, LEGEND[1] * K, LEGEND[2], LEGEND[3])


def wrap(d, text, fnt, maxw):
    """Splits a map name over two lines when it is wider than the rectangle allows."""
    if d.textlength(text, font=fnt) <= maxw or " " not in text:
        return [text]
    words = text.split()
    best = None
    for i in range(1, len(words)):
        a, b = " ".join(words[:i]), " ".join(words[i:])
        wmax = max(d.textlength(a, font=fnt), d.textlength(b, font=fnt))
        if best is None or wmax < best[0]:
            best = (wmax, [a, b])
    return best[1]


def dashed(d, p0, p1, col, w, dash=22, gap=14):
    import math
    (x0, y0), (x1, y1) = p0, p1
    L = math.hypot(x1 - x0, y1 - y0)
    if not L:
        return
    ux, uy, t = (x1 - x0) / L, (y1 - y0) / L, 0.0
    while t < L:
        e = min(t + dash, L)
        d.line([(x0 + ux * t, y0 + uy * t), (x0 + ux * e, y0 + uy * e)], fill=col, width=w)
        t = e + gap


def dashed_rect(d, box, col, w):
    x0, y0, x1, y1 = box
    for a, b in (((x0, y0), (x1, y0)), ((x1, y0), (x1, y1)), ((x1, y1), (x0, y1)), ((x0, y1), (x0, y0))):
        dashed(d, a, b, col, w)


def portal_point(a, b, orient, pos):
    A, B = MAPS[a], MAPS[b]
    if orient == "h":  # shared horizontal border
        y = A["y"] if abs(A["y"] - (B["y"] + B["h"])) < 3 else A["y"] + A["h"]
        if pos is None:
            pos = (max(A["x"], B["x"]) + min(A["x"] + A["w"], B["x"] + B["w"])) / 2
        return pos, y
    x = A["x"] if abs(A["x"] - (B["x"] + B["w"])) < 3 else A["x"] + A["w"]
    if pos is None:
        pos = (max(A["y"], B["y"]) + min(A["y"] + A["h"], B["y"] + B["h"])) / 2
    return x, pos


def check_layout():
    """Every portal pair must really share a border; no two rectangles may overlap."""
    for a, b, o, pos, _ in PORTALS:
        A, B = MAPS[a], MAPS[b]
        if o == "h":
            touch = abs(A["y"] - (B["y"] + B["h"])) < 3 or abs(B["y"] - (A["y"] + A["h"])) < 3
            span = (max(A["x"], B["x"]), min(A["x"] + A["w"], B["x"] + B["w"]))
        else:
            touch = abs(A["x"] - (B["x"] + B["w"])) < 3 or abs(B["x"] - (A["x"] + A["w"])) < 3
            span = (max(A["y"], B["y"]), min(A["y"] + A["h"], B["y"] + B["h"]))
        p = portal_point(a, b, o, pos)
        along = p[0] if o == "h" else p[1]
        assert touch and span[0] < along < span[1], ("portal not on a shared border", a, b, span, along)
    ids = list(MAPS)
    for i, a in enumerate(ids):
        A = MAPS[a]
        assert A["x"] >= 0 and A["y"] >= 0 and A["x"] + A["w"] <= W and A["y"] + A["h"] <= H, ("off canvas", a)
        for b in ids[i + 1:]:
            B = MAPS[b]
            if A["x"] + 2 < B["x"] + B["w"] and B["x"] + 2 < A["x"] + A["w"] and A["y"] + 2 < B["y"] + B["h"] and B["y"] + 2 < A["y"] + A["h"]:
                raise AssertionError(("overlap", a, b))
            # touching along an edge (more than a corner) without a portal reads as a link on this kind of map: warn
            hx = min(A["x"] + A["w"], B["x"] + B["w"]) - max(A["x"], B["x"])
            vy = min(A["y"] + A["h"], B["y"] + B["h"]) - max(A["y"], B["y"])
            edge = (hx > 24 and -3 < vy < 3) or (vy > 24 and -3 < hx < 3)
            linked = any({a, b} == {p[0], p[1]} for p in PORTALS)
            if edge and not linked:
                print("WARN touching without a portal:", a, b)


def sketch(out):
    """Flat layout sketch for ChatGPT: rectangles tinted by region, sea elsewhere, region names. 1536x1024."""
    img = Image.new("RGB", (W, H), (200, 225, 235))
    d = ImageDraw.Draw(img)
    for mp in MAPS.values():
        d.rectangle([mp["x"], mp["y"], mp["x"] + mp["w"], mp["y"] + mp["h"]], fill=REGION_TINT[mp["region"]], outline=(60, 60, 60), width=4)
    for name, lv, x, y in REGION_LABELS:
        d.text((x, y), name, font=F_REGION, fill=(30, 30, 30))
    img.resize((1536, 1024), Image.LANCZOS).save(out)


def draw_maps(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for mp in MAPS.values():
        box = [mp["x"], mp["y"], mp["x"] + mp["w"], mp["y"] + mp["h"]]
        if mp["built"]:
            d.rectangle(box, fill=(255, 255, 255, 55), outline=(255, 255, 255, 255), width=10)
            d.rectangle(box, outline=NAVY + (255,), width=4)
        else:
            d.rectangle(box, fill=(255, 255, 255, 95))
            dashed_rect(d, box, (255, 255, 255, 240), 8)
            dashed_rect(d, box, (112, 133, 141, 255), 5)
    img.alpha_composite(layer)


def draw_labels(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for mp in MAPS.values():
        cx, cy = mp["x"] + mp["w"] / 2, mp["y"] + mp["h"] / 2
        kind = {"village": "Town", "field": "Field", "fieldA": "Field A", "fieldB": "Field B", "dungeon": "Dungeon"}[mp["kind"]]
        lvs = [kind + "  " + mp["lv"]]
        if d.textlength(lvs[0], font=F_LV) > mp["w"] - 50 and " (" in lvs[0]:  # "Field B Lv 5-10 (now 1-10)": the code band on its own line
            a, b = lvs[0].split(" (", 1)
            lvs = [a, "(" + b]
        names = wrap(d, mp["name"], F_NAME, mp["w"] - 50)
        nws = [d.textlength(t, font=F_NAME) for t in names]
        lws = [d.textlength(t, font=F_LV) for t in lvs]
        bw = max(nws + lws) + 30
        bh = 42 * len(names) + 34 * len(lvs) + 12
        top = cy - bh / 2
        ink = NAVY if mp["built"] else FADED
        d.rounded_rectangle([cx - bw / 2, top, cx + bw / 2, top + bh], radius=16, fill=CREAM + ((235,) if mp["built"] else (200,)),
                            outline=(ink if mp["built"] else (160, 165, 170)) + (255,), width=3)
        for i, t in enumerate(names):
            d.text((cx - nws[i] / 2, top + 2 + i * 42), t, font=F_NAME, fill=ink)
        for i, t in enumerate(lvs):
            d.text((cx - lws[i] / 2, top + 4 + len(names) * 42 + i * 34), t, font=F_LV, fill=ink if i == 0 else (190, 60, 60))
        cy = top + 38  # COMING tag sits on the plate's top edge
        if mp.get("unlinked"):
            tag = "NOT LINKED YET"
            tw = d.textlength(tag, font=F_TAG)
            d.rounded_rectangle([cx + bw / 2 - tw - 22, cy - 56, cx + bw / 2, cy - 30], radius=10, fill=(215, 120, 40, 245))
            d.text((cx + bw / 2 - tw - 11, cy - 55), tag, font=F_TAG, fill=(255, 255, 255))
        if not mp["built"]:
            tag = "NEW - COMING" if mp["new"] else "COMING"
            tw = d.textlength(tag, font=F_TAG)
            d.rounded_rectangle([cx + bw / 2 - tw - 22, cy - 56, cx + bw / 2, cy - 30], radius=10, fill=((40, 150, 140, 245) if mp["new"] else (140, 150, 160, 240)))
            d.text((cx + bw / 2 - tw - 11, cy - 55), tag, font=F_TAG, fill=(255, 255, 255))
        if mp["boss"]:
            plate = (cx - bw / 2, top - (32 if mp.get("unlinked") else 0), cx + bw / 2, top + bh)
            tx, ty, txt = mp["boss"]
            bx, by = mp["x"] + (tx + 0.5) / mp["tw"] * mp["w"], mp["y"] + (ty + 0.5) / mp["th"] * mp["h"]
            t2 = d.textlength(txt, font=F_TAG)
            # the plate wins the middle: push the star out of it (keep it inside the rectangle), then pick a label side that misses the plate
            if plate[0] - 22 < bx < plate[2] + 22 and plate[1] - 22 < by < plate[3] + 22:
                by = plate[1] - 26 if by < cy else plate[3] + 26
            star(d, bx, by, 22)
            cands = [(bx - t2 / 2, by + 18), (bx - t2 / 2, by - 46), (bx + 22, by - 13), (bx - 22 - t2, by - 13)]
            def clash(lx, ly):
                return not (lx + t2 + 6 < plate[0] or lx - 6 > plate[2] or ly + 26 < plate[1] or ly > plate[3])
            def inside(lx, ly):
                return mp["x"] + 4 <= lx - 6 and lx + t2 + 6 <= mp["x"] + mp["w"] - 4 and mp["y"] + 4 <= ly and ly + 26 <= mp["y"] + mp["h"] - 4
            lx, ly = next((c for c in cands if inside(*c) and not clash(*c)), next((c for c in cands if not clash(*c)), cands[0]))
            d.rounded_rectangle([lx - 6, ly, lx + t2 + 6, ly + 26], radius=8, fill=(190, 50, 60, 235))
            d.text((lx, ly + 1), txt, font=F_TAG, fill=(255, 255, 255))
    img.alpha_composite(layer)


def star(d, x, y, r):
    import math
    pts = []
    for i in range(10):
        a = -math.pi / 2 + i * math.pi / 5
        rr = r if i % 2 == 0 else r * 0.45
        pts.append((x + rr * math.cos(a), y + rr * math.sin(a)))
    d.polygon(pts, fill=(220, 50, 60), outline=(255, 255, 255))


def draw_portals(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for a, b, o, pos, built in PORTALS:
        x, y = portal_point(a, b, o, pos)
        rw, rh = (30, 18) if o == "h" else (18, 30)
        col = PORTAL if built is True else PORTAL_PLANNED
        d.ellipse([x - rw - 4, y - rh - 4, x + rw + 4, y + rh + 4], fill=(255, 255, 255, 255))
        d.ellipse([x - rw, y - rh, x + rw, y + rh], fill=col + (255,))
        d.ellipse([x - rw * 0.45, y - rh * 0.45, x + rw * 0.45, y + rh * 0.45], fill=(225, 248, 255, 255))
        if built == "closed":
            lock(d, x + 30, y - 30)
    img.alpha_composite(layer)


def lock(d, x, y):
    """Padlock: a gate painted in the built map but closed (its neighbour is not built yet)."""
    d.ellipse([x - 22, y - 22, x + 22, y + 22], fill=(255, 255, 255, 255))
    d.arc([x - 9, y - 16, x + 9, y + 4], 180, 360, fill=(70, 80, 90), width=5)
    d.rounded_rectangle([x - 12, y - 6, x + 12, y + 13], radius=4, fill=(70, 80, 90))


def draw_travel(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for pts, style, label in TRAVEL:
        col = TRAVEL_STYLE[style]
        for p0, p1 in zip(pts, pts[1:]):
            d.line([p0, p1], fill=(255, 255, 255, 185), width=26)
            dashed(d, p0, p1, col + (255,), 13, 30, 16)
        for p in (pts[0], pts[-1]):
            d.ellipse([p[0] - 12, p[1] - 12, p[0] + 12, p[1] + 12], fill=col + (255,), outline=(255, 255, 255, 255), width=4)
        # label on the longest segment
        seg = max(zip(pts, pts[1:]), key=lambda s: (s[0][0] - s[1][0]) ** 2 + (s[0][1] - s[1][1]) ** 2)
        mx, my = (seg[0][0] + seg[1][0]) / 2, (seg[0][1] + seg[1][1]) / 2
        tw = d.textlength(label, font=F_LINK)
        d.rounded_rectangle([mx - tw / 2 - 12, my - 18, mx + tw / 2 + 12, my + 18], radius=14, fill=(255, 255, 255, 235), outline=col + (255,), width=3)
        d.text((mx - tw / 2, my - 15), label, font=F_LINK, fill=col)
    img.alpha_composite(layer)


def draw_arrows(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for mid, side, pos, label, col in ARROWS:
        mp = MAPS[mid]
        if side == "B":  # downward arrow under the map, label below it
            x, y = pos, mp["y"] + mp["h"]
            d.polygon([(x, y + 68), (x - 32, y + 10), (x + 32, y + 10)], fill=col + (255,), outline=(255, 255, 255, 255))
            tw = d.textlength(label, font=F_LINK)
            d.rounded_rectangle([x - tw / 2 - 12, y + 74, x + tw / 2 + 12, y + 114], radius=14, fill=(255, 255, 255, 240), outline=col + (255,), width=3)
            d.text((x - tw / 2, y + 77), label, font=F_LINK, fill=col)
            continue
        x = mp["x"] if side == "L" else mp["x"] + mp["w"]
        y = pos
        sgn = -1 if side == "L" else 1
        tip = x + sgn * 68
        d.polygon([(tip, y), (x + sgn * 10, y - 32), (x + sgn * 10, y + 32)], fill=col + (255,), outline=(255, 255, 255, 255))
        tw = d.textlength(label, font=F_LINK)
        lx = tip + 8 if side == "R" else tip - 8 - tw - 24
        d.rounded_rectangle([lx, y - 21, lx + tw + 24, y + 21], radius=14, fill=(255, 255, 255, 240), outline=col + (255,), width=3)
        d.text((lx + 12, y - 16), label, font=F_LINK, fill=col)
    img.alpha_composite(layer)


def draw_region_labels(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for name, lv, x, y in REGION_LABELS:
        tw, lw = d.textlength(name, font=F_REGION), d.textlength(lv, font=F_REGION_LV)
        d.rounded_rectangle([x, y, x + tw + lw + 66, y + 62], radius=30, fill=NAVY + (230,), outline=(255, 255, 255, 230), width=3)
        d.text((x + 24, y + 5), name, font=F_REGION, fill=(255, 255, 255))
        d.text((x + 24 + tw + 18, y + 14), lv, font=F_REGION_LV, fill=(255, 225, 150))
    img.alpha_composite(layer)


def draw_legend_and_title(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    title = "Asteria - World Map Routes (53 maps)"
    tw = d.textlength(title, font=F_TITLE)
    d.rounded_rectangle([W / 2 - tw / 2 - 44, 26, W / 2 + tw / 2 + 44, 130], radius=44, fill=CREAM + (240,), outline=NAVY + (255,), width=5)
    d.text((W / 2 - tw / 2, 34), title, font=F_TITLE, fill=NAVY)
    x, y, w, h = LEGEND
    d.rounded_rectangle([x, y, x + w, y + h], radius=26, fill=CREAM + (240,), outline=NAVY + (255,), width=4)
    d.text((x + 26, y + 14), "How to read", font=F_LEG_H, fill=NAVY)
    yy = y + 70
    d.rectangle([x + 30, yy, x + 110, yy + 44], outline=NAVY, width=4)
    d.text((x + 128, yy + 6), "Built map (name, type, level)", font=F_LEG, fill=NAVY)
    yy += 64
    dashed_rect(d, [x + 30, yy, x + 110, yy + 44], (90, 100, 110, 255), 3)
    d.text((x + 128, yy + 6), "Planned map (COMING)", font=F_LEG, fill=NAVY)
    yy += 56
    tag = "NEW - COMING"
    tw = d.textlength(tag, font=F_TAG)
    d.rounded_rectangle([x + 20, yy + 6, x + 20 + tw + 20, yy + 34], radius=10, fill=(40, 150, 140))
    d.text((x + 30, yy + 7), tag, font=F_TAG, fill=(255, 255, 255))
    d.text((x + 40 + tw + 14, yy + 4), "Added 05/12 (53-map plan)", font=F_LEG, fill=NAVY)
    yy += 70
    for col, txt in ((PORTAL, "Portal (built)"), (PORTAL_PLANNED, "Portal (planned)")):
        d.ellipse([x + 48, yy + 8, x + 92, yy + 34], fill=col)
        d.text((x + 128, yy + 4), txt, font=F_LEG, fill=NAVY)
        yy += 54
    d.ellipse([x + 48, yy + 8, x + 92, yy + 34], fill=PORTAL_PLANNED)
    lock(d, x + 96, yy + 4)
    d.text((x + 128, yy + 4), "Gate painted but closed", font=F_LEG, fill=NAVY)
    yy += 54
    tag = "NOT LINKED YET"
    tw = d.textlength(tag, font=F_TAG)
    d.rounded_rectangle([x + 20, yy + 6, x + 20 + tw + 20, yy + 34], radius=10, fill=(215, 120, 40))
    d.text((x + 30, yy + 7), tag, font=F_TAG, fill=(255, 255, 255))
    d.text((x + 40 + tw + 14, yy + 4), "Built, no way in yet", font=F_LEG, fill=NAVY)
    yy += 54
    star(d, x + 70, yy + 20, 17)
    d.text((x + 128, yy + 4), "Boss spot", font=F_LEG, fill=NAVY)
    yy += 56
    for style, txt in (("walk", "Road (planned)"), ("ship", "Ship (planned)"), ("air", "Airship (planned)"), ("current", "Sky current (planned)")):
        dashed(d, (x + 30, yy + 18), (x + 110, yy + 18), TRAVEL_STYLE[style], 9, 18, 10)
        d.text((x + 128, yy + 2), txt, font=F_LEG, fill=NAVY)
        yy += 50
    d.polygon([(x + 110, yy + 18), (x + 70, yy - 2), (x + 70, yy + 38)], fill=(214, 110, 30))
    d.text((x + 128, yy + 2), "Train / gate to a far map", font=F_LEG, fill=NAVY)
    img.alpha_composite(layer)


LEGEND = (1150, 1240, 680, 910)


def final(bg_path, out):
    bg = Image.open(bg_path).convert("RGBA").resize((W, H), Image.LANCZOS)
    img = Image.alpha_composite(bg, Image.new("RGBA", (W, H), (247, 248, 245, 38)))
    draw_maps(img)
    draw_travel(img)
    draw_portals(img)
    draw_arrows(img)
    draw_labels(img)
    draw_region_labels(img)
    draw_legend_and_title(img)
    img.convert("RGB").save(out, optimize=True)
    print("saved", out)


if __name__ == "__main__":
    scale_layout()
    check_layout()
    if sys.argv[1] == "sketch":
        sketch(sys.argv[2])
    else:
        final(sys.argv[2], sys.argv[3])
