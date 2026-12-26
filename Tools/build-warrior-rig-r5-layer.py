"""R5 repaint of one layered-rig PNG (25/12/2026, user: "làm cái sprite 2 trò mới y chang sprite cũ cho tui, chỉ là đổi qua tông màu mới").
ChatGPT repaints a single layer (body frame / head / tail) keeping its shape; this keys the magenta, scales the repaint so its alpha
bounding box matches the original layer's box, and writes it at the SAME path / size under Sprites/astral-kin-r5/ (the rig swaps it in
while the Delete test is on: AstralKinWalkFigure.Beach.cs Display). Pivots in warrior-walk.json stay valid because size + box match.
  python Tools/build-warrior-rig-r5-layer.py <layer path under Sprites/astral-kin, no .png> <chatgpt.png>
  e.g.  idle/warrior-idle-down-body-f2  docs/.../rig-r5/lion-rig-body-f2-r5-chatgpt.png
"""
import importlib.util, os, sys, uuid
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
spec = importlib.util.spec_from_file_location("v4", os.path.join(ROOT, "Tools", "build-astral-v4-idle-test.py"))
v4 = importlib.util.module_from_spec(spec); spec.loader.exec_module(v4)   # key(): magenta key that keeps purple / pink paint
SPR = os.path.join(ROOT, "Assets/Resources/Sprites")


def bbox(a):
    ys, xs = np.where(a > 40)
    return xs.min(), ys.min(), xs.max() + 1, ys.max() + 1


def main(layer, src):
    old_path = os.path.join(SPR, "astral-kin", layer + ".png")
    old = Image.open(old_path).convert("RGBA")
    new = Image.fromarray(v4.key(src))
    out = Image.new("RGBA", old.size, (0, 0, 0, 0))
    kx, ky = new.width / old.width, new.height / old.height
    if abs(kx - ky) < .01 * kx:
        # the repaint kept the canvas (an exact x3 / x4 of the layer): plain uniform downscale. Box fitting stretched the heads,
        # whose old PNGs carry faint stray pixels under the chin that the repaint cleaned (25/12/2026).
        out = new.resize(old.size, Image.LANCZOS)
        ox0 = oy0 = nx0 = ny0 = 0; ox1, oy1, nx1, ny1 = old.width, old.height, new.width, new.height
    else:
        ox0, oy0, ox1, oy1 = bbox(np.asarray(old)[..., 3])
        nx0, ny0, nx1, ny1 = bbox(np.asarray(new)[..., 3])
        fig = new.crop((nx0, ny0, nx1, ny1)).resize((ox1 - ox0, oy1 - oy0), Image.LANCZOS)   # box onto box (keeps every anchor)
        out.alpha_composite(fig, (ox0, oy0))
    dst = os.path.join(SPR, "astral-kin-r5", layer + ".png")
    os.makedirs(os.path.dirname(dst), exist_ok=True)
    out.save(dst)
    if not os.path.exists(dst + ".meta"):
        txt = open(old_path + ".meta", encoding="utf-8").read().split("\n")
        open(dst + ".meta", "w", encoding="utf-8").write("\n".join("guid: " + uuid.uuid4().hex if l.startswith("guid:") else l for l in txt))
    sx, sy = (ox1 - ox0) / (nx1 - nx0), (oy1 - oy0) / (ny1 - ny0)
    print(f"saved {dst}  box scale x {sx:.3f} y {sy:.3f}")


if __name__ == "__main__":
    main(sys.argv[1], sys.argv[2])
