"""Clockwork Outskirts east road to Galecrest Frontier (05/12/2026): pastes ChatGPT's edit of the east-edge crop (tiles x 63-72, y 11-17: the stone path from the
plaza stair now branches east to the map edge between two Sagittarius nomad posts) into the installed Clockwork ground chunks + minimap + full jpg.
Rigid only (affine ECC onto the crop, docs/map-design-rules.md Sổ lỗi 04/12: no optical flow), tone matched to the crop, feathered 0.6 tile on the three inner sides.
Run AFTER `python Tools/build-willowbrook-village-painted.py install clockwork` (install rewrites the chunks without this patch), then `rows clockwork`.

    python Tools/clockwork-east-road-patch.py
"""
import os, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "libra", "clockwork-outskirts")
TILES = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
X0, Y0, X1, Y1 = 63, 11, 72, 17          # tiles of the crop sent to ChatGPT (clockwork-east-road-layout-2.png)
T = 64


def main():
    import cv2
    sys.argv = [sys.argv[0], "grid", "clockwork"]
    sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
    import importlib.util
    spec = importlib.util.spec_from_file_location("bwv", os.path.join(ROOT, "Tools", "build-willowbrook-village-painted.py"))
    bwv = importlib.util.module_from_spec(spec); spec.loader.exec_module(bwv)
    rows, cols = bwv.CHUNKS
    chunks = [[np.asarray(Image.open(os.path.join(TILES, "%s-r%dc%d.png" % (bwv.NAME, r, c))).convert("RGB")) for c in range(cols)] for r in range(rows)]
    g = np.concatenate([np.concatenate(rr, axis=1) for rr in chunks], axis=0).astype(np.float32)
    w, h = (X1 - X0) * T, (Y1 - Y0) * T
    crop = g[Y0 * T:Y1 * T, X0 * T:X1 * T]
    red = np.asarray(Image.open(os.path.join(SRC, "clockwork-east-road-chatgpt-2.png")).convert("RGB").resize((w, h), Image.LANCZOS)).astype(np.float32)
    A = cv2.GaussianBlur(cv2.cvtColor(crop.astype(np.uint8), cv2.COLOR_RGB2GRAY), (0, 0), 2).astype(np.float32)
    B = cv2.GaussianBlur(cv2.cvtColor(red.astype(np.uint8), cv2.COLOR_RGB2GRAY), (0, 0), 2).astype(np.float32)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        _, M = cv2.findTransformECC(A, B, M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 200, 1e-5), None, 5)
    except cv2.error:
        pass
    if abs(M[0, 0] - 1) > 0.08 or abs(M[1, 1] - 1) > 0.08 or abs(M[0, 2]) > 40 or abs(M[1, 2]) > 40: M = np.eye(2, 3, dtype=np.float32)
    print("affine", np.round(M, 3).tolist())
    red = cv2.warpAffine(red, M, (w, h), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    red = (red - red.mean((0, 1))) / (red.std((0, 1)) + 1e-3) * crop.std((0, 1)) + crop.mean((0, 1))
    f = 0.6 * T
    xs = np.arange(w, dtype=np.float32) + 0.5; ys = np.arange(h, dtype=np.float32) + 0.5
    mx = np.clip(xs / f, 0, 1)                              # left edge feathered, right edge = map edge (hard)
    my = np.clip(np.minimum(ys, h - ys) / f, 0, 1)
    m = (my[:, None] * mx[None, :])[..., None]; m = m * m * (3 - 2 * m)
    g[Y0 * T:Y1 * T, X0 * T:X1 * T] = crop * (1 - m) + red * m
    bwv.write_ground(Image.fromarray(np.clip(g, 0, 255).astype(np.uint8)))


if __name__ == "__main__":
    main()
