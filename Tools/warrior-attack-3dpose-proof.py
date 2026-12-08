"""Proofs of the installed Warrior ATTACK (3D pose template, Tools/warrior-attack-3dpose-install.py), composed exactly like the game
(Tools/warrior-v64-walk-proof.py compose: sword / shield behind, body, front items, hand, head, collar).

usage (WARRIOR_RES = <root>/Assets/Resources, default D:/temp/zu-copy/Assets/Resources):
  python Tools/warrior-attack-3dpose-proof.py game OUT.png      8 dirs x (idle + 8 attack frames) with sword + shield, grips marked
  python Tools/warrior-attack-3dpose-proof.py neck OUT.png      chin / nape / collar 3x around each frame's head anchor, idle first
  python Tools/warrior-attack-3dpose-proof.py size OUT.png      no weapons: idle | F8 | F1 with idle outline (body size vs idle)
  python Tools/warrior-attack-3dpose-proof.py gif OUT_DIR       one GIF per dir at WarriorSlashFeel frame times (+ idle hold)
"""
import importlib.util
import os
import sys

import numpy as np
from PIL import Image, ImageDraw

sp = importlib.util.spec_from_file_location("P", os.path.join(os.path.dirname(os.path.abspath(__file__)), "warrior-v64-walk-proof.py"))
P = importlib.util.module_from_spec(sp)
sp.loader.exec_module(P)
CW, CH = P.CW, P.CH
MS = [30, 40, 25, 25, 55, 70, 75, 80]  # WarriorSlashFeel.FrameStartMs deltas (400 ms)


def game(out):
    Y0 = 40
    s = Image.new("RGB", (CW * 9, (CH - Y0) * 8), P.BG[:3])
    dr = ImageDraw.Draw(s)
    for d in range(8):
        y = d * (CH - Y0)
        s.paste(P.on_bg(P.compose("idle", d, 0)).crop((0, Y0, CW, CH)), (0, y))
        for f in range(8):
            im = P.on_bg(P.compose("attack", d, f))
            di = ImageDraw.Draw(im)
            for g in P.C["grips"]:
                if g["anim"] == "attack" and g["dir"] == d and g["f"] == f:
                    col = (255, 0, 0) if g["part"] == "weapon" else (0, 60, 255)
                    di.ellipse([g["x"] - 4, g["y"] - 4, g["x"] + 4, g["y"] + 4], outline=col, width=2)
                    di.text((4, 20 + (0 if g["part"] == "weapon" else 12)), "%s %d %s" % (g["part"][0], g["angle"], "B" if g["behind"] else "F"),
                            fill=col)
            s.paste(im.crop((0, Y0, CW, CH)), ((f + 1) * CW, y))
        dr.text((6, y + 6), "d%d %s  idle | attack F1..F8 (F5 = hit)" % (d, P.DIRS[d]), fill=(0, 0, 0))
    s.resize((s.width // 2, s.height // 2), Image.LANCZOS).save(out)
    print(out)


def neck(out, z=3):
    ww, wh = 140, 90
    s = Image.new("RGB", (ww * 9 * z, (wh + 6) * 8 * z), (255, 255, 255))
    dr = ImageDraw.Draw(s)
    for d in range(8):
        cells = [("idle", 0)] + [("attack", f) for f in range(8)]
        for i, (anim, f) in enumerate(cells):
            he = next(h for h in P.B["head"] if h["anim"] == anim and h["dir"] == d and h["f"] == f)
            X, Y = int(he["x"]), int(he["y"])
            box = (X - ww // 2, Y - 50, X + ww // 2, Y + 40)
            c = P.on_bg(P.compose(anim, d, f, weapons=False)).crop(box).resize((ww * z, wh * z), Image.NEAREST)
            s.paste(c, (i * ww * z, d * (wh + 6) * z))
        y = d * (wh + 6) * z
        dr.line([(0, y + 50 * z), (ww * 9 * z, y + 50 * z)], fill=(255, 0, 0))
        dr.text((14, y + 4), "d%d %s idle | F1..F8 (window follows the head anchor; red = anchor row)" % (d, P.DIRS[d]), fill=(255, 0, 0))
    s.save(out)
    print(out)


def neck2(out, z=2):
    """Head window 160 x 140 on each frame's own head anchor (idle first), no weapons, 8 dirs: chin / nape vs collar like the idle."""
    s = Image.new("RGB", (160 * 9 * z, 140 * 8 * z), (255, 255, 255))
    for d in range(8):
        for i, (anim, f) in enumerate([("idle", 0)] + [("attack", f) for f in range(8)]):
            he = next(h for h in P.B["head"] if h["anim"] == anim and h["dir"] == d and h["f"] == f)
            X, Y = int(he["x"]), int(he["y"])
            c = P.on_bg(P.compose(anim, d, f, weapons=False)).crop((X - 80, Y - 70, X + 80, Y + 70))
            s.paste(c.resize((160 * z, 140 * z), Image.NEAREST), (i * 160 * z, d * 140 * z))
    s.save(out)
    print(out)


def size(out):
    s = Image.new("RGB", (CW * 3 * 8 // 2, CH // 2 * 1), P.BG[:3])
    tiles = []
    for d in range(8):
        idle = P.compose("idle", d, 0, weapons=False)
        ia = np.array(idle)[..., 3] > 0
        edge = ia & ~(np.roll(ia, 1, 0) & np.roll(ia, -1, 0) & np.roll(ia, 1, 1) & np.roll(ia, -1, 1))
        for anim, f in (("idle", 0), ("attack", 7), ("attack", 0)):
            im = np.array(P.on_bg(P.compose(anim, d, f, weapons=False))).copy()
            if anim != "idle":
                im[edge] = (0, 200, 255)
            tiles.append(Image.fromarray(im).crop((40, 200, CW - 40, CH)))
    tw, th = tiles[0].size
    s = Image.new("RGB", (tw * 12, th * 2), P.BG[:3])
    for i, t in enumerate(tiles):
        s.paste(t, ((i % 12) * tw, (i // 12) * th))
    s.save(out)
    print(out)


def gifs(out_dir):
    os.makedirs(out_dir, exist_ok=True)
    for d in range(8):
        fr = [P.on_bg(P.compose("idle", d, 0)).crop((0, 40, CW, CH))] + [P.on_bg(P.compose("attack", d, f)).crop((0, 40, CW, CH)) for f in range(8)]
        fr = [f.resize((f.width // 2, f.height // 2), Image.LANCZOS) for f in fr]
        p = os.path.join(out_dir, "warrior-attack-d%d-%s.gif" % (d, P.DIRS[d]))
        fr[0].save(p, save_all=True, append_images=fr[1:], duration=[300] + MS, loop=0)
        print(p)


def grid(out, d, X0=50, X1=360, Y0=130, Y1=500, z=1.5):
    """Installed attack bodies of dir d (no weapons, head on) with a 20 px grid in CELL px and the grips (R red, L blue): read GRIP_FIX."""
    w, h = int((X1 - X0) * z), int((Y1 - Y0) * z)
    s = Image.new("RGB", (w * 4, h * 2), (255, 255, 255))
    for f in range(8):
        im = P.on_bg(P.compose("attack", d, f, weapons=False)).crop((X0, Y0, X1, Y1)).resize((w, h), Image.NEAREST)
        dr = ImageDraw.Draw(im)
        for x in range(X0 - X0 % 20 + 20, X1, 20):
            dr.line([((x - X0) * z, 0), ((x - X0) * z, h)], fill=(0, 0, 255) if x % 100 == 0 else (170, 170, 255))
            if x % 40 == 0:
                dr.text(((x - X0) * z + 2, 2), str(x), fill=(0, 0, 160))
        for y in range(Y0 - Y0 % 20 + 20, Y1, 20):
            dr.line([(0, (y - Y0) * z), (w, (y - Y0) * z)], fill=(255, 0, 0) if y % 100 == 0 else (255, 170, 170))
            if y % 40 == 0:
                dr.text((2, (y - Y0) * z + 2), str(y), fill=(160, 0, 0))
        for g in P.C["grips"]:
            if g["anim"] == "attack" and g["dir"] == d and g["f"] == f:
                col = (255, 0, 0) if g["part"] == "weapon" else (0, 60, 255)
                x, y = (g["x"] - X0) * z, (g["y"] - Y0) * z
                dr.ellipse([x - 8, y - 8, x + 8, y + 8], outline=col, width=3)
        dr.text((w - 40, h - 14), "F%d" % (f + 1), fill=(0, 0, 0))
        s.paste(im, ((f % 4) * w, (f // 4) * h))
    s.save(out)
    print(out)


if __name__ == "__main__":
    if len(sys.argv) > 3 and sys.argv[1] == "grid":
        grid(sys.argv[3], int(sys.argv[2]))
        sys.exit(0)
    fn = {"game": game, "neck": neck, "neck2": neck2, "size": size, "gif": gifs}.get(sys.argv[1] if len(sys.argv) > 1 else "")
    if fn is None:
        print(__doc__)
    else:
        fn(sys.argv[2])
