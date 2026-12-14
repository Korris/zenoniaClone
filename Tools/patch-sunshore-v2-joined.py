"""Sunshore v2 local repaints (13/12/2026, ChatGPT scale verdict docs/reference/art-direction/vivid-chibi/sunshore-map/v2/scale-verdicts-chatgpt-0800.txt).

After the units were drawn x1.5 on this map (Assets/Scripts/MapUnitScale.cs) some painted props were still as big as the hero (pier posts, crane,
barrel, pearl shells; temple stair steps 0.6 tile). ChatGPT repainted those spots on 1536 x 1024 crops of the joined picture at game scale
(patch-*-src.png -> patch-*-chatgpt-N.png). Each patch is aligned back onto its crop (ECC, affine, bounded) and pasted only inside its rect with a
soft edge, so the rest of the crop (which ChatGPT may have redrawn slightly) never replaces the approved painting.

Run AFTER `python Tools/build-sunshore-vivid-chunks.py stitch` (copy its result to sunshore-v2-joined-5760-stitched.png first), then
`python Tools/build-sunshore-beach-ground.py`.

Usage: python Tools/patch-sunshore-v2-joined.py
"""
import os
import numpy as np
import cv2
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2')
JOINED = os.path.join(DIR, 'sunshore-v2-joined-5760.png')
STITCHED = os.path.join(DIR, 'sunshore-v2-joined-5760-stitched.png')   # the min-cut result before patches: every run starts from it (no double patching)
FEATHER = 24
# (patch png, crop origin x, y on the joined picture (crop is 1536 x 1024), paste rect x0, y0, x1, y1 inside the crop)
PATCHES = [
    ('patch-pier-chatgpt-1.png', 3952, 2568, (40, 150, 1460, 840)),   # rect clear of the old crane top / shell edges (a tighter rect left their ghosts in the feather)   # pier group smaller + the three pearl shells (r3c2 / r3c3)
    ('patch-stairs-chatgpt-2.png', 3560, 280, (590, 400, 980, 720)),   # temple stairs: 16 steps of ~14 px (0.35 tile, measured) instead of ~10 of 22 px; painted on a 16-line guide (patch-stairs-guide-16.png); attempt 1 still had 10 steps
]


def align(patch, src):
    f = 0.25
    g = lambda a: cv2.GaussianBlur(cv2.cvtColor(cv2.resize(a, None, fx=f, fy=f, interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32), (0, 0), 2)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        cc, M = cv2.findTransformECC(g(src), g(patch), M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), None, 5)
    except cv2.error:
        cc = 0
    M[:, 2] /= f
    if np.abs(M[:, :2] - np.eye(2)).max() > 0.06 or np.abs(M[:, 2]).max() > 60:
        print('  ECC out of bounds, identity:', np.round(M, 3).tolist()); M = np.eye(2, 3, dtype=np.float32)
    print('  ECC cc %.3f %s' % (cc, np.round(M, 3).tolist()))
    return cv2.warpAffine(patch, M, (src.shape[1], src.shape[0]), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)


def main():
    canvas = np.asarray(Image.open(STITCHED if os.path.exists(STITCHED) else JOINED).convert('RGB'), np.float32)
    for name, ox, oy, (x0, y0, x1, y1) in PATCHES:
        src = canvas[oy:oy + 1024, ox:ox + 1536].copy()
        patch = np.asarray(Image.open(os.path.join(DIR, name)).convert('RGB').resize((1536, 1024), Image.LANCZOS), np.float32)
        print(name); patch = align(patch, src)
        m = np.zeros((1024, 1536), np.float32); m[y0 + FEATHER:y1 - FEATHER, x0 + FEATHER:x1 - FEATHER] = 1
        m = cv2.GaussianBlur(m, (0, 0), FEATHER / 2.0)[..., None]
        canvas[oy:oy + 1024, ox:ox + 1536] = patch * m + src * (1 - m)
        # seam check: colour step across the rect border vs 30 px inside (same measure as the chunk seams)
        b = canvas[oy + y0:oy + y1, ox + x0:ox + x1]
        step = np.abs(b[:, 2] - b[:, 8]).mean(); base = np.abs(b[:, 32] - b[:, 38]).mean()
        print('  left edge step %.1f vs %.1f (ratio %.2f)' % (step, base, step / max(base, 1e-3)))
    Image.fromarray(np.clip(canvas + 0.5, 0, 255).astype(np.uint8)).save(JOINED)
    print('patched', JOINED)


if __name__ == '__main__':
    main()
