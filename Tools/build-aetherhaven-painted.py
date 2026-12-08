"""Aetherhaven (Aquarius "Skydrift Isles" cloud city with the airship dock, Town Lv79-84, 72 x 48, 07/12/2026): painted background + collision rows.
Design + concept: ChatGPT (Tan Pham) chat "Thiết kế map Aetherhaven" https://chatgpt.com/c/6b168b24-d4b0-83ec-8f5f-8605f449cd61, text in
docs/reference/world-design/aquarius-aetherhaven/aetherhaven-design-chatgpt.txt. Same method as Tools/build-solara-oasis-v2-painted.py (the approved
concept = master, windows redrawn in the same chat, rigid affine ECC per window, one Lanczos warp, ownership polygons, light grade).
Sources: Assets/ArtLibrary/maps/aquarius/aetherhaven/aetherhaven-master-chatgpt-<N>.png, aetherhaven-w<i>-chatgpt-<N>.png (highest N wins).

    python Tools/build-aetherhaven-painted.py master    # master -> layout ground (64 px / tile) + window layouts to send to ChatGPT
    python Tools/build-aetherhaven-painted.py install   # align redraws, compose, grade -> full ground
    python Tools/build-aetherhaven-painted.py check     # 50 % blend of each aligned redraw over its layout + ownership map preview
    python Tools/build-aetherhaven-painted.py grid      # numbered tile grid crops of the composed ground (for the rows)
    python Tools/build-aetherhaven-painted.py game      # cut the full ground into the game chunks + minimap (Resources)
    python Tools/build-aetherhaven-painted.py rows      # Tools/aetherhaven_rows.py -> AetherhavenMap.cs (BEGIN / END PAINTED ROWS) + flood fill report
    python Tools/build-aetherhaven-painted.py solids    # red = solid tiles of AetherhavenMap.cs over the ground, NPC / portal / start marks
"""
import glob, os, re, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "aquarius", "aetherhaven")
REF = os.path.join(ROOT, "docs", "reference", "world-design", "aquarius-aetherhaven", "windows")
V = "aetherhaven"
W, H, T = 72, 48, 64
GW, GH = W * T, H * T
LAYOUT = (1536, 1024)
# windows (x, y, w, h) in tiles, 3:2, chosen so every landmark of the approved master sits wholly inside one window (Sổ lỗi 07/12 Solara)
WIN_TILES = [(0, 0, 39, 26), (16, 0, 45, 30), (33, 0, 39, 26), (0, 22, 39, 26), (27, 18, 45, 30)]
#   w0 TL Westwind Gate + Cloudsteel Forge   w1 TM Skyward Council + Aquarius Plaza fountain   w2 TR Zephyr Harbor (airship)
#   w3 BL Nimbus Bazaar   w4 BR Cloudfall Garden + Skyborn Court (south start terrace)
WINDOWS = [(x * T, y * T, w * T, h * T) for x, y, w, h in WIN_TILES]
FEATHER = 0.6                    # tiles, soft edge of the ownership seams
# Ownership polygons in tiles, applied in order over the default (nearest window centre among the windows that cover the tile).
OWNERS = [
    (0, [(0, 0), (27.5, 0), (27.5, 24.5), (0, 24.5)]),                                              # TL: Westwind Gate, forge yard
    (3, [(0, 24.5), (27.5, 24.5), (27.5, 48), (0, 48)]),                                            # BL: bazaar, west court
    (1, [(27.5, 0), (48.5, 0), (48.5, 12), (44, 12), (44, 28), (27.5, 28)]),                        # TM: council, statue, plaza
    (2, [(48.5, 0), (72, 0), (72, 23), (44, 23), (44, 12), (48.5, 12)]),                            # TR: harbour, dock stair, kiosk
    (4, [(27.5, 28), (44, 28), (44, 23), (72, 23), (72, 48), (27.5, 48)]),                          # BR: garden, east court
]
# Local fixes from a later ChatGPT edit of one window (file in SRC, window index, polygon in tiles), pasted over the composite.
PATCHES = []
UNGRADED = os.path.join(SRC, V + "-blended-ungraded.png")
FULL_PNG = os.path.join(SRC, V + "-ground-full.png")
FULL_JPG = os.path.join(SRC, V + "-ground-full.jpg")
MINIMAP = os.path.join(SRC, V + "-minimap.png")
GRADE = dict(sat=0.97, green=0.92, orange=1.0, pink=0.92, yellow=0.97, blue=0.92, contrast=0.96, bright=0.015, highlights=0.10, shadows=0.08,
             warm=(1.01, 1.0, 0.985))   # same light pass as Solara V2 (tuned after the install if needed)


def latest(pattern):
    fs = glob.glob(os.path.join(SRC, pattern))
    return max(fs, key=lambda f: int(re.search(r"-(\d+)\.png$", f).group(1))) if fs else None


def layout_ground_path(): return os.path.join(SRC, V + "-layout-ground.png")


def window_layout_path(i): return os.path.join(SRC, V + "-w%d-layout.png" % i)


def cmd_master():
    p = latest(V + "-master-chatgpt-*.png")
    m = Image.open(p).convert("RGB"); print("master", os.path.basename(p), m.size)
    g = m.resize((GW, GH), Image.LANCZOS); g.save(layout_ground_path())
    for i, (x0, y0, w, h) in enumerate(WINDOWS):
        g.crop((x0, y0, x0 + w, y0 + h)).resize(LAYOUT, Image.LANCZOS).save(window_layout_path(i)); print(window_layout_path(i))


def align(red, lay):
    """Rigid affine ECC of the redraw onto its window layout (no optical flow: it bends lamp posts / paving, Sổ lỗi 04/12)."""
    import cv2
    g = lambda a: cv2.GaussianBlur(cv2.cvtColor(a, cv2.COLOR_RGB2GRAY), (0, 0), 3)
    A, B = g(lay), g(red)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        _, M = cv2.findTransformECC(A.astype(np.float32), B.astype(np.float32), M, cv2.MOTION_AFFINE,
                                    (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), None, 5)
    except cv2.error:
        M = np.eye(2, 3, dtype=np.float32)
    if abs(M[0, 0] - 1) > 0.08 or abs(M[1, 1] - 1) > 0.08 or abs(M[0, 1]) > 0.06 or abs(M[1, 0]) > 0.06 or abs(M[0, 2]) > 90 or abs(M[1, 2]) > 90:
        print("  affine rejected:", np.round(M, 3).tolist()); M = np.eye(2, 3, dtype=np.float32)
    h, w = A.shape
    return cv2.warpAffine(red, M, (w, h), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT), M


def warp_once(src, M, size):
    """The affine of align() applied ONCE from the native redraw to the final window px with Lanczos (keeps it crisp, Sổ lỗi 27/11)."""
    import cv2
    W2, H2 = size; s = W2 / LAYOUT[0]
    xs, ys = np.meshgrid(np.arange(W2, dtype=np.float32), np.arange(H2, dtype=np.float32))
    qx = M[0, 0] * xs + M[0, 1] * ys + M[0, 2] * s; qy = M[1, 0] * xs + M[1, 1] * ys + M[1, 2] * s
    k = src.shape[1] / W2
    return cv2.remap(src, qx * k, qy * k, cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT)


def window_redraw(i):
    p = latest(V + "-w%d-chatgpt-*.png" % i)
    lay = np.asarray(Image.open(window_layout_path(i)).convert("RGB"))
    if not p: return None, lay, None, None
    src = Image.open(p).convert("RGB")
    al, M = align(np.asarray(src.resize(LAYOUT, Image.LANCZOS)), lay)
    print("window %d: %s affine %s" % (i, os.path.basename(p), np.round(M, 3).tolist()))
    return p, lay, al, (np.asarray(src), M)


def owner_map():
    """Label (window index) per pixel at 1/8 tile, from the nearest covering window centre + OWNERS polygons."""
    s = 8; lw, lh = W * s, H * s
    xs, ys = np.meshgrid((np.arange(lw) + 0.5) / s, (np.arange(lh) + 0.5) / s)
    best = np.full((lh, lw), 1e9); lab = np.full((lh, lw), len(WIN_TILES), np.int32)   # len(WIN_TILES) = master crop
    for i, (x, y, w, h) in enumerate(WIN_TILES):
        inside = (xs >= x) & (xs < x + w) & (ys >= y) & (ys < y + h)
        d = np.maximum(np.abs(xs - (x + w / 2)) / w, np.abs(ys - (y + h / 2)) / h)
        upd = inside & (d < best); best[upd] = d[upd]; lab[upd] = i
    img = Image.fromarray(lab.astype(np.uint8)); dr = ImageDraw.Draw(img)
    for i, poly in OWNERS:
        dr.polygon([(x * s, y * s) for x, y in poly], fill=i)
    lab = np.asarray(img).astype(np.int32)
    for i, (x, y, w, h) in enumerate(WIN_TILES):   # a polygon must not hand a pixel to a window that does not cover it
        bad = (lab == i) & ~((xs >= x) & (xs < x + w) & (ys >= y) & (ys < y + h))
        assert not bad.any(), "OWNERS gives window %d pixels outside it" % i
    return lab, s


def cmd_install():
    import cv2
    ref = np.asarray(Image.open(layout_ground_path()).convert("RGB")).astype(np.float32)
    lab, s = owner_map()
    out = np.zeros((GH, GW, 3), np.float32); wsum = np.zeros((GH, GW), np.float32)
    m = cv2.GaussianBlur(cv2.resize((lab == len(WINDOWS)).astype(np.float32), (GW, GH), interpolation=cv2.INTER_NEAREST), (0, 0), FEATHER * T / 2)
    out += ref * m[..., None]; wsum += m                                     # uncovered pixels: master crop
    for i, (x0, y0, w, h) in enumerate(WINDOWS):
        p, lay, al, nat = window_redraw(i)
        if p: im = warp_once(nat[0], nat[1], (w, h)).astype(np.float32)
        else:
            print("window %d: no redraw, master crop used" % i); im = ref[y0:y0 + h, x0:x0 + w].copy()
        crop = ref[y0:y0 + h, x0:x0 + w]
        im = (im - im.mean((0, 1))) / (im.std((0, 1)) + 1e-3) * crop.std((0, 1)) + crop.mean((0, 1))
        m = cv2.resize((lab == i).astype(np.float32), (GW, GH), interpolation=cv2.INTER_NEAREST)
        m = cv2.GaussianBlur(m, (0, 0), FEATHER * T / 2)
        m[:y0] = 0; m[y0 + h:] = 0; m[:, :x0] = 0; m[:, x0 + w:] = 0
        sl = (slice(y0, y0 + h), slice(x0, x0 + w))
        out[sl] += im * m[sl][..., None]; wsum[sl] += m[sl]
    out = out / np.maximum(wsum, 1e-4)[..., None]
    for fname, i, poly in PATCHES:
        x0, y0, w, h = WINDOWS[i]
        src = Image.open(os.path.join(SRC, fname)).convert("RGB"); lay = np.asarray(Image.open(window_layout_path(i)).convert("RGB"))
        if "egypt" in fname: M = window_redraw(i)[3][1]   # in-place edit of the same redraw frame: reuse its affine (own ECC drifts ~0.5 px)
        else: _, M = align(np.asarray(src.resize(LAYOUT, Image.LANCZOS)), lay)
        print("patch %s affine %s" % (fname, np.round(M, 3).tolist()))
        im = warp_once(np.asarray(src), M, (w, h)).astype(np.float32); crop = ref[y0:y0 + h, x0:x0 + w]
        im = (im - im.mean((0, 1))) / (im.std((0, 1)) + 1e-3) * crop.std((0, 1)) + crop.mean((0, 1))
        mi = Image.new("L", (GW, GH), 0); ImageDraw.Draw(mi).polygon([(x * T, y * T) for x, y in poly], fill=255)
        m = cv2.GaussianBlur(np.asarray(mi).astype(np.float32) / 255, (0, 0), FEATHER * T / 2)[y0:y0 + h, x0:x0 + w, None]
        out[y0:y0 + h, x0:x0 + w] = out[y0:y0 + h, x0:x0 + w] * (1 - m) + im * m
    out = np.clip(out, 0, 255).astype(np.uint8)
    Image.fromarray(out).save(UNGRADED)
    g = Image.fromarray(grade(out))
    g.save(FULL_PNG, optimize=True); g.save(FULL_JPG, quality=92)
    g.resize((W * 12, H * 12), Image.LANCZOS).save(MINIMAP, optimize=True)
    os.makedirs(REF, exist_ok=True); g.resize((1536, 1024), Image.LANCZOS).save(os.path.join(REF, V + "-composed-1536.jpg"), quality=90)
    print(FULL_PNG, g.size)


def grade(rgb8):
    import cv2
    gr = GRADE
    a = np.clip(rgb8.astype(np.float32) / 255.0, 0, 1)
    hsv = cv2.cvtColor(a, cv2.COLOR_RGB2HSV); h = hsv[..., 0]
    band = lambda lo, hi, soft=15.0: np.clip(np.minimum(h - lo + soft, hi - h + soft) / soft, 0, 1)
    k = gr["sat"] * (1 - (1 - gr["green"]) * band(60, 170)) * (1 - (1 - gr["orange"]) * band(15, 45)) * (1 - (1 - gr["pink"]) * band(270, 345)) \
        * (1 - (1 - gr["blue"]) * band(200, 250)) * (1 - (1 - gr["yellow"]) * band(45, 62, 8.0))
    hsv[..., 1] *= k
    a = cv2.cvtColor(hsv, cv2.COLOR_HSV2RGB)
    lum = (a * np.array([0.299, 0.587, 0.114], np.float32)).sum(-1, keepdims=True)
    new = 0.5 + (lum - 0.5) * gr["contrast"] + gr["bright"]
    new = new - gr["highlights"] * np.clip((new - 0.68) / 0.32, 0, 1) ** 2 * 0.25 + gr["shadows"] * np.clip((0.35 - new) / 0.35, 0, 1) * 0.35
    a = a * (new / np.maximum(lum, 1e-3)) * np.array(gr["warm"], np.float32)
    return (np.clip(a, 0, 1) * 255 + 0.5).astype(np.uint8)


def font(size):
    try: return ImageFont.truetype("arial.ttf", size)
    except OSError: return ImageFont.load_default()


def cmd_check():
    os.makedirs(REF, exist_ok=True)
    for i in range(len(WINDOWS)):
        p, lay, al, _ = window_redraw(i)
        if p is None: continue
        o = os.path.join(REF, V + "-w%d-blend50.jpg" % i); Image.blend(Image.fromarray(lay), Image.fromarray(al), 0.5).save(o, quality=85); print(o)
    lab, s = owner_map()
    cols = np.array([(230, 60, 60), (60, 200, 60), (60, 90, 230), (230, 200, 40), (200, 60, 220), (40, 40, 40)], np.uint8)
    ov = Image.fromarray(cols[lab]).resize((1536, 1024), Image.NEAREST)
    base = Image.open(layout_ground_path()).convert("RGB").resize((1536, 1024))
    Image.blend(base, ov, 0.35).save(os.path.join(REF, V + "-owners.jpg"), quality=85)


def cmd_grid():
    g = Image.open(FULL_PNG).convert("RGBA"); d = ImageDraw.Draw(g); f = font(13)
    for x in range(W + 1): d.line((x * T, 0, x * T, g.height), fill=(255, 255, 0, 200) if x % 6 == 0 else (255, 255, 255, 110))
    for y in range(H + 1): d.line((0, y * T, g.width, y * T), fill=(255, 255, 0, 200) if y % 6 == 0 else (255, 255, 255, 110))
    for y in range(H):
        for x in range(W): d.text((x * T + 3, y * T + 2), "%d,%d" % (x, y), fill=(255, 255, 255), font=f, stroke_width=2, stroke_fill=(0, 0, 0))
    g = g.convert("RGB"); os.makedirs(REF, exist_ok=True)
    for r in range(2):
        for c in range(3):
            o = os.path.join(REF, V + "-grid-r%dc%d.jpg" % (r, c)); g.crop((c * 24 * T, r * 24 * T, (c + 1) * 24 * T, (r + 1) * 24 * T)).save(o, quality=85); print(o)


TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")


CS = os.path.join(ROOT, "Assets", "Scripts", "Maps", "AetherhavenMap.cs")
NAME = "aetherhaven-ground"


def cmd_game():
    """The full ground -> Sprites/village/tiles/aetherhaven-ground-r{0,1}c{0,1,2}.png (1536 px each) + minimap (12 px / tile)."""
    g = Image.open(FULL_PNG).convert("RGB"); assert g.size == (GW, GH), g.size
    for r in range(2):
        for c in range(3):
            o = os.path.join(TILES, NAME + "-r%dc%d.png" % (r, c)); g.crop((c * 1536, r * 1536, (c + 1) * 1536, (r + 1) * 1536)).save(o, optimize=True); print(o)
    g.resize((W * 12, H * 12), Image.LANCZOS).save(os.path.join(TILES, NAME + "-minimap.png"), optimize=True)


def rows_and_marks():
    cs = open(CS, encoding="utf-8").read()
    i = cs.index("string[] Rows"); rows = re.findall(r'"([^"]+)"', cs[i:cs.index("};", i)])
    solid = set(re.search(r'base\(Rows, "(\w+)"\)', cs).group(1))
    npcs = [(m.group(1), int(m.group(2)), int(m.group(3))) for m in re.finditer(r'new MapNpc\("(\w+)", (\d+), (\d+)\)', cs)]
    portals = [(int(m.group(1)), int(m.group(2))) for m in re.finditer(r'new MapPortal\((\d+), (\d+),', cs)]
    st = re.search(r"PlazaTx = (\d+), PlazaTy = (\d+)", cs)
    arrivals = [(int(m.group(1)), int(m.group(2))) for m in re.finditer(r"\w*ArrivalTx = (\d+), \w*ArrivalTy = (\d+)", cs)]
    return rows, solid, npcs, portals, (int(st.group(1)), int(st.group(2))), arrivals


def cmd_rows():
    """Write the rows of Tools/aetherhaven_rows.py into AetherhavenMap.cs (between BEGIN / END PAINTED ROWS) and flood-fill them from the start."""
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import aetherhaven_rows as spec
    rows = ["".join(r) for r in spec.GRID]
    assert len(rows) == H and all(len(r) == W for r in rows)
    cs = open(CS, encoding="utf-8").read()
    a = cs.index("// BEGIN PAINTED ROWS"); b = cs.index("// END PAINTED ROWS")
    body = "// BEGIN PAINTED ROWS (generated by Tools/build-aetherhaven-painted.py rows from Tools/aetherhaven_rows.py)\n" + \
           "        static readonly string[] Rows =\n        {\n" + "".join('            "%s",\n' % r for r in rows) + "        };\n        "
    open(CS, "w", encoding="utf-8", newline="\n").write(cs[:a] + body + cs[b:])
    _, solid, npcs, portals, start, arrivals = rows_and_marks()
    blocked = {(x, y) for n, x, y in npcs}
    open_t = lambda x, y: 0 <= x < W and 0 <= y < H and rows[y][x] not in solid and (x, y) not in blocked
    seen, st = set(), [start]
    while st:
        x, y = st.pop()
        if (x, y) in seen or not open_t(x, y): continue
        seen.add((x, y)); st += [(x + 1, y), (x - 1, y), (x, y + 1), (x, y - 1)]
    bad = [(x, y) for y in range(H) for x in range(W) if open_t(x, y) and (x, y) not in seen]
    print("rows written; open tiles %d, unreachable %s" % (len(seen), bad[:40]))
    for p in portals + arrivals: print("  ", p, "open" if p in seen else "NOT REACHABLE")
    for n, x, y in npcs:
        nb = sum(1 for dx in (-1, 0, 1) for dy in (-1, 0, 1) if (dx or dy) and open_t(x + dx, y + dy))
        print("   npc %-22s %d,%d open neighbours %d" % (n, x, y, nb))


def cmd_solids():
    rows, solid, npcs, portals, start, arrivals = rows_and_marks()
    g = Image.open(FULL_PNG).convert("RGBA"); ov = Image.new("RGBA", g.size, (0, 0, 0, 0)); d = ImageDraw.Draw(ov); f = font(16)
    for y, r in enumerate(rows):
        for x, ch in enumerate(r):
            if ch in solid: d.rectangle((x * T, y * T, x * T + T - 1, y * T + T - 1), fill=(255, 0, 0, 95))
    for x in range(W + 1): d.line((x * T, 0, x * T, g.height), fill=(0, 0, 0, 60))
    for y in range(H + 1): d.line((0, y * T, g.width, y * T), fill=(0, 0, 0, 60))
    for x in range(0, W, 4):
        for y in range(0, H, 4): d.text((x * T + 3, y * T + 3), "%d,%d" % (x, y), fill=(255, 255, 255, 255), font=f, stroke_width=2, stroke_fill=(0, 0, 0))
    for n, x, y in npcs: d.rectangle((x * T + 8, y * T + 8, x * T + T - 8, y * T + T - 8), outline=(255, 255, 0, 255), width=4); d.text((x * T, y * T - 18), n, fill=(255, 255, 0, 255), font=f, stroke_width=2, stroke_fill=(0, 0, 0))
    for x, y in portals: d.rectangle((x * T + 4, y * T + 4, x * T + T - 4, y * T + T - 4), outline=(0, 255, 255, 255), width=4)
    for (x, y), c in [(start, (0, 255, 0, 255))] + [(a, (255, 0, 255, 255)) for a in arrivals]: d.ellipse((x * T + 12, y * T + 12, x * T + T - 12, y * T + T - 12), fill=c)
    out = Image.alpha_composite(g, ov).convert("RGB"); os.makedirs(REF, exist_ok=True)
    o = os.path.join(REF, V + "-solids.jpg"); out.resize((out.width // 2, out.height // 2), Image.LANCZOS).save(o, quality=88); print(o)
    o2 = os.path.join(REF, V + "-solids-full.jpg"); out.save(o2, quality=85); print(o2)


if __name__ == "__main__":
    cmds = {"master": cmd_master, "install": cmd_install, "check": cmd_check, "grid": cmd_grid, "game": cmd_game, "rows": cmd_rows, "solids": cmd_solids}
    if len(sys.argv) < 2 or sys.argv[1] not in cmds: raise SystemExit(__doc__)
    cmds[sys.argv[1]]()
