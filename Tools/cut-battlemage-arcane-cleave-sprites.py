"""Key #00FF00 out of the BM01 Arcane Cleave ChatGPT sheet (docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/sprites/bm01-arcane-cleave-sprites-v1-chatgpt.png), cut each painted element into its own transparent PNG (vfx-*.png in Assets/Resources/Sprites/classes/wizard/skills/astral-kin/arcane-cleave/ after renaming) and fit the arc circles.
Usage: python -I Tools/cut-battlemage-arcane-cleave-sprites.py <sheet.png> <out_dir> <preview.png>"""
import sys, json
import numpy as np
from PIL import Image
from scipy import ndimage

src, out_dir, preview = sys.argv[1], sys.argv[2], sys.argv[3]
im = np.asarray(Image.open(src).convert("RGB")).astype(np.float32) / 255.0
R, G, B = im[..., 0], im[..., 1], im[..., 2]
gex = G - np.maximum(R, B)                      # how "key green" a pixel is
# soft alpha: clear key (gex >= 0.55) -> 0, no green excess (<= 0.08) -> 1
a = 1.0 - np.clip((gex - 0.08) / (0.55 - 0.08), 0.0, 1.0)
a[gex > 0.55] = 0.0
# un-mix the key from edge pixels: c = (p - (1-a) k) / a, key = (0,1,0)
k = np.array([0.0, 1.0, 0.0], np.float32)
aa = np.maximum(a, 1e-3)[..., None]
col = (im - (1.0 - aa) * k) / aa
col = np.clip(col, 0.0, 1.0)
# despill: no green in this art (violet / gold / white): G <= max(R, B), gold keeps G up to R
g_cap = np.maximum(col[..., 0], col[..., 2])
col[..., 1] = np.minimum(col[..., 1], g_cap)
# teal wisps (translucent violet painted over the key: R low, G ~ B) -> violet: in this palette G never exceeds R
# (violet R > G, gold R > G, white R ~ G), so clamp G to R and lift R a little where it was the teal kind
# smooth weight (no hard mask edges): how much the ORIGINAL pixel leaned teal (G above R)
t = np.clip((G - R - 0.02) / 0.18, 0.0, 1.0) * (a > 0) * (B > R)   # warm olive = gold edge over the key: stays gold
t = np.clip(ndimage.gaussian_filter(t, 1.5) * 1.3, 0.0, 1.0)
col[..., 1] = np.minimum(col[..., 1], col[..., 0])
lum = np.maximum(col[..., 2], col[..., 0])                        # brightness of the cleaned pixel
violet = np.array([0.62, 0.34, 1.0], np.float32)
tint = np.clip(violet[None, None, :] * lum[..., None], 0.0, 1.0)
col = col * (1.0 - t[..., None]) + tint * t[..., None]
a = a * (1.0 - 0.3 * t)
# murky leftovers (dark, desaturated, semi-transparent smoke at the blade's inner edge) read as dirty grey on sand: fade them
mx, mn = col.max(axis=2), col.min(axis=2)
sat = (mx - mn) / np.maximum(mx, 1e-3)
murky = np.clip((0.42 - sat) / 0.2, 0, 1) * np.clip((0.7 - mx) / 0.3, 0, 1) * (a < 0.97)
a = a * (1.0 - 0.75 * ndimage.gaussian_filter(murky, 1.0))
a[a < 0.04] = 0.0

solid = a > 0.12
lab, n = ndimage.label(ndimage.binary_dilation(solid, iterations=14))
sizes = ndimage.sum(solid, lab, range(1, n + 1))
groups = [i + 1 for i, s in enumerate(sizes) if s > 3000]
print("groups", len(groups), sorted(int(s) for s in sizes if s > 3000))
names = {}
boxes = ndimage.find_objects(lab)
info = []
for gi in groups:
    sl = boxes[gi - 1]
    y0, y1, x0, x1 = sl[0].start, sl[0].stop, sl[1].start, sl[1].stop
    info.append((gi, x0, y0, x1, y1, (x0 + x1) / 2, (y0 + y1) / 2))

def pick(cond):
    c = [i for i in info if cond(i)]
    return c

# name by position on the 1254 sheet (ChatGPT list: A left big, B middle thin arc, C top right ring, D mid right crystal,
# E1 / E2 bottom stars left / right, F bottom right burst)
W = im.shape[1]
for i in info:
    gi, x0, y0, x1, y1, cx, cy = i
    w, h = x1 - x0, y1 - y0
    if cx < 0.33 * W and h > 0.5 * W: nm = "crescent-blade"
    elif cx < 0.62 * W and h > 0.4 * W: nm = "afterimage-arc"
    elif cy < 0.4 * W and cx > 0.6 * W: nm = "rune-circle"
    elif cy < 0.68 * W and cx > 0.6 * W: nm = "crystal-burst"
    elif cx > 0.68 * W: nm = "impact-burst"
    elif cx < 0.48 * W: nm = "star-wide"
    else: nm = "star-long"
    names[gi] = nm

out = {}
pad = 6
H_, W_ = a.shape
for gi, x0, y0, x1, y1, cx, cy in info:
    nm = names[gi]
    x0, y0, x1, y1 = max(0, x0 - pad), max(0, y0 - pad), min(W_, x1 + pad), min(H_, y1 + pad)
    m = (lab[y0:y1, x0:x1] == gi)
    rgba = np.zeros((y1 - y0, x1 - x0, 4), np.float32)
    rgba[..., :3] = col[y0:y1, x0:x1]
    rgba[..., 3] = a[y0:y1, x0:x1] * m
    # trim to alpha
    ys, xs = np.nonzero(rgba[..., 3] > 0.02)
    t0, t1, l0, l1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    t0, l0 = max(0, t0 - 2), max(0, l0 - 2); t1, l1 = min(rgba.shape[0], t1 + 2), min(rgba.shape[1], l1 + 2)
    rgba = rgba[t0:t1, l0:l1]
    # bleed edge colours into the transparent pixels (bilinear filtering + mip maps must not pull in the un-mixed key colour)
    far = rgba[..., 3] < 0.3
    idx = ndimage.distance_transform_edt(far, return_distances=False, return_indices=True)
    rgb = rgba[..., :3][idx[0], idx[1]]
    rgba[..., :3] = np.where(far[..., None], rgb, rgba[..., :3])
    img = Image.fromarray((rgba * 255 + 0.5).astype(np.uint8), "RGBA")
    img.save(f"{out_dir}/{nm}.png")
    out[nm] = dict(x=int(x0 + l0), y=int(y0 + t0), w=img.width, h=img.height)
    print(nm, out[nm])

# preview: every piece on dark, sand and snow backgrounds
pieces = [Image.open(f"{out_dir}/{nm}.png") for nm in sorted(out)]
cw = sum(p.width for p in pieces) + 20 * (len(pieces) + 1)
ch = max(p.height for p in pieces) + 40
sheet = Image.new("RGB", (cw, ch * 3))
for row, bg in enumerate([(30, 32, 48), (214, 196, 150), (226, 234, 244)]):
    band = Image.new("RGBA", (cw, ch), bg + (255,))
    x = 20
    for p in pieces:
        band.alpha_composite(p, (x, 20)); x += p.width + 20
    sheet.paste(band.convert("RGB"), (0, row * ch))
sheet.thumbnail((2000, 2000))
sheet.save(preview)
json.dump(out, open(f"{out_dir}/_boxes.json", "w"), indent=1)

# fit: circle of the two painted arcs (convex to +x): sprite centre from the circle centre + outer radius, in sprite heights (constants in BattlemageArcaneCleaveFx)
for path in [f"{out_dir}/crescent-blade.png", f"{out_dir}/afterimage-arc.png"]:
    a = np.asarray(Image.open(path))[..., 3].astype(float) / 255
    h, w = a.shape
    ys, xs = np.nonzero(a > 0.35)
    # outer (convex) edge: right-most opaque pixel of each row -> circle through it
    rows = {}
    for y, x in zip(ys, xs): rows[y] = max(rows.get(y, -1), x)
    py = np.array(sorted(rows)); px = np.array([rows[y] for y in py], float)
    A = np.c_[px, py, np.ones_like(px)]; b = -(px ** 2 + py ** 2)
    D, E, F = np.linalg.lstsq(A, b, rcond=None)[0]
    cx, cy = -D / 2, -E / 2; r = np.sqrt(cx * cx + cy * cy - F)
    ang = np.degrees(np.arctan2(py - cy, px - cx))
    # sprite y runs down; report in sprite-centred coords with y up
    print(path.split('\\')[-1], f"size {w}x{h}  centre dx={(cx - w / 2) / h:.3f}H dy={-(cy - h / 2) / h:.3f}H  outerR={r / h:.3f}H  span={ang.max() - ang.min():.0f}deg  ({ang.min():.0f}..{ang.max():.0f})")
    # thickness profile along the arc: mean opaque width per row (middle rows)
    mid = (py > h * 0.4) & (py < h * 0.6)
    print("   outer r px", round(r), "cx,cy px", round(cx), round(cy))

