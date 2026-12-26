"""Cut named pieces out of a flat #00FF00 ChatGPT VFX sheet by explicit boxes (when the blob cutter groups two close pieces or splits one).

Same keying / despill as cut-green-key-vfx-sheet.py; every piece is trimmed to its paint + 6 px.
Usage: python Tools/cut-green-key-vfx-sheet-by-boxes.py <sheet.png> <out_dir> name=x0,y0,x1,y1 ...
"""
import os, sys
import importlib.util
import numpy as np
from PIL import Image

_spec = importlib.util.spec_from_file_location('cutter', os.path.join(os.path.dirname(__file__), 'cut-green-key-vfx-sheet.py'))
_cutter = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(_cutter)


def main():
    src, out = sys.argv[1], sys.argv[2]
    img = np.asarray(Image.open(src).convert('RGB')).astype(np.float32)
    rgba = _cutter.key(img)
    # unmix the green on edge pixels (violet art left a dark teal halo with the shared key): a pixel = a * paint + (1 - a) * (0, 255, 0),
    # so where green dominates, alpha = 1 - spill / 140 and paint.r = r / a, paint.b = b / a, paint.g = min(r, b) / a (violet has little green)
    r, g, b = img[..., 0], img[..., 1], img[..., 2]
    # the glow ChatGPT paints over green turns grey-teal (g > r while b is still high), so measure the green against red: violet, lavender,
    # cream and gold all have r >= g, only green-contaminated pixels have g > r
    spill = g - r
    edge = spill > 0
    a = np.clip(1.0 - spill / 160.0, 0.0, 1.0)
    a = np.minimum(a, rgba[..., 3] / 255.0)
    inv = 1.0 / np.maximum(a, 0.05)
    rgba[..., 0] = np.where(edge, np.minimum(255, r * inv), rgba[..., 0])
    rgba[..., 2] = np.where(edge, np.minimum(255, b * inv), rgba[..., 2])
    rgba[..., 1] = np.where(edge, np.minimum(255, np.minimum(r, b) * inv), rgba[..., 1])
    rgba[..., 3] = np.where(edge, a * 255, rgba[..., 3])
    os.makedirs(out, exist_ok=True)
    for arg in sys.argv[3:]:
        name, box = arg.split('=')
        x0, y0, x1, y1 = (int(v) for v in box.split(','))
        piece = rgba[y0:y1, x0:x1].copy()
        ys, xs = np.where(piece[..., 3] > 8)
        piece = piece[max(0, ys.min() - 6):ys.max() + 7, max(0, xs.min() - 6):xs.max() + 7]
        Image.fromarray(np.clip(piece, 0, 255).astype(np.uint8), 'RGBA').save(os.path.join(out, name + '.png'))
        print(name, 'size', piece.shape[1], piece.shape[0])


if __name__ == '__main__':
    main()
