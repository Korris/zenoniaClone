"""Mechanic rabbit body sheets repainted in the Cozy Storybook V4.0 style (Mechanic V4 R4), 24/12/2026
(user: "làm cách 1 đi cho walk idle và attack trước"; rules: docs/world-art-direction-rules.md).

ChatGPT (pham tan) repaints a running sheet keeping its grid; the repaint never lands pixel-exact, and AstralRabbitMechanic reads
fixed atlas rects / feet / soles. So every pose is re-registered onto the OLD sheet: in each grid cell the figure is measured the
same way in old and new (alpha bbox height, feet = middle of the two widest runs just above the soles), the new figure is scaled to
the old height and moved so its feet land on the old feet, then pasted into a canvas of the old sheet's size.
Writes Assets/Resources/Sprites/astral-kin/mechanic-rabbit-<sheet>-r4.png (old file untouched; Delete / --v4-idle picks the R4 set)
and a check strip old | new per cell in docs/reference/art-direction/astral-kin-style-bible/mechanic-r4-sheets/check-<sheet>.png.
  python Tools/build-mechanic-r4-sheets.py stride <new-magenta.png>
  python Tools/build-mechanic-r4-sheets.py smash  <new-magenta.png>
"""
import importlib.util, os, sys
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location("v4", os.path.join(ROOT, "Tools", "build-astral-v4-idle-test.py"))
v4 = importlib.util.module_from_spec(spec); spec.loader.exec_module(v4)   # key(): magenta key that keeps purple / pink paint
au = v4.au
SPR = os.path.join(ROOT, "Assets/Resources/Sprites/astral-kin")
CHECK = os.path.join(ROOT, "docs/reference/art-direction/astral-kin-style-bible/mechanic-r4-sheets")
# Pose rects (x, y, w, h, top-left origin) exactly as AstralRabbitMechanic.BuildFrames reads them: stride in 1254 px, smash in 1536 px
RECTS = {
    "stride": [(95,0,320,398), (490,0,310,398), (891,0,320,398), (102,403,285,395), (490,403,300,395), (895,403,284,395),
               (48,804,315,423), (440,804,300,423), (842,804,315,423)],
    "smash": [(110,50,340,284), (625,0,250,334), (1040,53,338,305), (60,382,380,280), (620,336,268,326), (1012,391,430,274),
              (70,708,380,300), (610,659,265,349), (1010,721,410,287)],
}
REF_W = {"stride": 1254, "smash": 1536}


def measure(a):
    """alpha (H, W) -> (top, low, feet_x) or None: bbox top / bottom and the feet centre (two widest runs above the soles)."""
    ys, xs = np.where(a > 40)
    if len(ys) < 50:
        return None
    top, low = ys.min(), ys.max()
    rows_w = (a > 40).sum(axis=1)
    bot = max(y for y in range(top, low + 1) if rows_w[y] >= 0.12 * (xs.max() - xs.min() + 1))
    cols = np.where((a[max(top, bot - 40):bot + 1] > 40).any(axis=0))[0]
    runs = np.split(cols, np.where(np.diff(cols) > 1)[0] + 1)
    feet = np.concatenate(sorted(runs, key=len)[-2:])
    return top, low, bot, (feet.min() + feet.max()) / 2


def main():
    sheet, src = sys.argv[1], sys.argv[2]
    tag = sys.argv[3] if len(sys.argv) > 3 else "r4"   # r5: R4 with a slightly thicker outline (Insert in game)
    old = Image.open(os.path.join(SPR, f"mechanic-rabbit-{sheet}.png")).convert("RGBA")
    W, H = old.size
    s = W / REF_W[sheet]
    new = Image.fromarray(v4.key(src)).resize((W, H), Image.LANCZOS)   # the repaint keeps the layout; bring it to the old sheet size
    oa, na = np.asarray(old), np.asarray(new)
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    cw, ch = round(max(w for _, _, w, _ in RECTS[sheet]) * s), round(max(h for *_, h in RECTS[sheet]) * s)
    strip = Image.new("RGBA", (cw * 2 * 3, ch * 3), (236, 206, 150, 255))
    for n, (rx, ry, rw, rh) in enumerate(RECTS[sheet]):
            r, c = divmod(n, 3)
            x0, y0, x1, y1 = round(rx * s), round(ry * s), round((rx + rw) * s), round((ry + rh) * s)
            mo, mn = measure(oa[y0:y1, x0:x1, 3]), measure(na[y0:y1, x0:x1, 3])
            if mo is None or mn is None:
                print("cell", r, c, "empty", mo is None, mn is None); continue
            k = (mo[2] - mo[0]) / max(1, mn[2] - mn[0])               # top .. soles height of the old pose
            fig = new.crop((x0, y0, x1, y1))
            fig = fig.resize((max(1, round(fig.width * k)), max(1, round(fig.height * k))), Image.LANCZOS)
            dx = x0 + mo[3] - mn[3] * k                                 # feet on the old feet
            dy = y0 + mo[2] - mn[2] * k                                 # soles on the old soles
            cell = Image.new("RGBA", (W, H), (0, 0, 0, 0)); cell.alpha_composite(fig, (round(dx), round(dy)))
            out.alpha_composite(cell.crop((x0, y0, x1, y1)), (x0, y0))  # clip to the grid cell
            print(f"cell r{r} c{c}: scale {k:.3f} move ({dx - x0:.0f}, {dy - y0:.0f}) old h {mo[2] - mo[0]} feet {mo[3]:.0f}")
            strip.alpha_composite(old.crop((x0, y0, x1, y1)), (c * 2 * cw, r * ch))
            strip.alpha_composite(out.crop((x0, y0, x1, y1)), ((c * 2 + 1) * cw, r * ch))
    dst = os.path.join(SPR, f"mechanic-rabbit-{sheet}-{tag}.png")
    out.save(dst)
    meta = dst + ".meta"
    if not os.path.exists(meta):                                        # same import settings as the old sheet (max size, no compression)
        import uuid
        txt = open(os.path.join(SPR, f"mechanic-rabbit-{sheet}.png.meta"), encoding="utf-8").read().split("\n")
        open(meta, "w", encoding="utf-8").write("\n".join("guid: " + uuid.uuid4().hex if l.startswith("guid:") else l for l in txt))
    os.makedirs(CHECK, exist_ok=True)
    strip.convert("RGB").save(os.path.join(CHECK, f"check-{sheet}-{tag}.png"))
    print("saved", dst)


if __name__ == "__main__":
    main()
