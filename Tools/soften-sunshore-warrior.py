"""Bake the Sunshore F8 Warrior layers without changing pose, alpha or masks."""
from pathlib import Path
from hashlib import sha256
import re
import uuid
import cv2
from sunshore_paint import sand_bounce, painted_tone
import numpy as np

sprites = Path(__file__).resolve().parents[1] / "Assets/Resources/Sprites"
src = sprites / "astral-kin"
dst = sprites / "astral-kin-soft"


def paint(frame, body):
    alpha = frame[:, :, 3].astype(np.float32) / 255
    if not alpha.any():
        return
    c = frame[:, :, :3].astype(np.float32)
    # Smooth small paint strokes within a shade, retaining eyes and seams.
    local = cv2.bilateralFilter(c, 5, 32, 1.45)
    c += (local - c) * .45
    y = cv2.cvtColor(c, cv2.COLOR_BGR2GRAY)[:, :, None]
    painted_tone(c)
    # Ink the inside edge only. Alpha is immutable, including fringe pixels.
    edge = 1 - cv2.erode(alpha, cv2.getStructuringElement(cv2.MORPH_ELLIPSE, (5, 5)))
    ink = np.array([64, 72, 114], np.float32)
    c += (ink - c) * (.15 * np.clip((112 - y) / 86, 0, 1))
    c += (ink - c) * (.44 * edge[:, :, None])
    if body:
        sand_bounce(c, alpha)
    visible = alpha > 0
    frame[:, :, :3][visible] = np.clip(c[visible].round(), 0, 255).astype(np.uint8)


def main():
    paths = [p for p in sorted(src.rglob("warrior*.png")) if "-mask-" not in p.name]
    digest = lambda p: sha256(p.read_bytes()).digest()
    before = {p: digest(p) for p in paths}
    for path in paths:
        original = cv2.imread(str(path), -1)
        image = original.copy()
        h, w, channels = image.shape
        assert channels == 4, path
        if path.parent.name == "attack":
            cols, rows = 3, 2
        elif (w, h) == (1680, 940):
            cols, rows = 4, 2
        else:
            cols, rows = 1, 1
        for row in np.vsplit(image, rows):
            for frame in np.hsplit(row, cols):
                paint(frame, path.parent.name in ("body", "attack") or "-body" in path.stem)
        out = dst / path.relative_to(src)
        out.parent.mkdir(parents=True, exist_ok=True)
        meta = Path(str(out) + ".meta")
        if not meta.exists():
            template = Path(str(path) + ".meta").read_text()
            text, changes = re.subn(r"(?m)^guid: .*$", "guid: " + uuid.uuid4().hex, template)
            assert changes == 1
            meta.write_text(text)
        if not cv2.imwrite(str(out), image):
            raise IOError(out)
        actual = cv2.imread(str(out), -1)
        assert actual.shape == original.shape and np.array_equal(actual[:, :, 3], original[:, :, 3]), path
    assert all(before[p] == digest(p) for p in paths)
    print(len(paths), "verified Warrior layers, originals unchanged")


if __name__ == "__main__":
    main()
