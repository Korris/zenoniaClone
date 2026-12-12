"""Fit step of the Warrior "hybrid-test" skin (Soft Fantasy Hybrid V1.0, 12/12/2026; CLI: Tools/build-warrior-hybrid-test-skin.py).

Source (Assets/ArtLibrary/classes/warrior/hybrid-test/src/, ChatGPT on flat #00FF00):
  idle-down.png / idle-down-noweapon.png   1024x1536, one figure, with / without the sword (same framing, redrawn)
  walk-down.png / walk-down-noweapon.png   1536x1024, 6 walk frames in a row, with / without the sword
Known defects fixed here (Sổ lỗi 12/12, do not ask ChatGPT to redraw):
  - the walk figure drifts left inside its 256 px slot (head 152 -> 124 px) and F6's sword tip crosses into F5's slot:
    frames are split by CONNECTED FIGURE (not by slot) and every frame is re-centred on its head, sole on the foot line;
  - walk F6 no-weapon is offset vs the with-sword F6: the with-sword frame is REGISTERED onto the no-weapon one (scale + shift on head +
    torso) before the sword is cut, so the sword lands in the fists of the body actually drawn;
  - the with-sword walk still has the #0040FF leg-marker shoe: the body is ALWAYS the no-weapon drawing (its own shoes); marker-blue
    pixels are also dropped from the sword layer.
Body = no-weapon drawing, head painted in; sword = with-sword minus no-weapon (largest piece where the body is empty + clear differences
next to it), drawn in FRONT of the body at angle 0 so it reproduces the with-sword picture (like greatsword-palette-test).
Scale: chin -> sole = B 240 px (V6.2) on the idle; walk frames scaled so their median hair-top -> sole height equals the idle's.
"""
import importlib.util, json, os
import numpy as np
from PIL import Image
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("palette_test", os.path.join(HERE, "build-warrior-palette-test-skin.py"))
PT = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(PT)  # keyed / despill / register / warp of the palette-test skin tool

REPO = os.path.dirname(HERE)
SRC = os.path.join(REPO, "Assets/ArtLibrary/classes/warrior/hybrid-test")
CW, CH, FEET, CX = 406, 510, 498, 203.0
B_PX = 240.0          # V6.2 chin -> sole in the game cell
IDLE_CHIN_SRC = 597   # chin outline row of idle-down-noweapon.png, read by eye on a 3x crop with a row ruler (skin detector unreliable)
WALK_FRAMES = 6


def keyed(name):
    return PT.keyed(os.path.join(SRC, "src", name))  # absolute path: os.path.join in PT.keyed keeps it


def marker_blue(rgba):
    """The #0040FF leg-marker colour ChatGPT left on the with-sword walk (blade blues are lighter / greener)."""
    r, g, b = [rgba[..., i].astype(int) for i in range(3)]
    return (rgba[..., 3] > 0) & (b > 190) & (r < 60) & (g < 110)


def figures(rgba, n):
    """Split a strip into its n figures by connected pieces: the n biggest pieces sorted left -> right, every smaller piece joins the
    figure whose bounding box is nearest (sword tips cross the 256 px slots)."""
    op = rgba[..., 3] > 0
    lab, m = ndimage.label(op, structure=np.ones((3, 3)))
    sizes = ndimage.sum(op, lab, range(1, m + 1))
    big = sorted(np.argsort(sizes)[::-1][:n] + 1, key=lambda i: ndimage.center_of_mass(op, lab, i)[1])
    boxes = ndimage.find_objects(lab)
    owner = {b: k for k, b in enumerate(big)}
    for i in range(1, m + 1):
        if i in owner:
            continue
        sy, sx = boxes[i - 1]
        cy, cx = (sy.start + sy.stop) / 2.0, (sx.start + sx.stop) / 2.0
        dist = []
        for b in big:
            by, bx = boxes[b - 1]
            dist.append(max(0, bx.start - cx, cx - bx.stop) + max(0, by.start - cy, cy - by.stop))
        owner[i] = int(np.argmin(dist))
    out = []
    for k in range(n):
        ids = [i for i, o in owner.items() if o == k]
        f = rgba.copy()
        f[~np.isin(lab, ids)] = 0
        out.append(f)
    return out


def head_cx(rgba, frac=0.30):
    """Mean x of the opaque pixels in the top `frac` of the figure (hair + face): the steadiest centre of a walking figure."""
    op = rgba[..., 3] > 128
    ys = np.nonzero(op.any(1))[0]
    band = op[ys[0]:ys[0] + int(frac * (ys[-1] - ys[0]))]
    return float(np.nonzero(band)[1].mean())


def top_sole(rgba):
    ys = np.nonzero((rgba[..., 3] > 128).any(1))[0]
    return int(ys[0]), int(ys[-1])


def window(rgba, cx, half=230):
    """Columns cx-half .. cx+half of a full-height strip (zero padded), and the left column used."""
    x0 = int(round(cx)) - half
    out = np.zeros((rgba.shape[0], 2 * half, 4), np.uint8)
    a, b = max(0, x0), min(rgba.shape[1], x0 + 2 * half)
    out[:, a - x0:b - x0] = rgba[:, a:b]
    return out


def shoe_fix(A, B):
    """With-sword walk frame (registered onto B): the marker-blue shoe area (closed, filled, grown 5 px so its outline goes too) is
    replaced by the no-weapon drawing's pixels. Returns (fixed A, marker core px found)."""
    r, g, b = [A[..., i].astype(int) for i in range(3)]
    core = (A[..., 3] > 0) & (b > 200) & (r < 50) & (g < 70)  # #0040FF and its shades; design blues (soles, blade) have more R / G
    t, s = top_sole(B)
    core[:t + int(0.6 * (s - t))] = False  # legs only
    lab, n = ndimage.label(core, structure=np.ones((3, 3)))
    if n == 0:
        return A, 0
    sizes = ndimage.sum(core, lab, range(1, n + 1))
    blob = np.isin(lab, [i + 1 for i in range(n) if sizes[i] >= 30])
    region = ndimage.binary_dilation(ndimage.binary_fill_holes(ndimage.binary_closing(blob, iterations=4)), iterations=5)
    # anti-aliased marker rim just outside it (blue mixed with the outline / key): also from B
    bluish = (A[..., 3] > 0) & (b > 110) & (b > r + 70) & (b > g + 45)
    region |= ndimage.binary_dilation(region, iterations=6) & bluish
    out = A.copy()
    out[region] = B[region]
    return out, int(blob.sum())


def sword_of(A, B):
    """Sword piece of A (with sword, registered onto B): the largest piece where the no-weapon B is empty (blade + guard). The hilt in
    the fists stays in the body (A), so the sword layer + the body minus it reproduce A exactly, also outside the cell."""
    only = (A[..., 3] > 0) & ~(B[..., 3] > 128)  # walk: run after shoe_fix (no marker shoe left to pick up)
    lab, n = ndimage.label(only, structure=np.ones((3, 3)))
    only = lab == int(np.argmax(ndimage.sum(only, lab, range(1, n + 1)))) + 1
    only = ndimage.binary_fill_holes(only)
    s = A.copy()
    s[~only] = 0
    return s


def split_body(A, B):
    """(body, sword): body = A minus the sword piece (no pixel drawn twice), measured like B (head, sole)."""
    sword = sword_of(A, B)
    body = A.copy()
    body[sword[..., 3] > 0] = 0
    return body, sword


def place(body, sword, k):
    """Scale both by k (LANCZOS + despill), head centre -> x CX, sole -> FEET. Returns (cell RGBA, sword art RGBA, art top-left in cell)."""
    W, H = int(round(body.shape[1] * k)), int(round(body.shape[0] * k))
    sc = lambda a: PT.despill(np.array(Image.fromarray(a).resize((W, H), Image.LANCZOS)))
    Bs, Ss = sc(body), sc(sword)
    _, sole = top_sole(Bs)
    dx, dy = int(round(CX - head_cx(Bs))), FEET - sole
    pad = 400
    big = Image.new("RGBA", (CW + 2 * pad, CH + 2 * pad))
    big.alpha_composite(Image.fromarray(Bs), (dx + pad, dy + pad))
    cell = big.crop((pad, pad, pad + CW, pad + CH))
    ys, xs = np.nonzero(Ss[..., 3] > 0)
    art = Ss[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    return cell, Image.fromarray(art), (dx + int(xs.min()), dy + int(ys.min()))


def fit():
    out = os.path.join(SRC, "fitted"); os.makedirs(out, exist_ok=True)
    meta = {"idle": None, "walk": []}
    # idle
    B, _ = keyed("idle-down-noweapon.png")
    A, _ = keyed("idle-down.png")
    t, s = top_sole(B)
    k = B_PX / (s - IDLE_CHIN_SRC)
    Aa = PT.register(B, A)  # with-sword picture onto the no-weapon one
    cell, art, org = place(*split_body(Aa, B), k)
    cell.save(os.path.join(out, "idle-body.png")); art.save(os.path.join(out, "idle-sword.png"))
    meta["idle"] = dict(k=k, src_top=t, src_sole=s, art_xy=org, art_wh=art.size)
    h_idle = (s - t) * k
    print("idle: src top %d chin %d sole %d -> k %.4f, figure %.1f px, sword art %s at %s" % (t, IDLE_CHIN_SRC, s, k, h_idle, art.size, org))
    # walk
    Bw, _ = keyed("walk-down-noweapon.png")
    Aw, _ = keyed("walk-down.png")
    fb, fa = figures(Bw, WALK_FRAMES), figures(Aw, WALK_FRAMES)
    print("marker-blue px in no-weapon walk:", [int(marker_blue(f).sum()) for f in fb], "| with-sword walk:", [int(marker_blue(f).sum()) for f in fa])
    hs = [np.subtract(*top_sole(f)[::-1]) for f in fb]
    kw = h_idle / float(np.median(hs))
    print("walk heights", hs, "-> k %.4f" % kw)
    for i in range(WALK_FRAMES):
        cx = head_cx(fb[i])
        Bc, Ac = window(fb[i], cx), window(fa[i], cx)
        print("F%d head x: no-weapon %.1f, with-sword %.1f" % (i + 1, cx, head_cx(fa[i])))
        Aa, nblue = shoe_fix(PT.register(Bc, Ac), Bc)
        print("   marker shoe px replaced from no-weapon: %d" % nblue)
        cell, art, org = place(*split_body(Aa, Bc), kw)
        cell.save(os.path.join(out, "walk-body-%d.png" % i)); art.save(os.path.join(out, "walk-sword-%d.png" % i))
        meta["walk"].append(dict(k=kw, art_xy=org, art_wh=art.size))
    json.dump(meta, open(os.path.join(out, "fit.json"), "w"), indent=1)
    print("fitted ->", out)
