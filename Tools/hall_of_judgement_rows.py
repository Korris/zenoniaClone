"""Collision of Hall of Judgement (72 x 48, 05/12/2026), read by Tools/build-willowbrook-village-painted.py rows judgement.

The painting (ChatGPT, approved master + 4 rigid window redraws) is a ruined white-marble cathedral: light paving floors with gold inlay lines, raised
tiers with visible faces (arcades, balustrades), stairs, pillars / statues / banners along the walls, rubble and a purple crystal chasm.
Rows start from a per-pixel classifier on the INSTALLED ground (32 px / tile sample): floor = light, low-saturation paving with little local contrast
(the gold inlay lines are let through as floor); everything else (wall faces, pillars, rubble, chasm, statues) is solid. A tile opens when
>= OPEN_FRAC of it is floor. Then: 1-tile holes in the floor open (grout, an inlay diamond), hand overrides read on the zoomed solids crops
(FORCE_SOLID, then FORCE_OPEN for the painted stairs / broken passage whose steps and cracks read as "wall"), every open tile not connected to START
is closed, the 3 HUD rows and the border are solid.
PAINT is emitted as 1x1 rects so the shared build_rows() applies it unchanged.  p ground  T solid.
"""
import os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "libra", "hall-of-judgement", "ground", "hall-of-judgement-ground-full.jpg")
W, H = 72, 48
OPEN_FRAC = 0.50
START = (11, 32)        # HallOfJudgementMap.GateArrival (vestibule floor north of the arch gate)

# (x0, y0, x1, y1) inclusive tile rects, read on the zoomed solids crops
FORCE_SOLID = [
    (8, 37, 14, 44),                     # the arch gate (top, pillars, opening): portal at its foot on row 36, the hero never walks "through" the painted arch
]
FORCE_OPEN = [
    (13, 21, 18, 27),                    # vestibule up to the Chamber of Balance (5-tile stair, rails at x 12 / 19 stay solid)
    (52, 16, 58, 22),                    # Tribunal Court up to the Hall of Final Verdict (6-tile stair)
    # Shattered Passage, upper route: the broken corridor from the Chamber's east side over the chasm to the west end of the Tribunal Court
    (27, 17, 28, 19), (27, 20, 32, 21), (31, 22, 34, 22), (33, 23, 37, 24),
    # Shattered Passage, lower route: cracked floor from the vestibule's east side to the stair landing, then up the stair to the Tribunal Court
    (28, 28, 30, 30), (29, 27, 33, 28), (33, 26, 37, 27), (37, 27, 38, 29), (38, 28, 41, 30), (39, 25, 42, 28),
    # the walkway on the arches from the stair landing down to the south-east courtyard
    (41, 30, 43, 32), (42, 32, 45, 34), (44, 34, 47, 36), (46, 36, 50, 37),
]
# chasm under the passage (the crack crossing the lower route, the gap between the upper corridor and the arch pillar): solid after FORCE_OPEN
POST_SOLID = [(33, 20, 34, 21), (34, 28, 36, 29),
              # ChatGPT review 05/12 (8,6/10): tiles poking past the floor edge onto a tier face / the chasm rim
              (34, 22, 34, 22), (47, 15, 48, 15), (60, 39, 60, 41), (59, 40, 71, 41)]
EDGE_OPEN = []


def classify():
    """Per tile floor score 0..1 on the installed painting: paving = bright, not too saturated, smooth (median local contrast low)."""
    import cv2
    im = Image.open(PAINTING).convert("RGB").resize((W * 32, H * 32), Image.LANCZOS)
    a = np.asarray(im).astype(np.float32)
    lum = a.mean(2)
    sat = cv2.cvtColor((a / 255).astype(np.float32), cv2.COLOR_RGB2HSV)[..., 1]
    l = cv2.GaussianBlur(lum, (0, 0), 1)
    sd = np.sqrt(np.maximum(cv2.GaussianBlur(l * l, (0, 0), 3) - cv2.GaussianBlur(l, (0, 0), 3) ** 2, 0))
    px = (lum > 165) & (sat < 0.36) & (sd < 15)
    return px.astype(np.float32).reshape(H, 32, W, 32)[:, 3:29, :, 3:29].mean((1, 3))


def grid():
    fl = classify()
    g = [["p" if fl[y, x] >= OPEN_FRAC else "T" for x in range(W)] for y in range(H)]

    def fill(rects, ch):
        for x0, y0, x1, y1 in rects:
            for y in range(max(0, y0), min(H - 1, y1) + 1):
                for x in range(max(0, x0), min(W - 1, x1) + 1): g[y][x] = ch
    for _ in range(2):    # 1-tile holes in the floor (an inlay diamond, grout): a solid tile with 3+ open sides opens
        o = [[g[y][x] == "p" for x in range(W)] for y in range(H)]
        for y in range(1, H - 1):
            for x in range(1, W - 1):
                if g[y][x] == "T" and fl[y, x] > 0.25 and o[y - 1][x] + o[y + 1][x] + o[y][x - 1] + o[y][x + 1] >= 3: g[y][x] = "p"
    fill(FORCE_SOLID, "T"); fill(FORCE_OPEN, "p"); fill(POST_SOLID, "T")
    for y in range(H):
        for x in range(W):
            if y >= H - 3 or ((x in (0, W - 1) or y == 0) and (x, y) not in EDGE_OPEN): g[y][x] = "T"
    if os.environ.get("HJ_NOFLOOD"): return g
    seen, st = set(), [START]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not (0 <= x < W and 0 <= y < H) or g[y][x] != "p": continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    for y in range(H):
        for x in range(W):
            if g[y][x] == "p" and (x, y) not in seen: g[y][x] = "T"
    return g


# No footprint pass (docs/map-design-rules.md rule 11 tried 05/12/2026 with Tools/painted_map_footprints.py): the hall has almost no free-standing
# object on its floors (pillars, statues, banners all stand against tier faces / walls); the pass found only 4 small runs (stair newels, a stump)
# and their occluder pieces cut the pillars in half. Collision stays the classified rows.
GRID = grid()
PAINT = [(ch, x, y, x, y) for y, row in enumerate(GRID) for x, ch in enumerate(row) if ch != "T"]
