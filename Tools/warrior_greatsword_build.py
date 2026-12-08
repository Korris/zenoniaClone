"""Warrior greatsword test skin, phase 1 = DOWN direction only (08/12/2026, user: "chỉ làm đại đao thôi, ko dùng kiếm và khiên nữa").

Art: ChatGPT (Tan Pham) chat "Thiết kế đại đao Warrior" https://chatgpt.com/c/6b16eb10-98b0-83ec-be36-bce5d332c2fb,
sources Assets/ArtLibrary/classes/warrior/greatsword/src/ (gs-*.png, green #00FF00 key).
Bodies are HEADLESS weaponless edits of the approved V6.2 trickster-baked bodies (crop of the game cell sent x4, ChatGPT keeps the frame),
so the shared male-v62 heads, hairstyles and the collar layer keep working. The greatsword is a separate grip layer.

Commands:
  python Tools/warrior_greatsword_build.py install RES      write the test skin "greatsword" into RES (= <copy>/Assets/Resources)
  python Tools/warrior_greatsword_build.py proof RES OUT    every down frame composed as the game draws it + neck strip
"""
import copy, json, os, sys
sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/greatsword/src")
BASE_SKIN, SKIN = "trickster-baked", "greatsword"
CW, CH = 406, 510
CROP = (53, 235, 353, 510)  # body region of a cell sent to ChatGPT at x4 (1200 x 1100)


def key_green(rgb):
    """#00FF00 background -> alpha, green spill on the edge pulled back."""
    a = rgb.astype(np.int32)
    r, g, b = a[..., 0], a[..., 1], a[..., 2]
    green = (g - np.maximum(r, b))
    alpha = np.clip(255 - (green - 40) * 255 // 60, 0, 255)
    alpha = np.where(green > 100, 0, alpha)
    out = np.zeros(a.shape[:2] + (4,), np.uint8)
    g2 = np.where(green > 0, np.maximum(r, b) + np.maximum(0, (g - np.maximum(r, b)) // 4), g)
    out[..., 0], out[..., 1], out[..., 2], out[..., 3] = r, np.minimum(g, g2), b, alpha
    out[alpha < 30] = 0
    return out


def edit_to_cell(path, crop=CROP, dx=0, dy=0):
    """A ChatGPT edit of a CROP x4 picture (any size, same framing) -> RGBA game cell."""
    im = Image.open(path).convert("RGB")
    w, h = crop[2] - crop[0], crop[3] - crop[1]
    small = im.resize((w, h), Image.LANCZOS)
    rgba = key_green(np.array(small))
    cell = np.zeros((CH, CW, 4), np.uint8)
    x0, y0 = crop[0] + dx, crop[1] + dy
    cell[y0:y0 + h, x0:x0 + w] = rgba[:CH - y0, :CW - x0]
    return cell


def best_shift(cell, ref, rows, rng=6):
    """dx, dy that best lay `cell` on `ref` over rows (y0, y1) (unchanged part: shoes / legs), by alpha IoU."""
    best = (0, 0, -1)
    ra = ref[rows[0]:rows[1], :, 3] > 128
    for dy in range(-rng, rng + 1):
        for dx in range(-rng, rng + 1):
            ca = np.roll(np.roll(cell[..., 3] > 128, dy, 0), dx, 1)[rows[0]:rows[1]]
            iou = (ca & ra).sum() / max(1, (ca | ra).sum())
            if iou > best[2]:
                best = (dx, dy, iou)
    return best


def png(p):
    return np.array(Image.open(p).convert("RGBA"))


def save(a, p):
    os.makedirs(os.path.dirname(p), exist_ok=True)
    Image.fromarray(a).save(p)


def warp_y(cell, ya, da, yb, db):
    """Vertical linear remap: row ya moves by da, row yb by db (ChatGPT edits drift ~1-2 % in height)."""
    out = np.zeros_like(cell)
    k = ((yb + db) - (ya + da)) / float(yb - ya)
    for y in range(CH):
        src = ya + (y - (ya + da)) / k
        s = int(round(src))
        if 0 <= s < CH:
            out[y] = cell[s]
    return out


def fit_to_ref(cell, ref, top=(262, 300), bottom=(420, 500)):
    """Lay an edit on the approved body: collar band and shoe band each by best shift, linear between."""
    dxa, dya, _ = best_shift(cell, ref, top)
    dxb, dyb, _ = best_shift(cell, ref, bottom)
    dx = int(round((dxa + dxb) / 2))
    cell = np.roll(cell, dx, 1)
    cell = warp_y(cell, 280, dya, 470, dyb)
    return cell, (dx, dya, dyb)


WEAPON_LEN = 422  # px in the game cell = 110 % of H (hair top 113 -> sole 497 = 384 px), docs/reference/combat/basic-combo-design-chatgpt.txt


def weapon_art():
    """The greatsword standing alone (right half of gs-design-2), keyed, turned tip UP (game convention), scaled to WEAPON_LEN.
    Returns (rgba, gx, gy): grip = middle of the wrapped handle."""
    im = np.array(Image.open(os.path.join(SRC, "gs-design-2.png")).convert("RGB"))[:, 880:1300]
    a = key_green(im)
    ys, xs = np.where(a[..., 3] > 128)
    a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    h0 = a.shape[0]
    handle_mid = 170.0 / 883 * h0  # wrapped handle rows ~100-235 of 883 (pommel above, guard 240-330), measured on the cut
    a = a[::-1, ::-1]  # drawn tip down: turn 180 deg
    k = WEAPON_LEN / float(h0)
    im2 = Image.fromarray(a).resize((int(round(a.shape[1] * k)), WEAPON_LEN), Image.LANCZOS)
    gx = im2.width / 2.0
    gy = WEAPON_LEN - handle_mid * k
    return np.array(im2), gx, gy


def grid4(cells, crop=CROP, k=2):
    """4 cells (RGBA arrays) -> 2 x 2 picture of their CROP regions at xk on #00FF00 (what ChatGPT edits)."""
    w, h = crop[2] - crop[0], crop[3] - crop[1]
    g = Image.new("RGBA", (w * 2, h * 2), (0, 255, 0, 255))
    for i, c in enumerate(cells):
        g.alpha_composite(Image.fromarray(c[crop[1]:crop[3], crop[0]:crop[2]]), ((i % 2) * w, (i // 2) * h))
    return g.convert("RGB").resize((w * 2 * k, h * 2 * k), Image.NEAREST)


def grid4_cells(path, crop=CROP):
    """ChatGPT 2 x 2 edit (any size, same framing) -> 4 RGBA game cells."""
    im = Image.open(path).convert("RGB")
    w, h = crop[2] - crop[0], crop[3] - crop[1]
    small = np.array(im.resize((w * 2, h * 2), Image.LANCZOS))
    out = []
    for i in range(4):
        q = small[(i // 2) * h:(i // 2 + 1) * h, (i % 2) * w:(i % 2 + 1) * w]
        cell = np.zeros((CH, CW, 4), np.uint8)
        cell[crop[1]:crop[3], crop[0]:crop[2]] = key_green(q)
        out.append(cell)
    return out


ATK_CROP = (20, 100, 386, 510)  # attack keyframes: room for the blade arms above the shoulders (sent x1.5 as a 2 x 2 grid)


def skin_mask(cell):
    """Bare-skin pixels (fists / forearms): light warm peach."""
    r, g, b, a = [cell[..., i].astype(int) for i in range(4)]
    return (a > 200) & (r > 200) & (g > 150) & (g < 225) & (b > 110) & (b < 200) & (r - b > 40)


def fist_centres(cell, box):
    """Two fist centres (lower-left, upper-right) = skin blobs inside box (x0, y0, x1, y1), split at their median x."""
    x0, y0, x1, y1 = box
    m = skin_mask(cell)[y0:y1, x0:x1]
    ys, xs = np.nonzero(m)
    if len(xs) < 20:
        return None
    xs, ys = xs + x0, ys + y0
    mid = np.median(xs)
    L = (xs.mean() if (xs <= mid).sum() == 0 else xs[xs <= mid].mean(), ys[xs <= mid].mean())
    R = (xs[xs > mid].mean(), ys[xs > mid].mean()) if (xs > mid).sum() else L
    return L, R


def blue_line(cell):
    """Blade-direction marker (#0000FF) drawn by ChatGPT: (points, mask)."""
    r, g, b, a = [cell[..., i].astype(int) for i in range(4)]
    m = (a > 100) & (b > 140) & (r < 110) & (g < 110) & (b - np.maximum(r, g) > 70)
    return m


def hand_layer(cell, centres, radius=19):
    """Fist overlay over the handle: body pixels within `radius` of each fist centre (the game draws hand/ over the weapon)."""
    yy, xx = np.mgrid[0:CH, 0:CW]
    keep = np.zeros((CH, CW), bool)
    for cx, cy in centres:
        keep |= (xx - cx) ** 2 + (yy - cy) ** 2 <= radius * radius
    out = np.zeros_like(cell)
    out[keep] = cell[keep]
    return out


IDLE_WALK_ANGLE = 245.0  # down: blade down-left past the hip, tip above the sole line (docs/sprite-rules.md tư thế cầm 6)
FIST_BOX = (165, 330, 232, 388)
# attack keyframe -> 8 frames on WarriorSlashFeel's table (f0 crouch, f1 wind-up, f2 turn, f3 smear, f4 IMPACT, f5 overshoot, f6 settle, f7 guard)
# 6 frames a hit (08/12 scope: WarriorSlashFeel.FrameStartMs6 = f0 wind-up, f1 swing, f2 IMPACT at the blow, f3 overshoot, f4 settle, f5 guard)
KEY_OF_FRAME = [0, 1, 2, 2, 3, 3]
NF = len(KEY_OF_FRAME)
MIRROR_OF = {5: 3, 6: 2, 7: 1}  # left dirs = horizontal mirror of the right ones (user 08/12: two-handed grip, mirroring allowed)
MIRROR_KEY0 = {2}  # phase 1 down only (old gs-hit2-1)
END_ON_IDLE = {3, 4}  # the guard frame IS idle (ChatGPT review 08/12: Hit 3 ended with the blade on the wrong side)
ATTACK_SRC = {1: "gs-hit1-1.png", 2: "gs-hit2-1.png", 3: "gs-hit3-1.png", 4: "gs-hit4-1.png"}
BACK_DIRS = {3, 4, 5}  # the hands are in front of the body: blade drawn behind the body
WALK_SWAY = 4.0  # deg, down walk (phase 1 art has no marker): blade sways with the step


def base_paths(res):
    return (os.path.join(res, "Data/classes/warrior/test-skins", BASE_SKIN), os.path.join(res, "Sprites/classes/warrior/body", BASE_SKIN))


def base_rows(res, d):
    _, bs = base_paths(res)
    idle = png(os.path.join(bs, "idle.png"))[d * CH:(d + 1) * CH]
    walk = png(os.path.join(bs, "walk.png"))[d * CH:(d + 1) * CH]
    return idle, [walk[:, f * CW:(f + 1) * CW] for f in range(8)]


def sole_of(cell):
    m = blue_line(cell)
    rows = np.nonzero(((cell[..., 3] > 128) & ~m).any(1))[0]
    return int(rows.max())


def read_marker(c, default_angle, default_grip):
    """Blue blade marker -> (cleaned cell, (grip x, y), angle clockwise from up). Grip = skin (fists) near the marker's base end,
    or the base end itself when the fists are hidden (back views)."""
    from scipy.ndimage import binary_dilation, label
    m_all = blue_line(c)
    lab, n = label(binary_dilation(m_all, iterations=2))
    m = m_all
    if n > 1:  # a neighbour figure's long line can poke into this cell: keep the biggest stroke for the angle
        sizes = [(m_all & (lab == i)).sum() for i in range(1, n + 1)]
        m = m_all & (lab == 1 + int(np.argmax(sizes)))
    ys, xs = np.nonzero(m)
    sk = skin_mask(c)
    if len(xs) > 10:
        pts = np.stack([xs, ys], 1).astype(float)
        u, s, vt = np.linalg.svd(pts - pts.mean(0))
        dv = vt[0]
        t = (pts - pts.mean(0)) @ dv
        ends = [pts.mean(0) + dv * t.min(), pts.mean(0) + dv * t.max()]
        sy, sx = np.nonzero(sk)
        by, bx = np.nonzero((c[..., 3] > 128) & ~m)
        # base end = the end buried in the body (fists / arms around it), the tip end sticks out into the background
        mass = lambda e: (((bx - e[0]) ** 2 + (by - e[1]) ** 2) < 30 * 30).sum()
        base_end, tip_end = (ends[0], ends[1]) if mass(ends[0]) >= mass(ends[1]) else (ends[1], ends[0])
        v = tip_end - base_end
        ang = (np.degrees(np.arctan2(v[0], -v[1])) + 360) % 360
        sel = (sx - base_end[0]) ** 2 + (sy - base_end[1]) ** 2 < 26 * 26
        g = (sx[sel].mean(), sy[sel].mean()) if sel.sum() > 5 else (base_end[0], base_end[1])
    else:
        ang, g = default_angle, default_grip
    m = m_all
    nearm = binary_dilation(m, iterations=4)
    # stray specks (marker fringe, neighbour bits): drop blobs < 60 px detached from the figure (review 08/12 P1)
    lab2, n2 = label((c[..., 3] > 60) & ~(m | (nearm & ((c[..., 2].astype(int) > c[..., 0].astype(int) - 10) | (c[..., 1].astype(int) > c[..., 0].astype(int) + 10)))))
    if n2 > 1:
        sizes = np.bincount(lab2.ravel())
        small = np.isin(lab2, np.nonzero(sizes < 60)[0]) & (lab2 > 0)
        c = c.copy(); c[small] = 0
    r_, g_, b_ = [c[..., i].astype(int) for i in range(3)]
    cold = (b_ > r_ - 10) | (g_ > r_ + 10)
    c = c.copy()
    c[m | (nearm & cold)] = 0
    return c, (float(g[0]), float(g[1])), float(ang)



def coarse_align(cell, ref, rng=60, step=3, rng_y=16):
    """Translation that lays the whole body on the approved one (alpha IoU over the legs, rows 390-500), coarse then +-1 px."""
    best = (0, 0, -1)
    ra = ref[390:500, :, 3] > 128
    ca0 = cell[..., 3] > 128
    def iou(dx, dy):
        ca = np.roll(np.roll(ca0, dy, 0), dx, 1)[390:500]
        return (ca & ra).sum() / max(1, (ca | ra).sum())
    for dy in range(-rng_y, rng_y + 1, step):
        for dx in range(-rng, rng + 1, step):
            v = iou(dx, dy)
            if v > best[2]:
                best = (dx, dy, v)
    bx, by = best[0], best[1]
    for dy in (by - 1, by, by + 1):
        for dx in (bx - 1, bx, bx + 1):
            v = iou(dx, dy)
            if v > best[2]:
                best = (dx, dy, v)
    return np.roll(np.roll(cell, best[1], 0), best[0], 1), (best[0], best[1])


def norm_height(cell, ref):
    """Uniform scale about the sole so the figure (neck top -> sole, marker excluded) is as tall as the approved body (ChatGPT sometimes
    redraws a whole grid ~20 % smaller; a uniform scale is placement, the proportions are measured after)."""
    def span(c):
        from scipy.ndimage import label
        m = (c[..., 3] > 128) & ~blue_line(c)
        lab, n = label(m)
        if n > 1:  # the figure = biggest blob (stray marker fringe / neighbour bits dropped)
            sizes = np.bincount(lab.ravel())[1:]
            m = lab == 1 + int(np.argmax(sizes))
        rows = np.nonzero(m.sum(1) > 4)[0]
        return rows.min(), rows.max()
    t0, s0 = span(cell)
    t1, s1 = span(ref)
    k = (s1 - t1) / float(max(1, s0 - t0))
    if abs(k - 1) < 0.02:
        return cell
    xs = np.nonzero(((cell[..., 3] > 128)).any(0))[0]
    return scale_about(cell, k, float(xs.mean()), float(s0))

def dir_src(d, part):
    return os.path.join(SRC, "d%d" % d, part + ".png")


def idle_walk_frames(res, d):
    """[(cell, (gx, gy), angle)] for idle (1) and walk (8) of direction d, fitted on the approved body (collar + shoe bands)."""
    import warrior_greatsword_dirs as G
    idle_ref, walk_ref = base_rows(res, d)
    if d == 0:
        idle, _ = fit_to_ref(edit_to_cell(os.path.join(SRC, "gs-idle-hl-1.png")), idle_ref)
        walk = grid4_cells(os.path.join(SRC, "gs-walk-a-1.png")) + grid4_cells(os.path.join(SRC, "gs-walk-b-2.png"))
        walk = [fit_to_ref(c, walk_ref[f])[0] for f, c in enumerate(walk)]
        out = []
        for i, cell in enumerate([idle] + walk):
            fc = fist_centres(cell, FIST_BOX) or ((190.0, 354.0), (212.0, 348.0))
            g = ((fc[0][0] + fc[1][0]) / 2, (fc[0][1] + fc[1][1]) / 2)
            ang = IDLE_WALK_ANGLE
            if i > 0:  # P0 08/12: blade no longer static while walking: sway with the step, grip already follows the fists
                ang += WALK_SWAY * np.sin(2 * np.pi * (i - 1) / 8.0)
            out.append((cell, g, ang))
        return out[:1], out[1:]
    p_idle, p_walk = dir_src(d, "idle"), dir_src(d, "walk")
    if not (os.path.exists(p_idle) and os.path.exists(p_walk)):
        return None
    res_ = []
    for kind, path, refs in (("idle", p_idle, [idle_ref]), ("walk", p_walk, walk_ref)):
        frames = []
        for f, c in enumerate(G.read_grid(path, kind)):
            ref = refs[f]
            c, g, ang = read_marker(c, 180.0, (203.0, 350.0))
            if kind == "walk":
                c = norm_height(c, ref)
            c, (cdx, cdy) = coarse_align(c, ref) if kind == "walk" else (c, (0, 0))  # ChatGPT sometimes moves a whole row of the grid by ~10-20 px (placement, not size)
            g = (g[0] + cdx, g[1] + cdy)
            c2, (dx, dya, dyb) = fit_to_ref(c, ref)
            # the grip moves with the fit (dx; dy interpolated at its row)
            t = (g[1] - 280) / 190.0
            g = (g[0] + dx, g[1] + dya + (dyb - dya) * t)
            frames.append((c2, g, ang))
        res_.append(frames)
    return res_[0], res_[1]


def attack_keys(res, d, n, head=None):
    """Hit n of direction d: 4 (cell, (gx, gy), angle) keys standing on the idle sole line, or None."""
    import warrior_greatsword_dirs as G
    idle_ref, _ = base_rows(res, d)
    sole = sole_of(idle_ref)
    part = "atk12" if n in (1, 2) else "atk34"
    p = dir_src(d, part)
    if os.path.exists(p):
        cells = G.read_grid(p, "atk")
        cells = cells[:4] if n in (1, 3) else cells[4:]
    elif d == 0 and os.path.exists(os.path.join(SRC, ATTACK_SRC[n])):
        cells = grid4_cells(os.path.join(SRC, ATTACK_SRC[n]), ATK_CROP)
    else:
        return None
    cells = [np.roll(c, int(sole - sole_of(c)), 0) for c in cells]
    # size: ChatGPT redraws the attack bodies 5-8 % bigger / smaller than idle (the head layer is fixed, so the head would look
    # small / big). The K4 guard stands like idle: scale every key about the sole so K4's collar sits GUARD_DROP px under idle's.
    if head is not None:
        _, dy, _ = neck_shift(cells[3], idle_ref, neck_box(head))
        h_idle = sole - head["y"]
        k = (h_idle - GUARD_DROP) / max(1.0, h_idle - dy)
        if abs(k - 1) > 0.015:
            cells = [scale_about(c, k, CW / 2.0, sole) for c in cells]
    return [read_marker(c, IDLE_WALK_ANGLE, (200.0, 350.0)) for c in cells]


GUARD_DROP = 4  # px the guard stance (wider feet) sits lower than idle


def scale_about(cell, k, cx, cy):
    im = Image.fromarray(cell)
    w, h = int(round(CW * k)), int(round(CH * k))
    big = im.resize((w, h), Image.LANCZOS)
    out = Image.new("RGBA", (CW, CH))
    out.paste(big, (int(round(cx - cx * k)), int(round(cy - cy * k))))
    return np.array(out)


def neck_stub(cell):
    """(centre x, top y) of the bare neck stub = topmost skin rows of the headless body."""
    sk = skin_mask(cell)
    rows = np.nonzero(sk[200:330].any(1))[0]
    if not len(rows):
        return None
    top = 200 + rows.min()
    xs = np.nonzero(sk[top:top + 6].any(0))[0]
    return float(xs.mean()), float(top)



def neck_flat_top(cell, near_x, y_range=(170, 330)):
    """Bare neck stub of a headless body = the skin blob with a FLAT cut top (constant width over its first rows, 16-52 px wide);
    fists / forearms have rounded tops. Returns (centre x, top y) of the candidate nearest near_x, or None."""
    from scipy.ndimage import label
    sk = skin_mask(cell)
    sk[:y_range[0]] = False
    sk[y_range[1]:] = False
    lab, n = label(sk)
    best = None
    for i in range(1, n + 1):
        ys, xs = np.nonzero(lab == i)
        if len(xs) < 60:
            continue
        t = ys.min()
        w = [np.ptp(xs[ys == t + k]) + 1 if (ys == t + k).any() else 0 for k in (1, 3, 6)]
        if not (16 <= w[1] <= 52) or w[0] < 0.75 * w[2]:
            continue
        cx = xs[ys <= t + 4].mean()
        cand = (abs(cx - near_x), float(cx), float(t))
        if best is None or cand < best:
            best = cand
    return None if best is None else (best[1], best[2])

def neck_box(head):
    """Neck stub + collar template box around a direction's idle head anchor (down: (178, 252, 234, 292))."""
    x, y = int(round(head["x"])), int(round(head["y"]))
    return (x - 28, y - 14, x + 28, y + 26)


def neck_shift(cell, idle, box):
    """(dx, dy) that lays the idle neck / collar template on this frame: least colour difference over the template's opaque pixels."""
    x0, y0, x1, y1 = box
    t = idle[y0:y1, x0:x1].astype(np.float32)
    ta = t[..., 3] > 128
    best = (1e18, 0, 0)
    for dy in range(-20, 36):
        for dx in range(-36, 37):  # wider searches latched onto the hood / sleeves (head 70 px off, 08/12)
            if y0 + dy < 0 or x0 + dx < 0 or x1 + dx > CW:
                continue
            w = cell[y0 + dy:y1 + dy, x0 + dx:x1 + dx].astype(np.float32)
            diff = np.abs(w[..., :3] - t[..., :3]).sum(-1)
            diff = np.where(w[..., 3] > 128, diff, 300.0)
            # robust: share of template pixels that match (a raised arm hiding part of the collar only lowers the count)
            e = -float((diff[ta] < 70).mean()) + 0.0005 * (abs(dx) + abs(dy))
            if e < best[0]:
                best = (e, dx, dy)
    return float(best[1]), float(best[2]), best[0]


def collar_for(cell, base_collar, shift):
    """Collar overlay of a new frame: the frame's own non-skin pixels inside the approved idle collar shape moved by `shift` (+2 px)."""
    from scipy.ndimage import binary_dilation
    dx, dy = int(round(shift[0])), int(round(shift[1]))
    m = np.roll(np.roll(base_collar[..., 3] > 0, dy, 0), dx, 1)
    m = binary_dilation(m, iterations=2) & (cell[..., 3] > 0) & ~skin_mask(cell)
    out = np.zeros_like(cell)
    out[m] = cell[m]
    return out


def blade_hits_head(x, y, ang, head, length=330):
    """Does the blade (grip x, y, angle) cross the head disc (centre ~70 px above the neck anchor, radius 70)?"""
    hx, hy = head[0], head[1] - 70
    a = np.radians(ang)
    dx, dy = np.sin(a), -np.cos(a)
    t = np.clip((hx - x) * dx + (hy - y) * dy, 0, length)
    return np.hypot(x + dx * t - hx, y + dy * t - hy) < 70


def fists_over_head(cell, head):
    """Fist / glove pixels inside the head disc: they must stay above the hair (moved into the collar layer, drawn over the head)."""
    yy, xx = np.mgrid[0:CH, 0:CW]
    disc = (xx - head[0]) ** 2 + (yy - (head[1] - 72)) ** 2 < 66 * 66
    r, g, b, a = [cell[..., i].astype(int) for i in range(4)]
    glove = (a > 128) & (r < 90) & (g < 80) & (b < 80)
    m = disc & (skin_mask(cell) | glove) & (yy < head[1] - 34)  # not the chin / neck-cut zone (its outline read as glove)
    out = np.zeros_like(cell)
    out[m] = cell[m]
    return out




def clear_neck_top(cell, hd, half=24, below=4, above=34, light=False):
    """Neck-strip check 08/12: the headless body's own neck stub top (skin + its dark cut outline) peeked out beside the chin as thin black
    lines when the head anchor moved. Clear skin / outline pixels above the head cut row around the neck (the head layer draws the neck)."""
    out = cell.copy()
    x0, x1 = int(hd[0] - half), int(hd[0] + half)
    y1 = int(hd[1] + below)
    reg = out[max(0, y1 - above - below):y1, max(0, x0):x1]
    r, g, b = [reg[..., i].astype(int) for i in range(3)]
    lum = (r * 3 + g * 6 + b) // 10
    m = (reg[..., 3] > 0) & ((lum < 70) | skin_mask(reg) | (light & (reg[..., 3] < 200)))
    if light:  # collar layer over the chin: nothing of the body belongs above the cut row there
        m = reg[..., 3] > 0
    reg[m] = 0
    return out

def mirror_left(osd, heads, grips, new_dirs):
    """Left dirs 5 / 6 / 7 = horizontal mirror of 3 / 2 / 1 (body, fist overlay, collar, head anchor, greatsword grip) when the right dir
    is new art. The shared heads keep their own left-facing art: the anchor is the mirrored body's neck point."""
    names = ["idle", "walk", "attack1", "attack2", "attack3", "attack4"]
    for dst, src in MIRROR_OF.items():
        if src not in new_dirs:
            continue
        for name in names:
            for sub in ("", "hand", "collar"):
                p = os.path.join(osd, sub, name + ".png")
                a = png(p)
                if a.shape[0] < 8 * CH:
                    continue
                for f in range(a.shape[1] // CW):
                    a[dst * CH:(dst + 1) * CH, f * CW:(f + 1) * CW] = a[src * CH:(src + 1) * CH, f * CW:(f + 1) * CW][:, ::-1]
                save(a, p)
        heads[:] = [h for h in heads if not (h["dir"] == dst and h["anim"] in names)]
        heads += [dict(h, dir=dst, x=round(CW - h["x"], 1)) for h in list(heads) if h["dir"] == src and h["anim"] in names]
        grips[:] = [g for g in grips if not (g["dir"] == dst and g.get("anim") in names)]
        grips += [dict(g, dir=dst, x=round(CW - g["x"], 1), angle=round((360 - g["angle"]) % 360, 1), flip=not g.get("flip", False))
                  for g in list(grips) if g["dir"] == src and g.get("anim") in names]
        new_dirs.append(dst)

def install(res):
    import shutil
    bd, bs = base_paths(res)
    od = os.path.join(res, "Data/classes/warrior/test-skins", SKIN)
    osd = os.path.join(res, "Sprites/classes/warrior/body", SKIN)
    wd = os.path.join(res, "Sprites/classes/warrior/weapons", SKIN)
    for dd in (od, osd, wd, os.path.join(osd, "hand"), os.path.join(osd, "collar")):
        os.makedirs(dd, exist_ok=True)
    body = json.load(open(os.path.join(bd, "body.json"), encoding="utf-8"))
    cls = json.load(open(os.path.join(bd, "class.json"), encoding="utf-8"))
    sheets_rel = "Sprites/classes/warrior/body/%s/" % SKIN
    art, gx, gy = weapon_art()
    save(art, os.path.join(wd, "greatsword-t0.png"))
    wrel = "Sprites/classes/warrior/weapons/%s/greatsword-t0" % SKIN

    def sheet(name, sub=""):
        return png(os.path.join(bs, sub, name + ".png"))

    def put(a, d, f, cell):
        a[d * CH:(d + 1) * CH, f * CW:(f + 1) * CW] = cell

    def head_of(anim, d, f=0):
        return next(h for h in body["head"] if h["anim"] == anim and h["dir"] == d and h["f"] == f)

    grips, heads, report = [], [], {}
    new_dirs = []
    # --- idle + walk: new art where it exists, else the old sword body (fallback) with its old sword grip
    sheets = {n: (sheet(n), sheet(n, "hand"), sheet(n, "collar")) for n in ("idle", "walk")}
    for d in range(8):
        iw = None if d in MIRROR_OF else idle_walk_frames(res, d)
        if iw is None:
            for h in body["head"]:
                if h["anim"] in ("idle", "walk") and h["dir"] == d:
                    heads.append(dict(h))
            grips += [dict(g) for g in cls["grips"] if g["part"] == "weapon" and g["dir"] == d and g.get("anim") in ("idle", "walk")]
            continue
        new_dirs.append(d)
        for name, frames in (("idle", iw[0]), ("walk", iw[1])):
            b, h_, c_ = sheets[name]
            for f, (cell, g, ang) in enumerate(frames):
                put(b, d, f, cell)
                behind = d in BACK_DIRS
                put(h_, d, f, np.zeros_like(cell) if behind else hand_layer(cell, [g], 21))
                # collar: the approved collar of that frame (the edits keep the collar / neck); heads: the approved anchors
                heads.append(dict(head_of(name, d, f)))
                grips.append({"part": "weapon", "anim": name, "dir": d, "f": f, "x": round(g[0], 1), "y": round(g[1], 1),
                              "angle": round(ang % 360, 1), "behind": behind, "flip": False, "view": 0})
    for name, (b, h_, c_) in sheets.items():
        save(b, os.path.join(osd, name + ".png")); save(h_, os.path.join(osd, "hand", name + ".png")); save(c_, os.path.join(osd, "collar", name + ".png"))
    for extra in ("ride.png", "collar/ride.png"):
        if os.path.exists(os.path.join(bs, extra)):
            shutil.copyfile(os.path.join(bs, extra), os.path.join(osd, extra))
    # --- attack1-4
    battack, bhand, bcollar = sheet("attack"), sheet("attack", "hand"), sheet("attack", "collar")
    anims = [a for a in body["anims"] if a["name"] != "attack"] + [{"name": "attack", "frames": 8}]
    for n in (1, 2, 3, 4):
        name = "attack%d" % n
        b, h_, c_ = battack.copy(), bhand.copy(), bcollar.copy()
        anims.append({"name": name, "frames": NF})
        for d in range(8):
            keys = None if d in MIRROR_OF else attack_keys(res, d, n, head_of("idle", d))
            if keys is None:  # old single sword attack of that direction (fallback)
                heads += [dict(h, anim=name) for h in body["head"] if h["anim"] == "attack" and h["dir"] == d]
                grips += [dict(g, anim=name) for g in cls["grips"] if g["part"] == "weapon" and g["dir"] == d and g.get("anim") == "attack"]
                continue
            idle_ref, _ = base_rows(res, d)
            idle_new = idle_walk_frames(res, d)
            idle_cell = idle_new[0][0] if idle_new else None
            ih = head_of("idle", d)
            box = neck_box(ih)
            base_collar_idle = png(os.path.join(bs, "collar/idle.png"))[d * CH:(d + 1) * CH]
            kinfo = []
            for cell, g, ang in keys:
                sx, sy, err = neck_shift(cell, idle_ref, box)
                kinfo.append((cell, (g[0], g[1], ang), (sx, sy)))
            if d == 0 and n in MIRROR_KEY0 and not os.path.exists(dir_src(0, "atk12")):
                c0, (x0_, y0_, a0), _ = kinfo[0]
                c0 = c0[:, ::-1].copy()
                kinfo[0] = (c0, (CW - x0_, y0_, (360 - a0) % 360), neck_shift(c0, idle_ref, box)[:2])
            frames = [kinfo[KEY_OF_FRAME[f]] for f in range(NF)]
            if n in END_ON_IDLE and idle_new:
                c, g, a = idle_new[0][0]
                frames[NF - 1] = (c, (g[0], g[1], a), (0.0, 0.0))
            # in-between: blade + grip eased 40 % toward the next key, unless that sweeps the blade through the head (P0 08/12)
            for f in (3,):  # overshoot = impact body, blade eased toward the settle key
                c, (x, y, a), sh = frames[f]
                nx, ny, na = frames[f + 1][1]
                da = ((na - a + 540) % 360) - 180
                hd = (ih["x"] + sh[0], ih["y"] + sh[1])
                a2 = (a + 0.4 * da) % 360
                if abs(da) <= 100 and not (blade_hits_head(x, y, a2, hd) and not blade_hits_head(x, y, a, hd)):
                    frames[f] = (c, (x, y, a2), sh)
            behind = d in BACK_DIRS
            for f in range(NF):
                cell, (x, y, ang), shift = frames[f]
                hd = (ih["x"] + shift[0], ih["y"] + shift[1])
                raw, cell = cell, clear_neck_top(cell, hd)
                put(b, d, f, cell)
                put(h_, d, f, np.zeros_like(cell) if behind else hand_layer(cell, [(x, y)], 24))
                col = clear_neck_top(collar_for(cell, base_collar_idle, shift), hd, below=0, light=True)
                over = fists_over_head(raw, hd)  # P0 08/12: raised fists stay over the hair
                col[over[..., 3] > 0] = over[over[..., 3] > 0]
                put(c_, d, f, col)
                grips.append({"part": "weapon", "anim": name, "dir": d, "f": f, "x": round(x, 1), "y": round(y, 1), "angle": round(ang % 360, 1),
                              "behind": behind, "flip": False, "view": 0})
                heads.append({"anim": name, "dir": d, "f": f, "x": round(hd[0], 1), "y": round(hd[1], 1), "w": 1, "angle": 0})
            report["%s d%d" % (name, d)] = [(round(i[1][0]), round(i[1][1]), round(i[1][2]), tuple(round(v, 1) for v in i[2])) for i in kinfo]
        save(b, os.path.join(osd, name + ".png")); save(h_, os.path.join(osd, "hand", name + ".png")); save(c_, os.path.join(osd, "collar", name + ".png"))
    for sub in ("", "hand", "collar"):
        shutil.copyfile(os.path.join(bs, sub, "attack.png"), os.path.join(osd, sub, "attack.png"))
    for h in body["head"]:
        if h["anim"] in ("attack", "ride"):
            heads.append(dict(h))
    grips += [dict(g) for g in cls["grips"] if g["part"] == "weapon" and g.get("anim") in ("attack", "ride")]
    mirror_left(osd, heads, grips, new_dirs)
    body2 = dict(body, sheets=sheets_rel, anims=anims, head=heads,
                 note="Warrior GREATSWORD test skin (08/12/2026, Tools/warrior_greatsword_build.py): new directions %s (idle, walk, attack1-4, "
                      "headless + shared male-v62 heads); other directions = trickster-baked sword bodies." % new_dirs)
    cls2 = dict(cls, body="Data/classes/warrior/test-skins/%s/body" % SKIN,
                weapons=[{"part": "weapon", "sheet": wrel, "gx": round(gx, 1), "gy": round(gy, 1), "overHand": False, "view": 0, "item": 0}],
                grips=grips, note="Warrior greatsword test skin (dev-start warriorTestSkin \"greatsword\"); no shield.")
    json.dump(body2, open(os.path.join(od, "body.json"), "w", encoding="utf-8"), indent=1)
    json.dump(cls2, open(os.path.join(od, "class.json"), "w", encoding="utf-8"), indent=1)
    print("installed", od, "new dirs", new_dirs)
    for k, v in report.items():
        print(k, v)


def proof(res, out, d=0):
    """Down frames as the game draws them (padded so the blade is whole) + a neck strip (chin / nape / collar x3, idle first)."""
    import warrior_greatsword_compose as C
    bj = json.load(open(os.path.join(res, "Data/classes/warrior/test-skins", SKIN, "body.json"), encoding="utf-8"))
    rows = [(a["name"], a["frames"]) for a in bj["anims"] if a["name"] in ("idle", "walk", "attack1", "attack2", "attack3", "attack4")]
    P, cw, chh = 230, CW + 460, 560
    sheet = Image.new("RGBA", (cw * 8, chh * len(rows)), (214, 196, 160, 255))
    neck = Image.new("RGBA", (120 * 3 * 9, 90 * 3 * len(rows)), (214, 196, 160, 255))
    idle = C.compose(res, SKIN, "idle", d, 0, pad=P)
    for i, (a, n) in enumerate(rows):
        for f in range(n):
            im = C.compose(res, SKIN, a, d, f, pad=P)
            sheet.alpha_composite(im.crop((0, P + 20, cw, P + 20 + chh)), (f * cw, i * chh))
            h = next(x for x in bj["head"] if x["anim"] == a and x["dir"] == d and x["f"] == f)
            box = lambda img, hh: img.crop((int(hh["x"]) - 60 + P, int(hh["y"]) - 40 + P, int(hh["x"]) + 60 + P, int(hh["y"]) + 50 + P)).resize((360, 270), Image.NEAREST)
            if f == 0:
                ih = next(x for x in bj["head"] if x["anim"] == "idle" and x["dir"] == d)
                neck.alpha_composite(box(idle, ih), (0, i * 270))
            neck.alpha_composite(box(im, h), ((f + 1) * 360, i * 270))
    sheet.convert("RGB").resize((sheet.width // 2, sheet.height // 2), Image.LANCZOS).save(out)
    neck.convert("RGB").save(out.replace(".png", "-neck.png"))
    print(out)


if __name__ == "__main__":
    if sys.argv[1] == "install":
        install(sys.argv[2])
    elif sys.argv[1] == "proof":
        proof(sys.argv[2], sys.argv[3], int(sys.argv[4]) if len(sys.argv) > 4 else 0)
