"""Pack ChatGPT's 9 Inferno Crash V5 "Ember Shockwave" flipbook sheets (docs/reference/inferno-crash-v2/v5/inferno-v5-0N-*.png, square, 4x4 cells,
black bg) into ONE 3072x3072 atlas (each sheet resized to 1024, cells 256 exact) so a whole cast is a single material / draw call.

Layout (sheet index s = file number - 1): sheet s sits at column s % 3, row s // 3 (row 0 = top of the image), cell (c, r) inside it read
left->right, top->bottom. Must match InfernoCrashArt.FrameRect.
Writes Assets/Resources/Sprites/classes/warrior/fx/inferno-crash/inferno-flipbook-atlas.png (RGB, opaque black = nothing; the shader keys alpha
from brightness). The faint non-black haze ChatGPT leaves in the background is crushed to 0.

Usage:  python Tools/build-inferno-flipbook-atlas.py
"""
from pathlib import Path

from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
SRC = ROOT / "docs/reference/inferno-crash-v2/v5"
OUT = ROOT / "Assets/Resources/Sprites/classes/warrior/fx/inferno-crash/inferno-flipbook-atlas.png"
SHEETS = ["inferno-v5-01-ember-leap-trail.png", "inferno-v5-02-ground-impact-shockwave.png", "inferno-v5-03-sword-impact-burst.png",
          "inferno-v5-04-flame-crescent-slash.png", "inferno-v5-05-rising-flame-slash.png", "inferno-v5-06-inferno-final-ring.png",
          "inferno-v5-07-snow-dust-burst.png", "inferno-v5-08-heat-steam-dissolve.png", "inferno-v5-09-flying-ember.png"]
SHEET, CELL = 1024, 256


def main() -> None:
    atlas = Image.new("RGB", (3 * SHEET, 3 * SHEET), (0, 0, 0))
    for s, name in enumerate(SHEETS):
        im = Image.open(SRC / name).convert("RGB")
        assert im.width == im.height, (name, im.size)
        im = im.resize((SHEET, SHEET), Image.LANCZOS)
        im = im.point(lambda v: 0 if v < 6 else v)          # crush the near-black haze (it made rectangles round each cell)
        atlas.paste(im, ((s % 3) * SHEET, (s // 3) * SHEET))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    atlas.save(OUT)
    print("wrote", OUT, atlas.size)


if __name__ == "__main__":
    main()
