"""Gilded Dunes "Egypt" patch (07/12/2026, user: "thành phố đang sống kiểu Ả Rập, tàn tích cổ ngoài sa mạc kiểu Ai Cập"): the Lion King's
Necropolis (fallen lion + mausoleum colonnade) becomes a ruined step-pyramid cluster (ChatGPT, chat "Thiết kế bản đồ Necropolis"
https://chatgpt.com/c/6b168b64-4d90-83ec-a161-d043c96ed599). ChatGPT edited a crop of the installed ground in place
(Assets/ArtLibrary/maps/leo/gilded-dunes/egypt-necropolis/gilded-dunes-necropolis-layout-x12y20.png = tiles x 12-54, y 20-48 at 1536 x 1024);
this script aligns the edit (rigid affine ECC), matches its tone to the original crop on the kept edge band, and pastes it inside POLY with a soft edge
over the PRE-EGYPT ground (Assets/ArtLibrary/maps/leo/gilded-dunes/backup-pre-egypt/gilded-dunes-ground-full.jpg), then writes the full ground,
the game chunks and the minimap exactly like Tools/build-willowbrook-village-painted.py (write_ground).

    python Tools/gilded_dunes_egypt_patch.py     # after any re-install of the Dunes ground (install dunes), run this again

Then: python Tools/build-willowbrook-village-painted.py rows dunes ; python Tools/gilded_dunes_occluders.py
"""
import os

import numpy as np
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "leo", "gilded-dunes")
EDIT_DIR = os.path.join(SRC, "egypt-necropolis")
BASE = os.path.join(SRC, "backup-pre-egypt", "gilded-dunes-ground-full.jpg")
FULL = os.path.join(SRC, "ground", "gilded-dunes-ground-full.jpg")
TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
REF = os.path.join(ROOT, "docs", "reference", "world-design", "leo-solara-desert", "gilded-dunes")
NAME = "gilded-dunes-ground"
W, H, T = 72, 48, 64
CROP = (12, 20, 54, 48)                       # tiles of the crop sent to ChatGPT
FEATHER = 0.8                                 # tiles
# pasted area (tiles): everything ChatGPT redrew, inside the ~2-3 tile edge band it kept (roads / dunes line up there); the top-left corner dips
# to y 24.4 so the old half-buried stone arch at x 17-20, y 22-24 stays whole (ChatGPT review P1: the seam cut it)
POLY = [(14.6, 24.4), (21.2, 24.4), (21.2, 23.6), (33.6, 23.6), (33.6, 20.7), (48.6, 20.7), (48.6, 23.0), (52.6, 23.0), (52.6, 43.4), (14.6, 43.4)]
# ChatGPT review P0 (9,0/10): the temple door glowed like a portal (game rule: only real portals glow). Its fix (-chatgpt-2) re-rendered the whole crop,
# so only the door is taken from it, with a tight feather.
DOOR_EDIT = "gilded-dunes-necropolis-chatgpt-2.png"
DOOR_POLY = [(35.7, 27.25), (39.05, 27.25), (39.05, 30.75), (35.7, 30.75)]
DOOR_FEATHER = 0.25
EDIT = "gilded-dunes-necropolis-chatgpt-1.png"
# ChatGPT review P1: the old stone arch at the north-west seam (x 18-21, y 22-25) still looked cut -> ChatGPT repaired a crop of the COMPOSITE
# (tiles x 13-25, y 20-28, gilded-dunes-arch-seam-layout-x13y20.png) into a sand-buried arch; only the arch area is pasted back.
ARCH_EDIT = "gilded-dunes-arch-seam-chatgpt-1.png"
ARCH_CROP = (13, 20, 25, 28)
ARCH_POLY = [(17.3, 21.9), (22.2, 21.9), (22.2, 25.1), (17.3, 25.1)]
ARCH_FEATHER = 0.45


def warp_edit(path, orig):
    """Rigid affine ECC of a ChatGPT edit onto the original crop (1536-px layout), then ONE Lanczos remap from the native edit to crop px."""
    import cv2
    edit = Image.open(path).convert("RGB"); ch, cw = orig.shape[:2]
    lay = np.asarray(Image.fromarray(orig.astype(np.uint8)).resize((1536, 1024), Image.LANCZOS))
    red = np.asarray(edit.resize((1536, 1024), Image.LANCZOS))
    g = lambda a: cv2.GaussianBlur(cv2.cvtColor(a, cv2.COLOR_RGB2GRAY), (0, 0), 3).astype(np.float32)
    M = np.eye(2, 3, dtype=np.float32)
    _, M = cv2.findTransformECC(g(lay), g(red), M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), None, 5)
    assert abs(M[0, 0] - 1) < 0.03 and abs(M[1, 1] - 1) < 0.03 and abs(M[0, 2]) < 30 and abs(M[1, 2]) < 30, M
    print(os.path.basename(path), "affine", np.round(M, 3).tolist())
    s = cw / 1536.0
    xs, ys = np.meshgrid(np.arange(cw, dtype=np.float32), np.arange(ch, dtype=np.float32))
    qx = (M[0, 0] * xs + M[0, 1] * ys + M[0, 2] * s) * (edit.width / cw)
    qy = (M[1, 0] * xs + M[1, 1] * ys + M[1, 2] * s) * (edit.height / ch)
    return cv2.remap(np.asarray(edit), qx, qy, cv2.INTER_LANCZOS4, borderMode=cv2.BORDER_REFLECT).astype(np.float32)


def poly_mask(poly, cw, ch, feather):
    import cv2
    mi = Image.new("L", (cw, ch), 0)
    ImageDraw.Draw(mi).polygon([((x - CROP[0]) * T, (y - CROP[1]) * T) for x, y in poly], fill=255)
    hard = np.asarray(mi) > 0
    return hard, cv2.GaussianBlur(hard.astype(np.float32), (0, 0), feather * T / 2)


def main():
    import cv2
    base = np.asarray(Image.open(BASE).convert("RGB")).astype(np.float32)
    x0, y0, x1, y1 = (v * T for v in CROP)
    cw, ch = x1 - x0, y1 - y0
    orig = base[y0:y1, x0:x1]
    im = warp_edit(os.path.join(EDIT_DIR, EDIT), orig)
    hard, m = poly_mask(POLY, cw, ch, FEATHER)
    # tone: per-channel mean / std of the edit matched to the original on the band where both are kept (outside the hard polygon)
    band = ~hard
    im = (im - im[band].mean(0)) / (im[band].std(0) + 1e-3) * orig[band].std(0) + orig[band].mean(0)
    crop = orig * (1 - m[..., None]) + im * m[..., None]
    # the closed temple door from the second edit: tone matched on a 1-tile ring round the door against the first edit
    door = warp_edit(os.path.join(EDIT_DIR, DOOR_EDIT), orig)
    dh, dm = poly_mask(DOOR_POLY, cw, ch, DOOR_FEATHER)
    ring = cv2.dilate(dh.astype(np.uint8), np.ones((T, T), np.uint8)).astype(bool) & ~dh
    door = (door - door[ring].mean(0)) / (door[ring].std(0) + 1e-3) * crop[ring].std(0) + crop[ring].mean(0)
    crop = crop * (1 - dm[..., None]) + door * dm[..., None]
    out = base.copy()
    out[y0:y1, x0:x1] = crop
    # the sand-buried arch (edit of the composite): same warp, toned on a 1-tile ring, pasted in its own crop frame
    ax0, ay0, ax1, ay1 = (v * T for v in ARCH_CROP)
    comp = out[ay0:ay1, ax0:ax1].copy()
    arch = warp_edit(os.path.join(EDIT_DIR, ARCH_EDIT), comp)
    mi = Image.new("L", (ax1 - ax0, ay1 - ay0), 0)
    ImageDraw.Draw(mi).polygon([((x - ARCH_CROP[0]) * T, (y - ARCH_CROP[1]) * T) for x, y in ARCH_POLY], fill=255)
    ah = np.asarray(mi) > 0
    am = cv2.GaussianBlur(ah.astype(np.float32), (0, 0), ARCH_FEATHER * T / 2)
    ring = cv2.dilate(ah.astype(np.uint8), np.ones((T, T), np.uint8)).astype(bool) & ~ah
    arch = (arch - arch[ring].mean(0)) / (arch[ring].std(0) + 1e-3) * comp[ring].std(0) + comp[ring].mean(0)
    out[ay0:ay1, ax0:ax1] = comp * (1 - am[..., None]) + arch * am[..., None]
    gimg = Image.fromarray(np.clip(out, 0, 255).astype(np.uint8))
    rows, cols = 2, 3; cw2, ch2 = gimg.width // cols, gimg.height // rows
    for r in range(rows):
        for c in range(cols):
            o = os.path.join(TILES, "%s-r%dc%d.png" % (NAME, r, c)); gimg.crop((c * cw2, r * ch2, (c + 1) * cw2, (r + 1) * ch2)).save(o, optimize=True); print(o)
    gimg.resize((W * 12, H * 12), Image.LANCZOS).save(os.path.join(TILES, NAME + "-minimap.png"), optimize=True)
    gimg.save(FULL, quality=92); print(FULL)
    gimg.resize((1536, 1024), Image.LANCZOS).save(os.path.join(REF, "gilded-dunes-installed-ground.jpg"), quality=88)


if __name__ == "__main__":
    main()
