"""Generate Sunshore F8 sheets. Requires numpy and opencv-python."""
from pathlib import Path
import cv2
from sunshore_paint import soften_ink, sand_bounce, painted_tone
import numpy as np

root = Path(__file__).resolve().parents[1] / 'Assets/Resources/Sprites/monsters'
src, dst = root / 'sunshore', root / 'sunshore-soft'


def soften(frame):
    color = frame[:, :, :3].astype(np.float32)
    alpha = frame[:, :, 3:4].astype(np.float32) / 255
    # Alpha-weighted smoothing keeps transparent black out of the silhouette.
    def blur(a):
        return cv2.GaussianBlur(a, (7, 7), 1.05)
    local = blur(color * alpha) / np.maximum(blur(alpha[:, :, 0])[:, :, None], 1e-6)
    value = cv2.cvtColor(color, cv2.COLOR_BGR2GRAY)[:, :, None]
    ink = np.clip((145 - value) / 105, 0, 1)
    # Lift dark painted strokes toward warm umber, preserving shading and highlights.
    color += (local - color) * (.24 + .36 * ink)
    color += (np.array([64, 72, 114], np.float32) - color) * (.68 * ink**2)
    color += (np.array([126, 151, 170], np.float32) - color) * .06
    painted_tone(color)
    soften_ink(color, value[:, :, 0])
    # Shape the upper silhouette with warm light, leaving facial ink intact.
    a = alpha[:, :, 0]
    rim = np.maximum(0, a - cv2.GaussianBlur(a, (13, 13), 3))
    top = np.maximum(0, cv2.Sobel(a, cv2.CV_32F, 0, 1, ksize=5) / 48)
    color += (np.array([151, 211, 255]) - color) * (.29 * rim * top)[:, :, None]
    sand_bounce(color, alpha[:, :, 0])
    visible = alpha[:, :, 0] > 0
    frame[:, :, :3][visible] = np.clip(color[visible].round(), 0, 255).astype(np.uint8)


def main():
    for path in sorted(src.glob('*/*.png')):
        data = cv2.imread(str(path), cv2.IMREAD_UNCHANGED)
        cell = 512 if path.stem.endswith('-attack') else 384
        h, w, channels = data.shape
        assert channels == 4 and h % cell == w % cell == 0, path
        alpha = data[:, :, 3].copy()
        for y in range(0, h, cell):
            for x in range(0, w, cell):
                soften(data[y:y+cell, x:x+cell])
        out = dst / path.relative_to(src)
        out.parent.mkdir(parents=True, exist_ok=True)
        if not cv2.imwrite(str(out), data):
            raise IOError(out)
        assert np.array_equal(cv2.imread(str(out), -1)[:, :, 3], alpha)
        print(out.name, flush=True)


if __name__ == '__main__':
    main()
