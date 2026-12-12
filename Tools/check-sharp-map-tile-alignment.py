"""Sharp-map test (12/12/2026): upscale ChatGPT's sharp redraw of a ground chunk to the chunk size and measure how far it drifts from the
original (collision rows were made for the original), block by block.

usage: python Tools/check-sharp-map-tile-alignment.py ORIGINAL.png REDRAW.png OUT_DIR [--write UPSCALED.png]
  per 192 px block of the original (3 x 3 tiles at 64 px / tile): shift (dx, dy) in ORIGINAL px that best maps the redraw onto the
  original, by phase correlation on gradient-magnitude images; prints the table + max / median; writes
  OUT_DIR/align-blend.jpg (50 / 50), OUT_DIR/align-edges.jpg (original edges red, redraw edges cyan), OUT_DIR/align-shifts.jpg (arrows x4).
"""
import os, sys
import numpy as np
import cv2

BLOCK = 192


def edges(gray):
    g = cv2.GaussianBlur(gray, (0, 0), 1.5)
    gx, gy = cv2.Sobel(g, cv2.CV_32F, 1, 0), cv2.Sobel(g, cv2.CV_32F, 0, 1)
    return cv2.magnitude(gx, gy)


def main():
    orig_p, red_p, out = sys.argv[1], sys.argv[2], sys.argv[3]
    os.makedirs(out, exist_ok=True)
    O = cv2.imread(orig_p, cv2.IMREAD_COLOR)
    R0 = cv2.imread(red_p, cv2.IMREAD_COLOR)
    R = cv2.resize(R0, (O.shape[1], O.shape[0]), interpolation=cv2.INTER_LANCZOS4)
    if "--write" in sys.argv:
        cv2.imwrite(sys.argv[sys.argv.index("--write") + 1], R)
    eo, er = edges(cv2.cvtColor(O, cv2.COLOR_BGR2GRAY).astype(np.float32)), edges(cv2.cvtColor(R, cv2.COLOR_BGR2GRAY).astype(np.float32))
    H, W = eo.shape
    win = cv2.createHanningWindow((BLOCK * 2, BLOCK * 2), cv2.CV_32F)
    rows, shifts = [], []
    arrows = (0.5 * O + 0.5 * R).astype(np.uint8)
    for y in range(0, H - BLOCK + 1, BLOCK):
        line = []
        for x in range(0, W - BLOCK + 1, BLOCK):
            # 2x block window centred on the block (clamped) for a stable estimate
            x0, y0 = max(0, min(W - 2 * BLOCK, x - BLOCK // 2)), max(0, min(H - 2 * BLOCK, y - BLOCK // 2))
            a, b = eo[y0:y0 + 2 * BLOCK, x0:x0 + 2 * BLOCK], er[y0:y0 + 2 * BLOCK, x0:x0 + 2 * BLOCK]
            if a.std() < 4 or b.std() < 4:
                line.append(None); continue
            (dx, dy), resp = cv2.phaseCorrelate(b, a, win)  # shift that moves the redraw onto the original
            if resp < 0.05:
                line.append(None); continue
            line.append((dx, dy)); shifts.append((np.hypot(dx, dy), dx, dy, x, y))
            c = (x + BLOCK // 2, y + BLOCK // 2)
            cv2.arrowedLine(arrows, c, (int(c[0] + 4 * dx), int(c[1] + 4 * dy)), (0, 0, 255), 3, tipLength=0.3)
        rows.append(line)
    print("block shift redraw->original, ORIGINAL px (64 px = 1 tile); '--' = flat block")
    for y, line in enumerate(rows):
        print("r%2d " % y + " ".join("%+5.1f,%+5.1f" % v if v else "     --    " for v in line))
    m = np.array([s[0] for s in shifts])
    worst = sorted(shifts, reverse=True)[:6]
    print("blocks %d  median %.1f px  90%% %.1f px  max %.1f px" % (len(m), np.median(m), np.percentile(m, 90), m.max()))
    for d, dx, dy, x, y in worst:
        print("  worst: block at (%d, %d) px = tile (%d, %d): (%+.1f, %+.1f) = %.2f tile" % (x, y, x // 64, y // 64, dx, dy, d / 64))
    cv2.imwrite(os.path.join(out, "align-blend.jpg"), (0.5 * O + 0.5 * R).astype(np.uint8), [cv2.IMWRITE_JPEG_QUALITY, 88])
    e = np.zeros_like(O)
    e[..., 2] = np.clip(eo * 3, 0, 255).astype(np.uint8)
    e[..., 0] = e[..., 1] = np.clip(er * 3, 0, 255).astype(np.uint8)
    cv2.imwrite(os.path.join(out, "align-edges.jpg"), e, [cv2.IMWRITE_JPEG_QUALITY, 88])
    cv2.imwrite(os.path.join(out, "align-shifts.jpg"), arrows, [cv2.IMWRITE_JPEG_QUALITY, 85])


if __name__ == "__main__":
    main()
