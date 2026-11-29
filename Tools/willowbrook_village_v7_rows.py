"""Collision of Willowbrook Village V7 (48 x 32), classified by eye from the painting (docs/reference/world-design/village-v7-painted/grid-*.jpg,
checked on village-v7-solids*.jpg). Read by Tools/build-willowbrook-village-painted.py rows: the map starts all 'T' (solid), PAINT is applied in
order as inclusive rects (char, x0, y0, x1, y1): first the open ground, then the painted houses / walls / lanterns / rocks that cut into it.
p plaza paving  d dirt / lane  g grass (walkable flowers, small pots)  T solid. The 3 HUD rows and the border are forced solid afterwards.
Residences' front yards that only lead into the forest (SW cottage, blue cottage, SE cottage) stay solid: they would be dead-end pockets.
"""

PAINT = [
    # ---- open ground ----
    ("p", 13, 10, 35, 21),   # the big central plaza (user 27/11: "ở giữa to to ra để người chơi có thể buôn bán")
    ("p", 20, 20, 27, 24),   # the wide south road to the gate
    ("p", 22, 25, 25, 25),   # the gate portal row, at the foot of the arch (rows 26-28 under the painted arch stay solid: the hero would be drawn ON the arch)
    ("p", 22, 9, 25, 9),     # Guild Hall stairs
    ("d", 3, 11, 12, 11),    # lane in front of the Card shop (between it and the potion shop roof)
    ("d", 3, 18, 12, 18),    # lane in front of the potion shop
    ("d", 12, 16, 12, 17),   # its mouth onto the plaza, past the barrels
    ("p", 9, 17, 10, 17),    # potion shop steps
    ("g", 13, 7, 16, 9),     # grass between the Card shop fence and the Guild Hall
    ("g", 31, 7, 34, 9),     # grass between the Guild Hall and the Forge fence
    ("d", 34, 11, 35, 18),   # lane between the Forge, the Pet house and the plaza
    ("d", 36, 18, 38, 18),   # in front of the Pet house (Lumi at 39,18 closes its east end)
    ("p", 37, 17, 39, 17),   # Pet house steps
    ("g", 28, 21, 33, 24),   # flower lawn east of the south road
    # ---- painted things inside the open ground ----
    ("T", 13, 10, 13, 10),   # flower pot by the Card shop steps
    ("T", 15, 10, 15, 11),   # lantern NW (post + stone base)
    ("T", 32, 10, 32, 11),   # lantern NE
    ("T", 34, 10, 35, 10),   # flower pot + barrel by the Forge
    ("T", 35, 3, 46, 11),    # Forge (anvil, crates, barrels on row 11)
    ("T", 36, 12, 47, 16),   # Pet house + hay yard fence (anvil stump at 36,12)
    ("T", 36, 17, 36, 17), ("T", 40, 17, 47, 17),   # flower pots either side of the steps, yard fence
    ("T", 35, 15, 35, 15),   # lantern E
    ("T", 36, 19, 47, 26),   # SE cottage + its fence
    ("T", 34, 22, 35, 26),   # SE cottage west fence / barrel
    ("T", 32, 22, 33, 24),   # big rocks east of the road
    ("T", 34, 20, 34, 20),   # lantern SE
    ("T", 27, 22, 28, 22),   # lantern S right
    ("T", 19, 22, 20, 22),   # lantern S left
    ("T", 0, 25, 21, 28),    # gate wall + tower west of the arch
    ("T", 26, 25, 47, 28),   # gate wall + tower east of the arch
    ("T", 12, 15, 12, 15),   # lantern W
    ("T", 0, 19, 12, 19),    # SW cottage roof ridge
    ("T", 0, 20, 18, 24),    # SW cottage + blue-roof cottage (lantern SW at 13,20)
]

EDGE_OPEN = []   # no walkable border tile: the only exit is the gate's portal row (28), inside the map
