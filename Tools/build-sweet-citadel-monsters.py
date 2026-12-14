"""Sweet Citadel map 1 monsters (14/12/2026, Lv19-25, design docs/reference/art-direction/sweet-citadel-map/sweet-citadel-monster-sheet-v1.1.png,
ChatGPT 9.2): cut the ChatGPT sheets into the game WALK / IDLE / ATTACK sheets, exactly like the Sunshore beach set (this tool reuses
Tools/build-sunshore-monsters.py: keying, row / column valleys, feet placement, attack cells, check sheets; only folders, sizes and the
held-weapon row layout differ).

Source  Assets/ArtLibrary/monsters/sweet-citadel/<id>/<id>-{walk,idle,attack}-chatgpt-N.png   (highest N wins, flat #00FF00 or #FF00FF)
        3 rows (down, up, right; left = right mirrored) or, for monsters holding a weapon / prop in one hand (FOUR_ROWS), 4 rows
        (down, up, LEFT, right) so the weapon stays in the same hand when it turns left.
Output  Assets/Resources/Sprites/monsters/sweet-citadel/<id>/<id>.png         walk 4x4 cells 384, rows down, up, left, right
        Assets/Resources/Sprites/monsters/sweet-citadel/<id>/<id>-idle.png    idle, same layout
        Assets/Resources/Sprites/monsters/sweet-citadel/<id>/<id>-attack.png  attack 4x4 cells 512, feet row 448
Check   Assets/ArtLibrary/monsters/sweet-citadel/<id>/check/

Size: heights in H = the Astral Kin hero (engine scale 14/12: 35.65 world units = 2.23 tiles, sweet-citadel-master-layout-chatgpt.txt).
A 384 cell is 24 units (16 px / unit), so every Sweet monster is taller than its cell: the sheets are drawn at the cell cap and
MonsterDef.RenderScale makes up the rest; `build` prints the RenderScale and bodyHeightPx to put in MonsterDef.cs.
Line pass: ChatGPT's sprite-stage fix "outer lines 8-12 % lighter" is applied in code (Tools/soft-line-art-monster-pass.py, outer -10 %,
no thinning), so every frame gets the same amount.

  python Tools/build-sweet-citadel-monsters.py build <id> [...]
  python Tools/build-sweet-citadel-monsters.py check <id> [...]
  python Tools/build-sweet-citadel-monsters.py strip <id> <RenderScale> [px_per_unit]   game-scale check strip
  python Tools/build-sweet-citadel-monsters.py stack <id> <kind> <N>   boss: two 2-row images (parts/) -> one 4-row source
"""
import importlib.util, os, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
HERO_UNITS = 35.65          # Astral Kin hero height, world units (before MapUnitScale, which scales heroes and monsters alike)
UNIT_PX = 16                # sheet px per world unit in a 384 walk cell / 512 attack cell
# body height (tallest painted part of the main blob, idle median) in H; ChatGPT's plan / monster sheet V1.1
SIZE_H = {"sweetPuddingPuff": 0.8, "sweetGingerbreadGuard": 1.0, "sweetTeacupMimic": 0.9, "sweetMacaronHopper": 0.85,
          "sweetSugarKnight": 1.3, "sweetRoyalCakeGolem": 1.5, "sweetDuchessMarzipan": 2.5}   # user 14/12 evening: smaller than the plan's 0.9-3.5H
FOUR_ROWS = {"sweetGingerbreadGuard", "sweetSugarKnight", "sweetDuchessMarzipan"}   # one-handed weapon / prop: left row drawn, not mirrored
HOVER = {}
LINE = dict(thin=0.0, outer=0.10)


def _load(name, path):
    spec = importlib.util.spec_from_file_location(name, path)
    mod = importlib.util.module_from_spec(spec); spec.loader.exec_module(mod)
    return mod


sm = _load("sunshoremon", f"{ROOT}/Tools/build-sunshore-monsters.py")
sl = _load("softline", f"{ROOT}/Tools/soft-line-art-monster-pass.py")
sm.SRC = f"{ROOT}/Assets/ArtLibrary/monsters/sweet-citadel"
sm.OUT = f"{ROOT}/Assets/Resources/Sprites/monsters/sweet-citadel"
sm.HERO_H = HERO_UNITS * UNIT_PX / sm.MUL          # build(): target = round(SIZE_H * HERO_H) * MUL = sheet px of the wanted height
sm.SIZE_H = SIZE_H
sm.HOVER = HOVER
sm.FOUR_ROWS = {(m, k) for m in FOUR_ROWS for k in ("walk", "idle", "attack")}
sm.BLINK_ACTIVE = set()
sm.tm.DESPECK.update({k: 0.03 for k in SIZE_H})


# attack body vs idle body: the shared matcher (walk median vs attack recovery frame, source blobs) can leave the attack body a few % off;
# measured on the cut sheets (guard / recovery frame F4 vs idle) and corrected here per monster
# (the attack sheet is usually at its 512 cell cap because of the raised weapon, so the walk / idle sheets are shrunk instead:
# RenderScale, computed from the idle sheet, restores the in-game height)
WALK_GAIN = {}
ATK_GAIN = {"sweetMacaronHopper": 1.08, "sweetRoyalCakeGolem": 0.89}   # attack recovery frame F4 vs idle body measured on the cut sheets (attack sheet not at its cell cap)
_build_attack = sm.build_attack
sm.build_attack = lambda mid, s_walk, walk, lift: _build_attack(mid, s_walk * ATK_GAIN.get(mid, 1.0), walk, lift)

# feet: the shared cutter stands each frame on its main blob's lowest row, so a sword swung BELOW the feet (Gingerbread attack down F3)
# lifted the body off the ground. Grounded rows: no frame's bottom may sit deeper than the row's median bottom (+3 px source).
_frames = sm.frames


# walk rows where ChatGPT stepped with the same leg in F1 and F3: for a near-symmetric front / back view, F3 = F1 mirrored and F4 = F2
# mirrored gives the other leg (Royal Cake Golem down / up, ChatGPT review 14/12). (id, kind) -> rows (0 down, 1 up)
MIRROR_HALF = {("sweetRoyalCakeGolem", "walk"): (0, 1)}


def _mirror(f):
    g = dict(f)
    g["img"] = f["img"][:, ::-1].copy()
    g["main_cx"] = f["w"] - f["main_cx"]
    return g


# walk sheets whose rows ChatGPT drew at different body sizes (an edit that "kept" rows redrew them): each walk row is rescaled so
# its median body height, relative to the sheet, matches the idle sheet's same row
ROW_MATCH = {"sweetRoyalCakeGolem"}


def _rescale(f, r):
    h, w = f["img"].shape[:2]
    nh, nw = max(1, round(h * r)), max(1, round(w * r))
    g = dict(f)
    g["img"] = sm.mm.resize(f["img"], r)
    g["w"], g["h"] = g["img"].shape[1], g["img"].shape[0]
    g["main_cx"], g["main_h"] = f["main_cx"] * r, f["main_h"] * r
    g["bottom"] = f["oy"] + (f["bottom"] - f["oy"]) * r
    return g


def _row_match(mid, walk):
    idle = _frames(mid, "idle")
    med = lambda frs: float(np.median([f["main_h"] for f in frs]))
    ia, wa = med(idle), med(walk)
    for r in range(4):
        k = (med(idle[r * 4:(r + 1) * 4]) / ia) / (med(walk[r * 4:(r + 1) * 4]) / wa)
        for i in range(r * 4, r * 4 + 4):
            walk[i] = _rescale(walk[i], k)
        print(f"  row {r}: walk x{k:.3f}")
    return walk


def _frames_feet_clamped(mid, kind):
    frs = _frames(mid, kind)
    for r in MIRROR_HALF.get((mid, kind), ()):
        frs[r * 4 + 2], frs[r * 4 + 3] = _mirror(frs[r * 4]), _mirror(frs[r * 4 + 1])
    if mid not in HOVER:
        for r in range(4):
            row = frs[r * 4:(r + 1) * 4]
            ground = float(np.median([f["bottom"] for f in row]))
            for f in row:
                f["bottom"] = min(f["bottom"], ground + 3)
    return frs


sm.frames = _frames_feet_clamped
_current = {"mid": None, "n384": 0}
_place = sm.mm.place
# walk sheet only: ChatGPT's walk sheet is matched to the idle by painted area, which can leave it a little bigger / smaller than the idle
# (measured body height on the cut sheets); sm.build places the walk sheet first, then the idle sheet, both in 384 cells
WALK_ONLY_GAIN = {}


def _place_hook(frames, scale, cell, feet_y):
    k = 1.0
    if cell == 384:
        k = WALK_GAIN.get(_current["mid"], 1.0)
        if _current["n384"] == 0:
            k *= WALK_ONLY_GAIN.get(_current["mid"], 1.0)
        _current["n384"] += 1
    return _place(frames, scale * k, cell, feet_y)


sm.mm.place = _place_hook


def line_pass(path):
    im = np.asarray(Image.open(path).convert("RGBA")).astype(np.float32) / 255
    out = sl.line_pass(im, LINE)
    # #00FF00 key spill on the rim (alpha edge + 2 px in): G <= max(R, B). Inner green (leaves, mint) is design and stays.
    from scipy import ndimage
    rim = (out[..., 3] > 0) & ((out[..., 3] < 0.95) | (ndimage.distance_transform_edt(out[..., 3] > 0.5) <= 2))
    mx = np.maximum(out[..., 0], out[..., 2])
    out[..., 1] = np.where(rim, np.minimum(out[..., 1], mx), out[..., 1])
    Image.fromarray(np.round(out * 255).astype(np.uint8), "RGBA").save(path)


def _main_box(img):
    """(top, bottom) rows of the largest opaque blob of a cell (stray chips below the feet ignored)."""
    from scipy import ndimage
    a = np.asarray(img)[..., 3] > 76
    lab, n = ndimage.label(ndimage.binary_dilation(a, iterations=2))
    if not n:
        return 0, 0
    k = 1 + int(np.argmax(ndimage.sum(a, lab, range(1, n + 1))))
    ys = np.where(((lab == k) & a).any(1))[0]
    return int(ys.min()), int(ys.max()) + 1


def row_match_walk(mid):
    """ROW_MATCH: per row, scale every walk cell about its feet point (main blob bottom, cell centre) so the row's median body height
    equals the idle row's; stray chips are dropped. Runs on the cut sheets, after the line pass."""
    from PIL import Image as _I
    from scipy import ndimage
    wp, ip = f"{sm.OUT}/{mid}/{mid}.png", f"{sm.OUT}/{mid}/{mid}-idle.png"
    idle, wf = sm.rs.grid_frames(ip, 384), sm.rs.grid_frames(wp, 384)
    hgt = lambda f: (lambda t: t[1] - t[0])(_main_box(f))
    out = _I.new("RGBA", (4 * 384, 4 * 384))
    for r in range(4):
        k = float(np.median([hgt(f) for f in idle[r]])) / float(np.median([hgt(f) for f in wf[r]]))
        for c in range(4):
            cell = wf[r][c]
            a = np.asarray(cell)
            lab, n = ndimage.label(ndimage.binary_dilation(a[..., 3] > 20, iterations=2))
            if n > 1:   # keep only the main blob
                keep = lab == 1 + int(np.argmax(ndimage.sum(a[..., 3] > 20, lab, range(1, n + 1))))
                a = a * keep[..., None]
                cell = _I.fromarray(a.astype(np.uint8), "RGBA")
            _, bot = _main_box(cell)
            sc = cell.resize((max(1, round(384 * k)), max(1, round(384 * k))), _I.LANCZOS)
            canvas = _I.new("RGBA", (384, 384))
            ox, oy = round(192 - 192 * k), round(384 - bot * k)      # feet (main blob bottom) onto the feet line, cell centre fixed
            canvas.paste(sc, (ox, oy), sc)
            out.alpha_composite(canvas, (c * 384, r * 384))
        print(f"  walk row {r}: x{k:.3f}")
    out.save(wp)


# sheets where ChatGPT painted a ground shadow on the #00FF00 key anyway: after keying it is a dark olive smear under the feet
SHADOW_CLEAN = {"sweetDuchessMarzipan": ("sweetDuchessMarzipan.png",)}


def drop_baked_shadow(path, rows=48):
    """Clear greenish (olive) pixels in the lowest `rows` px of every 384 cell (the art has no green near the ground)."""
    im = np.asarray(Image.open(path).convert("RGBA")).astype(np.float32)
    r, g, b, a = im[..., 0], im[..., 1], im[..., 2], im[..., 3]
    yy = np.arange(im.shape[0])[:, None] % 384
    lum = 0.3 * r + 0.59 * g + 0.11 * b
    olive = (a > 0) & (((g >= r - 4) & (g > b + 12)) | ((g >= r - 18) & (g > b + 6) & (lum < 190))) & (yy >= 384 - rows)
    im[olive] = 0
    Image.fromarray(im.astype(np.uint8), "RGBA").save(path)
    print(f"  baked shadow: {int(olive.sum())} px cleared")


def build(mid):
    _current["mid"] = mid
    _current["n384"] = 0
    sm.build(mid)
    for name in (f"{mid}.png", f"{mid}-idle.png", f"{mid}-attack.png"):
        p = f"{sm.OUT}/{mid}/{name}"
        if os.path.exists(p):
            line_pass(p)
    if mid in ROW_MATCH:
        row_match_walk(mid)
    for name in SHADOW_CLEAN.get(mid, ()):
        drop_baked_shadow(f"{sm.OUT}/{mid}/{name}")
    # RenderScale / bodyHeightPx for MonsterDef: painted idle body (384 cell px) vs the wanted height
    rows = sm.rs.grid_frames(f"{sm.OUT}/{mid}/{mid}-idle.png", 384)
    nh = float(np.median([sm.rs.body_h(f) for row in rows for f in row]))
    want = SIZE_H[mid] * HERO_UNITS * UNIT_PX
    print(f"{mid}: idle body {nh:.0f} px, want {want:.0f} px ({SIZE_H[mid]}H) -> RenderScale = {want / nh:.2f}f, bodyHeightPx: {nh / 2:.0f}f")


HERO_SPRITE = f"{ROOT}/Assets/Resources/Sprites/astral-kin/warrior-lion.png"   # 400 opaque px = HERO_UNITS


def strip(mid, render_scale, px_per_unit=6.0, out=None):
    """Game-scale check: per sheet (walk, idle, attack) 4 rows (down, up, left, right) x 4 frames, each frame at its in-game size
    (sheet px / 16 x RenderScale world units) beside the Astral Kin warrior, all on one feet line per row (red), sand background,
    plus a 1:1 sheet-px strip of the idle down row. Shows size jumps between frames / sheets and feet drift."""
    from PIL import ImageDraw
    hero = Image.open(HERO_SPRITE).convert("RGBA")
    hk = px_per_unit * HERO_UNITS / 400.0
    hero = hero.resize((round(hero.width * hk), round(hero.height * hk)), Image.LANCZOS)
    sheets = [("walk", f"{mid}.png", 384, 384), ("idle", f"{mid}-idle.png", 384, 384), ("attack", f"{mid}-attack.png", 512, 448)]
    sheets = [s for s in sheets if os.path.exists(f"{sm.OUT}/{mid}/{s[1]}")]
    k = px_per_unit * render_scale / UNIT_PX
    cell_w = max(round(c * k) for _, _, c, _ in sheets)
    row_h = max(round(c * k) for _, _, c, _ in sheets) + 10
    W = hero.width + 20 + len(sheets) * (4 * cell_w + 24)
    H = 22 + 4 * row_h
    img = Image.new("RGBA", (W, H), (236, 205, 150, 255))
    d = ImageDraw.Draw(img)
    d.text((4, 4), f"{mid} at game scale (RenderScale {render_scale}), hero = Astral Kin warrior 1H; sheets: " + ", ".join(s[0] for s in sheets) + "; rows down, up, left, right", fill=(60, 40, 30))
    for r in range(4):
        base = 22 + r * row_h + row_h - 6          # feet line of this row
        img.alpha_composite(hero, (4, base - hero.height))
        d.line([(0, base), (W, base)], fill=(200, 60, 50, 255))
        x = hero.width + 20
        for name, f, cell, feet in sheets:
            frames = sm.rs.grid_frames(f"{sm.OUT}/{mid}/{f}", cell)
            for c in range(4):
                fr = frames[r][c]
                small = fr.resize((max(1, round(cell * k)), max(1, round(cell * k))), Image.LANCZOS)
                img.alpha_composite(small, (x + c * cell_w, base - round(feet * k)))
            x += 4 * cell_w + 24
    out = out or f"{sm.SRC}/{mid}/check/{mid}-game-scale.png"
    os.makedirs(os.path.dirname(out), exist_ok=True)
    img.convert("RGB").save(out)
    print(out)


if __name__ == "__main__":
    cmd, ids = sys.argv[1], sys.argv[2:]
    if cmd == "stack":            # stack <id> <kind> <N>: parts/<id>-<kind>-N-{a,b}.png (2 rows each: down+up, left+right) -> one 4-row source
        mid, kind, n = ids
        d = f"{sm.SRC}/{mid}"
        a, b = (Image.open(f"{d}/parts/{mid}-{kind}-{n}-{x}.png").convert("RGB") for x in "ab")
        out = Image.new("RGB", (max(a.width, b.width), a.height + b.height), a.getpixel((2, 2)))
        out.paste(a, (0, 0)); out.paste(b, (0, a.height))
        out.save(f"{d}/{mid}-{kind}-chatgpt-{n}.png")
        print(f"{d}/{mid}-{kind}-chatgpt-{n}.png", out.size)
        sys.exit(0)
    if cmd == "strip":            # strip <id> <RenderScale> [px_per_unit]
        strip(ids[0], float(ids[1]), float(ids[2]) if len(ids) > 2 else 6.0)
        sys.exit(0)
    for m in ids:
        build(m) if cmd == "build" else sm.check(m)
