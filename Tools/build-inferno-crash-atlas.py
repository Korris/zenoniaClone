"""Cut ChatGPT's Inferno Crash V2 pieces sheet (4x3, 12 painted fire pieces, RGBA) and pack them into one clean atlas (19/12/2026).

Each cell keeps its main painted blob (alpha > 24 plus blobs that are big or near it; the faint haze round it is dropped), is trimmed and
scaled to fit an atlas cell (aspect kept, PAD px so mip levels do not bleed), colour is bled under the transparent pixels.
Writes Assets/Resources/Sprites/classes/warrior/fx/inferno-crash/inferno-crash-atlas.png and prints each piece's UV rect
(left, bottom, right, top; y up as Unity samples) + its aspect for InfernoCrashArt.cs.

Usage:  python Tools/build-inferno-crash-atlas.py
"""
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

ROOT = Path(__file__).resolve().parents[1]
SHEET = ROOT / "docs/reference/inferno-crash-v2/inferno-crash-v2-pieces-chatgpt.png"
OUT = ROOT / "Assets/Resources/Sprites/classes/warrior/fx/inferno-crash"
NAMES = ["launch-flame", "sword-trail", "small-slash", "ground-impact",
         "wave-arc", "fissure", "flame-tongue", "burst-140",
         "crown-finale", "ember-shard", "coal-chip", "ash-smoke"]
COLS, ROWS = 4, 3
CELL_W, CELL_H = 512, 341   # atlas cell (2048 x 1023 -> padded to 2048 x 1024)
PAD = 8
ALPHA_MIN = 24
KEEP_FRACTION = 0.03


def clean(cell: np.ndarray, soft: bool) -> np.ndarray:
    """Keep the main blob (+ big / near ones); soft = the smoke, whose alpha is low everywhere."""
    solid = cell[..., 3] > (6 if soft else ALPHA_MIN)
    labels, n = ndimage.label(ndimage.binary_dilation(solid, iterations=2))
    if n == 0:
        return cell
    sizes = ndimage.sum(solid, labels, range(1, n + 1))
    main = int(np.argmax(sizes)) + 1
    keep = np.zeros(n + 1, bool)
    keep[main] = True
    near = ndimage.binary_dilation(labels == main, iterations=14)
    for i, s in enumerate(sizes, start=1):
        if s >= sizes[main - 1] * KEEP_FRACTION or (near & (labels == i)).any():
            keep[i] = True
    mask = ndimage.binary_dilation(keep[labels], iterations=3)
    out = cell.copy()
    out[~mask, 3] = 0
    if not soft:  # kill the wide low-alpha haze round the art: it would read as a dirty box on snow
        out[..., 3] = np.where(out[..., 3] < 14, 0, out[..., 3])
    return out


def trim(cell: np.ndarray) -> np.ndarray:
    ys, xs = np.where(cell[..., 3] > 8)
    return cell[ys.min():ys.max() + 1, xs.min():xs.max() + 1]


def main() -> None:
    sheet = np.array(Image.open(SHEET).convert("RGBA")).astype(np.float32)
    h, w = sheet.shape[:2]
    OUT.mkdir(parents=True, exist_ok=True)
    atlas = Image.new("RGBA", (CELL_W * COLS, 1024), (0, 0, 0, 0))
    for k, name in enumerate(NAMES):
        r, c = divmod(k, COLS)
        cell = sheet[r * h // ROWS:(r + 1) * h // ROWS, c * w // COLS:(c + 1) * w // COLS]
        piece = trim(clean(cell, name == "ash-smoke"))
        img = Image.fromarray(piece.astype(np.uint8), "RGBA")
        s = min((CELL_W - 2 * PAD) / img.width, (CELL_H - 2 * PAD) / img.height, 1.6)
        pw, ph = max(1, round(img.width * s)), max(1, round(img.height * s))
        img = img.resize((pw, ph), Image.LANCZOS)
        x0, y0 = c * CELL_W + (CELL_W - pw) // 2, r * CELL_H + (CELL_H - ph) // 2
        atlas.alpha_composite(img, (x0, y0))
        print(f'{name:14s} uv ({x0 / 2048:.4f}f, {1 - (y0 + ph) / 1024:.4f}f, {(x0 + pw) / 2048:.4f}f, {1 - y0 / 1024:.4f}f)  px {pw}x{ph}  aspect {pw / ph:.3f}')
    a = np.array(atlas).astype(np.float32)
    _, (iy, ix) = ndimage.distance_transform_edt(~(a[..., 3] > 0), return_indices=True)
    a[..., :3] = a[iy, ix, :3]  # colour bleed under transparent pixels (no black fringes in bilinear / mips)
    Image.fromarray(a.astype(np.uint8), "RGBA").save(OUT / "inferno-crash-atlas.png")


if __name__ == "__main__":
    main()
