"""Solara Oasis V2 "Open Royal Oasis" (07/12/2026): new painted background for map solaraOasis (72 x 48), phase 1 = art only.
Design: docs/reference/world-design/leo-solara-desert/solara-oasis/redesign-261207/solara-redesign-chatgpt.txt (ChatGPT, user approved
"làm theo nó đề xuất"); master = approved concept V2.2 (solara-redesign-concept-v3.png) copied to v2-open-royal/solara-oasis-v2-master-chatgpt-1.png.
The live map (Assets/ArtLibrary/maps/leo/solara-oasis/*, Sprites/village/tiles/solara-oasis-ground-*) is NOT touched: every output stays in
Assets/ArtLibrary/maps/leo/solara-oasis/v2-open-royal/ until phase 2 (rows / collision / occluders / code) installs it.

Same method as Tools/build-willowbrook-village-painted.py (rigid affine ECC per window, one Lanczos warp from the native redraw, tone match
to the master crop, light grade), but 5 windows so that every landmark sits wholly inside ONE window, and an explicit ownership map
(OWNERS polygons, feathered seams routed over plain paving / sand) instead of the overlap cross-fade:
    w0 TL (0,0) 39x26   forge + lion gate        w1 TM (15,0) 45x30  royal court + plaza / compass   w2 TR (33,0) 39x26  skyport + stairs
    w3 BL (0,22) 39x26  bazaar + west wall       w4 BR (27,17) 45x30 south sun gate + oasis lake (the 3 P0 fixes)
Row 47 east of x 39 (last HUD row, sand) is in no window: it keeps the master crop.

    python Tools/build-solara-oasis-v2-painted.py master    # master -> layout ground (64 px / tile) + window layouts to send to ChatGPT
    python Tools/build-solara-oasis-v2-painted.py regrade   # GRADE changed only: re-grade the saved composite
    python Tools/build-solara-oasis-v2-painted.py install   # align redraws (v2-w<i>-chatgpt-<N>.png, highest N), compose, grade -> full ground
    python Tools/build-solara-oasis-v2-painted.py check     # 50 % blend of each aligned redraw over its layout + ownership map preview
    python Tools/build-solara-oasis-v2-painted.py grid      # numbered tile grid crops of the composed ground (for phase 2 rows)
    python Tools/build-solara-oasis-v2-painted.py game      # phase 2: cut the full ground into the game chunks + minimap (Resources, map solaraOasis)
"""
import glob, os, re, sys
import numpy as np
from PIL import Image, ImageDraw, ImageFont

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "leo", "solara-oasis", "v2-open-royal")
REF = os.path.join(ROOT, "docs", "reference", "world-design", "leo-solara-desert", "solara-oasis", "redesign-261207", "windows")
V = "solara-oasis-v2"
W, H, T = 72, 48, 64
GW, GH = W * T, H * T
LAYOUT = (1536, 1024)
WIN_TILES = [(0, 0, 39, 26), (15, 0, 45, 30), (33, 0, 39, 26), (0, 22, 39, 26), (27, 17, 45, 30)]
WINDOWS = [(x * T, y * T, w * T, h * T) for x, y, w, h in WIN_TILES]
FEATHER = 0.6                    # tiles, soft edge of the ownership seams
# Ownership polygons in tiles, applied in order over the default (nearest window centre among the windows that cover the tile).
OWNERS = [
    (4, [(27.1, 17.5), (71.9, 17.5), (71.9, 46.9), (27.1, 46.9)]),                                        # BR: lake, east cliff, south gate
    (0, [(0, 0), (27.5, 0), (27.5, 11.3), (31.5, 11.3), (31.5, 16.5), (24, 16.5), (24, 22.5), (0, 22.5)]),  # TL: forge + lion gate
    (3, [(0, 22.5), (24, 22.5), (24, 29), (28.5, 29), (28.5, 47.9), (0, 47.9)]),                          # BL: bazaar + west wall
    (1, [(27.5, 0), (52.5, 0), (52.5, 11), (54.6, 11), (54.6, 17.5), (50.5, 17.5), (50.5, 19.2), (47, 19.2), (47, 29),
         (24, 29), (24, 16.5), (31.5, 16.5), (31.5, 11.3), (27.5, 11.3)]),                                # TM: royal court, plaza / compass, 2 NE planters
    (2, [(52.5, 0), (71.9, 0), (71.9, 17.5), (54.6, 17.5), (54.6, 11), (52.5, 11)]),                      # TR: skyport + stairs + bridge-foot paving
]
# Local fixes from a later ChatGPT edit of one window (file in SRC, window index, polygon in tiles): pasted over the composite after the
# ownership blend with the same feather, so the rest keeps the approved redraw.
# Egypt accent (07/12/2026, user: "thành phố đang sống kiểu Ả Rập, tàn tích cổ ngoài sa mạc kiểu Ai Cập"): ChatGPT edited window 1 in place
# (pixel-identical outside its two changes): the plaza sun compass -> a gold obelisk on a small plinth, and one far pyramid in the north sky.
# Pre-Egypt ground / rows / occluders: Assets/ArtLibrary/maps/leo/solara-oasis/v2-backup-pre-egypt/.
PATCHES = [
    ("solara-oasis-v2-w1-egypt-chatgpt-1.png", 1, [(31.0, 19.4), (37.2, 19.4), (37.2, 13.4), (41.0, 13.4), (41.0, 19.4), (47.4, 19.4), (47.4, 28.4), (31.0, 28.4)]),
    # Leo mascot (07/12/2026, user: "sao Aetherhaven để hình Bảo Bình ở giữa còn bên Leo không để hình sư tử"; village mascot rule
    # docs/reference/world-design/asteria-village-zodiac-mascot-chatgpt.txt: Solara = lying guardian lion, golden sandstone): ChatGPT replaced the obelisk
    # with a lying lion on a low plinth (bản 2: shrunk to the mascot rule after its own review, -chatgpt-1 was ~9 x 3 tiles). Its edit re-rendered the whole window slightly, so only the statue area is taken (tight polygon over plain paving,
    # between the two planters), pasted over the obelisk patch above (which still erases the old compass).
    ("solara-oasis-v2-w1-lion-chatgpt-2.png", 1, [(36.3, 13.2), (41.8, 13.2), (41.8, 18.6), (43.6, 19.6), (43.6, 24.4), (33.4, 24.4), (33.4, 19.6), (36.3, 18.6)]),
    ("solara-oasis-v2-w1-egypt-chatgpt-1.png", 1, [(45.5, 0.0), (49.3, 0.0), (49.3, 2.2), (45.5, 2.2)]),
]
UNGRADED = os.path.join(SRC, V + "-blended-ungraded.png")
FULL_PNG = os.path.join(SRC, V + "-ground-full.png")
FULL_JPG = os.path.join(SRC, V + "-ground-full.jpg")
MINIMAP = os.path.join(SRC, V + "-minimap.png")
# 07/12/2026: a darker / less pink grade was tried (user: "chói khó nhìn") and rolled back the same evening (user: "để như cũ"); keep this one.
GRADE = dict(sat=0.97, green=0.92, orange=1.0, pink=0.92, yellow=0.97, blue=0.92, contrast=0.96, bright=0.015, highlights=0.10, shadows=0.08,
             warm=(1.01, 1.0, 0.985))   # same light pass the live Solara / V8 capital use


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


def cmd_regrade():
    """Grade the saved ungraded composite again (GRADE changed) -> full ground + minimap, without re-aligning the redraws."""
    g = Image.fromarray(grade(np.asarray(Image.open(UNGRADED).convert("RGB"))))
    g.save(FULL_PNG, optimize=True); g.save(FULL_JPG, quality=92)
    g.resize((W * 12, H * 12), Image.LANCZOS).save(MINIMAP, optimize=True); print(FULL_PNG, g.size)


def cmd_game():
    """Phase 2 (07/12/2026): the V2 full ground -> Sprites/village/tiles/solara-oasis-ground-r{0,1}c{0,1,2}.png (1536 px each) + minimap (12 px / tile).
    V1 chunks are kept in Assets/ArtLibrary/maps/leo/solara-oasis/v1-backup/resources/."""
    g = Image.open(FULL_PNG).convert("RGB"); assert g.size == (GW, GH), g.size
    for r in range(2):
        for c in range(3):
            o = os.path.join(TILES, "solara-oasis-ground-r%dc%d.png" % (r, c)); g.crop((c * 1536, r * 1536, (c + 1) * 1536, (r + 1) * 1536)).save(o, optimize=True); print(o)
    g.resize((W * 12, H * 12), Image.LANCZOS).save(os.path.join(TILES, "solara-oasis-ground-minimap.png"), optimize=True)


if __name__ == "__main__":
    cmds = {"master": cmd_master, "install": cmd_install, "check": cmd_check, "grid": cmd_grid, "game": cmd_game, "regrade": cmd_regrade}
    if len(sys.argv) < 2 or sys.argv[1] not in cmds: raise SystemExit(__doc__)
    cmds[sys.argv[1]]()
