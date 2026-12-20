"""Sweet Citadel V4.1: re-lay the checkerboard plazas on ONE global lattice (15/12/2026).

Each ChatGPT window paints its own diamond lattice (slightly different phase / scale / tone), so plazas that span windows
show a cut. This takes real painted patches from the approved pilot R2C2 (sc-v4-R2C2-chatgpt-5.png, plaza in its lower right),
measures the lattice there, and quilts phase-aligned patches over every checker area of the canvas. Pixels near a plaza edge
that are green (painted grass fringe) are kept, so the painted edge stays.

  python Tools/sweet-citadel-v4-checker-relay.py            -> Assets/ArtLibrary/sweet-citadel/ground-v4/canvas-relaid.png (+ preview)
"""
import os

import cv2
import numpy as np
from PIL import Image

Image.MAX_IMAGE_PIXELS = None
REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
WORK = os.path.join(REPO, 'Assets/ArtLibrary/sweet-citadel/ground-v4')
SRC = os.path.join(WORK, 'raw/sc-v4-R2C2-chatgpt-5.png')
SRC_BOX = (700, 520, 1536, 1024)          # x0,y0,x1,y1 inside R2C2: pure checker region (checked by eye on the pilot)
MATERIAL64 = None                          # built from the layout tool at 64 px/tile on demand
PATCH_PERIODS = (4, 4)                     # patch = 4 x 4 lattice periods
FEATHER = 18


def lattice(src):
    """Return (px, py): colour-preserving horizontal / vertical periods (subpixel) from the autocorrelation."""
    g = cv2.cvtColor(src, cv2.COLOR_RGB2GRAY).astype(np.float32)
    g -= g.mean()
    F = np.fft.fft2(g)
    ac = np.fft.fftshift(np.real(np.fft.ifft2(F*np.conj(F))))
    ac /= ac.max()
    h, w = ac.shape
    cy, cx = h//2, w//2

    def peak(y0, y1, x0, x1):
        sub = ac[y0:y1, x0:x1]
        iy, ix = np.unravel_index(np.argmax(sub), sub.shape)
        y, x = y0+iy, x0+ix
        # parabolic subpixel
        dy = (ac[y-1, x]-ac[y+1, x]) / (2*(ac[y-1, x]-2*ac[y, x]+ac[y+1, x]) + 1e-9)
        dx = (ac[y, x-1]-ac[y, x+1]) / (2*(ac[y, x-1]-2*ac[y, x]+ac[y, x+1]) + 1e-9)
        return y+dy-cy, x+dx-cx
    hy, hx = peak(cy-8, cy+9, cx+60, cx+130)       # horizontal period
    vy, vx = peak(cy+40, cy+80, cx-8, cx+9)        # vertical period
    return (hx, hy), (vx, vy)


def material_checker_mask():
    import importlib.util
    spec = importlib.util.spec_from_file_location('lay', os.path.join(REPO, 'Tools/build-sweet-citadel-v4-layout.py'))
    lay = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(lay)
    m = lay.materials(64)
    return m == lay.MAT['checker']


def main():
    src_full = np.asarray(Image.open(SRC).convert('RGB'))
    x0, y0, x1, y1 = SRC_BOX
    src = src_full[y0:y1, x0:x1]
    (hx, hy), (vx, vy) = lattice(src)
    print('lattice: horizontal (%.2f, %.2f)  vertical (%.2f, %.2f)' % (hx, hy, vx, vy))
    pw = int(round(PATCH_PERIODS[0]*hx))
    ph = int(round(PATCH_PERIODS[1]*vy))
    # candidate source patches on the lattice inside the source region
    cands = []
    for j in range(0, 40):
        for i in range(0, 40):
            sx = i*hx + j*vx
            sy = i*hy + j*vy
            if sx >= 0 and sy >= 0 and sx + pw + 2*FEATHER <= src.shape[1] and sy + ph + 2*FEATHER <= src.shape[0]:
                cands.append((int(round(sx)), int(round(sy))))
    print('source patches', len(cands), 'patch', pw, ph)
    canvas = np.asarray(Image.open(os.path.join(WORK, 'canvas.png')).convert('RGB')).astype(np.float32)
    H, W = canvas.shape[:2]
    # global layer: patches placed on the global lattice (origin 0,0), feathered overlap
    layer = np.zeros_like(canvas)
    wsum = np.zeros((H, W), np.float32)
    rng = np.random.RandomState(4101)
    win = np.ones((ph+2*FEATHER, pw+2*FEATHER), np.float32)
    ramp = np.linspace(0, 1, FEATHER+2)[1:-1]
    win[:FEATHER, :] *= ramp[:, None]; win[-FEATHER:, :] *= ramp[::-1][:, None]
    win[:, :FEATHER] *= ramp[None, :]; win[:, -FEATHER:] *= ramp[::-1][None, :]
    need = material_checker_mask()
    need_d = cv2.dilate(need.astype(np.uint8), np.ones((97, 97), np.uint8)) > 0
    n = 0
    for gy in range(-1, int(H/ph)+2):
        for gx in range(-1, int(W/pw)+2):
            tx, ty = gx*pw - FEATHER, gy*ph - FEATHER
            ax0, ay0 = max(0, tx), max(0, ty)
            ax1, ay1 = min(W, tx+pw+2*FEATHER), min(H, ty+ph+2*FEATHER)
            if ax1 <= ax0 or ay1 <= ay0 or not need_d[ay0:ay1, ax0:ax1].any():
                continue
            sx, sy = cands[rng.randint(len(cands))]
            patch = src[sy:sy+ph+2*FEATHER, sx:sx+pw+2*FEATHER].astype(np.float32)
            layer[ay0:ay1, ax0:ax1] += patch[ay0-ty:ay1-ty, ax0-tx:ax1-tx] * win[ay0-ty:ay1-ty, ax0-tx:ax1-tx, None]
            wsum[ay0:ay1, ax0:ax1] += win[ay0-ty:ay1-ty, ax0-tx:ax1-tx]
            n += 1
    layer /= np.maximum(wsum, 1e-6)[..., None]
    print('patches placed', n)
    # composite: layout checker mask with soft 10 px edge; keep painted green pixels (grass fringe) near the edge
    soft = cv2.GaussianBlur(need.astype(np.float32), (0, 0), 5)
    hsv = cv2.cvtColor(canvas.astype(np.uint8), cv2.COLOR_RGB2HSV)
    green = (hsv[..., 0] > 25) & (hsv[..., 0] < 90) & (hsv[..., 1] > 80)
    green = cv2.GaussianBlur(green.astype(np.float32), (0, 0), 1.5)
    alpha = np.clip(soft * (1 - green), 0, 1)
    painted = np.asarray(Image.open(os.path.join(WORK, 'canvas-painted-mask.png'))) > 127
    alpha *= painted                               # unpainted areas stay as guide for now
    out = canvas*(1-alpha[..., None]) + layer*alpha[..., None]
    out = np.clip(out, 0, 255).astype(np.uint8)
    Image.fromarray(out).save(os.path.join(WORK, 'canvas-relaid.png'))
    Image.fromarray(out[32*64:64*64, 48*64:96*64]).resize((1536, 1024), Image.LANCZOS).save(
        os.path.join(WORK, 'review', 'pilot-relaid-1536.jpg'), quality=92)
    print('wrote canvas-relaid.png')


if __name__ == '__main__':
    main()
