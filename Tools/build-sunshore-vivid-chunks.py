"""Sunshore Beach Vivid (12/12/2026): ONE approved overview -> overlapping detail windows painted by ChatGPT -> one seamless picture.

v2 (13/12/2026, current settings below): 144 x 96 tiles at 40 px / tile = 5760 x 3840 canvas, 4 x 4 windows r{row}c{col} of 1740 x 1160 (ChatGPT
paints 1536 x 1024, x1.13), overlap 400 px across / 267 px down, files in sunshore-map/v2/ (sunshore-v2-overview.png, window-*.png,
chunk-*-chatgpt-*.png, approved.json, sunshore-v2-joined-5760.png, review/seam-*.jpg; aligned chunks cached in review/cache/).
The text below describes the v1 run (2 x 2 windows of the 1536 x 1024 overview, 3072 x 2048) and still holds for the method.

Why: the first Sunshore was 4 separately painted chunks with straight cuts and a repeated waterfall (docs/map-design-rules.md Sổ lỗi 12/12).
Now ChatGPT paints the whole map once (overview 1536x1024, approved 9.1/10), then each quarter at full detail from the matching crop of the
overview. Each window is its quarter grown by 100 overview px toward the map interior (868 x 579, still 3:2), so neighbouring windows overlap
by 200 overview px = 400 canvas px. The window sent to ChatGPT already carries the REAL painting of the approved neighbours in the overlap, so
the new chunk continues it; the join is then a min-cut seam inside the overlap (lowest colour difference path) with a 6 px feather.

Files (docs/reference/art-direction/vivid-chibi/sunshore-map/):
  sunshore-vivid-overview-v1.png        approved overview
  window-<k>.png                        input sent to ChatGPT for chunk k (nw, ne, sw, se), 1536x1024
  chunk-<k>-chatgpt-<n>.png             ChatGPT outputs;  approved.json {k: file}
  sunshore-vivid-joined-3072.png        stitched result (also copied to Assets/ArtLibrary/maps/sunshore-beach/sunshore-beach-joined-3072.png
                                        by `install-ground`, which the rows / props / ambience tools read)
  review/seam-*.jpg                     zoomed strips of every seam; numbers printed by `seams`

Usage:
  python Tools/build-sunshore-vivid-chunks.py window <k>          -> window-<k>.png (needs the chunks before k in ORDER approved)
  python Tools/build-sunshore-vivid-chunks.py approve <k> <png>   -> record + stitch + seam report
  python Tools/build-sunshore-vivid-chunks.py stitch              -> rebuild joined + seam report + preview
"""
import json
import os
import sys
import numpy as np
import cv2
from PIL import Image

REPO = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
DIR = os.path.join(REPO, 'docs/reference/art-direction/vivid-chibi/sunshore-map/v2')
OVERVIEW = os.path.join(DIR, 'sunshore-v2-overview.png')
APPROVED = os.path.join(DIR, 'approved.json')
JOINED = os.path.join(DIR, 'sunshore-v2-joined-5760.png')
REVIEW = os.path.join(DIR, 'review')
# v2 (13/12/2026): the map is 144 x 96 tiles at 40 px / tile (canvas 5760 x 3840), 2x the world of v1 so props sit at hero scale.
# 4 x 4 windows of 1740 x 1160 canvas px (3:2, ChatGPT paints 1536 x 1024 -> x1.13, no big upscale), overlapping 400 px across, 267 px down.
CW, CH = 5760, 3840
NC, NR = 4, 4
WW, WH = 1740, 1160
OVX, OVY = 400, 267
ORDER = ['r%dc%d' % (r, c) for r in range(NR) for c in range(NC)]
WIN = {'r%dc%d' % (r, c): (c * (WW - OVX), int(round(r * (CH - WH) / (NR - 1))), c * (WW - OVX) + WW, int(round(r * (CH - WH) / (NR - 1))) + WH)
       for r in range(NR) for c in range(NC)}     # canvas px
FEATHER = 6


def load(p):
    return np.asarray(Image.open(p).convert('RGB'), np.float32)


def save(a, p, q=None):
    im = Image.fromarray(np.clip(a + 0.5, 0, 255).astype(np.uint8))
    im.save(p, quality=q) if q else im.save(p)


def approved():
    return json.load(open(APPROVED)) if os.path.exists(APPROVED) else {}


def wbox(k):
    return WIN[k]


def base_canvas():
    return np.asarray(Image.open(OVERVIEW).convert('RGB').resize((CW, CH), Image.LANCZOS), np.float32)


def aligned_chunk(k, png, ref):
    """ChatGPT output (any size, 3:2) -> window size on the canvas, then affine ECC onto `ref` (the window input at canvas scale).
    Returns the aligned chunk and the matrix (identity row printed so a rejected ECC is visible: sổ lỗi Solara 07/12)."""
    x0, y0, x1, y1 = wbox(k)
    w, h = x1 - x0, y1 - y0
    a = np.asarray(Image.open(png).convert('RGB').resize((w, h), Image.LANCZOS), np.float32)
    f = 0.25
    g1 = cv2.cvtColor(cv2.resize(ref, None, fx=f, fy=f, interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
    g2 = cv2.cvtColor(cv2.resize(a, None, fx=f, fy=f, interpolation=cv2.INTER_AREA).astype(np.uint8), cv2.COLOR_RGB2GRAY).astype(np.float32)
    g1 = cv2.GaussianBlur(g1, (0, 0), 2); g2 = cv2.GaussianBlur(g2, (0, 0), 2)
    M = np.eye(2, 3, dtype=np.float32)
    try:
        cc, M = cv2.findTransformECC(g1, g2, M, cv2.MOTION_AFFINE, (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 300, 1e-6), None, 5)
    except cv2.error as e:
        print('  ECC failed (%s): identity' % e); cc = 0
    M2 = M.copy(); M2[:, 2] /= f
    if np.abs(M2[:, :2] - np.eye(2)).max() > 0.08 or np.abs(M2[:, 2]).max() > 90:
        print('  ECC matrix out of bounds, identity used:', np.round(M2, 3).tolist()); M2 = np.eye(2, 3, dtype=np.float32)
    print('  %s ECC cc %.3f affine %s' % (k, cc, np.round(M2, 3).tolist()))
    out = cv2.warpAffine(a, M2, (w, h), flags=cv2.INTER_LANCZOS4 | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
    return out


def min_cut(cost, axis):
    """Cheapest path through `cost` crossing it along `axis` (0: one x per row = vertical seam; 1: one y per column). Returns indices."""
    c = cost if axis == 0 else cost.T
    n, m = c.shape
    acc = c.copy(); back = np.zeros((n, m), np.int32)
    for i in range(1, n):
        prev = acc[i - 1]
        l = np.r_[np.inf, prev[:-1]]; r = np.r_[prev[1:], np.inf]
        st = np.vstack([l, prev, r]); j = st.argmin(axis=0)
        acc[i] += st[j, np.arange(m)]; back[i] = np.arange(m) + j - 1
    path = np.zeros(n, np.int32); path[-1] = int(acc[-1].argmin())
    for i in range(n - 1, 0, -1): path[i - 1] = back[i, path[i]]
    return path


def seam_cost(new, old):
    d = np.abs(new - old).sum(axis=2)
    d = cv2.GaussianBlur(d, (0, 0), 1.5)
    return d


def compose(chunks):
    """chunks: {k: aligned array}. Paint in ORDER; returns canvas, painted mask and the seams [(k, axis, offset, path)]."""
    canvas = base_canvas(); painted = np.zeros((CH, CW), bool); seams = []
    for k in ORDER:
        if k not in chunks: continue
        x0, y0, x1, y1 = wbox(k); new = chunks[k]; old = canvas[y0:y1, x0:x1]; pw = painted[y0:y1, x0:x1]
        h, w = pw.shape
        take = np.ones((h, w), bool)
        if pw[:, 0].any() and x0 > 0:                       # painted neighbour on the left: vertical seam in the left band
            band = OVX
            cost = seam_cost(new[:, :band], old[:, :band])
            cost += np.abs(np.linspace(-1, 1, band))[None, :] ** 4 * 60     # keep away from the band edges
            path = min_cut(cost, 0)
            take &= np.arange(w)[None, :] >= path[:, None]
            seams.append((k, 'v', (x0, y0), path))
        if pw[0, :].any() and y0 > 0:                       # painted neighbour above: horizontal seam in the top band
            band = OVY
            cost = seam_cost(new[:band], old[:band])
            cost += np.abs(np.linspace(-1, 1, band))[:, None] ** 4 * 60
            path = min_cut(cost, 1)
            take &= np.arange(h)[:, None] >= path[None, :]
            seams.append((k, 'h', (x0, y0), path))
        take |= ~pw                                         # anything not painted yet is the new chunk's
        alpha = cv2.GaussianBlur(take.astype(np.float32), (0, 0), FEATHER / 2.0)
        alpha = np.where(pw, alpha, 1.0)[..., None]
        canvas[y0:y1, x0:x1] = new * alpha + old * (1 - alpha)
        painted[y0:y1, x0:x1] = True
    return canvas, painted, seams


def load_chunks(upto=None):
    """Aligned chunks in ORDER. The alignment of chunk k depends only on the chunks before it, so it is cached (review/cache/<k>-<file>)
    and only a newly approved chunk is aligned (v2 has 16 chunks: re-aligning all of them each time took minutes)."""
    ap = approved(); out = {}
    cache = os.path.join(REVIEW, 'cache'); os.makedirs(cache, exist_ok=True)
    for k in ORDER:
        if k == upto: break
        if k not in ap: continue
        cp = os.path.join(cache, '%s-%s' % (k, ap[k]))
        if os.path.exists(cp):
            out[k] = np.asarray(Image.open(cp).convert('RGB'), np.float32); continue
        canvas, _, _ = compose(out)
        x0, y0, x1, y1 = wbox(k)
        out[k] = aligned_chunk(k, os.path.join(DIR, ap[k]), canvas[y0:y1, x0:x1])
        save(out[k], cp)
    return out


def seam_report(canvas, seams):
    """Per seam: mean colour step across the joint (pixels 3 px each side) vs the same measure 40 px away (texture baseline). A ratio near 1
    = no visible cut. Also writes a zoomed strip of each seam (2x, seam drawn as faint dots on a second copy)."""
    os.makedirs(REVIEW, exist_ok=True)
    rep = []
    for k, axis, (x0, y0), path in seams:
        steps, base = [], []
        for i, p in enumerate(path):
            if axis == 'v':
                y, x = y0 + i, x0 + p
                if 3 <= x < CW - 45:
                    steps.append(np.abs(canvas[y, x - 3] - canvas[y, x + 3]).mean()); base.append(np.abs(canvas[y, x + 37] - canvas[y, x + 43]).mean())
            else:
                x, y = x0 + i, y0 + p
                if 3 <= y < CH - 45:
                    steps.append(np.abs(canvas[y - 3, x] - canvas[y + 3, x]).mean()); base.append(np.abs(canvas[y + 37, x] - canvas[y + 43, x]).mean())
        s = cv2.GaussianBlur(np.array(steps, np.float32)[:, None], (0, 0), 8).ravel()
        b = cv2.GaussianBlur(np.array(base, np.float32)[:, None], (0, 0), 8).ravel()
        worst = int(np.argmax(s - b))
        rep.append('%s %s seam: mean step %.1f vs baseline %.1f (ratio %.2f), worst run %.1f vs %.1f at %d' % (
            k, axis, np.mean(steps), np.mean(base), np.mean(steps) / max(np.mean(base), 1e-3), s[worst], b[worst], worst))
        # review sheets in natural orientation: segments of 512 px along the seam, 240 px across; each segment twice (clean | seam
        # marked with magenta dots every 6 px) so a cut can be judged on the clean copy and located on the marked one
        segs = []
        for i0 in range(0, len(path), 512):
            sub = path[i0:i0 + 512]; c = int(np.median(sub))
            if axis == 'v':
                xa = int(np.clip(x0 + c - 120, 0, CW - 240)); seg = canvas[y0 + i0:y0 + i0 + len(sub), xa:xa + 240].copy()
                mk = seg.copy()
                for j in range(0, len(sub), 6): mk[j, np.clip(x0 + sub[j] - xa, 0, 239)] = (255, 0, 255)
                pair = np.concatenate([seg, np.full((seg.shape[0], 6, 3), 0, np.float32), mk], axis=1)
                segs.append(np.pad(pair, ((0, 512 - pair.shape[0]), (0, 10), (0, 0))))
            else:
                ya = int(np.clip(y0 + c - 120, 0, CH - 240)); seg = canvas[ya:ya + 240, x0 + i0:x0 + i0 + len(sub)].copy()
                mk = seg.copy()
                for j in range(0, len(sub), 6): mk[np.clip(y0 + sub[j] - ya, 0, 239), j] = (255, 0, 255)
                pair = np.concatenate([seg, np.full((6, seg.shape[1], 3), 0, np.float32), mk], axis=0)
                segs.append(np.pad(pair, ((0, 10), (0, 512 - pair.shape[1]), (0, 0))))
        strip = np.concatenate(segs, axis=1 if axis == 'v' else 0)
        save(strip, os.path.join(REVIEW, 'seam-%s-%s.jpg' % (k, axis)), 90)
    for r in rep: print(' ', r)
    return rep


def cmd_window(k):
    chunks = load_chunks(upto=k)
    canvas, painted, _ = compose(chunks)
    x0, y0, x1, y1 = wbox(k)
    win = Image.fromarray(np.clip(canvas[y0:y1, x0:x1] + 0.5, 0, 255).astype(np.uint8)).resize((1536, 1024), Image.LANCZOS)
    p = os.path.join(DIR, 'window-%s.png' % k); win.save(p)
    print('window', k, '->', p, 'painted part %.0f %%' % (100 * painted[y0:y1, x0:x1].mean()))


def cmd_stitch():
    chunks = load_chunks()
    canvas, painted, seams = compose(chunks)
    save(canvas, JOINED)
    os.makedirs(REVIEW, exist_ok=True)
    save(cv2.resize(canvas, (1536, 1024), interpolation=cv2.INTER_AREA), os.path.join(REVIEW, 'stitched-preview-1536.jpg'), 90)
    print('joined', JOINED, 'painted %.0f %%' % (100 * painted.mean()))
    seam_report(canvas, seams)


def main():
    cmd = sys.argv[1]
    if cmd == 'window': cmd_window(sys.argv[2])
    elif cmd == 'approve':
        ap = approved(); ap[sys.argv[2]] = os.path.basename(sys.argv[3]); json.dump(ap, open(APPROVED, 'w'), indent=1); cmd_stitch()
    elif cmd == 'stitch': cmd_stitch()
    else: raise SystemExit(__doc__)


if __name__ == '__main__':
    main()
