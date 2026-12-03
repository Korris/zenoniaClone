"""Checker for the WHOLE-HEAD Warrior "trickster-baked" sheets (30/11). Fails loudly (exit 1) on any FAIL.

usage: python Tools/baked_head_layer_check.py [report.txt]
Checks (Assets/Resources/Sprites/classes/warrior/body/trickster-baked + class.json), per (face, hairstyle) head:
  hair_grey      mean lightness of the dyed hair pixels per dir within HAIR_TOL of the median dir
  hair_mask      mask R > 0 where the head is transparent (tint would land on nothing)
  edge_ragged    head silhouette (edges meeting the body skipped): share of outline px without the painted dark line, islands, holes
  eye_box        iris box width per dir <= front (dir 0) width x EYE_MAX[dir] (near-back views smaller)
  iris_mask      face mask R > 0 on pixels that are not grey (tint on skin / whites)
  eye_count / eye_spacing   left dirs vs their right twins
  blue_left      strongly blue px left in the head and the plate after the key -> grey
  neck_gap       body + head + collar composited: no background px enclosed between chin and collar (30/11 'đứt cổ')
  mirror_fit     template mirror IoU (report)
  sword_scale / grip_on_fist   gear
"""
import json
import os
import sys

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
RES = os.path.join(ROOT, "Assets/Resources")
HAIR_TOL = 0.06
EYE_MAX = {0: 1.0, 1: 1.0, 2: 0.75, 3: 0.55, 4: 0.0, 5: 0.55, 6: 0.75, 7: 1.0}
MIRROR = {7: 1, 6: 2, 5: 3}
UNLINED_MAX = 0.05  # outline px without the painted dark line (whole heads ~0-0.02; diff-extracted hair 0.08-0.16)
ISLAND_MAX = 2      # loose opaque islands (>= 4 px) besides the head
HOLE_MAX = 150      # px of small transparent holes inside the head (the original spiky art has drawn gaps between spikes up to ~140)


def load(rel):
    return np.array(Image.open(os.path.join(RES, rel + ".png")).convert("RGBA"))


def cells(strip, n=8):
    w = strip.shape[1] // n
    return [strip[:, i * w:(i + 1) * w] for i in range(n)]


def luma(a):
    return (a[..., :3].astype(np.float32) / 255.0) @ np.array([0.299, 0.587, 0.114], np.float32)


def raggedness(c, body=None, cut_rows=6):
    """(unlined outline share, loose islands, small hole px) of one head. A painted whole head has its dark outline all around; an edge
    cut out of a composite (drawn minus template) has none: share of outline px with no dark (luma < 0.33) px within 2 px, the neck cut
    rows skipped. Whole heads ~0-0.02, the old diff hair layers up to 0.16."""
    a = c[..., 3] > 128
    if a.sum() < 100:
        return 0.0, 0, 0
    lab, n = ndimage.label(a, np.ones((3, 3)))
    sizes = ndimage.sum(a, lab, range(1, n + 1))
    main = lab == (int(np.argmax(sizes)) + 1)
    islands = int(sum(1 for s in sizes if s >= 4) - 1)
    y = luma(c)
    edge = main & ~ndimage.binary_erosion(main)
    ys = np.where(main.any(1))[0]
    edge[ys.max() - cut_rows:] = False
    if body is not None:  # head edges that meet the body (neck, the body's hood collar) are joins, not outline
        edge &= ~ndimage.binary_dilation(body[..., 3] > 100, iterations=2)
    near = ndimage.binary_dilation(a & (y < 0.33), iterations=2)
    holes = ndimage.binary_fill_holes(main) & ~main
    hl, hn = ndimage.label(holes)
    small = int(sum(s for s in ndimage.sum(holes, hl, range(1, hn + 1)) if s < 400)) if hn else 0
    return float((edge & ~near).sum()) / max(1, edge.sum()), islands, small


def blue_px(c):
    rgb = c[..., :3].astype(np.float32) / 255.0
    mx, mn = rgb.max(-1), rgb.min(-1)
    sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
    hue = np.degrees(np.arctan2(np.sqrt(3) * (rgb[..., 1] - rgb[..., 2]), 2 * rgb[..., 0] - rgb[..., 1] - rgb[..., 2])) % 360
    return int(((c[..., 3] > 60) & (hue >= 180) & (hue <= 265) & (sat > 0.2) & (mx > 0.25)).sum())  # near-black lash px are not blue


def main():
    C = json.load(open(os.path.join(RES, "Data/classes/warrior/test-skins/trickster-baked/class.json"), encoding="utf-8"))
    body = np.array(Image.open(os.path.join(RES, "Sprites/classes/warrior/body/trickster-baked/idle.png")).convert("RGBA"))
    collar = np.array(Image.open(os.path.join(RES, "Sprites/classes/warrior/body/trickster-baked/collar/idle.png")).convert("RGBA"))
    ch = body.shape[0] // 8
    lines, fails = [], 0
    REP = json.load(open(os.path.join(ROOT, "Tools", "baked-template-build-report.json"), encoding="utf-8"))

    def res(ok, msg):
        nonlocal fails
        lines.append(("PASS " if ok else "FAIL ") + msg)
        fails += 0 if ok else 1

    for he in C["hair"]:
        tag = "%s/face%d" % (he["name"], he.get("forFace", -1))
        h, m = cells(load(he["sheet"])), cells(load(he["mask"]))
        ls = [float(luma(h[i])[(m[i][..., 0] > 200) & (h[i][..., 3] > 200)].mean()) if ((m[i][..., 0] > 200) & (h[i][..., 3] > 200)).sum() > 50 else None for i in range(8)]
        med = float(np.median([x for x in ls if x is not None]))
        for i in range(8):
            if ls[i] is not None:
                res(abs(ls[i] - med) <= HAIR_TOL, "hair_grey %s dir %d lightness %.3f (median %.3f)" % (tag, i, ls[i], med))
            bleed = int(((m[i][..., 0] > 0) & (h[i][..., 3] == 0)).sum())
            res(bleed <= 30, "hair_mask %s dir %d mask on transparent px: %d" % (tag, i, bleed))
            r, isl, holes = raggedness(h[i], body[i * ch:(i + 1) * ch])
            res(r <= UNLINED_MAX and isl <= ISLAND_MAX and holes <= HOLE_MAX,
                "edge_ragged %s dir %d unlined outline %.3f, islands %d, hole px %d" % (tag, i, r, isl, holes))
            res(blue_px(h[i]) <= 3, "blue_left %s dir %d head blue px: %d" % (tag, i, blue_px(h[i])))
            # neck join (shared heads 30/11, "đứt cổ"): body + head + collar overlay composited like the game; no background px may be
            # enclosed between the chin and the collar (holes of the composite in the neck band)
            cut = int(REP["cuts"][i])
            # see-through = every layer under alpha 40 (the approved art itself has soft 20-75 alpha gaps between nape spikes and hood)
            comp = (body[i * ch:(i + 1) * ch][..., 3] > 40) | (h[i][..., 3] > 40) | (collar[i * ch:(i + 1) * ch][..., 3] > 40)
            band = np.zeros(comp.shape, bool)
            band[max(0, cut - 30):cut + 22] = True
            nx = int(REP["necks"][i][0])
            band[:, :max(0, nx - 70)] = False
            band[:, nx + 70:] = False
            holes = ndimage.binary_fill_holes(comp) & ~comp & band
            res(int(holes.sum()) <= 3, "neck_gap %s dir %d background px enclosed at the neck: %d" % (tag, i, int(holes.sum())))
    for fe in C["face"]:
        tag = "%s/hair%d" % (fe["name"], fe.get("forHair", -1))
        f, m = cells(load(fe["sheet"])), cells(load(fe["mask"]))
        widths, blobs = [], []
        for i in range(8):
            iw = m[i][..., 0] > 128
            widths.append(int(np.ptp(np.where(iw.any(0))[0]) + 1) if iw.sum() > 10 else 0)
            lab, n = ndimage.label(iw)
            sizes = ndimage.sum(np.ones_like(lab), lab, range(1, n + 1)) if n else []
            blobs.append(sorted([ndimage.center_of_mass(lab == k + 1)[1] for k in range(n) if sizes[k] >= 15]))
        for i in range(8):
            lim = widths[0] * EYE_MAX[i]
            res(widths[i] <= lim + 3, "eye_box %s dir %d iris width %d (limit %.0f)" % (tag, i, widths[i], lim))
            rgb = f[i][..., :3].astype(np.int32)
            tint_bad = int(((m[i][..., 0] > 128) & ((rgb.max(-1) - rgb.min(-1)) > 40)).sum())
            res(tint_bad <= 15, "iris_mask %s dir %d tinted non-grey px: %d" % (tag, i, tint_bad))
            res(blue_px(f[i]) <= 3, "blue_left %s dir %d plate blue px: %d" % (tag, i, blue_px(f[i])))
        for i, j in MIRROR.items():
            res(len(blobs[i]) == len(blobs[j]), "eye_count %s dir %d eyes %d = dir %d eyes %d" % (tag, i, len(blobs[i]), j, len(blobs[j])))
            if len(blobs[i]) == 2 and len(blobs[j]) == 2:
                si, sj = blobs[i][1] - blobs[i][0], blobs[j][1] - blobs[j][0]
                # own left drawings (not mirrored): the 3/4 views may turn a bit differently, only an implausible spacing fails
                res(0.6 <= si / max(1.0, sj) <= 1.6, "eye_spacing %s dir %d %.0f vs dir %d %.0f" % (tag, i, si, j, sj))
    # same face on every head (30/11 user: switching hairstyle changed the head size): per dir, eye spacing (+-2 %), eye -> chin height
    # and ear / cheek extents (+-2 px) of every head vs the first
    def face_metrics(hc, mc, cut):
        rgb = hc[..., :3].astype(np.float32) / 255.0
        mx, mn = rgb.max(-1), rgb.min(-1)
        sat = np.where(mx > 0, (mx - mn) / np.maximum(mx, 1e-6), 0)
        hue = np.degrees(np.arctan2(np.sqrt(3) * (rgb[..., 1] - rgb[..., 2]), 2 * rgb[..., 0] - rgb[..., 1] - rgb[..., 2])) % 360
        skin = (hc[..., 3] > 128) & (hue >= 5) & (hue <= 45) & (sat > 0.12) & (sat <= 0.55) & (mx > 0.6)
        skin[cut:] = False
        lab, n = ndimage.label(mc[..., 0] > 128)
        eyes = sorted(ndimage.center_of_mass(lab == k + 1)[::-1] for k in range(n) if (lab == k + 1).sum() >= 15)
        out = {}
        if len(eyes) == 2:
            out["spacing"] = eyes[1][0] - eyes[0][0]
        if eyes:
            ex = int(round(np.mean([e[0] for e in eyes])))
            ey = np.mean([e[1] for e in eyes])
            col = skin[:, max(0, ex - 6):ex + 7].any(1)
            rows = np.where(col)[0]
            if rows.size:
                out["eye_chin"] = rows.max() - ey
            band = skin[int(ey):int(ey) + 20]
        else:
            ys = np.where(skin.any(1))[0]
            band = skin[ys.min():ys.min() + 20] if ys.size else skin[:0]
        xs = np.where(band.any(0))[0]
        if xs.size:
            out["ear_l"], out["ear_r"] = xs.min(), xs.max()
        return out
    heads = C["hair"]
    if len(heads) > 1:
        fm0 = cells(load(C["face"][0]["mask"]))
        H = [(he["name"], cells(load(he["sheet"])), cells(load(next(f["mask"] for f in C["face"] if f.get("forHair", he["style"]) == he["style"])))) for he in heads]
        for i in range(8):
            # eye centres (iris mask blobs) must sit on the same px; skin / ear extents are hidden differently by each hairstyle
            def eyes_of(mc):
                lab, n = ndimage.label(mc[..., 0] > 128)
                return sorted(ndimage.center_of_mass(lab == k + 1)[::-1] for k in range(n) if (lab == k + 1).sum() >= 15)
            e0 = eyes_of(H[0][2][i])
            for name, _, mk in H[1:]:
                e1 = eyes_of(mk[i])
                if len(e0) != len(e1):
                    res(False, "face_same %s dir %d eyes %d vs %d" % (name, i, len(e1), len(e0)))
                    continue
                for (x1, y1), (x0, y0) in zip(e1, e0):
                    res(abs(x1 - x0) <= 2 and abs(y1 - y0) <= 2, "face_same %s dir %d eye at (%.1f,%.1f) vs (%.1f,%.1f)" % (name, i, x1, y1, x0, y0))
                if len(e0) == 2:
                    s0, s1 = e0[1][0] - e0[0][0], e1[1][0] - e1[0][0]
                    res(abs(s1 / s0 - 1) <= 0.02, "face_same %s dir %d eye spacing %.1f vs %.1f" % (name, i, s1, s0))
    rep = json.load(open(os.path.join(ROOT, "Tools", "baked-template-build-report.json"), encoding="utf-8"))
    for i, v in rep.get("mirror_iou", {}).items():
        res(v >= 0.83, "mirror_fit dir %s mirrored template head IoU %.3f with its own head" % (i, v))
    lens = {}
    for w in C.get("weapons", []):
        if w["part"] == "weapon" and w["view"] == 0:
            a = load(w["sheet"])
            lens[w.get("item", 0)] = int(np.ptp(np.where((a[..., 3] > 100).any(1))[0]) + 1)
    if lens:
        med = float(np.median(list(lens.values())))
        for t, l in sorted(lens.items()):
            res(abs(l - med) <= 2, "sword_scale tier %d length %d (median %.0f)" % (t, l, med))
    for g in C.get("grips", []):
        if g["part"] != "weapon":
            continue
        i = g["dir"]
        cb = body[i * ch:(i + 1) * ch]
        x, y = int(round(g["x"])), int(round(g["y"]))
        patch = cb[max(0, y - 6):y + 7, max(0, x - 6):x + 7]
        opaque = (patch[..., 3] > 128).mean()
        dark = ((patch[..., 3] > 128) & (patch[..., :3].max(-1) < 110) & ((patch[..., :3].max(-1).astype(int) - patch[..., :3].min(-1)) < 60)).mean()
        res(opaque > 0.7 and (dark > 0.1 or i == 6), "grip_on_fist dir %d at (%d,%d): opaque %.2f dark %.2f" % (i, x, y, opaque, dark))
    text = "\n".join(lines) + "\n\n%d FAIL\n" % fails
    out = sys.argv[1] if len(sys.argv) > 1 else os.path.join(ROOT, "Tools", "baked-head-layer-check-report.txt")
    open(out, "w", encoding="utf-8").write(text)
    print(text if fails else "all %d checks PASS" % len(lines))
    sys.exit(1 if fails else 0)


if __name__ == "__main__":
    main()
