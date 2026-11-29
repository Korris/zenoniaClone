"""Clean face layers for the Warrior Trickster modular idle (29/11/2026): two ways to get ONLY brows + eyes + mouth, tested on face 1's design
("Mischievous": red eyes, fang grin). Face 1 (trickster_modular_face.second_face) was cut out of ChatGPT's own redrawn bald head by region +
colour, so it carried a skin halo, collar / ear / jacket junk (sprite-rules Sổ lỗi 29/11). Both methods here build an alpha MATTE instead.

  refs        ref/face-ab-heads-3dir-x4.png: our EXACT blank heads (game body cells, dirs down / down-right / right, crop TILE around the
              head anchor, x UP lanczos) side by side on flat magenta, GAP px apart. Sent to ChatGPT for both methods.
  method A    (trickster_modular_face_ab_standalone) ChatGPT draws ONLY the features (no head / skin / ears / clothes) on flat #00FF00, same canvas + layout as the ref. Soft green key,
              skin-coloured leftovers dropped, scaled back by the canvas ratio, each tile refined so its eye centre sits on face 0's eyes.
  method B    ChatGPT adds the features ONTO the ref image. Each tile registered back (scale + shift, cv2.matchTemplate on the head with the
              face zone masked out), then a DIFFERENCE MATTE against our own blank head S: alpha from |C - S| (ramp T0..T1), colour
              F = S + (C - S) / alpha, so F over S gives back exactly what ChatGPT painted and plain skin gives alpha 0 (no halo). Only inside
              the face zone (head skin, eroded, ears / outline / clothes excluded).
Both return 8 head-anchor cells (back dirs empty, left dirs = trickster_modular_face.mirror_left).
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import trickster_modular_core as core

TILE_W, TILE_H, UP, GAP = 180, 175, 4, 60  # crop around the anchor: x - 90 .. + 90, y - 90 .. + 85
DIRS = (0, 1, 2)
ART = os.path.join(core.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-modular")
REF = os.path.join(ART, "ref/face-ab-heads-3dir-x4.png")
SRC_A = os.path.join(ART, "src/trickster-face1-methodA-3dir-chatgpt-1.png")
SRC_B = os.path.join(ART, "src/trickster-face1-methodB-3dir-chatgpt-1.png")
MAGENTA = (255, 0, 255)


def tile_origin(anchor):
    return int(anchor[0] - 90), int(anchor[1] - 90)


def sheet_size():
    return 3 * TILE_W * UP + 4 * GAP, TILE_H * UP + 2 * GAP


def tile_box(j):
    """(x, y) of tile j in the ref sheet."""
    return GAP + j * (TILE_W * UP + GAP), GAP


def head_tiles(bodies, anchors):
    """Blank head tiles (game px, RGBA) for DIRS."""
    out = []
    for d in DIRS:
        x0, y0 = tile_origin(anchors[d])
        out.append(bodies[d][y0:y0 + TILE_H, x0:x0 + TILE_W].copy())
    return out


def ref_sheet(bodies, anchors):
    """The ref image (RGB on magenta) + the upscaled tiles (RGBA)."""
    W, H = sheet_size()
    sheet = Image.new("RGBA", (W, H), MAGENTA + (255,))
    ups = []
    for j, t in enumerate(head_tiles(bodies, anchors)):
        u = core.resize(t, UP, Image.LANCZOS)
        ups.append(u)
        sheet.alpha_composite(Image.fromarray(u, "RGBA"), tile_box(j))
    return sheet.convert("RGB"), ups


def write_refs(bodies, anchors, path=REF):
    img, _ = ref_sheet(bodies, anchors)
    img.save(path)
    print("wrote", path, img.size)


def face_zone(tile_up, eb_up, up_px=40, dn_px=36, chin_cut=False):
    """Bool mask (upscaled tile px) where face features may be: head skin interior near the eye line, ears / outline / neck excluded."""
    a = tile_up[..., 3] > 128
    inner = ndimage.binary_erosion(a, iterations=2 * UP)
    ey, ex0, ex1 = eb_up
    box = np.zeros(a.shape, bool)
    box[max(0, int(ey - up_px * UP)):int(ey + dn_px * UP), max(0, int(ex0 - 14 * UP)):int(ex1 + 14 * UP)] = True
    zone = inner & box
    if not chin_cut:  # face 3 keeps its 29/11 03:10 zone
        return zone
    # 29/11: never below the chin outline (a deeper zone reached the hoodie): per column, cut from the first dark outline pixel 24 px under the eyes
    rgb = tile_up[..., :3].astype(float)
    dark = (rgb @ np.array([0.299, 0.587, 0.114]) < 110) & a
    y0 = int(ey + 24 * UP)
    for x in np.where(zone.any(0))[0]:
        hit = np.where(dark[y0:, x])[0]
        if len(hit):
            zone[max(0, y0 + hit[0] - UP):, x] = False
    return zone


def eb_tile(eye_box, anchor):
    """face 0's eye box (cell px) -> upscaled tile px."""
    x0, y0 = tile_origin(anchor)
    ey, ex0, ex1 = eye_box
    return (ey - y0) * UP, (ex0 - x0) * UP, (ex1 - x0) * UP


def down_to_cell(rgba_up, anchor, cell_around):
    """Upscaled-tile RGBA matte -> head-anchor cell at game px (premultiplied box downscale, no fringe)."""
    f = rgba_up.astype(float)
    a = f[..., 3:4] / 255.0
    pm = np.dstack([f[..., :3] * a, a * 255.0]).astype(np.float32)
    small = np.dstack([np.array(Image.fromarray(pm[..., i]).resize((TILE_W, TILE_H), Image.BOX)) for i in range(4)])
    al = small[..., 3]
    rgb = small[..., :3] / np.maximum(al[..., None] / 255.0, 1e-4)
    t = np.dstack([np.clip(rgb, 0, 255), np.where(al < 10, 0, al)]).astype(np.uint8)
    x0, y0 = tile_origin(anchor)
    full = np.zeros((y0 + TILE_H + 400, x0 + TILE_W + 400, 4), np.uint8)
    full[y0:y0 + TILE_H, x0:x0 + TILE_W] = t
    return cell_around(full, full[..., 3] > 0, anchor)


def clean_alpha(alpha, min_px):
    """Drop specks: components of alpha > 0.25 smaller than min_px (upscaled px), and everything not touching a kept component."""
    lab, n = ndimage.label(alpha > 0.25)
    if not n:
        return alpha * 0
    sizes = ndimage.sum(np.ones_like(alpha), lab, range(1, n + 1))
    keep = np.isin(lab, np.where(sizes >= min_px)[0] + 1)
    grow = ndimage.binary_dilation(keep, iterations=2 * UP)
    return np.where(grow, alpha, 0)


def _to_sheet(path):
    """ChatGPT image (RGB float) resized to the ref sheet's canvas (it keeps the layout but not the pixel size)."""
    im = Image.open(path).convert("RGB")
    W, H = sheet_size()
    if abs(im.width / im.height - W / H) > 0.12 * W / H:
        print("  warning: aspect %.2f vs ref %.2f (layout changed?)" % (im.width / im.height, W / H))
    return np.array(im.resize((W, H), Image.LANCZOS)).astype(float)


def drop_border_pieces(alpha, zone, band=3, frac=0.3):
    """Drop matte pieces hugging the face zone's edge (ChatGPT re-drew the chin / jaw line there: not a feature)."""
    edge = zone & ~ndimage.binary_erosion(zone, iterations=band * UP)
    lab, n = ndimage.label(alpha > 0.25)
    out = alpha.copy()
    for i in range(1, n + 1):
        m = lab == i
        if (m & edge).sum() > frac * m.sum():
            out[ndimage.binary_dilation(m, iterations=UP)] = 0
    return out


def red_iris_up(C):
    """Face 1's red iris on the upscaled ChatGPT tile (float RGB)."""
    return (C[..., 0] > C[..., 1] + 70) & (C[..., 0] > C[..., 2] + 50) & (C[..., 0] > 140)


def blue_iris_up(C):
    """Faces 4-8: the iris ChatGPT painted Sapphire Blue (the game dyes it, trickster_modular_face_eyes)."""
    return (C[..., 2] > C[..., 0] + 45) & (C[..., 2] > C[..., 1] + 10) & (C[..., 2] > 80)


def eye_interior(alpha, C, is_iris=red_iris_up):
    """Bool: inside each eye (lash line + iris + white), closed 1 px and hole-filled; only pieces that hold iris pixels."""
    m = ndimage.binary_closing(alpha > 0.4, iterations=UP)
    m = ndimage.binary_fill_holes(m)
    iris = is_iris(C)
    lab, n = ndimage.label(m)
    keep = np.unique(lab[iris & m])
    return np.isin(lab, keep[keep > 0])


def _register(O, ref_up, zone, x, y):
    """Best (score, scale, x, y, scaled O) mapping the ref tile at (x, y) of the sheet onto ChatGPT's sheet O: edge images, face zone masked."""
    import cv2

    def edges(rgb):
        g = cv2.cvtColor(np.clip(rgb, 0, 255).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
        return cv2.magnitude(cv2.Sobel(g, cv2.CV_32F, 1, 0), cv2.Sobel(g, cv2.CV_32F, 0, 1))
    mask = (ref_up[..., 3] > 128) & ~ndimage.binary_dilation(zone, iterations=8)
    mask = ndimage.binary_dilation(mask, iterations=6).astype(np.uint8)  # keep the head outline / ear edges in
    T = edges(np.where(ref_up[..., 3:4] > 128, ref_up[..., :3], MAGENTA))
    best = None
    m = 120
    for k in np.arange(0.90, 1.101, 0.01):
        S = cv2.resize(O.astype(np.float32), None, fx=k, fy=k, interpolation=cv2.INTER_AREA if k < 1 else cv2.INTER_CUBIC)
        cx, cy = int(x * k), int(y * k)
        x0, y0 = max(0, cx - m), max(0, cy - m)
        win = S[y0:cy + ref_up.shape[0] + m, x0:cx + ref_up.shape[1] + m]
        if win.shape[0] < T.shape[0] or win.shape[1] < T.shape[1]:
            continue
        res = cv2.matchTemplate(edges(win), T, cv2.TM_CCORR_NORMED, mask=mask)
        _, mv, _, ml = cv2.minMaxLoc(res)
        if best is None or mv > best[0]:
            best = (mv, k, x0 + ml[0], y0 + ml[1], S)
    return best


def method_b(bodies, anchors, eye_boxes, cell_around, t0=34.0, t1=85.0, src=SRC_B, is_iris=red_iris_up, tag="B", up_px=40, dn_px=36, min_px=20):
    """3 head-anchor cells from ChatGPT's features painted ONTO our exact heads (difference matte), or None while missing.
    src: ChatGPT's edit of the head ref (face 3 = face 1's design; faces 4-8 = the 29/11 new designs on the repaired-body ref)."""
    if not os.path.exists(src):
        return None
    O = _to_sheet(src)
    _, ups = ref_sheet(bodies, anchors)
    cells = []
    for j, d in enumerate(DIRS):
        ref = ups[j]
        zone = face_zone(ref, eb_tile(eye_boxes[d], anchors[d]), up_px, dn_px, min_px != 20)  # up_px 54 for the 29/11 faces: Cheerful's arched brows sit high
        x, y = tile_box(j)
        mv, k, mx, my, S_img = _register(O, ref, zone, x, y)
        C = S_img[my:my + ref.shape[0], mx:mx + ref.shape[1]].astype(float)
        S = ref[..., :3].astype(float)
        head = (ref[..., 3] > 128) & ~ndimage.binary_dilation(zone, iterations=6)
        C = C - np.median((C - S)[head], axis=0)  # global tone shift of the re-render
        dlt = ndimage.gaussian_filter(np.sqrt(((C - S) ** 2).sum(-1)), 1.2)
        a_diff = np.clip((dlt - t0) / (t1 - t0), 0, 1)
        lum = lambda x: x @ np.array([0.299, 0.587, 0.114])
        white = (C.min(-1) > 195) & (C.max(-1) - C.min(-1) < 42)  # near-neutral white (eye whites, fangs), never the warm cheek
        a_white = np.clip((lum(C) - lum(S) - 4.0) / 8.0, 0, 1) * white  # low contrast to skin, but brighter: opaque, not unmixed
        alpha = clean_alpha(drop_border_pieces(np.maximum(a_diff, a_white) * zone, zone), min_px * UP * UP)  # min_px game px: 10 for the 29/11 faces (a thin smile breaks in halves)
        F = S + (C - S) / np.maximum(alpha, 1e-3)[..., None]  # unmix: F over our own skin S gives back ChatGPT's pixel
        F = np.where((a_white >= a_diff)[..., None] & white[..., None], C, F)  # whites keep ChatGPT's colour (mirrored dirs sit on other skin)
        solid = eye_interior(alpha, C, is_iris)  # the whole eye opaque: its pink-shaded white is half-matted otherwise (streaks on the mirrored dirs)
        alpha = np.where(solid, 1.0, alpha)
        F = np.where(solid[..., None], C, F)
        t = np.dstack([np.clip(F, 0, 255), alpha * 255.0])
        cells.append(down_to_cell(t.astype(np.uint8), anchors[d], cell_around))
        print("face %s dir %d: scale %.2f, shift %+d %+d, match %.3f, %d px" % (tag, d, k, mx - int(x * k), my - int(y * k), mv,
                                                                            int((cells[-1][..., 3] > 128).sum())))
    return cells


def clip_to_head(cells, bodies, anchors, cell_around):
    """Face cells limited to the body's silhouette (1 px inside): a feature never pokes out past the cheek / profile line (method A's side
    mouth, the mirrored 3/4 far eye)."""
    out = []
    for d, c in enumerate(cells):
        body = cell_around(bodies[d], bodies[d][..., 3] > 0, anchors[d])
        inside = ndimage.binary_erosion(body[..., 3] > 128, iterations=1)
        c = c.copy()
        c[..., 3] = np.where(inside, c[..., 3], 0)
        out.append(c)
    return out
