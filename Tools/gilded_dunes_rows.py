"""Collision of Gilded Dunes (72 x 48, 07/12/2026, Leo hunting map), read by Tools/build-willowbrook-village-painted.py rows dunes.
An OPEN desert (ChatGPT design: a battlefield, not terraces): the golden sand and the sunken paved roads are walkable, the red sandstone cliffs / rock stacks,
the pale ruins (columns, walls, obelisks, mausoleums), palms, bone heaps, statues and both gates are solid. Method (Tools/xiii_painted_rows_common.py):
per-pixel colour classifier on the INSTALLED painting for sand + paving (warm hue, enough saturation, bright) with a per-tile smoothness test (ruins / rock
are busy, sand is smooth), then hand overrides read on the zoomed solids crops (FORCE_SOLID / FORCE_OPEN / POST_SOLID), HUD rows + border solid, flood fill.
Footprint collision (07/12/2026, docs/map-design-rules.md rule 11, user: "kiến trúc phải thực tế: đi vào chỗ có cột thì cột che hero, đi qua cột rồi
thì hero hiện ra trước cột"): every standing OBJECT in OBJECTS (obelisks, steles, the sun wheel, the mausoleum colonnade, the fallen lion, palms, banners,
rib cages, the free rock spires) blocks only at its FOOT (`foot` rects); the tiles of its height (`open` rects) become walkable and the same pixels are
drawn over the hero, y-sorted at `base` (Tools/gilded_dunes_occluders.py -> Data/maps/gilded-dunes-occluders.json, PaintedMapOccluders.cs). Cliffs,
mesas, the map rim, the Eclipse Palace lion gate and the north sun gate stay whole (walking "behind" a cliff edge puts the hero inside the rock; the
gates are only ever stood in front of). Hand objects instead of Tools/painted_map_footprints.py: the sand, sandstone and gold ruins share one hue band,
so neither the column-run split nor the colour-histogram mask finds them (same lesson as Clockwork, map rules Sổ lỗi 05/12).
p ground  T solid.
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "leo", "gilded-dunes", "ground", "gilded-dunes-ground-full.jpg")
W, H = 72, 48
START = (18, 9)        # GildedDunesMap.GateArrival (sand road below the sun-gate stair)


def floor(hue, sat, val):
    """Sand + paving = NOT an object pixel. Objects: red sandstone / ruin bases (hue < 24, the sand is 26-40, measured 07/12 on the installed painting),
    the dark brown outlines and shadows every painted object has, palm green, banner red, pale grey stone / bone."""
    rock = (hue < 24) & (sat > 0.30)
    dark = val < 0.47
    green = (hue > 55) & (hue < 170) & (sat > 0.25)
    banner = (hue > 330) & (sat > 0.35)
    pale = (sat < 0.24) & (val > 0.55)
    return ~(rock | dark | green | banner | pale)


FORCE_SOLID = []
# read on the zoomed solids crops (docs/reference/world-design/leo-solara-desert/gilded-dunes/); x0, y0, x1, y1 inclusive tiles
FORCE_OPEN = [
    (17, 3, 20, 8),           # the sun gate's inner court + stair down to the road (the north portal row 3)
    (60, 25, 65, 27),         # the Eclipse Palace stair up to the sealed lion gate (stand at the door; the door row 24 stays solid)
    (46, 7, 59, 9),           # the Royal Hunt ground's open middle (boss court; pebbles only)
    (46, 11, 48, 13), (48, 13, 50, 15),   # the paved road up into the Royal Hunt ground (the classifier read its red rock verges across it)
    # Pyramid Necropolis (Egypt patch 07/12/2026): the great pyramid's temple stair up to the (sealed, dark) door landing + the west pyramid's stair
    (36, 30, 38, 30), (35, 31, 37, 31), (32, 32, 37, 35),
    (21, 32, 22, 34),
    (53, 14, 53, 14),          # JPEG re-encode of the Egypt patch flipped this road tile (pre-patch rows: open)
]
POST_SOLID = [
    (31, 16, 35, 22), (36, 16, 37, 21),   # the gold sun-wheel ruin (its ring is an OBJECT below: the ground behind the ring opens again)
    (63, 4, 67, 6),           # rib arcs on the north-east rim of the Royal Hunt ground (rocks behind them: no way round, stay whole)
    (5, 12, 6, 12),           # the doorway of the cliff arch behind the twin steles (decor, not a passage)
    (61, 20, 64, 24),         # the sealed lion gate's door
    # Pyramid Necropolis (Egypt patch 07/12/2026): the great pyramid's mass, the two seated Anubis statues + their plinths beside the temple stair
    (32, 23, 44, 29), (32, 30, 35, 30), (39, 30, 44, 30), (32, 31, 34, 31), (38, 31, 44, 31),
    (30, 32, 31, 34), (38, 32, 39, 34), (40, 33, 41, 33),   # the two fire-bowl pedestals beside the temple stair + the low wall east of it
    (24, 32, 26, 32),          # west pyramid: pillar base + low broken arch beside its stair
    (45, 28, 51, 32),          # east (small) pyramid + its shrine door
    (18, 16, 18, 16), (2, 34, 2, 34), (4, 34, 4, 34), (55, 37, 55, 37),   # JPEG re-encode of the Egypt patch opened these (pre-patch rows: solid)
]
EDGE_OPEN = []

# ---- footprint objects (rule 11). Coordinates in TILES (64 px each), read on 0.5-tile grid crops of the installed painting.
#   base  sort row of the occluder piece (the row of the object's ground contact): a hero whose feet are north of base + 0.65 is drawn under it
#   poly  outline of the piece (the part drawn over the hero); mask: "gc" GrabCut decides only a thin band round the polygon (tight outlines),
#         "gcfull" GrabCut inside the polygon (rough outlines of ruins / rings with ground showing through), "obj" the colour object mask inside
#         the polygon, the polygon itself ("poly": banners); "force" = polygons always drawn (palm trunks), "fill" = largest hole filled (px), "holes" minus "keep" = polygons forced to ground (seen through the object)
#   foot  rects (x0, y0, x1, y1 inclusive) that block; open  rects of the object's height that become walkable (only if reachable afterwards)
# the sun wheel: the opening inside the ring (paving behind it, the hero shows there) minus the sun disk and its 8 rays (read on a 1.6x crop)
HOLES_SUN_WHEEL = [[(34.25, 20.6), (34.25, 19.4), (34.5, 18.55), (34.9, 17.85), (35.4, 17.45), (35.9, 17.3), (36.45, 17.4), (36.95, 17.75), (37.3, 18.35),
                    (37.42, 19.2), (37.42, 20.6)]]
KEEP_SUN_DISK = [[(35.95, 17.1), (36.24, 18.43), (37.0, 18.1), (36.6, 18.84), (37.35, 19.3), (36.5, 19.37), (36.8, 20.45), (36.15, 19.6), (36.0, 20.9), (35.84, 19.6), (35.15, 20.5), (35.51, 19.38), (34.45, 19.4), (35.39, 18.89), (34.85, 18.2), (35.71, 18.45)]]
OBJECTS = [
    # Obelisk Fields (middle)
    dict(name="great-obelisk", base=15, mask="gc", foot=[(29, 14, 31, 15)], open=[(29, 9, 31, 13)],
         poly=[(30.0, 9.2), (30.8, 10.0), (30.8, 13.9), (31.25, 13.9), (31.25, 16.0), (28.85, 16.0), (28.85, 13.9), (29.1, 13.9), (29.1, 10.0)]),
    dict(name="small-obelisk-north", base=15, mask="gc", foot=[(28, 15, 28, 15)], open=[(27, 13, 28, 14)],
         poly=[(28.0, 12.95), (28.35, 13.4), (28.35, 15.0), (28.7, 15.0), (28.7, 15.95), (27.3, 15.95), (27.3, 15.0), (27.6, 15.0), (27.6, 13.4)]),
    dict(name="small-obelisk-middle", base=20, mask="gc", foot=[(29, 20, 30, 20)], open=[(29, 18, 30, 19)],
         poly=[(30.0, 17.3), (30.35, 17.75), (30.35, 19.9), (30.55, 19.9), (30.55, 20.6), (29.45, 20.6), (29.45, 19.9), (29.65, 19.9), (29.65, 17.75)]),
    dict(name="sun-wheel", base=20, mask="gcfull", foot=[(33, 20, 38, 20)], open=[(34, 16, 37, 19)],
         poly=[(32.95, 20.65), (32.95, 18.8), (32.1, 18.05), (33.2, 17.6), (33.3, 16.9), (34.0, 16.5), (34.3, 15.75), (35.0, 16.0), (35.6, 15.2),
               (36.2, 15.9), (37.0, 15.8), (37.3, 16.5), (38.1, 16.6), (38.0, 17.3), (38.95, 17.5), (38.5, 18.3), (38.7, 19.6), (38.7, 20.65)],
         holes=HOLES_SUN_WHEEL, keep=KEEP_SUN_DISK),
    dict(name="stele-east-clearing", base=20, mask="gc", foot=[(44, 20, 44, 20)], open=[(44, 18, 44, 19)],
         poly=[(44.25, 18.3), (44.65, 18.75), (44.65, 20.4), (44.8, 20.4), (44.8, 21.05), (43.8, 21.05), (43.8, 20.4), (43.9, 20.4), (43.9, 18.75)]),
    dict(name="banner-gate-road", base=10, mask="parts", fill=0, foot=[(25, 10, 25, 10)], open=[],
         force=[[(25.05, 7.92), (26.55, 7.92), (26.55, 8.18), (25.05, 8.18)], [(25.25, 8.1), (25.42, 8.1), (25.42, 10.0), (25.25, 10.0)], [(26.12, 8.1), (26.27, 8.1), (26.27, 10.05), (26.12, 10.05)], [(25.27, 9.93), (26.29, 9.93), (26.29, 10.25), (25.27, 10.25)]],
         cloth=[[(25.4, 8.1), (26.15, 8.1), (26.15, 10.05), (25.4, 10.05)]],
         poly=[(25.05, 7.92), (26.55, 7.92), (26.55, 10.25), (25.05, 10.25)]),
    dict(name="stele-twin-sunfang", base=14, mask="gcfull", foot=[(4, 14, 5, 14)], open=[(5, 13, 6, 13)],
         poly=[(3.95, 12.8), (6.2, 12.8), (6.2, 14.85), (3.95, 14.85)]),
    # palms (crown + trunk; the trunk tile is the foot)
    dict(name="palm-gate-road", base=10, mask="gcfull", foot=[(17, 10, 17, 10)], open=[(16, 8, 17, 8), (17, 9, 17, 9)],
         poly=[(15.55, 8.75), (16.2, 8.3), (17.0, 8.2), (17.8, 8.35), (18.55, 8.8), (18.4, 9.45), (17.4, 9.35), (17.4, 10.5), (16.45, 10.5), (16.45, 9.35), (15.6, 9.35)]),
    dict(name="palm-planter", base=6, mask="gcfull", force=[[(9.2, 5.6), (9.5, 5.6), (9.5, 6.0), (9.98, 6.0), (9.98, 7.05), (8.65, 7.05), (8.65, 6.0), (9.2, 6.0)]],
         foot=[(9, 6, 9, 6)], open=[],
         poly=[(8.6, 5.1), (9.1, 4.5), (9.9, 4.5), (10.3, 5.0), (10.1, 5.7), (9.5, 5.75), (9.5, 6.0), (9.98, 6.0), (9.98, 7.05), (8.65, 7.05), (8.65, 6.0),
               (9.2, 6.0), (9.2, 5.75)]),
    dict(name="palm-gate-road-east-a", base=9, mask="gcfull", foot=[(23, 9, 23, 9)], open=[],
         poly=[(22.1, 8.4), (22.6, 7.85), (23.4, 7.75), (24.15, 8.15), (24.1, 8.85), (23.75, 8.85), (23.75, 9.7), (22.95, 9.7), (22.95, 8.85), (22.2, 8.85)]),
    dict(name="palm-gate-road-east-b", base=9, mask="gcfull", foot=[(24, 9, 24, 9)], open=[],
         poly=[(23.25, 7.1), (23.8, 6.55), (24.6, 6.5), (25.3, 6.9), (25.6, 7.6), (25.0, 7.75), (24.6, 7.75), (24.6, 9.6), (23.8, 9.6), (23.8, 7.75), (23.35, 7.75)]),
    dict(name="palm-rock-road", base=14, mask="gcfull", foot=[(23, 14, 23, 14)], open=[(23, 13, 24, 13)],
         poly=[(22.75, 13.1), (23.2, 12.6), (24.1, 12.55), (24.8, 12.95), (24.5, 13.6), (23.65, 13.65), (23.65, 14.45), (22.85, 14.45), (22.85, 13.65), (22.85, 13.55)]),
    dict(name="palm-west-rim", base=23, mask="gcfull", foot=[(2, 23, 2, 23)], open=[(1, 22, 2, 22)],
         poly=[(1.1, 22.0), (1.7, 21.45), (2.8, 21.4), (3.3, 21.9), (3.0, 22.55), (2.6, 22.6), (2.6, 23.55), (1.75, 23.55), (1.75, 22.6), (1.2, 22.55)]),
    dict(name="palm-shrine", base=20, mask="gcfull", foot=[(17, 20, 18, 20)], open=[(17, 19, 18, 19)],
         poly=[(16.9, 18.95), (17.5, 18.5), (18.6, 18.45), (19.35, 18.9), (19.0, 19.45), (18.6, 19.45), (18.6, 20.5), (17.8, 20.5), (17.8, 19.45), (17.05, 19.4)]),
    dict(name="palm-basin-south", base=30, mask="gcfull", foot=[(8, 30, 8, 30)], open=[],
         poly=[(7.35, 28.8), (8.1, 28.2), (9.4, 28.15), (10.05, 28.75), (9.8, 29.35), (9.2, 29.35), (9.2, 30.15), (8.35, 30.15), (8.35, 29.35), (7.5, 29.3)]),
    # small ruins / steles
    dict(name="shrine-sunfang", base=20, mask="gcfull", foot=[(16, 20, 16, 20)], open=[(16, 19, 16, 19)],
         poly=[(15.8, 19.15), (17.1, 19.15), (17.1, 21.05), (15.8, 21.05)]),
    dict(name="ruin-pillar-west", base=26, mask="gcfull", foot=[(6, 26, 7, 26)], open=[(6, 25, 7, 25)],
         poly=[(6.0, 24.95), (8.05, 24.95), (8.05, 27.15), (6.0, 27.15)]),
    dict(name="stele-south-west", base=34, mask="gc", foot=[(3, 34, 3, 34)], open=[(3, 33, 3, 33)],
         poly=[(3.3, 32.05), (3.9, 32.6), (3.9, 34.7), (2.7, 34.7), (2.7, 32.6)]),
    dict(name="pillars-south-west", base=34, mask="gcfull", foot=[(6, 34, 8, 34)], open=[(6, 32, 8, 33)],
         poly=[(6.3, 32.35), (7.15, 32.35), (7.15, 32.0), (8.65, 32.0), (8.65, 35.25), (6.3, 35.3)]),
    # Pyramid Necropolis (Egypt patch 07/12/2026, Tools/gilded_dunes_egypt_patch.py; replaced the fallen lion + mausoleum colonnade, ChatGPT design):
    # the great step pyramid's apex is height (walk behind it on the Obelisk Fields road, rows 21-22), its mass + temple facade stay solid (POST_SOLID);
    # the east obelisk at the Praetorian court has open sand north of it
    dict(name="great-pyramid-apex", base=23, mask="poly", foot=[(35, 23, 41, 23)], open=[(36, 21, 40, 22)],
         poly=[(38.25, 21.2), (40.4, 23.05), (41.65, 23.55), (41.65, 24.4), (34.85, 24.4), (34.85, 23.55), (36.1, 23.05)]),
    dict(name="east-pyramid-apex", base=28, mask="poly", foot=[], open=[],
         poly=[(48.1, 27.3), (49.15, 28.3), (50.1, 29.2), (46.1, 29.2), (47.05, 28.3)]),
    dict(name="obelisk-praetorian-west", base=38, mask="gc", foot=[(16, 37, 17, 38)], open=[(17, 35, 17, 36)],
         poly=[(17.3, 33.15), (17.95, 34.0), (17.95, 37.3), (18.2, 37.3), (18.2, 38.65), (16.4, 38.65), (16.4, 37.3), (16.65, 37.3), (16.65, 34.0)]),
    dict(name="pillars-praetorian-west-twin", base=38, mask="gc", foot=[(19, 38, 20, 38)], open=[(19, 35, 20, 37)],
         poly=[(18.55, 35.3), (20.45, 35.3), (20.45, 39.05), (18.55, 39.05)]),
    dict(name="pillar-praetorian-west-3", base=38, mask="gc", foot=[(21, 38, 21, 38)], open=[(21, 37, 21, 37)],
         poly=[(20.75, 36.65), (21.85, 36.65), (21.85, 38.95), (20.75, 38.95)]),
    dict(name="pillar-praetorian-west-4", base=38, mask="gc", foot=[(22, 38, 23, 38)], open=[],
         poly=[(22.25, 37.55), (23.35, 37.55), (23.35, 39.05), (22.25, 39.05)]),
    dict(name="pillar-praetorian-east-a", base=39, mask="gc", foot=[(40, 39, 41, 39)], open=[(40, 38, 41, 38)],
         poly=[(40.35, 38.15), (41.65, 38.15), (41.65, 40.3), (40.35, 40.3)]),
    dict(name="pillar-praetorian-east-b", base=39, mask="gc", foot=[(42, 39, 43, 39)], open=[(42, 37, 43, 38)],
         poly=[(42.15, 36.95), (43.35, 36.95), (43.35, 39.9), (42.15, 39.9)]),
    dict(name="pillar-praetorian-east-c", base=38, mask="gc", foot=[(47, 38, 48, 38)], open=[(47, 36, 48, 37)],
         poly=[(47.25, 36.35), (48.75, 36.35), (48.75, 39.0), (47.25, 39.0)]),
    dict(name="obelisk-praetorian-east", base=38, mask="gc", foot=[(44, 38, 45, 38)], open=[(44, 35, 45, 37)],
         poly=[(45.3, 34.2), (45.95, 35.0), (45.95, 38.3), (46.2, 38.3), (46.2, 39.1), (44.4, 39.1), (44.4, 38.3), (44.65, 38.3), (44.65, 35.0)]),
    # bones (pale on the sand)
    dict(name="rib-cage-sunfang", base=20, mask="gcfull", foot=[(1, 20, 8, 20)], open=[(1, 16, 8, 19)],
         poly=[(0.3, 21.3), (0.3, 19.8), (1.0, 18.6), (1.5, 17.3), (2.8, 17.25), (4.4, 16.55), (6.5, 16.3), (7.95, 16.85), (8.75, 18.6), (9.05, 19.7), (8.9, 21.3)]),
    dict(name="rib-cage-south-west", base=41, mask="gcfull", foot=[(1, 41, 7, 41)], open=[(1, 38, 7, 40)],
         poly=[(0.1, 42.0), (0.2, 39.4), (1.5, 38.55), (3.6, 38.3), (5.9, 38.1), (6.55, 39.0), (7.45, 40.3), (7.75, 41.3), (7.25, 42.0)]),
    dict(name="rib-arcs-royal-hunt", base=6, mask="gcfull", foot=[(53, 6, 58, 6)], open=[(54, 5, 56, 5)],
         poly=[(53.2, 7.05), (53.5, 6.0), (53.85, 5.6), (54.8, 4.95), (56.0, 4.8), (57.4, 4.9), (58.7, 5.35), (59.35, 6.3), (59.35, 7.1)]),
    dict(name="bone-heap-royal-hunt", base=11, mask="gcfull", foot=[(51, 11, 55, 11)], open=[(52, 10, 55, 10)],
         poly=[(51.25, 11.5), (51.35, 10.6), (52.2, 10.0), (52.75, 9.55), (53.35, 9.55), (53.65, 10.0), (54.6, 10.05), (55.5, 10.45), (56.05, 11.0), (56.05, 11.65), (51.2, 11.65)]),
    # Royal Hunt ground banners
    dict(name="banner-spire-royal-hunt", base=10, mask="parts", fill=0, foot=[(60, 10, 61, 10)], open=[(60, 8, 61, 9)],
         force=[[(60.04, 10.48), (60.3, 8.6), (60.48, 7.55), (60.66, 8.6), (60.98, 10.48)], [(60.74, 6.98), (62.26, 6.98), (62.26, 7.18), (60.74, 7.18)], [(60.97, 7.1), (61.12, 7.1), (61.12, 10.23), (60.97, 10.23)], [(61.8, 7.1), (61.92, 7.1), (61.92, 10.2), (61.8, 10.2)]],
         cloth=[[(61.12, 7.15), (61.82, 7.15), (61.82, 9.7), (61.12, 9.7)]],
         poly=[(60.0, 6.98), (62.26, 6.98), (62.26, 10.48), (60.0, 10.48)]),
    dict(name="banner-royal-hunt-north", base=5, mask="parts", fill=0, foot=[(49, 5, 50, 5)], open=[],
         force=[[(49.58, 3.27), (50.98, 3.27), (50.98, 3.43), (49.58, 3.43)], [(49.72, 3.35), (49.89, 3.35), (49.89, 6.12), (49.72, 6.12)], [(50.62, 3.35), (50.76, 3.35), (50.76, 5.97), (50.62, 5.97)], [(49.68, 5.95), (49.93, 5.95), (49.93, 6.15), (49.68, 6.15)]],
         cloth=[[(49.88, 3.4), (50.65, 3.4), (50.65, 5.75), (49.88, 5.75)]],
         poly=[(49.58, 3.27), (50.98, 3.27), (50.98, 6.15), (49.58, 6.15)]),
    # free-standing red rock spires (only these, not the mesas / cliffs)
    dict(name="rock-spire-south", base=40, mask="gcfull", fill=6000, foot=[(56, 39, 58, 40)], open=[(56, 35, 58, 38)],
         poly=[(55.25, 40.35), (55.55, 38.0), (56.15, 36.0), (56.95, 35.25), (58.05, 35.35), (58.65, 36.0), (58.85, 37.5), (59.45, 39.0), (59.55, 40.35)]),
    dict(name="rock-blade-north", base=10, mask="gcfull", fill=6000, foot=[(34, 9, 35, 10)], open=[(34, 7, 35, 8)],
         poly=[(33.35, 10.5), (33.55, 9.6), (34.35, 8.0), (35.15, 6.4), (35.65, 5.7), (35.8, 6.6), (35.55, 8.0), (35.35, 9.5), (35.25, 10.5)]),
]


def apply_objects(g):
    """Opens the height of every OBJECT and blocks its foot (open first, so a foot never opens); the caller flood-fills afterwards."""
    for o in OBJECTS:
        for x0, y0, x1, y1 in o["open"]:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = "p"
    for o in OBJECTS:
        for x0, y0, x1, y1 in o["foot"]:
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = "T"
    return g


def grid():
    """The colour-classified rows BEFORE the footprint objects (Tools/gilded_dunes_occluders.py draws its 'before' image from this)."""
    return common.grid(PAINTING, W, H, START, floor, open_frac=0.86, force_solid=FORCE_SOLID, force_open=FORCE_OPEN, post_solid=POST_SOLID,
                       edge_open=EDGE_OPEN, noflood=bool(os.environ.get("DUNES_NOFLOOD")))


if os.environ.get("DUNES_NOFOOT"):
    GRID = grid()
else:
    _g = common.grid(PAINTING, W, H, START, floor, open_frac=0.86, force_solid=FORCE_SOLID, force_open=FORCE_OPEN, post_solid=POST_SOLID,
                     edge_open=EDGE_OPEN, noflood=True)
    GRID = common.finish(apply_objects(_g), W, H, START, edge_open=EDGE_OPEN)
PAINT = common.paint(GRID)
