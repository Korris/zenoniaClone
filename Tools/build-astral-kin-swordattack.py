#!/usr/bin/env python3
"""Inspect/build six-frame Warrior Lion sword-attack sheets.

Uses the exact runtime sword texture and grip pivot from the Astral Kin data.
Sprite VFX are intentionally not included.
"""

from pathlib import Path
import sys

import cv2
import numpy as np
from PIL import Image, ImageDraw


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets/ArtLibrary/astral-kin/attack"
RES = ROOT / "Assets/Resources"
CELL = 512
COLS = 3


def glove_mask(cell: np.ndarray) -> np.ndarray:
    r, g, b, a = [cell[:, :, i].astype(np.int16) for i in range(4)]
    return ((a > 150) & (r > 55) & (r < 170) & (g > 28) & (g < 110)
            & (b > 18) & (b < 90) & (r - b > 25) & (r - g > 12))


def inspect(direction: str) -> None:
    sheet_path = ART / f"warrior-lion-swordattack-{direction}-body-v2-cutout.png"
    sheet = np.asarray(Image.open(sheet_path).convert("RGBA"))
    if sheet.shape[:2] != (CELL * 2, CELL * COLS):
        raise ValueError(f"Expected 1536x1024, got {sheet.shape[1]}x{sheet.shape[0]}")
    print(direction)
    for f in range(6):
        x0, y0 = (f % COLS) * CELL, (f // COLS) * CELL
        cell = sheet[y0:y0 + CELL, x0:x0 + CELL]
        alpha = cell[:, :, 3]
        ys, xs = np.where(alpha > 128)
        n, comps, stats, centers = cv2.connectedComponentsWithStats(glove_mask(cell).astype(np.uint8), 8)
        hands = []
        for j in range(1, n):
            x, y, w, h, area = (int(v) for v in stats[j])
            if area >= 40:
                hands.append((area, round(float(centers[j][0]), 1), round(float(centers[j][1]), 1), (x, y, w, h)))
        hands.sort(reverse=True)
        bbox = (int(xs.min()), int(ys.min()), int(xs.max() + 1), int(ys.max() + 1))
        print(f"  f{f}: silhouette={bbox}, soleY={int(ys.max())}, gloveCandidates={hands[:8]}")


if __name__ == "__main__":
    direction = sys.argv[1] if len(sys.argv) > 1 else "inspect"
    for d in ("left", "right") if direction == "inspect" else (direction,):
        inspect(d)
