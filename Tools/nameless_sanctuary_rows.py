"""Collision of Nameless Sanctuary (72 x 48, 06/12/2026, XIII Ophiuchus town), read by Tools/build-willowbrook-village-painted.py rows nameless.
Shared method: Tools/xiii_painted_rows_common.py. Walkable on the painting = the cream-grey limestone paving of the Memory Plaza, its roads and the service
forecourts (low saturation, light); solid = the silver cliffs, lawns / flower beds / silver-leaf trees, the temple, houses, pillars, lamp posts and the sealed
Memory Gate (south, Reverie Shoals not built). Overrides read on the zoomed solids crops (docs/reference/world-design/xiii-forgotten-realm/nameless-sanctuary/).
"""
import os
import sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import xiii_painted_rows_common as common

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "ophiuchus", "nameless-sanctuary")
PAINTING = os.path.join(SRC, "ground", "nameless-sanctuary-ground-full.jpg")
if not os.path.exists(PAINTING): PAINTING = os.path.join(SRC, "nameless-sanctuary-layout-ground.png")
W, H = 72, 48
START = (36, 33)       # NamelessSanctuaryMap.Plaza (south of the Memory Plaza)

FORCE_SOLID = [
    (10, 31, 12, 34),         # the waystone crystal + pedestal (Waystone Terrace, south-west)
    (40, 8, 40, 10),          # temple window glass east of the stairs (cyan, reads as floor)
    (3, 8, 17, 15), (8, 15, 12, 16),      # the Merchant Quarter shop (its white columns / pale roof read as paving) + counter
    (4, 19, 17, 24), (5, 25, 10, 26),     # the Archive Vault (pale roof) + its crates
]
FORCE_OPEN = [
    (69, 21, 69, 22),         # the East Passage doorway (portals to Ruins of the First World)
    (66, 21, 68, 22),         # the east road's last tiles up to the doorway
    (5, 33, 14, 36),          # the Waystone Terrace ring (lilac-tinted paving, the classifier closes it); its crystal is put back in POST_SOLID
]
POST_SOLID = [
    (64, 24, 71, 27),         # white flower bush + rocks south of the east road (bright, read as paving)
    (45, 34, 53, 36),         # white / lilac flower bed south of the quest board road
    (14, 30, 17, 31),         # white flowers between the waystone road and the plaza
    (10, 31, 12, 34), (3, 37, 6, 38),   # waystone pedestal again (after the ring FORCE_OPEN) + white flowers west of the ring
    (55, 34, 58, 34),         # white flowers south of the quest board forecourt
]
EDGE_OPEN = []


def floor(hue, sat, val):
    # cream-grey limestone paving (#D5CFBD-ish, slightly lilac in places): low saturation, light
    return (sat < 0.17) & (val > 0.70)


GRID = common.grid(PAINTING, W, H, START, floor, 0.55, FORCE_SOLID, FORCE_OPEN, POST_SOLID, EDGE_OPEN)
PAINT = common.paint(GRID)
