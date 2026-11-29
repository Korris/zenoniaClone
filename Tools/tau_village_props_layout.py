"""Props of Willowbrook Village V6 "Compact Town" (116x66, 27/11/2026) for Tools/place-tau-25d-props.py, placed on Tools/tau_village_greybox_layout.py
(ChatGPT concept docs/reference/world-design/village-v6-compact/willowbrook-v6-compact-concept-chatgpt-1.png).
Art: human-scale houses (village-v5/wv5s-* front-facing, village-v6/* turned 45 deg), the V5 gatehouse / grand stairs / Taurus statue, the V4 fountain,
the V2 kit (trees, lamps, banners, planters, crates, stalls, fences, sheep, guild terrace walls); sizes in Tools/tau_25d_props_layout.py SIZE.

P(name, tx, ty) = bottom-left footprint tile. Houses: their solid tiles are in the rows (tau_village_house_footprints), FootH 0 here. Lamps, banners,
planters, stalls on the paving are walk-through. The avenue's middle rows 30-35 stay empty.
"""
import random
import tau_village_greybox_layout as VL
from tau_25d_props_layout import DECOR, SIZE, fill_forest

STAIRS = "tauV5GuildTerraceStairs"


def P(name, tx, ty): return (name, tx, ty)


def buildings():
    out = [P(name, tx, ty) for name, tx, ty, _ in VL.HOUSES if name in VL.HOUSE_FW]
    out += [P(name, tx, ty) for name, tx, ty in VL.KIOSKS if name in VL.HOUSE_FW]
    out.append(P("tauSunwellFountain", VL.FOUNTAIN[0], VL.FOUNTAIN[3]))
    out.append(P("tauV5TaurusStatue", VL.STATUE[0], VL.STATUE[3]))
    out += [P("tauV5EastGateBack", VL.GATE_X0, VL.GATE_ROWS[1] + 1), P("tauV5EastGateFront", VL.GATE_X0, VL.GATE_TOWERS[1][3])]
    return out


def terrace_walls():
    """Retaining wall of the Guild court: kit wall runs either side of the grand stairs (whose sprite carries its own jamb walls), wall ends at the hedges."""
    kinds = ["tauTerraceWall", "tauTerraceWallC", "tauTerraceWallB"]
    out, k0 = [], 0

    def run(a, b, wy, short_first):
        nonlocal k0
        n = b - a + 1; segs = []; x = a
        if n < 2: return []
        if short_first and n % 4: segs.append(("tauTerraceWallShort", x)); x += 2
        while x + 3 <= b: segs.append((kinds[k0 % 3], x)); x += 4; k0 += 1
        if x + 1 <= b: segs.append(("tauTerraceWallShort", x))
        return [P(k, sx, wy) for k, sx in segs]
    for t in VL.TERRACES:
        wy = t["wall_rows"][1]; x = t["x"][0]; xe = t["x"][1]
        out.append(P("tauTerraceWallEndL", x, wy)); x += 2
        out.append(P("tauTerraceWallEndR", xe - 1, wy)); xe -= 2
        for i, (s0, s1) in enumerate(t["stairs"]):
            half = SIZE[STAIRS][0] / 2.0; mid = (s0 + s1 + 1) / 2.0
            out += run(x, int(mid - half), wy, i > 0)   # overlaps the stairs' jamb by one tile: no gap
            out += [P(STAIRS, s0, wy + 1), P("tauBannerLampPost", s0 - 2, wy + 3), P("tauBannerLampPost", s1 + 2, wy + 3)]
            x = int(mid + half + 0.999)
        out += run(x, xe, wy, True)
    return out


def guild_court():
    out = [P("tauMarketBanner", x, 18) for x in (42, 50, 67, 75)]
    out += [P("tauOakPlanterBed", 52, 17), P("tauOakPlanterBed", 63, 17), P("tauFlowerPlanterBox", 41, 19), P("tauFlowerPlanterBox", 74, 19)]
    out += [P("tauRoundTreeB", 41, 12), P("tauCherryTreeSmall", 76, 12), P("tauRoundBush", 40, 8), P("tauFlowerBushSmall", 75, 7)]
    return out


def streets():
    out = []
    out.append(P("tauPlazaCompassInlay", 54, 44))                           # compass on the south plaza between statue and fountain
    # lamps on the avenue kerbs, not a grid (review V5 round 2): two rows offset, a few gaps
    for i, x in enumerate(range(6, 106, 11)):
        if i % 4 != 2: out.append(P("tauBannerLampPost", x, 28))
        if i % 4 != 0: out.append(P("tauBannerLampPost", x + 5, 37))
    out += [P("tauFlowerPlanterBox", x, 37) for x in (14, 47, 74, 96)]
    # south plaza: stalls by the fountain, planters, rest corner (parasol tables) west of the statue
    out += [P("tauMarketStallA", 58, 40), P("tauMarketStallB", 62, 40), P("tauFlowerPlanterBox", 73, 43), P("tauFlowerPlanterBox", 48, 43)]
    out += [P("tauParasolTable", 40, 44), P("tauFlowerBasket", 76, 39), P("tauCratesSacks", 77, 42)]
    # north plaza (foot of the stairs): stalls either side, planters
    out += [P("tauMarketStallB", 42, 25), P("tauMarketStallA", 46, 25), P("tauMarketStallA", 69, 25), P("tauMarketStallB", 73, 25)]
    out += [P("tauFlowerPlanterBox", 50, 27), P("tauFlowerPlanterBox", 66, 27)]
    # shop fronts: banners / crates / barrels by the doors (walk-through), the card table, the forge's anvil and barrels
    out += [P("tauCardPlayTable", 21, 29), P("tauMarketBanner", 25, 28), P("tauFlowerBarrel", 37, 27)]
    out += [P("tauAnvil", 94, 29), P("tauBarrels", 79, 27), P("tauCratesSacks", 98, 28), P("tauMarketBanner", 106, 28)]
    # south lane: planters / lamps / barrels along the doors
    out += [P("tauBannerLampPost", x, 59) for x in (24, 38, 66, 90, 110)]
    out += [P("tauFlowerPlanterBox", x, 58) for x in (14, 48, 62, 84, 101)] + [P("tauBarrels", 44, 59), P("tauCrates", 91, 58)]
    # lanes between south houses: a fence along one side, barrels
    out += [P("tauFenceSmall", 37, y) for y in (46, 48, 50)] + [P("tauBarrels", 25, 47), P("tauFlowerBarrel", 68, 50), P("tauCrates", 88, 48)]
    # Pet keeper's corner: sheep on the south lane edge
    out += [P("tauSheep", 31, 59), P("tauLamb", 34, 58)]
    return out


def village_props(rows):
    H, W = len(rows), len(rows[0])
    rng = random.Random(27112026)
    def PV(name, x, y): return (name, x, y)
    out = buildings() + terrace_walls() + guild_court() + streets()
    taken = set()
    for hx0, hy0, hx1, hy1 in VL.HEDGES:      # a round tree on the hedge behind each wall end
        out.append(P("tauRoundTreeB", hx0, VL.TERRACES[0]["wall_rows"][1] - 2)); taken.add((hx0, VL.TERRACES[0]["wall_rows"][1] - 2))
    for r in VL.GATE_TOWERS:
        taken |= {(x, y) for y in range(r[1], r[3] + 1) for x in range(r[0], r[2] + 1)}
    for tiles in VL.HOUSE_TILES.values(): taken |= tiles
    # the forest rows right under the south lane get low bushes only: a tree there stands in front of a hero on the lane and hides him (2D, no fade)
    sy = VL.SOUTH_LANE[3] + 1
    for x in range(3, W - 2, 2):
        out.append(P("tauRoundBush" if x % 4 else "tauFlowerBushSmall", x, sy + (x // 2) % 2))
    taken |= {(x, y) for y in (sy, sy + 1) for x in range(W)}
    fill_forest(rows, rng, PV, out, taken, lambda x, y: "village", reach=2, filler="tauPineTreeSmall")
    decor = []
    for y in range(3, H - 4):
        for x in range(3, W - 3):
            if rows[y][x] != "g" or any(rows[y + dy][x + dx] != "g" for dy in (-2, 0, 2) for dx in (-2, 0, 2)): continue
            if rng.random() > 0.05 or any(abs(x - a) < 4 and abs(y - b) < 4 for a, b in decor): continue
            decor.append((x, y)); out.append(P(rng.choice(DECOR["g"] + ["tauRoundBush", "tauFlowerBushSmall"]), x, y))
    return [p for p in out if p[0] in SIZE]
