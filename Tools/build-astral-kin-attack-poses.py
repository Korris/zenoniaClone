#!/usr/bin/env python3
"""Normalize generated 4x2 Astral Kin Warrior Lion attack pose sheets.

The image generator does not honor exact pixel dimensions, so this tool crops its
4x2 layout by proportional cell boundaries and resizes each cell uniformly into
the chosen 420x512 runtime-ready frame size. It preserves transparency and frame
order. It does not add weapons or attack VFX.
"""

from pathlib import Path
import cv2
import numpy as np
from PIL import Image


ROOT = Path(__file__).resolve().parents[1]
ART = ROOT / "Assets/ArtLibrary/astral-kin/attack"
FRAME_W, FRAME_H = 420, 512
COLS, ROWS = 4, 2
FIGURE_H, SOLE_Y = 430, 480


def normalize(direction: str) -> None:
    src = ART / f"warrior-lion-attack-{direction}-poses-v1-raw.png"
    dst = ART / f"warrior-lion-attack-{direction}-4x2-v1.png"
    sheet = Image.open(src).convert("RGBA")
    output = Image.new("RGBA", (FRAME_W * COLS, FRAME_H * ROWS), (0, 0, 0, 0))
    rgba = np.asarray(sheet)
    count, labels, stats, centroids = cv2.connectedComponentsWithStats(
        (rgba[:, :, 3] > 0).astype(np.uint8), connectivity=8
    )
    slots: dict[tuple[int, int], list[tuple[int, int]]] = {}
    for label in range(1, count):
        x, y, w, h, area = (int(v) for v in stats[label])
        if area < 5000:
            continue
        cx, cy = centroids[label]
        col = min(COLS - 1, int(cx * COLS / sheet.width))
        row = min(ROWS - 1, int(cy * ROWS / sheet.height))
        slots.setdefault((row, col), []).append((area, label))

    for row in range(ROWS):
        for col in range(COLS):
            candidates = slots.get((row, col), [])
            if not candidates:
                raise ValueError(f"No character silhouette in {direction} row={row} col={col}")
            _, label = max(candidates)
            x, y, w, h, _ = (int(v) for v in stats[label])
            rgba_crop = rgba[y:y + h, x:x + w].copy()
            rgba_crop[labels[y:y + h, x:x + w] != label, 3] = 0
            frame = Image.fromarray(rgba_crop, "RGBA")
            scale = min(FIGURE_H / h, (FRAME_W - 20) / w)
            size = (round(w * scale), round(h * scale))
            frame = frame.resize(size, Image.Resampling.LANCZOS)
            px = (FRAME_W - size[0]) // 2
            py = SOLE_Y - size[1]
            output.alpha_composite(frame, (col * FRAME_W + px, row * FRAME_H + py))
    output.save(dst, optimize=True)
    print(f"{dst.relative_to(ROOT)} {output.size} RGBA")


if __name__ == "__main__":
    for facing in ("left", "right"):
        normalize(facing)
