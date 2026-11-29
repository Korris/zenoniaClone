"""Clover Meadows: the WHOLE map as seen in game with the F9 collision overlay (red = blocked tile), stitched from many in-game shots.

    python Tools/capture-clover-f9-fullmap.py <Zenonia.exe> <out dir> [--reuse]

Runs the player once per spot (--tp x,y --solids --shots, 1280x720 window), then places every shot on a canvas the size of the ground
painting at in-game scale by template matching the shot (HUD margins cut) against the painting, so camera clamping at the map edges does
not matter. Writes <out>/clover-f9-fullmap.jpg and <out>/clover-f9-vs-painting.jpg (left: F9 map, right: the painting, same scale).
"""
import os, subprocess, sys
import numpy as np, cv2
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
XS = (11, 30, 49, 68, 85)
YS = (6, 12, 17, 23, 28, 34, 39, 45, 50, 57)
CROP = (40, 110, 1240, 640)   # x0, y0, x1, y1 of the shot kept (HUD rows and the minimap corner are left out)


def painting():
    tiles = os.path.join(ROOT, "Assets", "Resources", "Sprites", "village", "tiles")
    g = np.zeros((64 * 64, 96 * 64, 3), np.uint8)
    for r in range(4):
        for c in range(4):
            im = np.asarray(Image.open(os.path.join(tiles, "tau-clover-meadows-ground-r%dc%d.png" % (r, c))).convert("RGB"))
            g[r * 1024:(r + 1) * 1024, c * 1536:(c + 1) * 1536] = im
    return g


def shoot(exe, out, reuse):
    w = out.replace("/", "\\")
    shots = []
    for y in YS:
        for x in XS:
            name = "f9-%02d-%02d" % (x, y)
            p = os.path.join(out, name + "_1.png")
            if not (reuse and os.path.exists(p)):
                subprocess.call([exe, "--map", "tauCloverMeadows", "--class", "warrior", "--god", "--tp", "%d,%d" % (x, y), "--solids", "--shots", "4",
                                 "--shot-path", w + "\\" + name, "-screen-width", "1280", "-screen-height", "720", "-screen-fullscreen", "0",
                                 "-logFile", w + "\\" + name + ".log"], timeout=90)
            if os.path.exists(p): shots.append(p)
    return shots


def main():
    exe, out = sys.argv[1], sys.argv[2]
    os.makedirs(out, exist_ok=True)
    shots = shoot(exe, out, "--reuse" in sys.argv)
    g = painting()
    first = np.asarray(Image.open(shots[0]).convert("RGB"))[CROP[1]:CROP[3], CROP[0]:CROP[2]]
    # in-game px per ground px: try scales on the first shot
    best = (-1, None)
    for s in np.arange(0.70, 1.0, 0.01):
        gs = cv2.resize(g, (int(g.shape[1] * s * 0.5), int(g.shape[0] * s * 0.5)), interpolation=cv2.INTER_AREA)
        tpl = cv2.resize(first, (first.shape[1] // 2, first.shape[0] // 2), interpolation=cv2.INTER_AREA)
        r = cv2.matchTemplate(cv2.cvtColor(gs, cv2.COLOR_RGB2GRAY), cv2.cvtColor(tpl, cv2.COLOR_RGB2GRAY), cv2.TM_CCOEFF_NORMED)
        if r.max() > best[0]: best = (r.max(), s)
    s = best[1]; print("scale", round(s, 3), "score", round(best[0], 3))
    gs = cv2.resize(g, (int(g.shape[1] * s), int(g.shape[0] * s)), interpolation=cv2.INTER_AREA)
    gray = cv2.cvtColor(gs, cv2.COLOR_RGB2GRAY)
    canvas = gs.copy() // 3
    found, weak = [], []
    for p in shots:
        im = np.asarray(Image.open(p).convert("RGB"))[CROP[1]:CROP[3], CROP[0]:CROP[2]]
        r = cv2.matchTemplate(gray, cv2.cvtColor(im, cv2.COLOR_RGB2GRAY), cv2.TM_CCOEFF_NORMED)
        _, mv, _, (mx, my) = cv2.minMaxLoc(r)
        tx, ty = map(int, os.path.basename(p).split("_")[0].split("-")[1:3])
        (found if mv >= 0.3 else weak).append((p, im, tx, ty, mx, my))
    # weak matches (red overlay over plain grass): place them from the camera model fitted on the good ones (offset per axis, clamped to the map)
    H2, W2 = gray.shape
    ox = np.median([mx - tx * 64 * s for _, _, tx, ty, mx, my in found if 0 < mx < W2 - (CROP[2] - CROP[0]) - 2])
    oy = np.median([my - ty * 64 * s for _, _, tx, ty, mx, my in found if 0 < my < H2 - (CROP[3] - CROP[1]) - 2])
    for p, im, tx, ty, mx, my in weak:
        mx = int(np.clip(tx * 64 * s + ox, 0, W2 - im.shape[1])); my = int(np.clip(ty * 64 * s + oy, 0, H2 - im.shape[0]))
        print("placed by model", os.path.basename(p), mx, my)
        found.append((p, im, tx, ty, mx, my))
    for p, im, tx, ty, mx, my in found:
        canvas[my:my + im.shape[0], mx:mx + im.shape[1]] = im
    Image.fromarray(canvas).save(os.path.join(out, "clover-f9-fullmap.jpg"), quality=88)
    both = np.concatenate([canvas, gs], axis=1)
    Image.fromarray(both).resize((both.shape[1] // 2, both.shape[0] // 2)).save(os.path.join(out, "clover-f9-vs-painting.jpg"), quality=88)
    print(os.path.join(out, "clover-f9-fullmap.jpg"))


if __name__ == "__main__":
    main()
