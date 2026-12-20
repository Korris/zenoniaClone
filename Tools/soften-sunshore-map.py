"""Build independent F8 beach assets from the untouched village PNGs."""
from pathlib import Path
import hashlib
import re
import uuid
import cv2
from sunshore_paint import soften_ink
import numpy as np

base = Path(__file__).resolve().parents[1] / "Assets/Resources/Sprites/village"
target = base / "sunshore-soft"


def sources():
    for pattern in ("tiles/sunshore-beach[12]-ground-r*c*.png",
                    "tiles/sunshore-beach-occluders-*.png",
                    "props/ss[bd]*.png", "props/sunshore-ground-cover-atlas.png"):
        yield from sorted(base.glob(pattern))


def render(path, src):
    # Pointwise on tiles and occluders so opposite edges always receive the same grade.
    c = src[:, :, :3].astype(np.float32)
    b, g, r = cv2.split(c)
    water = np.clip((np.minimum(b, g) - r - 12) / 55, 0, 1)
    y = cv2.cvtColor(c, cv2.COLOR_BGR2GRAY)
    if path.parent.name == "props":
        a = src[:, :, 3].astype(np.float32) / 255
        def blur(x):
            return cv2.GaussianBlur(x, (5, 5), .88)
        local = blur(c * a[..., None]) / np.maximum(blur(a)[..., None], .00001)
        ink = np.clip((150 - y) / 105, 0, 1)
        c += (local - c) * (.2 + .28 * ink[..., None])
        c += (np.array([61, 79, 120]) - c) * (.59 * ink[..., None] ** 2)
        c += (y[..., None] - c) * .045
    else:
        # Preserve peak brightness in the turquoise shallows.
        c += (c.max(2, keepdims=True) - c) * (.18 * water[..., None])
        ink = np.clip((136 - y) / 98, 0, 1) * (1 - water)
        c += (np.array([65, 82, 118]) - c) * (.46 * ink[..., None] ** 2)
    if path.parent.name == "props" or "occluders" in path.stem:
        soften_ink(c, y)
    foliage = np.clip((g - r + 20) / 48, 0, 1) * np.clip((g - b - 8) / 64, 0, 1)
    sand = np.clip((r - g - 8) / 26, 0, 1) * np.clip((g - b - 12) / 54, 0, 1) * np.clip((y - 118) / 64, 0, 1)
    c += (y[..., None] - c) * (.15 * foliage[..., None])
    c += np.array([2, -13, 1]) * foliage[..., None]
    if path.stem.startswith("ssb") or path.stem == "sunshore-ground-cover-atlas":
        # Temper bright green tips and lift dark clumps, keeping the sand details crisp.
        c += (np.array([83, 152, 139]) - c) * (.13 * foliage[..., None])
    c += (np.array([204, 235, 255]) - c) * (.13 * sand[..., None])
    out = src.copy()
    out[:, :, :3] = np.clip(np.rint(c), 0, 255).astype(np.uint8)
    if src.shape[2] == 4:
        out[src[:, :, 3] == 0] = src[src[:, :, 3] == 0]
    return out


def main():
    paths = list(sources())
    # Four samples per tile for footsteps and bounce light. 0 other, 1 sand, 2 sea, 3 grass.
    masks = {1: np.zeros((384, 360), np.uint8), 2: np.zeros((384, 432), np.uint8)}
    digest = lambda p: hashlib.sha256(p.read_bytes()).digest()
    before = {p: digest(p) for p in paths}
    for path in paths:
        out = target / path.relative_to(base)
        out.parent.mkdir(parents=True, exist_ok=True)
        src = cv2.imread(str(path), -1)
        tile = re.fullmatch(r"sunshore-beach([12])-ground-r(\d+)c(\d+)", path.stem)
        if tile:
            beach, row, col = map(int, tile.groups())
            b, g, r = cv2.split(cv2.resize(src[:, :, :3], (72, 48), interpolation=cv2.INTER_AREA).astype(np.int16))
            cells = masks[beach][row*48:row*48+48, col*72:col*72+72]
            cells[(r > 176) & (r > g) & (g > 138) & (g > b + 24)] = 1
            cells[(b > r + 16) & (g > r + 12)] = 2
            cells[(g > r - 8) & (g > b + 25)] = 3
        result = render(path, src)
        meta = Path(str(out) + ".meta")
        if not meta.exists() or not meta.stat().st_size:
            original = Path(str(path) + ".meta").read_text()
            if not re.search(r"(?m)^guid: [a-f0-9]{32}$", original):
                raise ValueError(f"Invalid source metadata: {path}.meta")
            meta.write_text(re.sub(r"(?m)^guid: .*$", "guid: " + uuid.uuid4().hex, original))
        if not cv2.imwrite(str(out), result):
            raise IOError(out)
        check = cv2.imread(str(out), -1)
        assert check.shape == src.shape and np.array_equal(check[:, :, 3:], src[:, :, 3:])
    assert all(before[p] == digest(p) for p in paths)
    for beach, cells in masks.items():
        assert sum(f"beach{beach}-ground-r" in p.name for p in paths) == cells.size // (72 * 48)
        (target / f"sunshoreBeach{beach}-surface.bytes").write_bytes(cells.tobytes())
    print(len(paths), "verified, originals unchanged")


if __name__ == "__main__":
    main()
