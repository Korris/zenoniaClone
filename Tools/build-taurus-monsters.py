"""Taurus V4 monsters (2026-11-24): cut the ChatGPT 4 x 3 sheets (4 frames x rows down, up, right; left = right mirrored)
into game monster sheets. Same format as Tools/build-ro-soft-monsters.py (reuses its keying / splitting / placing):

Source  Assets/ArtLibrary/monsters/taurus/<id>/<id>-{walk,attack}-chatgpt-N.png   (highest N wins, flat #FF00FF or #00FF00)
Output  Assets/Resources/Sprites/monsters/taurus/<id>/<id>.png         walk 4x4 cells 192 (768x768), rows down, up, left, right, feet = last px row
        Assets/Resources/Sprites/monsters/taurus/<id>/<id>-attack.png  attack 4x4 cells 256 (1024x1024), feet y = 224
Check   Assets/ArtLibrary/monsters/taurus/<id>/check/<id>-frames.png   every frame on light meadow + dark forest, hero for scale

Body height = fraction of the hero height H (production sheet V4 MON-T0x), H = 164 px in a 192 cell (hero_ref of the ro-soft tool).
Not wired into the game here (MonsterDef / Resources paths are another task).

  python Tools/build-taurus-monsters.py build <id> [...]
  python Tools/build-taurus-monsters.py check <id> [...]
"""
import importlib.util, os, sys
import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC = f"{ROOT}/Assets/ArtLibrary/monsters/taurus"
OUT = f"{ROOT}/Assets/Resources/Sprites/monsters/taurus"
# Libra (05/12/2026, Clockwork Outskirts): `lib*` ids live in .../monsters/libra/<id>/ (same format, same cells)
def region_dirs(mid):
    reg = "libra" if mid.startswith("lib") else "sagittarius" if mid.startswith("sag") else "cancer" if mid.startswith("can") else "ophiuchus" if mid.startswith("oph") else "leo" if mid.startswith("leo") else "taurus"   # Sagittarius (05/12/2026, Galecrest Frontier): sag* ids
    return f"{ROOT}/Assets/ArtLibrary/monsters/{reg}", f"{ROOT}/Assets/Resources/Sprites/monsters/{reg}"
HERO_H = 164
# body height as a fraction of H (taurus-production-sheet-v3-part1 VI)
SIZE_H = {"tauCloverSlime": 0.55, "tauHornRabbit": 0.72, "tauMossMushroom": 0.75,
          "tauReedFrog": 0.60, "tauBrambleBoar": 0.90, "tauLeafMantis": 0.85, "tauRootling": 0.85,
          "tauThornSprite": 0.75,
          # 1.20H = 197 px does not fit the 192 cell: the walk scale is capped by the cell, the game must enlarge it
          # (RenderScale = 1.20H / printed body height)
          "tauAncientBarkling": 1.20,
          # 2026-11-24 field boss + Ancient Root Shrine (taurus-bosses-dungeon-approval-animation-spec-chatgpt.txt).
          # Bosses above ~1.1H are capped by the 192 / 256 cells: the game enlarges them with RenderScale (printed by build)
          "tauAmberSporeling": 0.75, "tauRuneBarkGuardian": 1.30,
          "tauBramblebackMatriarch": 2.10, "tauElderRootGuardian": 3.75,
          # Libra Clockwork Outskirts (ChatGPT design: Soldier 1.19 / Juggernaut 2.81 of the hero). V2 05/12 (user: "mấy con chuột nhỏ nhỏ chán quá"):
          # the libGearRat id is now the Ironfang Hound (1.10H tall, body ~1.6H long) and libRogueAutomaton the Chrono Sentinel (1.25H)
          "libGearRat": 1.10, "libRogueAutomaton": 1.25, "libClockworkSoldier": 1.19, "libClockworkJuggernaut": 2.81,
          # Libra Hall of Judgement (05/12/2026, ChatGPT design hall-of-judgement-design-chatgpt.txt): Knight 1.5H, Justicar 1.75H (with her hover), Executioner 1.875H, boss Aegis Arbiter 2.94H
          "libOathbreakerKnight": 1.50, "libVeilboundJusticar": 1.75, "libGravestoneExecutioner": 1.875, "libAegisArbiter": 2.94,
          # Sagittarius Galecrest Frontier (05/12/2026, ChatGPT design galecrest-frontier-design-chatgpt.txt): Galefang 1.6H (2.1H long), Huntress 1.8H, Colossus 2.0H, boss Tempest Chieftain 2.8H
          "sagGalefangRavager": 1.60, "sagWindveilHuntress": 1.80, "sagSkyhornColossus": 2.00, "sagTempestChieftain": 2.80,
          # Sagittarius Celestial Archery Grounds (05/12/2026, ChatGPT design celestial-archery-grounds-design-chatgpt.txt): Sentinel 1.65H, Quillkeeper 1.45H, Bastion 1.95H (with its hover), boss Asterion 2.8H
          "sagIvoryHalberdSentinel": 1.65, "sagAstralQuillkeeper": 1.45, "sagZephyrBastion": 1.95, "sagAsterion": 2.80,
          # Cancer Lunar Reef Temple (05/12/2026, ChatGPT design lunar-reef-temple-design-chatgpt.txt): Pearl Guardian 1.4H, Moon Eel 1.7H (with its hover), Coralback Lobster 1.9H, boss Mooncarapace 2.8H
          "canPearlGuardian": 1.40, "canMoonEel": 1.70, "canCoralbackLobster": 1.90, "canMooncarapace": 2.80,
          # XIII Ophiuchus (06/12/2026, ChatGPT design xiii-region-design-chatgpt.txt): Soldier 1.55H, Devourer 1.85H (hovering), Watcher 2.4H, Beast 1.6H (2.1H long), Guardian 1.9H (hovering),
          # Null Colossus 2.7H, field boss Worldbreaker 3.5H (4.8H wide)
          "ophForgottenSoldier": 1.55, "ophMemoryDevourer": 1.85, "ophEternalWatcher": 2.40, "ophNamelessBeast": 1.60, "ophChronicleGuardian": 1.90, "ophNullColossus": 2.70, "ophWorldbreaker": 3.50,
          # Leo Gilded Dunes (07/12/2026, ChatGPT design leo-region-design-chatgpt.txt): Sunfang 1.8H, Reaver 2.1H, Praetorian 2.5H, field boss Azrakhan 3.4H (~4.5H wide)
          "leoSunfangRavager": 1.80, "leoDuneReaver": 2.10, "leoObsidianPraetorian": 2.50, "leoAzrakhan": 3.40}
# boss skill sheets: source <id>-<skill>-chatgpt-N.png (4 x 3 like attack) -> <id>-<skill>.png, 4x4 cells 256, feet y = 224
SKILLS = {"tauBramblebackMatriarch": ["charge", "stomp"],
          "tauElderRootGuardian": ["sweep", "pulse", "awaken"]}
# big bosses are cut at DOUBLE cells (walk 384 / attack 512, feet 448; the def sets WalkCellPx 384 / AttackCellPx 512): the 1536 x 1024 ChatGPT sources hold ~340 px bodies,
# a 192 cell would throw half of them away and the game would then enlarge the blurry result 3.4x (Elder Root Guardian, art director note 24/11)
CELL_MUL = {"tauElderRootGuardian": 2, "libClockworkJuggernaut": 2, "libGearRat": 2, "libRogueAutomaton": 2,
            "libOathbreakerKnight": 2, "libVeilboundJusticar": 2, "libGravestoneExecutioner": 2, "libAegisArbiter": 2,
            "sagGalefangRavager": 2, "sagWindveilHuntress": 2, "sagSkyhornColossus": 2, "sagTempestChieftain": 2,
            "sagIvoryHalberdSentinel": 2, "sagAstralQuillkeeper": 2, "sagZephyrBastion": 2, "sagAsterion": 2,
            "canPearlGuardian": 2, "canMoonEel": 2, "canCoralbackLobster": 2, "canMooncarapace": 2,
            "ophForgottenSoldier": 2, "ophMemoryDevourer": 2, "ophEternalWatcher": 2, "ophNamelessBeast": 2, "ophChronicleGuardian": 2, "ophNullColossus": 2, "ophWorldbreaker": 2,
            "leoSunfangRavager": 2, "leoDuneReaver": 2, "leoObsidianPraetorian": 2, "leoAzrakhan": 2}   # Hall of Judgement + Galecrest Frontier: all big; V2 hound / sentinel: long / tall bodies
# flyers: body lifted this many px (192 cell) above the feet line; the game draws the shadow at the feet
HOVER = {"ophMemoryDevourer": 10, "ophChronicleGuardian": 10, "canMoonEel": 8, "sagZephyrBastion": 10, "tauThornSprite": 16, "libRogueAutomaton": 10, "libVeilboundJusticar": 12, "libAegisArbiter": 8}   # Justicar / Arbiter float (Hall of Judgement)   # Chrono Sentinel hovers (05/12)
# sources with a soft light haze painted in the gaps between arm and body (keys to a grey veil): drop faint, light pixels
DEHAZE = {"tauAncientBarkling"}
# #00FF00 sources whose enclosed key gaps (open mouth between teeth) keep a green tint after keying: clamp G to max(R, B) on green-dominant pixels
DESPILL = {"leoSunfangRavager"}
# sources with loose particles painted around the body (Sporeling spores: the art director wants them as a Unity Particle System):
# drop every detached blob smaller than this fraction of the 12 frames' median blob
DESPECK = {"tauAmberSporeling": 0.08,
           # Hall of Judgement: blade tips that cross the 4 x 3 row split land as small detached chips in the neighbour row
           "libOathbreakerKnight": 0.03, "libVeilboundJusticar": 0.03, "libGravestoneExecutioner": 0.03, "libAegisArbiter": 0.03,
           "sagGalefangRavager": 0.03, "sagWindveilHuntress": 0.03, "sagSkyhornColossus": 0.03, "sagTempestChieftain": 0.03,
           "sagIvoryHalberdSentinel": 0.03, "sagAstralQuillkeeper": 0.03, "sagZephyrBastion": 0.004, "sagAsterion": 0.03,   # Bastion: keep its floating shards
           "canPearlGuardian": 0.03, "canMoonEel": 0.03, "canCoralbackLobster": 0.03, "canMooncarapace": 0.03,
           # XIII: floating pieces are part of these designs (Soldier's detached forearm, Devourer's glass shards, Watcher's eye stones, Colossus slabs) => keep blobs down to 0.4 %
           "ophForgottenSoldier": 0.004, "ophMemoryDevourer": 0.004, "ophEternalWatcher": 0.004, "ophNamelessBeast": 0.01, "ophChronicleGuardian": 0.004, "ophNullColossus": 0.004, "ophWorldbreaker": 0.004,
           "leoSunfangRavager": 0.03, "leoDuneReaver": 0.03, "leoObsidianPraetorian": 0.03, "leoAzrakhan": 0.01}

# red scales a little darker (ChatGPT in-game review 07/12 P2, Sunspine Ravager: the red scales blend with the red desert rock): red-dominant pixels x factor
DIM_RED = {"leoSunfangRavager": 0.935}

# Aries Embermaw Caldera (07/12/2026, ChatGPT design docs/reference/world-design/aries-embermaw-caldera/embermaw-design-chatgpt.txt): `ari*` ids live in .../monsters/aries/<id>/.
# Pangolin 1.25H, Salamander 1.65H, Moth 1.5H (with its hover), Brute 2.05H, field boss Magmahide Ravager 3.1H (~4.8H long). Kept in one block (the dict lines above are shared).
SIZE_H.update({"ariCindercoilPangolin": 1.25, "ariScorchmawSalamander": 1.65, "ariPyrewingMoth": 1.50, "ariCrucibleBrute": 2.05, "ariMagmahideRavager": 2.70})   # boss 3.1H -> 2.7H: ChatGPT map review 07/12, the arena is ~12 x 8 tiles
CELL_MUL.update({k: 2 for k in ("ariCindercoilPangolin", "ariScorchmawSalamander", "ariPyrewingMoth", "ariCrucibleBrute", "ariMagmahideRavager")})
DESPECK.update({"ariCindercoilPangolin": 0.03, "ariScorchmawSalamander": 0.03, "ariPyrewingMoth": 0.2, "ariCrucibleBrute": 0.03, "ariMagmahideRavager": 0.01})
HOVER.update({"ariPyrewingMoth": 12})   # Moth DESPECK 0.2: the painted ember clot leaving its body on F3 is dropped (EmberClotShotFx draws the real projectile; the sheet flew it to the right in every row)
# ChatGPT sheet review 07/12 (P1): in these front (0) / back (1) walk rows F2 and F4 lift the same leg; the views are near-symmetric, so F4 is mirrored
# (the Salamander's back row is not: its tail curls to one side)
MIRROR_WALK_F4 = {"ariCindercoilPangolin": (1,), "ariCrucibleBrute": (0, 1), "ariMagmahideRavager": (0, 1)}
_region_dirs_shared = region_dirs


def region_dirs(mid):
    if mid.startswith("ari"):
        return f"{ROOT}/Assets/ArtLibrary/monsters/aries", f"{ROOT}/Assets/Resources/Sprites/monsters/aries"
    return _region_dirs_shared(mid)


def dim_red(arr, k):
    """Visible red-dominant pixels (G and B both under 0.6 x R, R > 0.15; gold armour has G ~0.75 R and stays) get RGB x k."""
    rgb = arr[..., :3]
    m = (arr[..., 3] > 0) & (rgb[..., 0] > 0.15) & (rgb[..., 1] < 0.6 * rgb[..., 0]) & (rgb[..., 2] < 0.6 * rgb[..., 0])
    rgb[m] *= k
    return int(m.sum())


def dehaze(arr):
    """Pixels that are both faint (alpha < 0.55) and light in every channel (min RGB > 0.55) are haze, not art."""
    m = (arr[..., 3] < 0.55) & (arr[..., :3].min(axis=2) > 0.55)
    arr[m] = 0
    return int(m.sum())

def despill(arr):
    """Green-dominant visible pixels (G above both R and B by > 0.06) get G = max(R, B): kills the #00FF00 tint left in enclosed key gaps."""
    rgb = arr[..., :3]
    mx = np.maximum(rgb[..., 0], rgb[..., 2])
    m = (arr[..., 3] > 0) & (rgb[..., 1] > mx + 0.06)
    rgb[..., 1][m] = mx[m]
    return int(m.sum())


_spec = importlib.util.spec_from_file_location("rosoft", f"{ROOT}/Tools/build-ro-soft-monsters.py")
rs = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(rs)
mm = rs.mm
_key_any = rs.key_any


def despeck(rgba, frac):
    """Clear detached blobs much smaller than a frame (painted particles); the 12 largest blobs are the frames."""
    from scipy import ndimage
    lab, n = ndimage.label(rgba[..., 3] > 0.2)
    if n <= 12:
        return rgba
    sizes = ndimage.sum(np.ones(lab.shape), lab, index=np.arange(1, n + 1))
    ref = float(np.median(np.sort(sizes)[-12:]))
    small = np.where(sizes < frac * ref)[0] + 1
    rgba[np.isin(lab, small)] = 0
    print(f"  despeck: {len(small)} blobs cleared")
    return rgba


def _current_mid(path):
    return os.path.basename(os.path.dirname(path))


rs.key_any = lambda path: (despeck(_key_any(path), DESPECK[_current_mid(path)]) if _current_mid(path) in DESPECK else _key_any(path))


def build(mid):
    global SRC, OUT
    SRC, OUT = region_dirs(mid)
    rs.SRC = f"{SRC}/{mid}"                       # latest() reads rs.SRC
    os.makedirs(f"{OUT}/{mid}", exist_ok=True)
    mul = CELL_MUL.get(mid, 1)
    wc, ac, feet = 192 * mul, 256 * mul, 224 * mul
    walk, atk = rs.frames_4x3(rs.latest(mid, "walk")), rs.frames_4x3(rs.latest(mid, "attack"))
    for r in MIRROR_WALK_F4.get(mid, ()):   # front / back walk rows whose F2 and F4 lift the same leg: mirror F4 so the legs alternate
        f = walk[r * 4 + 3]; f["img"] = f["img"][:, ::-1].copy(); f["main_cx"] = f["w"] - f["main_cx"]
    mm.WALK_CELL, mm.ATK_CELL, mm.ATK_FEET = wc, ac, feet
    target = round(SIZE_H[mid] * HERO_H) * mul
    want, cap = mm.fit_scale(walk, atk, target, wc, wc)
    s = min(want, cap)
    lift = HOVER.get(mid, 0) * mul
    if lift:
        s = min(s, (wc - lift - mm.MARGIN) / max(f["h"] for f in walk), (feet - lift - mm.MARGIN) / max(f["h"] for f in atk))
    # attack body = walk body: scale the attack frames so the guard frame (column 4) matches the walk median height (+-25 %)
    k = float(np.median([f["main_h"] for f in walk])) / float(np.median([atk[r * 4 + 3]["main_h"] for r in range(4)]))
    sa = s * min(1.25, max(0.8, k))
    sa = min([sa] + [min((ac - 2 * mm.MARGIN) / f["w"], (feet - lift - mm.MARGIN) / f["h"]) for f in atk])
    w = mm.sheet_from(mm.place(walk, s, wc, wc - lift), wc)
    a = mm.sheet_from(mm.place(atk, sa, ac, feet - lift), ac)
    if mid in DEHAZE:
        print(f"  dehaze: walk {dehaze(w)} px, attack {dehaze(a)} px")
    if mid in DESPILL:
        print(f"  despill: walk {despill(w)} px, attack {despill(a)} px")
    if mid in DIM_RED:
        print(f"  dim red x{DIM_RED[mid]}: walk {dim_red(w, DIM_RED[mid])} px, attack {dim_red(a, DIM_RED[mid])} px")
    mm.to_image(w).save(f"{OUT}/{mid}/{mid}.png"); mm.to_image(a).save(f"{OUT}/{mid}/{mid}-attack.png")
    walk_med = float(np.median([f["main_h"] for f in walk]))
    for sk in SKILLS.get(mid, []):
        try:
            fr = rs.frames_4x3(rs.latest(mid, sk))
        except SystemExit as e:
            print(f"  skill {sk}: {e}"); continue
        # skill body = walk body: match the wind-up frame (column 1) to the walk median (+-25 %), then fit the cell
        k = walk_med / float(np.median([fr[r * 4]["main_h"] for r in range(4)]))
        ss = s * min(1.25, max(0.8, k))
        ss = min([ss] + [min((ac - 2 * mm.MARGIN) / f["w"], (feet - lift - mm.MARGIN) / f["h"]) for f in fr])
        sk_sheet = mm.sheet_from(mm.place(fr, ss, ac, feet - lift), ac)
        mm.to_image(sk_sheet).save(f"{OUT}/{mid}/{mid}-{sk}.png")
        print(f"  skill {sk}: x{ss / s:.3f} of walk scale, halo {mm.halo_count(sk_sheet)}")
    nh = int(np.median([rs.body_h(f) for row in rs.grid_frames(f"{OUT}/{mid}/{mid}.png", wc) for f in row]))
    print(f"{mid}: walk scale {s:.3f} (wanted {want:.3f}, cap {cap:.3f}), attack x{sa / s:.3f}; body {nh} px "
          f"(target {target} = {SIZE_H[mid]}H); halo walk {mm.halo_count(w)} attack {mm.halo_count(a)}"
          + (f"; RenderScale needed {target / nh:.2f}" if nh < target * 0.97 else ""))


def check(mid, second="attack"):
    """Walk (left) + attack or a skill sheet (right), 4 rows x 4 frames, on light meadow (top) and dark forest (bottom); hero beside each walk row."""
    global SRC, OUT
    SRC, OUT = region_dirs(mid)
    mul = CELL_MUL.get(mid, 1)
    wc, ac, feet = 192 * mul, 256 * mul, 224 * mul
    walk = rs.grid_frames(f"{OUT}/{mid}/{mid}.png", wc)
    atk = rs.grid_frames(f"{OUT}/{mid}/{mid}-{second}.png", ac)
    hero = rs.hero_ref(wc)
    pad, top = 6, 18
    bw = (wc + pad) * 5 + pad * 3 + (ac + pad) * 4
    bh = top + 4 * (ac + pad)
    sheet = Image.new("RGBA", (bw, 2 * bh), (0, 0, 0, 255))
    d = ImageDraw.Draw(sheet)
    for bi, (bg, ink) in enumerate((((168, 206, 120, 255), (40, 50, 30, 255)), ((46, 62, 44, 255), (230, 230, 210, 255)))):
        y0 = bi * bh
        d.rectangle([0, y0, bw, y0 + bh - 1], fill=bg)
        d.text((4, y0 + 3), f"{mid}  walk 192 | {second} 256   rows: down, up, left, right   red = feet line", fill=ink)
        for r in range(4):
            ry = y0 + top + r * (ac + pad)
            sheet.alpha_composite(hero, (0, ry + ac - wc))
            for c in range(4):
                for cell, fr, x0 in ((wc, walk, wc + pad), (ac, atk, (wc + pad) * 5 + pad * 3)):
                    cx = x0 + c * (cell + pad)
                    cy = ry + ac - cell
                    d.rectangle([cx, cy, cx + cell - 1, cy + cell - 1], outline=(120, 110, 90, 255))
                    fy = cy + (cell - 1 if cell == wc else feet)
                    d.line([(cx, fy), (cx + cell - 1, fy)], fill=(200, 60, 50, 255))
                    sheet.alpha_composite(fr[r][c], (cx, cy))
    os.makedirs(f"{SRC}/{mid}/check", exist_ok=True)
    out = f"{SRC}/{mid}/check/{mid}-frames.png" if second == "attack" else f"{SRC}/{mid}/check/{mid}-{second}-frames.png"
    sheet.convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    cmd, ids = sys.argv[1], sys.argv[2:]
    for m in ids:
        if cmd == "build":
            build(m)
        else:
            for second in ["attack"] + [sk for sk in SKILLS.get(m, []) if os.path.exists(f"{OUT}/{m}/{m}-{sk}.png")]:
                check(m, second)
