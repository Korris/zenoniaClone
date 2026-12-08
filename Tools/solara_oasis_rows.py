"""Collision of Solara Oasis V2 "Open Royal Oasis" (72 x 48, 07/12/2026), read by Tools/build-willowbrook-village-painted.py rows solara and by
Tools/solara_oasis_occluders.py (occluder pieces). Painting: Assets/ArtLibrary/maps/leo/solara-oasis/v2-open-royal/solara-oasis-v2-ground-full.png
(5 ChatGPT windows, user-approved design docs/reference/world-design/leo-solara-desert/solara-oasis/redesign-261207/solara-redesign-chatgpt.txt).
V1 tool + rows: Assets/ArtLibrary/maps/leo/solara-oasis/v1-backup/.

Why by hand: the pink-beige paving, the cream stone, the sand and the gold trim share one colour band and the compass / shadows break any colour test
(the V1 classifier opened under 1/3 of the plaza), and the V2 plan is large and simple. So:
1. OPEN = walkable spans per row (x0, x1 inclusive), read on 42-64 px / tile grid crops of the painting, including the tiles a standing object
   only HIDES (its height: the area behind a palm canopy, a pillar shaft, a stall canopy, the hall roof / columns);
2. OBJECTS (docs/map-design-rules.md rules 11-13): every standing thing blocks only at its FOOT (foot rects, solid); its height stays open and is
   drawn over the hero by an occluder piece cut from the painting (poly, refined by GrabCut in Tools/solara_oasis_occluders.py), y-sorted at `base`
   (a hero whose feet are north of base + 0.65 is drawn under it). Pieces only (no foot) for things nobody stands under from the north: the
   dock's near railing and the near railing of the dock stair (rule 12), the arch of the south sun gate (its opening is walkable: portal row 39);
3. the 3 HUD rows and the border solid, flood fill from START (unreachable open tiles close).
p ground  T solid  H building foot (never rounded into an ellipse by TileMapBase.RoundIsolatedSolids).
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
PAINTING = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "leo", "solara-oasis", "v2-open-royal", "solara-oasis-v2-ground-full.png")
W, H = 72, 48
START = (39, 29)       # SolaraOasisMap.PlazaTx/Ty (court inside the south sun gate)

# walkable spans per row, x0..x1 inclusive (height tiles of objects included, their feet are cut back by OBJECTS)
OPEN = {
    8: [(58, 60)],                                                    # dock deck west of the airship hull (portal ring top)
    9: [(28, 48), (57, 67)],                                          # royal hall floor under the roof (back colonnade = row 8); dock deck
    10: [(28, 48), (57, 67)],                                         # hall front row (front piers / pots = feet); dock deck front row
    11: [(31, 48), (58, 60)],                                         # hall forecourt (bushes behind the forge stall x 27-30); dock stair head
    12: [(31, 47), (57, 59)],                                         # palm canopy of the NW planter = height (open)
    13: [(31, 47), (56, 58)],
    14: [(21, 25), (31, 47), (55, 58)],                                         # forge floor in front of the anvil (Karim, x 21-25, ChatGPT 07/12: smith stands at his anvil); forge counter / forge-side stall = solid up to row 14
    15: [(12, 40), (55, 57)],                                         # Karim's yard in front of the forge; plaza; dock stair
    16: [(12, 28), (36, 40), (50, 56)],                               # Karim's yard: the planter's front flowers row 16 walkable (coordinator 07/12)
    17: [(23, 25), (36, 40), (50, 60)],                               # north shore lane to the north bridge head
    18: [(23, 24), (36, 40), (48, 51), (59, 60)],
    19: [(23, 24), (33, 50), (59, 60)],                               # (50, 19-20) = lake-side pillar height
    20: [(23, 24), (30, 50), (59, 60)],
    21: [(1, 3), (6, 8), (11, 49), (59, 60)],                         # lion gate foot (gate spots x 6-8), plaza; north bridge
    22: [(1, 49), (59, 60), (67, 70)],                                # waterfall terrace
    23: [(1, 49), (59, 60), (67, 69)],
    24: [(10, 18), (21, 49), (59, 60), (66, 69)],                     # teal stall canopy + pillar height; north bridge behind the gazebo dome
    25: [(10, 18), (27, 49), (58, 61), (65, 68)],
    26: [(29, 49), (56, 63), (65, 68)],                               # island ring + gazebo floor
    27: [(31, 47), (56, 62), (65, 68)],
    28: [(32, 44), (58, 61), (65, 68)],
    29: [(1, 2), (12, 18), (26, 27), (34, 41), (59, 60), (65, 68)],   # market lanes; south avenue; south bridge
    30: [(1, 2), (12, 18), (26, 27), (35, 41), (59, 60), (66, 69)],
    31: [(2, 2), (12, 17), (26, 28), (35, 41), (59, 60), (66, 69)],
    32: [(2, 2), (12, 17), (26, 28), (35, 41), (59, 60), (66, 69)],
    33: [(2, 4), (6, 47), (59, 60), (65, 66)],                        # south lane; gate tower tops / arch ring = height
    34: [(2, 47), (59, 60), (65, 66)],
    35: [(11, 66)],                                                   # south lanes; gate opening (37-40, portal row 39)
    36: [(29, 31), (37, 40), (46, 66)],
    37: [(37, 40)],
    38: [(37, 40)],
    39: [(37, 40)],
}
FORCE_SOLID = []

# ---- standing objects (rule 11). Tiles: foot = solid rects (x0, y0, x1, y1 inclusive); base = sort row of the piece; poly = outline of the piece in
# tiles (fractional), mask "gc" (GrabCut in a +-14 px band round a tight outline), "gcfull" (GrabCut inside a rough outline), "poly" (the outline
# itself: architecture with straight edges), "force" = parts always drawn (thin palm trunks), "holes" = ground seen through the object.
OBJECTS = [
    # palms: canopy over the walk = height (open), trunk base = foot; the trunk is forced (GrabCut drops thin brown trunks)
    dict(name="palm-lion-gate", base=26, mask="gcfull", foot=[(2, 26, 2, 26)],
         poly=[(0.05, 20.85), (4.95, 20.85), (4.95, 24.60), (2.60, 24.60), (2.60, 26.50), (1.90, 26.50), (1.90, 24.60), (0.05, 24.60)],
         force=[[(2.00, 24.20), (2.50, 24.20), (2.50, 26.50), (2.00, 26.50)]]),
    dict(name="palm-west-flowerbed", base=27, mask="gcfull", foot=[(6, 27, 6, 27)],
         poly=[(4.70, 23.50), (8.65, 23.50), (8.65, 26.25), (6.65, 26.25), (6.65, 27.10), (5.97, 27.10), (5.97, 26.25), (4.70, 26.25)],
         force=[[(6.07, 25.85), (6.55, 25.85), (6.55, 27.10), (6.07, 27.10)]]),
    dict(name="palm-forge-planter", base=20, mask="gcfull", foot=[(17, 20, 17, 20)],
         poly=[(16.10, 15.10), (20.10, 15.10), (20.10, 18.35), (18.00, 18.35), (18.00, 20.50), (17.40, 20.50), (17.40, 18.35), (16.10, 18.35)],
         force=[[(17.50, 17.95), (17.90, 17.95), (17.90, 20.50), (17.50, 20.50)]]),
    dict(name="palm-nw-planter", base=16, mask="gcfull", foot=[(32, 16, 32, 16)],
         poly=[(30.95, 11.50), (34.65, 11.50), (34.65, 15.45), (32.90, 15.45), (32.90, 16.90), (32.40, 16.90), (32.40, 15.45), (30.95, 15.45)],
         force=[[(32.50, 15.05), (32.80, 15.05), (32.80, 16.90), (32.50, 16.90)]]),
    dict(name="palm-ne-planter", base=17, mask="gcfull", foot=[(45, 17, 45, 17)],
         poly=[(43.35, 11.50), (47.05, 11.50), (47.05, 15.45), (45.65, 15.45), (45.65, 17.30), (45.16, 17.30), (45.16, 15.45), (43.35, 15.45)],
         force=[[(45.26, 15.05), (45.55, 15.05), (45.55, 17.30), (45.26, 17.30)]]),
    dict(name="palm-sw-planter", base=28, mask="gcfull", foot=[(25, 28, 25, 28)],
         poly=[(22.25, 22.90), (27.20, 22.90), (27.20, 25.95), (25.60, 25.95), (25.60, 28.00), (25.00, 28.00), (25.00, 25.95), (22.25, 25.95)],
         force=[[(25.10, 25.55), (25.50, 25.55), (25.50, 28.00), (25.10, 28.00)]]),
    dict(name="palm-south-lane-west", base=38, mask="gcfull", foot=[],
         poly=[(10.75, 33.75), (15.30, 33.75), (15.30, 36.75), (13.80, 36.75), (13.80, 38.50), (13.10, 38.50), (13.10, 36.75), (10.75, 36.75)],
         force=[[(13.20, 36.35), (13.70, 36.35), (13.70, 38.50), (13.20, 38.50)]]),
    dict(name="palm-south-wall-west", base=38, mask="gcfull", foot=[],
         poly=[(25.35, 34.55), (29.65, 34.55), (29.65, 37.50), (27.55, 37.50), (27.55, 38.40), (27.00, 38.40), (27.00, 37.50), (25.35, 37.50)],
         force=[[(27.10, 37.10), (27.45, 37.10), (27.45, 38.40), (27.10, 38.40)]]),
    dict(name="palm-east-path-north", base=27, mask="gcfull", foot=[(69, 27, 69, 27)],
         poly=[(68.15, 22.35), (71.85, 22.35), (71.85, 25.85), (69.95, 25.85), (69.95, 27.40), (69.40, 27.40), (69.40, 25.85), (68.15, 25.85)],
         force=[[(69.50, 25.45), (69.85, 25.45), (69.85, 27.40), (69.50, 27.40)]]),
    dict(name="palm-east-path-south", base=33, mask="gcfull", foot=[(69, 33, 70, 33)],
         poly=[(67.75, 29.05), (71.65, 29.05), (71.65, 31.75), (69.90, 31.75), (69.90, 33.50), (69.30, 33.50), (69.30, 31.75), (67.75, 31.75)],
         force=[[(69.40, 31.35), (69.80, 31.35), (69.80, 33.50), (69.40, 33.50)]]),
    dict(name="palm-south-wall-a", base=38, mask="gcfull", foot=[], holes=[[(47.5, 33.0), (49.2, 33.0), (47.5, 34.7)]],
         poly=[(47.65, 33.15), (51.65, 33.15), (51.65, 36.05), (50.10, 36.05), (50.10, 38.80), (49.50, 38.80), (49.50, 36.05), (47.65, 36.05)],
         force=[[(49.60, 35.65), (50.00, 35.65), (50.00, 38.80), (49.60, 38.80)]]),
    dict(name="palm-south-wall-b", base=38, mask="gcfull", foot=[],
         poly=[(51.75, 35.65), (55.35, 35.65), (55.35, 37.95), (53.60, 37.95), (53.60, 39.00), (53.10, 39.00), (53.10, 37.95), (51.75, 37.95)],
         force=[[(53.20, 37.55), (53.50, 37.55), (53.50, 39.00), (53.20, 39.00)]]),
    dict(name="palm-south-wall-c", base=38, mask="gcfull", foot=[],
         poly=[(62.65, 35.65), (66.15, 35.65), (66.15, 37.95), (64.70, 37.95), (64.70, 39.00), (64.10, 39.00), (64.10, 37.95), (62.65, 37.95)],
         force=[[(64.20, 37.55), (64.60, 37.55), (64.60, 39.00), (64.20, 39.00)]]),
    # lamp / banner pillars: shaft = height, pedestal row = foot
    dict(name="pillar-forge-planter", base=20, mask="gcfull", foot=[], poly=[(20.20, 15.75), (21.90, 15.75), (21.90, 20.50), (20.20, 20.50)]),
    dict(name="pillar-nw-planter", base=17, mask="gcfull", foot=[], poly=[(34.50, 12.60), (36.00, 12.60), (36.00, 17.25), (34.50, 17.25)]),
    dict(name="pillar-ne-planter", base=16, mask="gcfull", foot=[], poly=[(42.10, 12.60), (43.55, 12.60), (43.55, 17.05), (42.10, 17.05)]),
    dict(name="pillar-sw-planter-a", base=26, mask="gcfull", foot=[], poly=[(27.00, 22.20), (28.70, 22.20), (28.70, 26.65), (27.00, 26.65)]),
    dict(name="pillar-sw-planter-b", base=31, mask="gcfull", foot=[], poly=[(30.80, 26.40), (32.55, 26.40), (32.55, 31.95), (30.80, 31.95)]),
    dict(name="pillar-se-planter", base=31, mask="gcfull", foot=[], poly=[(44.25, 26.40), (45.90, 26.40), (45.90, 31.95), (44.25, 31.95)]),
    dict(name="pillar-lake-north", base=21, mask="gcfull", foot=[(50, 21, 50, 21)], poly=[(49.80, 17.95), (51.25, 17.95), (51.25, 22.10), (49.80, 22.10)]),
    dict(name="pillar-lake-south", base=27, mask="gcfull", foot=[(49, 27, 49, 27)], poly=[(49.00, 23.05), (50.70, 23.05), (50.70, 27.85), (49.00, 27.85)]),
    dict(name="pillar-north-bridge-west", base=20, mask="gcfull", foot=[], poly=[(57.35, 17.60), (58.45, 17.60), (58.45, 21.05), (57.35, 21.05)]),
    dict(name="pillar-north-bridge-east", base=20, mask="gcfull", foot=[], poly=[(60.45, 17.60), (61.55, 17.60), (61.55, 21.05), (60.45, 21.05)]),
    dict(name="post-south-bridge-west", base=29, mask="gcfull", foot=[], poly=[(58.05, 28.35), (58.80, 28.35), (58.80, 30.10), (58.05, 30.10)]),
    dict(name="post-south-bridge-east", base=29, mask="gcfull", foot=[], poly=[(60.30, 28.35), (61.10, 28.35), (61.10, 30.10), (60.30, 30.10)]),
    dict(name="pillar-south-bridge-west", base=35, mask="gcfull", foot=[(58, 35, 58, 35)], poly=[(57.40, 32.05), (58.60, 32.05), (58.60, 35.45), (57.40, 35.45)]),
    dict(name="pillar-south-bridge-east", base=35, mask="gcfull", foot=[(61, 35, 61, 35)], poly=[(60.55, 32.05), (61.85, 32.05), (61.85, 35.45), (60.55, 35.45)]),
    dict(name="lamp-island-west", base=27, mask="gcfull", foot=[(55, 27, 55, 27)], poly=[(54.70, 24.95), (55.85, 24.95), (55.85, 27.95), (54.70, 27.95)]),
    dict(name="lamp-island-east", base=27, mask="gcfull", foot=[(63, 27, 63, 27)], poly=[(63.15, 24.95), (64.30, 24.95), (64.30, 27.95), (63.15, 27.95)]),
    dict(name="pillar-wall-west", base=40, mask="gcfull", foot=[], poly=[(29.45, 35.45), (31.20, 35.45), (31.20, 41.80), (29.45, 41.80)]),
    dict(name="pillar-wall-east", base=40, mask="gcfull", foot=[], poly=[(46.15, 35.50), (47.95, 35.50), (47.95, 41.80), (46.15, 41.80)]),
    # plaza Leo mascot (07/12/2026: obelisk -> lying golden-sandstone lion, village mascot rule docs/reference/world-design/asteria-village-zodiac-mascot-chatgpt.txt):
    # the whole low plinth (rows 22-23, x 35-41 = 14 tiles, rule max 5 x 3 ~ 15) is the foot, the lion's body / mane / head above it is height (walk behind it from the north, it covers the hero)
    dict(name="plaza-lion", base=23, mask="gcfull", foot=[(35, 22, 41, 23)],
         poly=[(35.0, 23.75), (35.0, 22.6), (35.55, 21.95), (35.85, 21.3), (36.35, 20.4), (37.25, 20.05), (37.55, 18.8), (38.55, 18.0), (39.75, 18.05),
               (40.55, 19.0), (40.55, 20.3), (41.15, 21.0), (41.45, 21.9), (41.95, 22.6), (41.95, 23.75)]),
    # royal hall: the front piers + flower pots stand on row 10; the floor under the roof (row 9) is walkable, the back colonnade (row 8) solid
    dict(name="hall-pier-1", base=10, mask="poly", foot=[(30, 10, 31, 10)], poly=[(30.50, 6.35), (31.65, 6.35), (31.65, 10.50), (30.50, 10.50)]),
    dict(name="hall-pot-1", base=10, mask="gcfull", foot=[(32, 10, 32, 10)], poly=[(31.65, 8.95), (33.10, 8.95), (33.10, 10.55), (31.65, 10.55)]),
    dict(name="hall-pier-2", base=10, mask="poly", foot=[(35, 10, 35, 10)], poly=[(34.75, 6.35), (35.95, 6.35), (35.95, 10.50), (34.75, 10.50)]),
    dict(name="hall-pier-3", base=10, mask="poly", foot=[(42, 10, 42, 10)], poly=[(42.15, 6.30), (43.20, 6.30), (43.20, 10.60), (42.15, 10.60)]),
    dict(name="hall-pot-2", base=10, mask="gcfull", foot=[(45, 10, 45, 10)], poly=[(44.95, 9.05), (46.35, 9.05), (46.35, 10.60), (44.95, 10.60)]),
    dict(name="hall-pier-4", base=10, mask="poly", foot=[(46, 10, 46, 10)], poly=[(46.35, 6.30), (47.45, 6.30), (47.45, 10.60), (46.35, 10.60)]),
    # market: the teal cloth stall (canopy over its back = height, counter rows 26-28 = foot, lamp pillar foot (10, 26))
    dict(name="stall-teal", base=28, mask="gcfull", foot=[(11, 26, 18, 28), (10, 26, 10, 26)], poly=[(10.00, 22.25), (18.90, 22.25), (18.90, 28.90), (10.00, 28.90)]),
    # island gazebo: dome (GrabCut) + its 4 thin columns (forced); front column bases (58, 27) / (60, 27) round feet, the floor between them walkable
    dict(name="gazebo", base=27, mask="gcfull", foot=[(58, 27, 58, 27), (60, 27, 60, 27)],
         poly=[(59.5, 21.75), (61.0, 22.4), (61.9, 23.4), (62.45, 24.6), (62.45, 28.05), (56.6, 28.05), (56.6, 24.6), (57.1, 23.4), (58.0, 22.4)],
         holes=[[(57.45, 25.75), (57.95, 25.75), (57.95, 28.1), (57.45, 28.1)], [(58.65, 25.75), (60.35, 25.75), (60.35, 28.1), (58.65, 28.1)],
                [(61.05, 25.75), (61.55, 25.75), (61.55, 28.1), (61.05, 28.1)], [(56.5, 26.2), (56.85, 26.2), (56.85, 28.1), (56.5, 28.1)],
                [(62.15, 26.2), (62.5, 26.2), (62.5, 28.1), (62.15, 28.1)]],
         force=[[(56.88, 25.6), (57.42, 25.6), (57.42, 27.65), (56.88, 27.65)], [(57.98, 25.6), (58.62, 25.6), (58.62, 28.0), (57.98, 28.0)],
                [(60.38, 25.6), (61.02, 25.6), (61.02, 28.0), (60.38, 28.0)], [(61.58, 25.6), (62.12, 25.6), (62.12, 27.65), (61.58, 27.65)]]),
    # airship dock: near railing of the deck + the stair-head pillars (rule 12: drawn over a hero on the deck), crates, near rail of the stair
    dict(name="dock-rail-west", base=11, mask="gcfull", foot=[],
         poly=[(54.55, 9.0), (55.6, 9.3), (55.65, 9.95), (56.05, 10.35), (56.55, 10.4), (56.55, 9.0), (57.6, 9.0), (57.6, 11.4), (56.0, 11.3), (55.0, 10.9), (54.55, 10.2)]),
    dict(name="dock-rail-east", base=11, mask="gcfull", foot=[],
         poly=[(60.5, 9.7), (61.65, 9.7), (61.65, 11.0), (63.55, 11.0), (63.6, 10.35), (64.25, 10.35), (64.3, 11.0), (66.8, 10.95), (66.85, 10.2), (67.5, 10.2),
               (67.6, 10.85), (68.6, 10.6), (68.7, 10.15), (69.25, 10.15), (69.6, 9.85), (70.2, 9.7), (71.0, 9.0), (71.45, 9.0), (71.45, 10.4), (70.8, 11.0),
               (69.5, 11.55), (68.0, 11.8), (66.0, 12.05), (60.5, 12.05)]),
    dict(name="dock-crates", base=10, mask="gcfull", foot=[], poly=[(67.75, 8.0), (70.45, 8.0), (70.45, 10.55), (67.75, 10.55)]),
    dict(name="dock-stair-rail-top", base=12, mask="poly", foot=[], poly=[(60.45, 11.45), (61.05, 11.9), (60.25, 12.75), (59.55, 12.75), (59.0, 13.05)]),
    dict(name="dock-stair-rail-low", base=14, mask="poly", foot=[], poly=[(59.55, 12.75), (60.25, 12.75), (59.4, 13.65), (58.45, 14.7), (58.0, 14.3), (59.0, 13.05)]),
    dict(name="dock-stair-pillar", base=16, mask="gcfull", foot=[], poly=[(56.95, 13.35), (58.45, 13.35), (58.45, 16.95), (56.95, 16.95)]),
    # south sun gate: towers + arch ring + crest; the opening is walkable (portal row 39), its floor is ground (holes), the crest is cut by GrabCut
    dict(name="sun-gate", base=40, mask="gcfull", foot=[], fill=0,
         poly=[(32.0, 41.65), (32.0, 34.45), (32.6, 33.85), (33.25, 33.1), (33.9, 33.85), (34.75, 34.45), (35.1, 34.45), (35.4, 34.25), (36.0, 33.45), (36.55, 33.05),
               (36.65, 31.6), (37.6, 32.25), (38.75, 30.3), (39.9, 32.25), (40.6, 31.6), (40.75, 32.9), (41.3, 33.05), (42.0, 33.85), (42.3, 34.45), (42.75, 34.45),
               (43.6, 33.85), (44.0, 33.1), (44.4, 33.85), (45.35, 34.45), (45.35, 41.65)],
         holes=[[(36.8, 40.65), (36.8, 36.4), (37.0, 35.6), (37.5, 35.1), (38.0, 35.0), (39.5, 35.0), (40.1, 35.2), (40.5, 35.6), (40.72, 36.4), (40.72, 40.65)]],
         keep=[[(38.55, 34.8), (38.95, 34.8), (38.85, 35.2), (38.65, 35.2)]],
         force=[[(32.0, 34.45), (34.75, 34.45), (34.75, 41.65), (32.0, 41.65)], [(42.7, 34.45), (45.35, 34.45), (45.35, 41.65), (42.7, 41.65)],
                [(32.35, 34.45), (32.65, 33.9), (33.25, 33.2), (33.85, 33.9), (34.4, 34.45)], [(43.05, 34.45), (43.6, 33.9), (44.0, 33.2), (44.45, 33.9), (45.0, 34.45)],
                [(35.0, 41.0), (35.0, 36.4), (35.05, 35.3), (35.4, 34.3), (36.0, 33.5), (36.8, 32.95), (38.0, 32.6), (39.5, 32.6), (40.7, 32.95), (41.5, 33.5),
                 (42.1, 34.3), (42.5, 35.3), (42.6, 36.4), (42.6, 41.0), (40.72, 41.0), (40.72, 36.4), (40.5, 35.6), (40.1, 35.2), (39.5, 34.95), (38.0, 34.95),
                 (37.4, 35.2), (37.0, 35.6), (36.8, 36.4), (36.8, 41.0)]]),
]


for _o in OBJECTS: _o.setdefault("open", [])   # the shared cutter / solids image (Tools/gilded_dunes_occluders.py) reads it; height tiles are in OPEN here
EDGE_OPEN = []


def floor(hue, sat, val):
    """Pink-beige sandstone paving (#E9C9B5-ish), the ground colour; only seeds GrabCut's object model in Tools/solara_oasis_occluders.py."""
    return ((hue < 40) | (hue > 345)) & (sat > 0.10) & (sat < 0.42) & (val > 0.72)


def build():
    g = [["T"] * W for _ in range(H)]
    for y, spans in OPEN.items():
        for x0, x1 in spans:
            for x in range(x0, x1 + 1): g[y][x] = "p"
    for x0, y0, x1, y1 in FORCE_SOLID:
        for y in range(y0, y1 + 1):
            for x in range(x0, x1 + 1): g[y][x] = "T"
    for o in OBJECTS:
        ch = "H" if o.get("house") else "T"
        for x0, y0, x1, y1 in o.get("foot", ()):
            for y in range(y0, y1 + 1):
                for x in range(x0, x1 + 1): g[y][x] = ch
    rows = common.finish(["".join(r) for r in g], W, H, START, edge_open=EDGE_OPEN)
    return rows


def grid():
    return build()


GRID = build()
PAINT = common.paint(GRID)
