"""Asteria World Routes map: ChatGPT's text-free background + a route diagram drawn on top (labels, nodes, links).

Design by ChatGPT (docs/reference/world-design/region-route-maps/region-route-maps-design-chatgpt.txt): art without text,
labels / nodes / routes laid over it by code so every name and level is spelled right. Connections for built maps come from
the game code (region-route-maps/map-connections.txt); planned ones from the World Master Plan.

Usage: python Tools/build-world-route-map.py <background.png> <out.png>
"""
import sys
from PIL import Image, ImageDraw, ImageFont, ImageFilter

W, H = 3072, 2048
FONT_DIR = "Assets/Resources/Fonts/Nunito/"
F_REGION = ImageFont.truetype(FONT_DIR + "Nunito-ExtraBold.ttf", 40)
F_REGION_LV = ImageFont.truetype(FONT_DIR + "Nunito-Bold.ttf", 28)
F_NAME = ImageFont.truetype(FONT_DIR + "Nunito-ExtraBold.ttf", 27)
F_LV = ImageFont.truetype(FONT_DIR + "Nunito-Bold.ttf", 23)
F_TAG = ImageFont.truetype(FONT_DIR + "Nunito-ExtraBold.ttf", 19)
F_TITLE = ImageFont.truetype(FONT_DIR + "Nunito-ExtraBold.ttf", 60)
F_LEG = ImageFont.truetype(FONT_DIR + "Nunito-Bold.ttf", 26)
F_LEG_H = ImageFont.truetype(FONT_DIR + "Nunito-ExtraBold.ttf", 32)

NAVY = (50, 86, 107)
INK_FADED = (120, 132, 140)
CREAM = (255, 251, 240)
KIND_COLOR = {"village": (226, 160, 60), "field": (96, 170, 90), "dungeon": (140, 100, 190)}
LINK_STYLE = {  # colour, width, dashed
    "walk": ((110, 84, 60), 14, False),
    "train": ((214, 110, 30), 16, False),
    "walk-planned": ((125, 105, 85), 12, True),
    "ship-planned": ((40, 120, 205), 12, True),
    "air-planned": ((225, 140, 40), 12, True),
    "gate-planned": ((140, 75, 210), 12, True),
}

# ---- map nodes: id -> (name, kind, level text, built, x, y)  (x, y = node centre on the 3072x2048 canvas, set per region below)
NODES = {}
NODE_REGION = {}
REGIONS = []  # (name, lv, x, y) region plaque positions


def region(name, lv, x, y, nodes):
    """A region block: navy plaque at (x, y) (top-left), its maps stacked under it, north first. nodes: [(id, name, kind, lv, built)]."""
    REGIONS.append((name, lv, x, y))
    for i, (nid, nname, kind, nlv, built) in enumerate(nodes):
        NODE_REGION[nid] = name
        NODES[nid] = (nname, kind, nlv, built, x + 40, y + 116 + i * 124)


def build_layout(blocks):
    """blocks: region name -> (x, y) top-left of its block on the 3072x2048 canvas."""
    b = blocks
    region("TAURUS", "Lv 1-10", *b["Taurus"], [
        ("rootshrine", "Ancient Root Shrine", "dungeon", "Lv 8-10 - Boss Lv 10", True),
        ("clover", "Clover Meadows", "field", "Lv 1-10 - Boss Lv 9", True),
        ("willowbrook", "Willowbrook Village", "village", "Start town - Safe", True)])
    region("GEMINI", "Lv 11-18", *b["Gemini"], [
        ("twinleaf", "Twinleaf Haven", "village", "Lv 11-18", False),
        ("whispermirror", "Whispermirror Forest", "field", "Lv 11-18", False),
        ("reflections", "Hall of Reflections", "dungeon", "Lv 18", False)])
    region("CANCER", "Lv 19-26", *b["Cancer"], [
        ("silvermoon", "Silvermoon Shores", "field", "Lv 19-26", False),
        ("pearlharbor", "Pearlharbor", "village", "Lv 19-26 - port", False),
        ("nacreveil", "Nacreveil Palace", "village", "Sea-floor town - Safe", True),
        ("lunarreef", "Lunar Reef Temple", "dungeon", "Lv 24-26 - Boss Lv 27", True)])
    region("CAPRICORN", "Lv 27-34", *b["Capricorn"], [
        ("snowrest", "Snowrest Village", "village", "Lv 27-34", False),
        ("rimepine", "Rimepine Highlands", "field", "Lv 27-34", False),
        ("glacial", "Glacial Crown Cavern", "dungeon", "Lv 34", False)])
    region("VIRGO", "Lv 35-42", *b["Virgo"], [
        ("sylvan", "Sylvan Sanctuary", "village", "Lv 35-42", False),
        ("everroot", "Everroot Wilds", "field", "Lv 35-42", False),
        ("renewal", "Sanctuary of Renewal", "dungeon", "Lv 42", False)])
    region("LIBRA", "Lv 43-50", *b["Libra"], [
        ("judgement", "Hall of Judgement", "dungeon", "Lv 47-49 - Boss Lv 50", True),
        ("clockwork", "Clockwork Outskirts", "field", "Lv 44-48 - Boss Lv 49", True),
        ("aurelith", "Aurelith Capital", "village", "Capital - Safe", True)])
    region("SAGITTARIUS", "Lv 51-57", *b["Sagittarius"], [
        ("windrunner", "Windrunner Camp", "village", "Lv 51-57", False),
        ("galecrest", "Galecrest Frontier", "field", "Lv 51-55 - Boss Lv 56", True),
        ("archery", "Celestial Archery Grounds", "dungeon", "Lv 54-56 - Boss Lv 57", True)])
    region("SCORPIO", "Lv 58-64", *b["Scorpio"], [
        ("duskmire", "Duskmire Refuge", "village", "Lv 58-64", False),
        ("venomfen", "Venomfen Expanse", "field", "Lv 58-64", False),
        ("drowned", "Drowned Reliquary", "dungeon", "Lv 64", False)])
    region("ARIES", "Lv 65-71", *b["Aries"], [
        ("ashenhold", "Ashenhold Fortress", "village", "Lv 65-71", False),
        ("cinderfall", "Cinderfall Highlands", "field", "Lv 65-71", False),
        ("infernal", "Infernal Forge", "dungeon", "Lv 71", False)])
    region("LEO", "Lv 72-78", *b["Leo"], [
        ("solara", "Solara Oasis", "village", "Lv 72-78", False),
        ("gilded", "Gilded Dunes", "field", "Lv 72-78", False),
        ("eclipse", "Eclipse Palace", "dungeon", "Lv 78", False)])
    region("AQUARIUS", "Lv 79-84", *b["Aquarius"], [
        ("aetherhaven", "Aetherhaven", "village", "Lv 79-84", False),
        ("skydrift", "Skydrift Archipelago", "field", "Lv 79-84", False),
        ("starfall", "Starfall Observatory", "dungeon", "Lv 84", False)])
    region("PISCES", "Lv 85-90", *b["Pisces"], [
        ("moontide", "Moontide Haven", "village", "Lv 85-90", False),
        ("starlit", "Starlit Tides", "field", "Lv 85-90", False),
        ("abyss", "Abyss of Remembrance", "dungeon", "Lv 90", False)])
    region("XIII", "Lv 90+", *b["XIII"], [
        ("nameless", "Nameless Sanctuary", "village", "Lv 90", False),
        ("firstworld", "Ruins of the First World", "field", "Lv 90", False),
        ("oblivion", "Throne of Oblivion", "dungeon", "Lv 90", False)])


# ---- links: (a, b, style). Built ones = portals in code; planned ones = World Master Plan / design decisions.
LINKS = [
    # built (code)
    ("willowbrook", "clover", "walk"), ("clover", "rootshrine", "walk"),
    ("willowbrook", "aurelith", "train"),
    ("aurelith", "clockwork", "walk"), ("clockwork", "judgement", "walk"), ("clockwork", "galecrest", "walk"),
    ("galecrest", "archery", "walk"),
    ("nacreveil", "lunarreef", "walk"),
    # planned inside regions
    ("twinleaf", "whispermirror", "walk-planned"), ("whispermirror", "reflections", "walk-planned"),
    ("pearlharbor", "silvermoon", "walk-planned"), ("pearlharbor", "nacreveil", "walk-planned"),
    ("snowrest", "rimepine", "walk-planned"), ("rimepine", "glacial", "walk-planned"),
    ("sylvan", "everroot", "walk-planned"), ("everroot", "renewal", "walk-planned"),
    ("galecrest", "windrunner", "walk-planned"),
    ("duskmire", "venomfen", "walk-planned"), ("venomfen", "drowned", "walk-planned"),
    ("ashenhold", "cinderfall", "walk-planned"), ("cinderfall", "infernal", "walk-planned"),
    ("solara", "gilded", "walk-planned"), ("gilded", "eclipse", "walk-planned"),
    ("aetherhaven", "skydrift", "walk-planned"), ("skydrift", "starfall", "walk-planned"),
    ("moontide", "starlit", "walk-planned"), ("starlit", "abyss", "walk-planned"),
    ("nameless", "firstworld", "walk-planned"), ("firstworld", "oblivion", "walk-planned"),
    # planned between regions (World Master Plan V3)
    ("clover", "whispermirror", "walk-planned", ("L", "R", 535)),      # Taurus -> Gemini: forest road NW, on foot
    ("twinleaf", "pearlharbor", "ship-planned", ("L", "L", 70)),       # Gemini -> Cancer: river down to the harbour, ship
    ("pearlharbor", "snowrest", "ship-planned", ("L", "L", 70)),       # Cancer -> Capricorn: coastal ship to the mountain foot
    ("rimepine", "everroot", "walk-planned"),         # Capricorn -> Virgo: mountain pass, on foot
    ("everroot", "clockwork", "walk-planned"),        # Virgo -> Libra: forest avenue, on foot
    ("galecrest", "venomfen", "walk-planned", ("R", "L", 2420)),        # Sagittarius -> Scorpio: pass down to the swamp
    ("venomfen", "cinderfall", "walk-planned", ("R", "R", 2995)),       # Scorpio -> Aries: stone bridge
    ("cinderfall", "gilded", "walk-planned", ("R", "R", 2995)),         # Aries -> Leo: canyon road
    ("solara", "aetherhaven", "air-planned"),         # Leo -> Aquarius: desert airship
    ("skydrift", "starlit", "gate-planned"),          # Aquarius -> Pisces: sky current gate
    ("abyss", "nameless", "gate-planned"),            # Pisces -> XIII: memory gate after the final story
]


def dashed_line(d, a, b, color, width, dash=26, gap=18):
    import math
    (x0, y0), (x1, y1) = a, b
    L = math.hypot(x1 - x0, y1 - y0)
    if L == 0:
        return
    ux, uy = (x1 - x0) / L, (y1 - y0) / L
    t = 0.0
    while t < L:
        e = min(t + dash, L)
        d.line([(x0 + ux * t, y0 + uy * t), (x0 + ux * e, y0 + uy * e)], fill=color, width=width)
        t = e + gap


def draw_icon(d, kind, cx, cy, r, built):
    col = KIND_COLOR[kind] if built else (175, 178, 180)
    edge = (255, 255, 255)
    d.ellipse([cx - r, cy - r, cx + r, cy + r], fill=col, outline=edge, width=5)
    s = r * 0.55
    w = (255, 255, 255)
    if kind == "village":  # little house
        d.polygon([(cx - s, cy), (cx, cy - s), (cx + s, cy)], fill=w)
        d.rectangle([cx - s * 0.7, cy, cx + s * 0.7, cy + s * 0.8], fill=w)
    elif kind == "field":  # crossed swords look: a diamond
        d.polygon([(cx, cy - s), (cx + s, cy), (cx, cy + s), (cx - s, cy)], fill=w)
    else:  # dungeon: an arch
        d.rectangle([cx - s * 0.8, cy - s * 0.1, cx + s * 0.8, cy + s * 0.85], fill=w)
        d.ellipse([cx - s * 0.8, cy - s * 0.9, cx + s * 0.8, cy + s * 0.7], fill=w)
        d.rectangle([cx - s * 0.3, cy + s * 0.05, cx + s * 0.3, cy + s * 0.85], fill=col)


def draw_node(img, nid):
    name, kind, lv, built, x, y = NODES[nid]
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    r = 30
    tw = max(d.textlength(name, font=F_NAME), d.textlength(lv, font=F_LV))
    bx0, by0 = x - r - 10, y - 40
    bx1, by1 = x + r + 18 + tw + 22, y + 40
    fill = CREAM + ((246,) if built else (205,))
    edge = KIND_COLOR[kind] if built else (170, 175, 180)
    d.rounded_rectangle([bx0 + 4, by0 + 6, bx1 + 4, by1 + 6], radius=24, fill=(40, 60, 80, 60))  # soft shadow
    d.rounded_rectangle([bx0, by0, bx1, by1], radius=24, fill=fill, outline=edge + (255,), width=4)
    draw_icon(d, kind, x, y, r, built)
    ink = NAVY if built else INK_FADED
    d.text((x + r + 18, y - 32), name, font=F_NAME, fill=ink)
    d.text((x + r + 18, y + 2), lv, font=F_LV, fill=ink)
    if not built:
        tag = "COMING"
        tw2 = d.textlength(tag, font=F_TAG)
        d.rounded_rectangle([bx1 - tw2 - 26, by0 - 16, bx1 - 4, by0 + 12], radius=12, fill=(150, 160, 170, 235))
        d.text((bx1 - tw2 - 15, by0 - 15), tag, font=F_TAG, fill=(255, 255, 255))
    img.alpha_composite(layer)


def draw_region_plaque(img, name, lv, x, y):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    tw = d.textlength(name, font=F_REGION)
    lw = d.textlength(lv, font=F_REGION_LV)
    w = tw + lw + 70
    x = x + w / 2; y = y + 34
    d.rounded_rectangle([x - w / 2, y - 32, x + w / 2, y + 32], radius=32, fill=(50, 86, 107, 225), outline=(255, 255, 255, 230), width=3)
    d.text((x - w / 2 + 26, y - 27), name, font=F_REGION, fill=(255, 255, 255))
    d.text((x - w / 2 + 26 + tw + 18, y - 18), lv, font=F_REGION_LV, fill=(255, 226, 150))
    img.alpha_composite(layer)


def card_box(nid):
    """Card rectangle of a node (same maths as draw_node)."""
    name, kind, lv, built, x, y = NODES[nid]
    tw = max(F_NAME.getlength(name), F_LV.getlength(lv))
    return (x - 40, y - 40, x + 30 + 18 + tw + 22, y + 40)


def anchors(a, b):
    """Same region (stacked): icon centre to icon centre, the line shows in the gap between cards. Otherwise the pair of
    card-edge midpoints closest to each other, so a road never runs under its own cards."""
    if same_region(a, b):
        return NODES[a][4:6], NODES[b][4:6]
    def pts(nid):
        x0, y0, x1, y1 = card_box(nid)
        return [((x0 + x1) / 2, y0), ((x0 + x1) / 2, y1), (x0, (y0 + y1) / 2), (x1, (y0 + y1) / 2)]
    best = min(((pa, pb) for pa in pts(a) for pb in pts(b)), key=lambda q: (q[0][0] - q[1][0]) ** 2 + (q[0][1] - q[1][1]) ** 2)
    return best


def same_region(a, b):
    return NODE_REGION[a] == NODE_REGION[b]


def draw_links(img):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    for link in LINKS:
        a, b, style = link[:3]
        col, w, dashed = LINK_STYLE[style]
        if len(link) > 3:  # elbow route through a gutter: leave a's card on side sa, run along x = gx, enter b's card on side sb
            sa, sb, gx = link[3]
            def side(nid, sd):
                x0, y0, x1, y1 = card_box(nid)
                return (x0 if sd == "L" else x1, (y0 + y1) / 2)
            pa, pb = side(a, sa), side(b, sb)
            path = [pa, (gx, pa[1]), (gx, pb[1]), pb]
        else:
            pa, pb = anchors(a, b)
            path = [pa, pb]
        for q0, q1 in zip(path, path[1:]):
            draw_segment(d, q0, q1, col, w, dashed)
        if not same_region(a, b):
            for (px, py) in (pa, pb):
                d.ellipse([px - 14, py - 14, px + 14, py + 14], fill=col + (255,), outline=(255, 255, 255, 255), width=5)
    img.alpha_composite(layer)


def draw_segment(d, pa, pb, col, w, dashed):
    if True:
        if dashed:  # continuous light halo under the dashes so the route reads on the busy art
            d.line([pa, pb], fill=(255, 255, 255, 190), width=w + 12)
            dashed_line(d, pa, pb, col + (255,), w, 30, 16)
        else:
            d.line([pa, pb], fill=(255, 255, 255, 235), width=w + 12)
            d.line([pa, pb], fill=col + (255,), width=w)


def draw_legend(img, x, y):
    layer = Image.new("RGBA", img.size, (0, 0, 0, 0))
    d = ImageDraw.Draw(layer)
    lines = [("walk", "Road / portal (built)"), ("train", "Train (built)"),
             ("walk-planned", "Road (planned)"), ("ship-planned", "Ship (planned)"),
             ("air-planned", "Airship (planned)"), ("gate-planned", "Magic gate (planned)")]
    w, h = 800, 256
    d.rounded_rectangle([x, y, x + w, y + h], radius=26, fill=CREAM + (240,), outline=NAVY + (255,), width=4)
    d.text((x + 26, y + 8), "How to read", font=F_LEG_H, fill=NAVY)
    yy = y + 56
    for i, (style, label) in enumerate(lines):
        cx = x + 26 + (i % 2) * 390
        ry = yy + (i // 2) * 34
        col, lw, dashed = LINK_STYLE[style]
        if dashed:
            dashed_line(d, (cx, ry + 16), (cx + 80, ry + 16), col + (255,), lw, 16, 10)
        else:
            d.line([(cx, ry + 16), (cx + 80, ry + 16)], fill=col + (255,), width=lw)
        d.text((cx + 96, ry), label, font=F_LEG, fill=NAVY)
    ry = yy + 3 * 34 + 2
    cx = x + 26
    for kind, label in (("village", "Village"), ("field", "Hunting field"), ("dungeon", "Dungeon")):
        draw_icon(d, kind, cx + 20, ry + 18, 20, True)
        d.text((cx + 50, ry + 2), label, font=F_LEG, fill=NAVY)
        cx += 70 + d.textlength(label, font=F_LEG) + 20
    ry += 42
    d.rounded_rectangle([x + 26, ry + 4, x + 136, ry + 34], radius=12, fill=(150, 160, 170, 235))
    d.text((x + 38, ry + 6), "COMING", font=F_TAG, fill=(255, 255, 255))
    d.text((x + 150, ry), "Not built yet (faded)   Boss Lv = field / dungeon boss", font=F_LEG, fill=NAVY)
    img.alpha_composite(layer)


def main(bg_path, out_path, centres):
    bg = Image.open(bg_path).convert("RGBA").resize((W, H), Image.LANCZOS)
    veil = Image.new("RGBA", (W, H), (255, 255, 255, 60))  # soften the art so routes and labels read
    img = Image.alpha_composite(bg, veil)
    build_layout(centres)
    draw_links(img)
    for name, lv, x, y in REGIONS:
        draw_region_plaque(img, name, lv, x, y)
    for nid in NODES:
        draw_node(img, nid)
    d = ImageDraw.Draw(img)
    title = "Asteria - World Routes"
    tw = d.textlength(title, font=F_TITLE)
    d.rounded_rectangle([W / 2 - tw / 2 - 40, 22, W / 2 + tw / 2 + 40, 112], radius=40, fill=CREAM + (240,), outline=NAVY + (255,), width=4)
    d.text((W / 2 - tw / 2, 30), title, font=F_TITLE, fill=NAVY)
    draw_legend(img, LEGEND_XY[0], LEGEND_XY[1])
    img.convert("RGB").save(out_path, optimize=True)
    print("saved", out_path)


# Region centres on the 3072x2048 canvas (from ChatGPT's reply for the background, scaled x2) and the legend corner.
CENTRES = {  # top-left of each region block
    "Taurus": (560, 1540), "Gemini": (120, 1170), "Cancer": (120, 590), "Capricorn": (180, 170), "Virgo": (720, 150),
    "Libra": (1400, 540), "Sagittarius": (1900, 150), "XIII": (2560, 130), "Scorpio": (2480, 540), "Aries": (2500, 950),
    "Leo": (2440, 1360), "Aquarius": (1800, 1560), "Pisces": (1100, 1600),
}
LEGEND_XY = (2240, 1782)

if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2], CENTRES)
