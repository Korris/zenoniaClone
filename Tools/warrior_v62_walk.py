"""Warrior V6.2 WALK redo (02/12/2026; user: "walk cá»§a warrior cÃ¡i cá»• váº«n dÃ i vÃ  khi Ä‘i bá»‹ hÆ°á»›ng ngÆ°á»i tá»›i quÃ¡ mÃ  nhÃ¬n Ä‘á»™ng tÃ¡c cáº§m vÅ© khÃ­
cÅ©ng khÃ´ng tá»± nhiÃªn, báº¡n kÃªu chatgpt design theo Ã½ nÃ³ Ä‘i"). ChatGPT designed the walk itself (design notes:
docs/reference/character-trickster-style/v62-warrior-walk-design-chatgpt.txt) and drew it WHOLE (head + sword + shield, the ground truth)
on the walk guide (Tools/warrior_v62_walk_guide.py), then edited exactly those pictures into HEADLESS WEAPONLESS bodies.

Art: Assets/ArtLibrary/classes/warrior/trickster-v6/walk/src/v62walk-whole-<group>-<n>.png and v62walk-hl-<group>-<n>.png (WALK_SRC).

Per dir d, frame f (used by Tools/build-warrior-v6-layered-skin.py):
- body: the headless figure, one scale per dir = the idle headless body's clothes-top -> sole height / the 75th percentile of the frames'
  (the neck stub is not counted: its length differs between drawings), lowest px on feetY (the bob is in the drawing), chest band centred
  on the idle chest band (walks in place);
- whole: the whole figure registered on that body by alpha IoU below the neck (scale 0.92-1.08 x the body mapping, shift searched);
- head offset: the in-game head (scaled_head style 0) shifted for the least colour difference with the whole frame in the head / neck /
  collar band (like attack_refit), so the neck matches what ChatGPT drew, NOT the neck stub of the headless edit;
- grips: the game's sword (item 0) / shield (item 0, view d + 1) art fitted (female_baked_write.weapon_fit) on the whole frame near the
  tracked fists of the body: sword angle + grip per frame, shield position per frame; behind = the whole frame shows the body over it.
"""
import os

import numpy as np
from PIL import Image

import warrior_v6_layered_cells as C
import warrior_v6_head_layer as HL
import warrior_v6_walk as OLD

FRAMES = 8
# idle orders (warrior_v6_layered_grips SWORD_BEHIND / SHIELD_BEHIND): sword behind the body only on the far-hand dirs 5 / 6
SWORD_BEHIND_IDLE = {0: False, 1: False, 2: False, 3: False, 4: False, 5: True, 6: True, 7: True}
SWORD_IDLE_ANGLE = {0: -145, 1: -145, 2: 75, 3: 150, 4: 150, 5: 150, 6: -78, 7: 150}  # warrior_v6_layered_grips SWORD[d]["idle"]
SHIELD_BEHIND_IDLE ={0: False, 1: True, 2: True, 3: True, 4: True, 5: False, 6: False, 7: False}
# (whole picture, headless picture, rows, [(row, Dir8)]); left dirs are drawn, not mirrored; back views in their own pictures
WALK_SRC = [
    # sword-carry redo (02/12 (3), "sw" = ChatGPT edits of the approved sheets: only the sword arm + sword changed)
    # Carry V2 test sheets v62walk-sw-whole-a-1 / sw-hl-a-1 / sw-whole-b-1 were REJECTED by the user (02/12): not used
    ("v62walk-whole-a-2.png", "v62walk-hl-a-1.png", 2, [(0, 0), (1, 1)]),  # a-1: head 20 % too big, redrawn
    ("v62walk-whole-b-1.png", "v62walk-hl-b-1.png", 1, [(0, 2)]),
    ("v62walk-whole-c-1.png", "v62walk-hl-c-1.png", 1, [(0, 3)]),
    ("v62walk-whole-d-1.png", "v62walk-hl-d-1.png", 2, [(0, 6), (1, 7)]),
    # e: the top row (meant as up-left) came out as a second "up" row -> only its bottom row (up) is used; up-left redrawn alone (f)
    ("v62walk-whole-e-1.png", "v62walk-hl-e-1.png", 2, [(1, 4)]),
    ("v62walk-whole-f-1.png", "v62walk-hl-f-2.png", 1, [(0, 5)]),  # hl-f-1 kept a shield rim behind the left shoulder
]
# Sword carry 3 "cầm kiếm ngang trước hông" (user pick 02/12, docs/reference/character-trickster-style/v62-warrior-walk-sword-options.png):
# ChatGPT edits of the sheets above, only the sword arm + sword changed: v62walk-c3-whole-<g>-1.png + v62walk-c3-hl-<g>-1.png, used
# (instead of the entry above) when both exist; g = the letter of the entry.
C3 = {"a": 0, "b": 1, "c": 2, "d": 3, "e": 4, "f": 5}


def _c3(i, entry):
    g = [k for k, v in C3.items() if v == i][0]
    w, h = "v62walk-c3-whole-%s-1.png" % g, "v62walk-c3-hl-%s-1.png" % g
    if os.path.exists(os.path.join(SRC, w)) and os.path.exists(os.path.join(SRC, h)):
        return (w, h) + tuple(entry[2:])
    return entry
SRC = os.path.join(C.SRC, "walk/src")
FILES = [os.path.join(SRC, n) for w, h, _, _ in WALK_SRC for n in (w, h)] + [os.path.join(SRC, "v62walk-c3-%s-%s-1.png" % (k, g)) for g in C3 for k in ("whole", "hl")]

# V6.4 walk (03/12/2026 evening, user: "khi đi cây kiếm lắc lên lắc xuống kì vậy, khi đi tay phải đánh tới lui ... lấy cái hình mẫu ở nhánh
# unity kêu nó vẽ tay chân chuyển động theo nhưng giữ nguyên nhân vật hiện tại"): ChatGPT redrew the walk on the branch-unity motion, ONE
# picture per dir (1 row x 8 frames), arms swinging, NO sword / shield drawn (both are game layers on the tracked fists, see
# build-warrior-v6-layered-skin.py apply_walk). walk-v64/src/sources.json = {"<dir>": ["<whole>.png", "<headless>.png"]}; a dir listed
# there replaces its V6.2 entry above.
V64_SRC = os.path.join(C.SRC, "walk-v64/src")


def v64_sources():
    """{Dir8: (whole path, headless path)} of the V6.4 pictures that exist."""
    p = os.path.join(V64_SRC, "sources.json")
    if not os.path.exists(p):
        return {}
    import json
    with open(p, encoding="utf-8") as fh:
        js = json.load(fh)
    out = {}
    for d, (w, h) in js.items():
        wp, hp = os.path.join(V64_SRC, w), os.path.join(V64_SRC, h)
        if os.path.exists(wp) and os.path.exists(hp):
            out[int(d)] = (wp, hp)
    return out


V64 = v64_sources()
# Per-dir extra body scale for V6.4 pictures whose clothes-top is not comparable to the idle one (04/12: d3 drawn over the 3D
# pose template has a tall raised hood + slimmer torso, so clothes-top -> sole made the body ~12 % too small next to the shared head).
V64_K_MUL = {3: 1.025}  # per-dir multipliers, set after measuring the 3D-template walk against the idle (04-12)
FILES += [p for wh in V64.values() for p in wh] + ([os.path.join(V64_SRC, "sources.json")] if V64 else [])


def clothes_top(cell):
    """Top row of the opaque non-skin px (collar / hood / shoulders), ignoring the drawn neck stub."""
    m = (cell[..., 3] > 128) & ~C.skin(cell)
    rows = np.nonzero(m.sum(1) > 6)[0]
    return int(rows.min())


def _paste(r, x0, y0):
    cell = np.zeros((C.CELL_H, C.CELL_W, 4), np.uint8)
    ys0, xs0 = max(0, y0), max(0, x0)
    ys1, xs1 = min(C.CELL_H, y0 + r.shape[0]), min(C.CELL_W, x0 + r.shape[1])
    if ys1 > ys0 and xs1 > xs0:
        cell[ys0:ys1, xs0:xs1] = r[ys0 - y0:ys1 - y0, xs0 - x0:xs1 - x0]
    return cell


def place_body(fig, k, cx_target):
    """(cell, (x0, y0)) with fig scaled by k, lowest px on FEET, chest band centred on cx_target."""
    r = C.resize(fig, k)
    y0 = C.FEET - r.shape[0] + 1
    tmp = _paste(r, C.CELL_W // 2 - r.shape[1] // 2, y0)
    ny = clothes_top(tmp)
    band = tmp[ny + 15:ny + 60, :, 3] > 128
    xs = np.nonzero(band.any(0))[0]
    x0 = C.CELL_W // 2 - r.shape[1] // 2 + int(round(cx_target - (xs.min() + xs.max()) / 2.0))
    return _paste(r, x0, y0), (x0, y0)


def chest_cx(cell):
    ny = clothes_top(cell)
    xs = np.nonzero((cell[ny + 15:ny + 60, :, 3] > 128).any(0))[0]
    return (xs.min() + xs.max()) / 2.0


def _half(m):
    return m[::2, ::2]


def register_whole(wfig, body, k, box):
    """Whole figure in the cell: scale k * s (s 0.92-1.08), bottom-left first guess = the body's box, shift searched (+-30 px) for the best
    alpha IoU with the body below its clothes top + 12 (weapons add the same noise everywhere). Returns (cell, iou, s)."""
    ref = body[..., 3] > 128
    region = np.zeros(ref.shape, bool)
    region[clothes_top(body) + 12:] = True
    refh, regh = _half(ref & region), _half(region)
    best = None
    bx0, by0, bw, bh = box
    for s in np.arange(0.84, 1.301, 0.02):
        r = C.resize(wfig, k * s)
        # first guess: same width centre / bottom as the body figure box
        gx = int(round(bx0 + bw / 2.0 - r.shape[1] / 2.0))
        gy = int(round(by0 + bh - r.shape[0]))
        for dy in range(-36, 37, 3):
            for dx in range(-24, 25, 3):
                c = _paste(r, gx + dx, gy + dy)
                a = _half(c[..., 3] > 128) & regh
                inter = (a & refh).sum()
                v = inter / float((a | refh).sum() or 1)
                if best is None or v > best[0]:
                    best = (v, s, gx + dx, gy + dy, r)
    _, s, x0, y0, r = best
    fine = None
    for dy in range(-2, 3):
        for dx in range(-2, 3):
            c = _paste(r, x0 + dx, y0 + dy)
            v2 = HL.iou((c[..., 3] > 128) & region, ref & region)
            if fine is None or v2 > fine[0]:
                fine = (v2, x0 + dx, y0 + dy)
    v, x0, y0 = fine
    return _paste(r, x0, y0), float(v), float(s)


def cells(idle_bodies):
    """({d: [8 headless body cells]}, {d: [8 whole cells]}, info) for the dirs whose pictures exist."""
    bodies, wholes, info = {}, {}, {}
    entries = []
    for i, entry in enumerate(WALK_SRC):
        wname, hname, nrows, dirs = _c3(i, entry)
        dirs = [(r, d) for r, d in dirs if d not in V64]  # V6.4 picture replaces this dir
        if dirs:
            entries.append((os.path.join(SRC, wname), os.path.join(SRC, hname), nrows, dirs))
    entries += [(wp, hp, 1, [(0, d)]) for d, (wp, hp) in sorted(V64.items())]
    for wp, hp, nrows, dirs in entries:
        if not (os.path.exists(wp) and os.path.exists(hp)):
            continue
        hrows = C.rows(C.key_figures(hp), nrows)
        wrows = C.rows(C.key_figures(wp), nrows)
        for r, d in dirs:
            hf, wf = hrows[r][:FRAMES], wrows[r][:FRAMES]
            ib = idle_bodies[d]
            idle_h = C.FEET - clothes_top(ib) + 1
            hs = []
            for f in hf:
                a = f[..., 3] > 128
                m = a & ~C.skin(f)
                top = np.nonzero(m.sum(1) > 3)[0].min()
                hs.append(f.shape[0] - top)
            k = idle_h / float(np.percentile(hs, 75)) * V64_K_MUL.get(d, 1.0)
            cx = chest_cx(ib)
            bl, wl, il = [], [], []
            for f, w in zip(hf, wf):
                cell, (x0, y0) = place_body(f, k, cx)
                rr = C.resize(f, k)
                wc, v, s = register_whole(w, cell, k, (x0, y0, rr.shape[1], rr.shape[0]))
                bl.append(cell)
                wl.append(wc)
                il.append((round(v, 3), round(s, 3)))
            bodies[d], wholes[d] = bl, wl
            info[d] = (round(k, 3), il)
    return bodies, wholes, info


def collar_track(idle_body, body, rng=30):
    """(dx, dy) of the walk body's collar / chest vs the idle body: the idle band clothes-top - 4 .. + 55 (hood, collar, chest, shoulders;
    no skin) matched by mean colour difference (+ alpha mismatch) within +-rng px. The head rides on it, so the neck stays the idle neck
    (02/12: the whole frames draw the head ~10 % bigger than the in-game head: colour-matching the head on them sank it 40-50 px)."""
    ct = clothes_top(idle_body)
    y0, y1 = ct - 4, ct + 55
    tpl = idle_body[y0:y1].astype(np.float32)
    m = (tpl[..., 3] > 128) & ~C.skin(idle_body[y0:y1])
    xs = np.nonzero(m.any(0))[0]
    x0, x1 = xs.min(), xs.max() + 1
    tpl, m = tpl[:, x0:x1], m[:, x0:x1]
    best = None
    for dy in range(-rng, rng + 1):
        for dx in range(-rng, rng + 1, 2):
            win = body[y0 + dy:y1 + dy, x0 + dx:x1 + dx].astype(np.float32)
            if win.shape[:2] != tpl.shape[:2]:
                continue
            e = np.abs(win[..., :3] - tpl[..., :3]).mean(-1)
            e = np.where(win[..., 3] > 128, np.minimum(e, 160.0), 160.0)[m].mean()
            if best is None or e < best[0]:
                best = (e, dx, dy)
    e, bx, by = best
    for dx in (bx - 1, bx + 1):
        win = body[y0 + by:y1 + by, x0 + dx:x1 + dx].astype(np.float32)
        if win.shape[:2] == tpl.shape[:2]:
            e2 = np.where(win[..., 3] > 128, np.minimum(np.abs(win[..., :3] - tpl[..., :3]).mean(-1), 160.0), 160.0)[m].mean()
            if e2 < best[0]:
                best = (e2, dx, by)
    return (best[1], best[2]), round(float(best[0]), 1)


def head_fit(body, whole, head, head_err):
    """(dx, dy) of the in-game head vs ANCHOR for the least colour difference (head_err of the layered builder) with the whole frame in the
    head / neck / collar band; coarse 3 px then 1 px."""
    ra = whole[..., 3] > 128
    ys = np.nonzero(ra.any(1))[0]
    top, h = int(ys.min()), int(ys.max() - ys.min())
    band = (max(0, top - 4), min(C.CELL_H, top + int(0.62 * h)), 40, C.CELL_W - 40)
    hb = None
    for dy in range(-48, 49, 3):
        for dx in range(-30, 31, 3):
            e = head_err(body, head, whole, dx, dy, band)
            if hb is None or e < hb[0]:
                hb = (e, dx, dy)
    e, bx, by = hb
    for dy in range(by - 2, by + 3):
        for dx in range(bx - 2, bx + 3):
            e2 = head_err(body, head, whole, dx, dy, band)
            if e2 < hb[0]:
                hb = (e2, dx, dy)
    return (hb[1], hb[2]), hb[0]


def behind(body, whole, layer):
    """True = the weapon is behind the body: where the placed weapon covers opaque body px, the whole frame matches the body there."""
    a = (layer[..., 3] > 128) & (body[..., 3] > 128)
    if a.sum() < 30:
        return True
    dw = np.abs(whole[..., :3].astype(np.float32) - layer[..., :3].astype(np.float32)).mean(-1)[a]
    db = np.abs(whole[..., :3].astype(np.float32) - body[..., :3].astype(np.float32)).mean(-1)[a]
    return float(np.mean(dw < db)) < 0.5


def blade_angle(whole, fist):
    """Blade direction drawn in the whole frame, clockwise degrees from tip-up (HeroLayeredView), or None: the most elongated bright
    low-saturation blob (steel) with a point within 80 px of the fist; direction = from its end nearest the fist to its far end.
    (02/12: fitting the game sword art on the drawn sword failed: the drawn sword is shorter and the whole <-> body registration is a few
    px off at the hand, so the art matched the white shirt.)"""
    from scipy import ndimage
    rgb = whole[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-6)
    m = (whole[..., 3] > 128) & (mx > 0.55) & (sat < 0.22)
    lab, n = ndimage.label(m)
    best = None
    for i in range(1, n + 1):
        ys, xs = np.nonzero(lab == i)
        if len(ys) < 150:
            continue
        pts = np.stack([xs, ys], 1).astype(np.float32)
        dist = np.hypot(pts[:, 0] - fist[0], pts[:, 1] - fist[1])
        if dist.min() > 80:
            continue
        cen = pts.mean(0)
        u, s, vt = np.linalg.svd(pts - cen, full_matrices=False)
        elong = s[0] / max(s[1], 1e-3)
        if elong < 2.5:
            continue
        ax = vt[0]
        proj = (pts - cen) @ ax
        a_end, b_end = cen + ax * proj.min(), cen + ax * proj.max()
        near, far = (a_end, b_end) if np.hypot(*(a_end - fist)) < np.hypot(*(b_end - fist)) else (b_end, a_end)
        v = far - near
        score = len(ys) * elong
        if best is None or score > best[0]:
            best = (score, float(np.degrees(np.arctan2(v[0], -v[1]))), elong, len(ys))
    return None if best is None else best[1:]


def weapon_layer(art, grip, x, y, angle, place):
    canvas = Image.new("RGBA", (C.CELL_W, C.CELL_H), (0, 0, 0, 0))
    place(canvas, art, grip, x, y, angle)
    return np.array(canvas)


CARRY = True  # True once the sword-carry redo pictures (WALK_SRC) are in: grips_carry instead of grips
# carry 3 blade direction when nothing can be read (forward, near horizontal; never the idle tip-down angle)
CARRY_FALLBACK = {0: 88, 1: 78, 2: 85, 3: 50, 4: 25, 5: 25, 6: -85, 7: -78}  # 3 / 5: redrawn 02/12 (blade raised ~45 deg, visible)
CARRY_NO_ART = {4}  # up / up-left: ChatGPT left the old tip-down sword (02/12) -> fallback angle on the idle fist carried by the body
CARRY_GRIP_IDLE = {6}  # left / down-left: the far-hand hilt is hidden; snapping found the dark shoe soles (grip at the ankle, 02/12)
CARRY_BEHIND = {4: True, 5: True, 7: False}  # 7: redrawn 02/12, the sword passes in front of the body (left of the shield)
CARRY_OVER_SHIELD = {0}  # walk down: sword drawn over the shield (grip flag overShield, HeroLayeredView), as ChatGPT drew it
SOLE_CLEAR = 30 # the blade tip at least this many px above the sole line in every frame (user 02/12: "kiếm lê lết dưới đất")


def drawn_sword(whole):
    """(hilt (x, y), angle clockwise from tip-up, length px, elongation) of the sword ChatGPT drew in a whole frame, or None: the most
    elongated bright low-saturation blob (blade); its hilt end = the end with more gold px (cross-guard) within 26 px; the hilt point is
    18 px past that end (in the handle, where the fist closes)."""
    from scipy import ndimage
    rgb = whole[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = (mx - mn) / np.maximum(mx, 1e-6)
    a = whole[..., 3] > 128
    steel = a & (mx > 0.55) & (sat < 0.22)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    gold = a & (r > 0.75) & (g > 0.5) & (b < 0.45) & (sat > 0.4)
    lab, n = ndimage.label(steel)
    best = None
    for i in range(1, n + 1):
        ys, xs = np.nonzero(lab == i)
        if len(ys) < 150:
            continue
        pts = np.stack([xs, ys], 1).astype(np.float32)
        cen = pts.mean(0)
        u, s, vt = np.linalg.svd(pts - cen, full_matrices=False)
        elong = s[0] / max(s[1], 1e-3)
        ax = vt[0]
        proj = (pts - cen) @ ax
        length = proj.max() - proj.min()
        if elong < 3.0 or length < 45:
            continue
        score = len(ys) * elong
        if best is None or score > best[0]:
            best = (score, cen, ax, proj.min(), proj.max(), elong, length)
    if best is None:
        return None
    _, cen, ax, p0, p1, elong, length = best
    e0, e1 = cen + ax * p0, cen + ax * p1
    gy, gx = np.nonzero(gold)
    gp = np.stack([gx, gy], 1).astype(np.float32) if len(gx) else np.zeros((0, 2), np.float32)

    def gold_near(e):
        return int((np.hypot(gp[:, 0] - e[0], gp[:, 1] - e[1]) < 26).sum()) if len(gp) else 0
    hilt_end, tip = (e0, e1) if gold_near(e0) >= gold_near(e1) else (e1, e0)
    v = (tip - hilt_end) / max(np.hypot(*(tip - hilt_end)), 1e-3)
    hilt = hilt_end - v * 18
    return (float(hilt[0]), float(hilt[1])), float(np.degrees(np.arctan2(v[0], -v[1]))), float(length), float(elong)


def tip_row(x, y, angle, grip_len):
    """Cell row of the blade tip of the game sword gripped at (x, y), angle clockwise from tip-up, grip -> tip grip_len px."""
    return y - grip_len * np.cos(np.radians(angle))


def grips_carry(bodies, wholes, idle_fists, idle_bodies, sword, place, lost):
    """V6.2 walk sword carry redo (02/12): {d: [((sx, sy, angle, behind, flag), (hx, hy, 0, behind, 0)) x 8]} from the new whole frames.
    Sword: hilt + angle read from the drawn sword (drawn_sword), the grip snapped onto the body's glove blob nearest the drawn hilt
    (<= 35 px); frames whose reading fails (no elongated blade) take the mean of their neighbours. No clamp to the idle angle. Order:
    the whole frame decides where the game sword overlaps the body (behind()), else the idle order. lost(d, f) = rows the shoe squash moves
    the figure down (the tip check is done in game rows). Shield: idle left fist carried by the collar, idle angle / order."""
    s_art, s_grip = sword
    grip_len = s_grip[1]
    out, report = {}, {}
    for d, frames in bodies.items():
        reads = []
        cols = [collar_track(idle_bodies[d], b)[0] for b in frames]
        for f, body in enumerate(frames):
            ds = None if d in CARRY_NO_ART else drawn_sword(wholes[d][f])
            if ds is None:
                reads.append(None)
                continue
            (hx, hy), ang, length, elong = ds
            gl = OLD.gloves(body)
            if gl:
                gx, gy = min(gl, key=lambda p: np.hypot(p[0] - hx, p[1] - hy))
                if np.hypot(gx - hx, gy - hy) <= 35:
                    hx, hy = gx, gy
            if abs((ang - CARRY_FALLBACK[d] + 180) % 360 - 180) > 60:  # not a forward carry (old tip-down blade left in the picture)
                reads.append(None)
                continue
            reads.append((hx - cols[f][0], hy - cols[f][1], ang))  # grip relative to the body (collar track)
        # robust per dir: readings > 20 px (grip vs body) or > 15 deg from the dir's median are replaced by the median (02/12: the hidden
        # far-hand hilt of the left dirs jumped 100-300 px); dirs with no reading at all keep the fallback
        ok = [r for r in reads if r is not None]
        if ok:
            mx_, my_ = float(np.median([r[0] for r in ok])), float(np.median([r[1] for r in ok]))
            a0 = np.radians([r[2] for r in ok])
            ma = float(np.degrees(np.arctan2(np.median(np.sin(a0)), np.median(np.cos(a0)))))
            for f in range(len(frames)):
                r = reads[f]
                if r is None or np.hypot(r[0] - mx_, r[1] - my_) > 20 or abs((r[2] - ma + 180) % 360 - 180) > 15:
                    reads[f] = (mx_, my_, ma)
        if d in CARRY_GRIP_IDLE:  # far hand, hilt hidden behind the shield: the reading gives the angle only, the grip = idle fist + body
            reads = [None if r is None else (idle_fists[d][0][0], idle_fists[d][0][1], r[2]) for r in reads]
        reads = [None if r is None else (r[0] + cols[f][0], r[1] + cols[f][1], r[2]) for f, r in enumerate(reads)]
        seq, rep = [], []
        for f, body in enumerate(frames):
            whole = wholes[d][f]
            cdx, cdy = cols[f]
            if reads[f] is None:
                irx, iry = idle_fists[d][0]
                x, y, ang, flag = irx + cdx, iry + cdy, float(CARRY_FALLBACK[d]), -2.0
            else:
                x, y, ang = reads[f]
                flag = -1.0
            lay = weapon_layer(s_art, s_grip, x, y, ang, place)
            over = ((lay[..., 3] > 128) & (body[..., 3] > 128)).sum()
            sb = CARRY_BEHIND.get(d, SWORD_BEHIND_IDLE[d])  # 02/12: the overlap test read the body where the long game blade passes the short drawn one
            ilx, ily = idle_fists[d][1]
            seq.append(((x, y, int(round(ang)), sb, flag), (ilx + cdx, ily + cdy, 0, SHIELD_BEHIND_IDLE[d], 0.0)))
            tip = tip_row(x, y + lost(d, f), ang, grip_len)
            rep.append((int(round(ang)), round(C.FEET - tip)))
        out[d] = seq
        report[d] = rep
    return out, report


def grips(bodies, wholes, idle_fists, idle_bodies, sword, shields, place):
    """{d: [((sx, sy, sangle, sbehind), (hx, hy, hangle, hbehind)) x 8]}; sword = (art, grip); shields = {view: (art, grip)}."""
    import female_baked_write as FW
    fists = OLD.fists(bodies, idle_fists, idle_bodies)
    out = {}
    s_art, s_grip = sword
    for d, frames in bodies.items():
        seq = []
        for f, body in enumerate(frames):
            whole = wholes[d][f]
            (rx, ry), (lx, ly) = fists[d][f]
            # sword: the grip stays IN the body's right fist (+-8 px), the blade angle read on the whole frame; the body's own px are
            # excluded so the blade is matched on the drawn blade, not on the clothes (02/12: free fits pointed the blade up the chest)
            body_m = body[..., 3] > 128
            (cdx, cdy), _ = collar_track(idle_bodies[d], body)
            irx, iry = idle_fists[d][0]
            if np.hypot(rx - irx - cdx, ry - iry - cdy) > 30:  # the tracked fist drifted (far / hidden hand): idle fist carried by the body
                rx, ry = irx + cdx, iry + cdy
            ba = blade_angle(whole, (rx, ry))
            # angle kept near the idle sword angle (ChatGPT's design: +-9 deg swing): a reading > 25 deg off is a wrong blob (d7: the far
            # blade shows on both sides of the shield) -> idle angle; otherwise clamped to +-12 deg
            ia = SWORD_IDLE_ANGLE[d]
            if ba is not None and abs((ba[0] - ia + 180) % 360 - 180) <= 25:
                diff = (ba[0] - ia + 180) % 360 - 180
                x, y, ang, err = rx, ry, ia + max(-12.0, min(12.0, diff)), -1.0
            else:
                x, y, ang, err = rx, ry, float(ia), -2.0
            # order as idle (the game sword is longer than the drawn one, so an overlap test on the whole frame reads leg / shirt px)
            sb = SWORD_BEHIND_IDLE[d]
            # shield: the idle left fist carried by the body (collar track), idle angle / order (ChatGPT's design: the shield arm stays
            # steady, sway +-2-3 deg). 02/12: tracking the left fist frame to frame drifted 40-90 px where it is the far, hidden hand.
            ilx, ily = idle_fists[d][1]
            seq.append(((x, y, int(round(ang)), sb, round(err, 1)), (ilx + cdx, ily + cdy, 0, SHIELD_BEHIND_IDLE[d], 0.0)))
        out[d] = seq
    return out










