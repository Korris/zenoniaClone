"""Sunshore "High Resolution Repaint V1" pilot (13/12/2026, ChatGPT round 5, docs/reference/art-direction/vivid-chibi/sunshore-map/v2/line-weight-verdict-chatgpt.txt):
the temple stairs area repainted by ChatGPT at 80 px / tile (2x the 40 px / tile ground) and laid over the ground chunks by GroundPatches.cs.

  guide : python Tools/install-sunshore-hires-patch.py guide     -> v2/hires-pilot/pilot-temple-guide-2x.png (the rolled-back ground crop, Lanczos 2x)
  install: python Tools/install-sunshore-hires-patch.py install <chatgpt.png>
           -> aligned to the guide (ECC affine, bounded, so shapes / collision stay where the rows expect them), its border feathered into the
              2x guide (the patch edge melts into the 40 px ground underneath), saved as
              Assets/Resources/Sprites/village/tiles/sunshore-beach-hires-temple.png (1536 x 1024 <= 2048 for Android)
              + Assets/Resources/Data/maps/sunshore-beach-ground-patches.json (SunshoreBeachMap.GroundPatchData)
Collision is not touched (rows come from the geometry picture).
"""
import json
import os
import sys
import numpy as np
import cv2
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
V2 = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2')
GROUND = os.path.join(V2, 'sunshore-v2-joined-5760-thin.png')       # the game ground (rolled back, round-3 grass tone)
GUIDE = os.path.join(V2, 'hires-pilot/pilot-temple-guide-2x.png')
OUT_TEX = os.path.join(REPO, 'Assets/Resources/Sprites/village/tiles/sunshore-beach-hires-temple.png')
OUT_JSON = os.path.join(REPO, 'Assets/Resources/Data/maps/sunshore-beach-ground-patches.json')
PX = 40                       # ground px / tile
SCALE = 2                     # patch = 80 px / tile
BOX = (3856, 520, 4624, 1032)  # ground px: tiles x 96.4-115.6, y 13.0-25.8 (stairs 106-110 x 16-24; clear of the ruin occluders north of y 12.3)
FEATHER = 40                  # patch px melted into the 2x guide along the border
COLOR_BAND = 260              # px from the border over which the patch's low-frequency colour is pulled to the guide (V2 sand drifted orange)


def guide():
    g = Image.open(GROUND).convert('RGB').crop(BOX)
    os.makedirs(os.path.dirname(GUIDE), exist_ok=True)
    g.save(GUIDE.replace('-guide-2x', '-src-40px'))
    g.resize((g.width * SCALE, g.height * SCALE), Image.LANCZOS).save(GUIDE)
    print('->', GUIDE)


def align(patch, src):
    f = 0.25
    gray = lambda a: cv2.GaussianBlur(cv2.cvtColor(cv2.resize(a, None, fx=f, fy=f, interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32), (0, 0), 2)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        cc, M = cv2.findTransformECC(gray(src), gray(patch), M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), None, 5)
    except cv2.error:
        cc = 0
    M[:, 2] /= f
    if np.abs(M[:, :2] - np.eye(2)).max() > 0.06 or np.abs(M[:, 2]).max() > 60:
        print('  ECC out of bounds, identity:', np.round(M, 3).tolist()); M = np.eye(2, 3, dtype=np.float32)
    print('  ECC cc %.3f %s' % (cc, np.round(M, 3).tolist()))
    return cv2.warpAffine(patch, M, (src.shape[1], src.shape[0]), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)


def install(path):
    src = np.asarray(Image.open(GUIDE).convert('RGB'), np.float32)
    h, w = src.shape[:2]
    patch = np.asarray(Image.open(path).convert('RGB').resize((w, h), Image.LANCZOS), np.float32)
    patch = align(patch, src)
    # colour match towards the border: the repaint's sand / grass can drift in hue; inside a band of COLOR_BAND px from the edge the low frequencies
    # (gaussian sigma 40) are pulled to the guide, fading to 0 at COLOR_BAND, so the patch meets the 40 px ground without a coloured box
    yy, xx = np.mgrid[0:h, 0:w]
    d = np.minimum(np.minimum(xx, w - 1 - xx), np.minimum(yy, h - 1 - yy)).astype(np.float32)
    band = np.clip(1 - d / COLOR_BAND, 0, 1)[..., None]
    corr = cv2.GaussianBlur(src, (0, 0), 40) - cv2.GaussianBlur(patch, (0, 0), 40)
    patch = patch + corr * band
    m = np.zeros((h, w), np.float32); m[FEATHER:h - FEATHER, FEATHER:w - FEATHER] = 1
    m = cv2.GaussianBlur(m, (0, 0), FEATHER / 2.5)[..., None]
    out = patch * m + src * (1 - m)
    Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8)).save(OUT_TEX, optimize=True)
    x0, y0, x1, y1 = BOX
    data = {'patches': [{'texture': 'Sprites/village/tiles/sunshore-beach-hires-temple', 'x': x0 / PX, 'y': y0 / PX, 'w': (x1 - x0) / PX, 'h': (y1 - y0) / PX}]}
    json.dump(data, open(OUT_JSON, 'w'), indent=1)
    print('->', OUT_TEX, (w, h), '+', OUT_JSON, data['patches'][0])


if __name__ == '__main__':
    if sys.argv[1:2] == ['guide']: guide()
    elif sys.argv[1:2] == ['install']: install(sys.argv[2])
    else: print(__doc__)
