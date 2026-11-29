"""Collision of Willowbrook V8 "capital of districts" (96 x 64), classified by eye from the approved master painting
(village-v8-master-chatgpt-4, user: "ok hình mới ổn rồi đó"; the 3 x 3 window redraws keep every position) on a numbered tile grid.
Read by Tools/build-willowbrook-village-painted.py rows: the map starts all 'T' (solid), PAINT is applied in order as inclusive rects
(char, x0, y0, x1, y1): first the open ground, then painted buildings / walls / banner bases / water cut back in. p paving  w water  T solid.
The 3 HUD rows (61-63) and the border are forced solid afterwards.
Walkable districts: central plaza (low), palace landing + twin stairs + porch (high), market street (W), craftsmen terrace with the Forge (E,
up its stair from the plaza), Pet house terrace (SE, along the path south of the canal), south road to the city gate.
The observatory (NW) and the residential hill (NE) are painted backdrop only: their stairs are not opened (no NPC or shop there).
"""
import math

PAINT = []

# ---- central plaza (ellipse) + south road ----
for _y in range(26, 46):
    _h = math.sqrt(max(0.0, 1 - ((_y - 35.5) / 9.6) ** 2)) * 16
    PAINT.append(("p", int(round(48 - _h)), _y, int(round(48 + _h)), _y))
PAINT += [
    ("p", 44, 40, 52, 48),   # south road to the city gate (portal row 48 at the foot of the arch)
    ("p", 43, 23, 53, 26),   # lower central stair: plaza -> palace landing
    ("p", 37, 20, 61, 22),   # palace landing
    ("p", 41, 12, 44, 19),   # palace stair W
    ("p", 52, 12, 56, 19),   # palace stair E
    ("p", 43, 11, 55, 12),   # palace porch in front of the door
    ("T", 45, 18, 51, 20),   # emblem + hedge between the palace stairs
    # ---- market street (W) + its link to the plaza ----
    ("p", 12, 29, 33, 34), ("p", 9, 34, 33, 39), ("p", 18, 28, 21, 28),   # market street (potion shop door x9-11 rows 30-33, card shop door x18-20 rows 25-28)
    ("T", 11, 36, 12, 38),   # market lamp post
    ("p", 29, 29, 36, 33),
    ("T", 20, 30, 30, 35),   # big market stall (its west edge column 19 is walkable)
    ("T", 23, 35, 32, 39),   # market house by the bridge
    ("T", 32, 32, 33, 33),   # banner base W
    # ---- craftsmen terrace (E): stair up from the plaza, the Forge front ----
    ("p", 66, 32, 71, 36), ("p", 63, 35, 66, 36),   # stair up to the craftsmen terrace + its foot on the plaza
    ("p", 70, 33, 80, 33),   # terrace in front of the Forge, to the fire where Bram stands (east of it only crates) (row 34 is its low balustrade: solid, ChatGPT in-game review 27/11)
    ("T", 76, 33, 78, 33),   # anvil
    ("p", 75, 34, 79, 34),   # step round the anvil along the balustrade foot (else the terrace east of the anvil is cut off)
    ("T", 64, 31, 65, 32),   # banner base E
    # ---- canal (E) and the path south of it to the Pet house terrace ----
    ("w", 56, 37, 70, 43), ("w", 70, 35, 92, 37),
    ("p", 53, 44, 56, 46),   # gap past the end of the low wall east of the road
    ("p", 56, 46, 62, 47), ("p", 62, 45, 69, 46),   # path along the canal
    ("p", 69, 45, 74, 47),   # stair up to the Pet house terrace
    ("p", 73, 44, 76, 44), ("p", 70, 45, 77, 45), ("p", 75, 46, 77, 46),   # Pet house doorstep + forecourt (fence / stall at x78+ stay solid)
    # ---- low walls / banners on the plaza rim ----
    ("T", 39, 38, 41, 40), ("T", 55, 38, 57, 40),   # lower banner bases on the low walls
    ("T", 34, 26, 39, 28), ("T", 57, 26, 62, 28),   # small balustrades at the top of the plaza
]
# low wall from the market link down to the gate tower (W of the road): everything SW of it is grass / canal
for _y in range(34, 49):
    PAINT.append(("T", 30, _y, min(43, int(round(33 + (_y - 34) * 1.4))), _y))
# low wall E of the road (except the gap at rows 44-45) and the plaza edge above the canal
for _y in range(40, 49):
    if _y not in (44, 45):
        PAINT.append(("T", 53, _y, 55, _y))

EDGE_OPEN = []
