"""Cut a ChatGPT 2x2 painted FX sheet (Cleric skills, 19/12/2026) into 4 trimmed transparent sprites.

Each cell keeps only the main painted object: alpha (or the #FF00FF key colour) -> mask, the largest connected blob plus any blob
that is big or near it, everything else (stray specks touching the cell borders) cleared, then trimmed with a small margin.

Usage:
  python Tools/cut-cleric-painted-fx-sheet.py <sheet.png> <out-dir> <name-top-left> <name-top-right> <name-bottom-left> <name-bottom-right>
"""
import sys
from pathlib import Path

import numpy as np
from PIL import Image
from scipy import ndimage

MARGIN = 6          # px kept round the trimmed object
KEEP_FRACTION = 0.04  # extra blobs at least this share of the main blob survive (feather tips, petals)


def to_rgba(img: Image.Image) -> np.ndarray:
    a = np.array(img.convert("RGBA")).astype(np.float32)
    if a[..., 3].min() > 250:  # opaque sheet: key out magenta
        rgb = a[..., :3]
        dist = np.sqrt(((rgb - np.array([255, 0, 255])) ** 2).sum(-1))
        a[..., 3] = np.clip((dist - 60) / 80, 0, 1) * 255
    return a


def clean_cell(cell: np.ndarray) -> np.ndarray:
    solid = cell[..., 3] > 24
    labels, n = ndimage.label(solid)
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
    mask = keep[labels]
    mask = ndimage.binary_dilation(mask, iterations=2)  # keep the soft alpha fringe of the kept blobs
    out = cell.copy()
    out[~mask, 3] = 0
    return out


def trim(cell: np.ndarray) -> np.ndarray:
    ys, xs = np.where(cell[..., 3] > 8)
    if len(xs) == 0:
        return cell
    y0, y1 = max(0, ys.min() - MARGIN), min(cell.shape[0], ys.max() + 1 + MARGIN)
    x0, x1 = max(0, xs.min() - MARGIN), min(cell.shape[1], xs.max() + 1 + MARGIN)
    return cell[y0:y1, x0:x1]


def main() -> None:
    if len(sys.argv) != 7:
        sys.exit(__doc__)
    sheet, out_dir, names = Path(sys.argv[1]), Path(sys.argv[2]), sys.argv[3:]
    out_dir.mkdir(parents=True, exist_ok=True)
    a = to_rgba(Image.open(sheet))
    h, w = a.shape[:2]
    for k, name in enumerate(names):
        r, c = divmod(k, 2)
        cell = a[r * h // 2:(r + 1) * h // 2, c * w // 2:(c + 1) * w // 2]
        piece = trim(clean_cell(cell))
        Image.fromarray(piece.astype(np.uint8), "RGBA").save(out_dir / f"{name}.png")
        print(f"{name}: {piece.shape[1]}x{piece.shape[0]}")


if __name__ == "__main__":
    main()
