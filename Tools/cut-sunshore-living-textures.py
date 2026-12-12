"""Sunshore Beach "living map" textures: cut ChatGPT's two magenta-key sheets into soft-alpha PNGs for SunshoreAmbience.

Sheets (docs/reference/art-direction/beach-tone/sunshore-beach/living/):
  priority1: god rays x2, water sparkles (dots / stars / streaks / glints), shore foam strips x3, golden dust / bokeh, bird shadows (3 single + flock)
  priority2: wind streaks x5, waterfall flipbook x8, mist puffs x6, splashes x8
Light textures: colour-to-alpha against the sheet's magenta (minimal alpha, colour un-mixed) -> white-ish light with its real colour.
Bird shadows: the same alpha as a mask, colour forced to a neutral dark (the shader / renderer tints them).
-> Assets/Resources/Sprites/fx/sunshore/<name>.png (fx shared folder per CLAUDE.md: map ambience is not a class asset)

Usage: python Tools/cut-sunshore-living-textures.py
"""
import os
import numpy as np
from PIL import Image
from scipy import ndimage

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(REPO, 'docs/reference/art-direction/beach-tone/sunshore-beach/living')
OUT = os.path.join(REPO, 'Assets/Resources/Sprites/fx/sunshore')

# sheet -> list of (name, (x0, y0, x1, y1), mode): one sprite per rect, read on the sheets
def cols(prefix, spans, y0, y1, mode='light'):
    """One sprite per x span (the sheets are laid out in regular rows; blob labelling either merged a whole row or split puffs apart)."""
    return [('%s%d' % (prefix, i), (x0, y0, x1, y1), mode) for i, (x0, x1) in enumerate(spans)]


CUTS = {
    'sunshore-living-tex-priority1-chatgpt.png': [
        ('ray0', (40, 50, 450, 400), 'light'), ('ray1', (460, 50, 840, 400), 'light'),
        *cols('dot', [(975, 1030), (1060, 1115), (1150, 1210), (1260, 1320), (1380, 1445)], 85, 135),
        *cols('star', [(975, 1035), (1055, 1120), (1145, 1220), (1250, 1335), (1365, 1460)], 140, 240),
        *cols('streak', [(975, 1050), (1085, 1175), (1205, 1320), (1345, 1465)], 243, 278),
        *cols('glint', [(980, 1030), (1060, 1115), (1155, 1215), (1260, 1340), (1375, 1460)], 292, 360),
        ('foam0', (25, 425, 500, 560), 'light'), ('foam1', (510, 430, 1010, 560), 'light'), ('foam2', (1020, 440, 1515, 560), 'light'),
        *cols('bokeh', [(875, 1000), (1065, 1200), (1295, 1440)], 595, 745),
        ('bird0', (100, 810, 320, 940), 'shadow'), ('bird1', (410, 800, 590, 945), 'shadow'), ('bird2', (630, 810, 850, 905), 'shadow'),
        ('flock', (1030, 770, 1440, 930), 'shadow'),
    ],
    'sunshore-living-tex-priority2-chatgpt.png': [
        *cols('wind', [(70, 215), (255, 475), (515, 755), (785, 1085), (1115, 1495)], 25, 180),
        *cols('fall', [(c - 98, c + 98) for c in (108, 292, 480, 667, 856, 1045, 1238, 1421)], 228, 552),
        *cols('mist', [(30, 240), (260, 490), (510, 745), (770, 1000), (1025, 1250), (1280, 1495)], 595, 765),
        *cols('splash', [(25, 165), (185, 345), (360, 525), (540, 705), (760, 925), (960, 1140), (1165, 1340), (1360, 1515)], 800, 960),
    ],
}


def to_alpha(rgb, key):
    k = key[None, None, :]
    ratio = np.where(rgb > k, (rgb - k) / np.maximum(1.0 - k, 1e-6), (k - rgb) / np.maximum(k, 1e-6))
    a = ratio.max(axis=2)
    a = np.clip((a - 0.10) / 0.85, 0, 1)
    # the sheet's magenta carries compression speckle (purple dots around every sprite, first cut): keep only pixels whose median-filtered
    # green channel rose above the background (every light / shadow here has green, the key has none), with a soft ramp
    g = ndimage.median_filter(rgb[..., 1], size=5)
    a = a * np.clip((g - 0.09) / 0.10, 0, 1)
    f = np.where(a[..., None] > 0.01, (rgb - (1 - a[..., None]) * k) / np.maximum(a[..., None], 0.01), 1.0)
    return a, np.clip(f, 0, 1)


def save(name, a, f, mode):
    ys, xs = np.nonzero(a > 0.03)
    if len(ys) == 0:
        print('empty', name); return
    a = a[ys.min():ys.max() + 1, xs.min():xs.max() + 1]; f = f[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    if mode == 'shadow':
        a = a / max(1e-3, np.percentile(a[a > 0.05], 95)); a = np.clip(a, 0, 1)
        f = np.full_like(f, 0.16)
    rgba = np.dstack([f, a])
    pad = np.zeros((rgba.shape[0] + 4, rgba.shape[1] + 4, 4), np.float32); pad[2:-2, 2:-2] = rgba   # clear border: no clamp streaks
    Image.fromarray((pad * 255 + 0.5).astype(np.uint8), 'RGBA').save(os.path.join(OUT, name + '.png'), optimize=True)


def main():
    os.makedirs(OUT, exist_ok=True)
    total = 0
    for sheet, cuts in CUTS.items():
        im = np.asarray(Image.open(os.path.join(SRC, sheet)).convert('RGB'), np.float32) / 255
        key = np.median(im[:10, :10].reshape(-1, 3), axis=0)
        a, f = to_alpha(im, key)
        for name, (x0, y0, x1, y1), mode in cuts:
            save(name, a[y0:y1, x0:x1], f[y0:y1, x0:x1], mode); total += 1
    print(total, 'textures ->', OUT)


if __name__ == '__main__':
    main()
