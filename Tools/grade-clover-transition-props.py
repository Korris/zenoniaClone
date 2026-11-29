"""Clover Meadows V4.2 polish (ChatGPT review round 7, P1-03): the new tier-link pieces (A2-A7 slopes / stairs, T01-T05 terraced flights) read
brighter and more saturated than the ground around them and keep a thin magenta rim at the foot. Grades every cut PNG in place:
saturation -12 %, highlights -6 %, pink-fringe pixels removed, the bottom 12 px faded into the ground.

    python Tools/grade-clover-transition-props.py      # run after Tools/cut-clover-v35-transitions.py (it rewrites the cuts), then place-tau-25d-props.py
"""
import glob, os
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
CUT = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut")


def grade(path):
    a = np.asarray(Image.open(path).convert("RGBA")).astype(np.float32)
    rgb, al = a[..., :3], a[..., 3]
    pink = (rgb[..., 0] > rgb[..., 1] + 45) & (rgb[..., 2] > rgb[..., 1] + 45)      # #FF00FF leftovers
    al[pink] = 0
    grey = rgb.mean(axis=2, keepdims=True)
    rgb = grey + (rgb - grey) * 0.88
    lum = grey[..., 0] / 255.0
    rgb *= (1 - 0.06 * np.clip((lum - 0.6) / 0.4, 0, 1))[..., None]
    rows = np.nonzero(al.max(axis=1) > 40)[0]
    if len(rows):
        y1 = rows[-1]
        for i in range(12):
            al[y1 - i] *= (i + 1) / 13.0
    out = np.dstack([np.clip(rgb, 0, 255), al]).astype(np.uint8)
    Image.fromarray(out).save(path)


def main():
    names = glob.glob(os.path.join(CUT, "tauCloverA[2-7]*Inlay.png")) + glob.glob(os.path.join(CUT, "tauCloverT0*Inlay.png"))
    for p in sorted(names): grade(p); print("graded", os.path.basename(p))


if __name__ == "__main__":
    main()
