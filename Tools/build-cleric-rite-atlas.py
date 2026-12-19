"""Pack the cut ChatGPT pieces of a Cleric painted skill into one clean atlas for a batched rite material (19/12/2026).

The cut pieces (Tools/cut-cleric-painted-fx-sheet.py, already cleaned of the sheet's stray specks) are scaled to fit a grid cell
(aspect kept, 10 px padding so mip levels do not bleed) and written to Assets/Resources/Sprites/classes/cleric/fx/<skill>-atlas.png.
The broken chain is split at its crack into a left and a right half (they fly apart at the cleanse).
Prints each piece's UV rect (left, bottom, right, top; y up as Unity samples) and its size in atlas px for the C# tables
(PhoenixRebirth.cs / HolyBellRite.cs, ClericRiteArt.cs).

Usage:
  python Tools/build-cleric-rite-atlas.py
"""
from pathlib import Path

import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
FX = ROOT / "Assets/Resources/Sprites/classes/cleric/fx"
SIZE = 1024
PAD = 10
SETS = {
    "divine-ascension": (2, ["phoenix-spread", "phoenix-folded", "lotus-bud", "lotus-bloom"]),
    "purification": (3, ["bell", "chain-left", "chain-right", "crystal-seal", "water-ribbon"]),
}


def split_chain(img: Image.Image) -> dict:
    """Two halves of the broken chain, cut at the emptiest column of its middle third (the crack)."""
    a = np.array(img)
    cover = (a[..., 3] > 40).sum(0)
    w = a.shape[1]
    lo, hi = int(w * 0.35), int(w * 0.65)
    cut = lo + int(np.argmin(cover[lo:hi]))
    halves = {}
    for name, part in (("chain-left", a[:, :cut]), ("chain-right", a[:, cut:])):
        ys, xs = np.where(part[..., 3] > 8)
        halves[name] = Image.fromarray(part[ys.min():ys.max() + 1, xs.min():xs.max() + 1])
    print(f"chain crack at x={cut} of {w}")
    return halves


def build(skill: str, cols: int, names: list) -> None:
    pieces = {}
    for n in names:
        p = FX / skill / f"{n}.png"
        if p.exists():
            pieces[n] = Image.open(p).convert("RGBA")
    if "chain-left" in names:
        pieces.update(split_chain(Image.open(FX / skill / "broken-chain.png").convert("RGBA")))
    rows = (len(names) + cols - 1) // cols
    cw, ch = SIZE // cols, SIZE // rows
    atlas = Image.new("RGBA", (SIZE, SIZE), (0, 0, 0, 0))
    print(f"--- {skill}-atlas.png {SIZE}x{SIZE}")
    for k, n in enumerate(names):
        img = pieces[n]
        s = min((cw - 2 * PAD) / img.width, (ch - 2 * PAD) / img.height)
        w, h = max(1, round(img.width * s)), max(1, round(img.height * s))
        img = img.resize((w, h), Image.LANCZOS)
        c, r = k % cols, k // cols
        x0 = c * cw + (cw - w) // 2
        y0 = r * ch + (ch - h) // 2
        atlas.alpha_composite(img, (x0, y0))
        l, b, rt, t = x0 / SIZE, 1 - (y0 + h) / SIZE, (x0 + w) / SIZE, 1 - y0 / SIZE
        print(f'{n:15s} uv ({l:.4f}f, {b:.4f}f, {rt:.4f}f, {t:.4f}f)  px {w}x{h}')
    # colour bleed under transparent pixels: copy the nearest painted colour so bilinear / mips do not pull in black fringes
    a = np.array(atlas).astype(np.float32)
    solid = a[..., 3] > 0
    from scipy import ndimage
    _, (iy, ix) = ndimage.distance_transform_edt(~solid, return_indices=True)
    a[..., :3] = a[iy, ix, :3]
    Image.fromarray(a.astype(np.uint8), "RGBA").save(FX / f"{skill}-atlas.png")


def main() -> None:
    for skill, (cols, names) in SETS.items():
        build(skill, cols, names)


if __name__ == "__main__":
    main()
