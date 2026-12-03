"""Branch `unity` Warrior walk = the motion model of the V6.4 Warrior walk (03/12/2026): one strip per dir from the unity exe captures
(E:/temp/cmp/unity, Tools-less capture scripts E:/temp/cmp/capture-all.ps1: straight dirs = --record-walk 8 samples over one cycle,
diagonals = --bot walk8 shots _1.._8) + the clean unity body sheet (git 1bc7ffb0 Sprites/hero-layered/male/body/walk.png, 4 frames,
rows down, down-right, right, up-right, up; left dirs = the right rows mirrored, as unity drew them).

usage: python Tools/warrior-v64-unity-walk-strips.py OUT_DIR [TAG=unity]
"""
import os
import sys

from PIL import Image, ImageDraw

sys.path.insert(0, "E:/temp/cmp")
import montage_cmp as M  # noqa: E402

DIRS = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
SHEET = "Assets/ArtLibrary/classes/warrior/trickster-v6/walk-v64/ref/unity-male-body-walk-sheet.png"
ROW_OF = {0: (0, False), 1: (1, False), 2: (2, False), 3: (3, False), 4: (4, False), 5: (3, True), 6: (2, True), 7: (1, True)}


def ingame(tag, d):
    name = DIRS[d]
    if "-" not in name or os.path.isdir("%s/%s/warrior-walk-%s" % (M.ROOT, tag, name)):
        return M.walk_cells(tag, "warrior", name)
    return [M.crop("%s/%s/warrior-walk-%s_%d.png" % (M.ROOT, tag, name, i)) for i in range(1, 9)]


def body_frames(d):
    sh = Image.open(SHEET).convert("RGBA")
    cw, ch = 320, 256
    r, mirror = ROW_OF[d]
    out = []
    for f in range(4):
        c = sh.crop((f * cw, r * ch, (f + 1) * cw, (r + 1) * ch))
        if mirror:
            c = c.transpose(Image.FLIP_LEFT_RIGHT)
        bg = Image.new("RGBA", c.size, (255, 255, 255, 255))
        bg.alpha_composite(c)
        out.append(bg.convert("RGB").crop((60, 10, 260, 252)))
    return out


def main(out_dir, tag="unity"):
    os.makedirs(out_dir, exist_ok=True)
    for d in range(8):
        cells = ingame(tag, d)
        img = Image.new("RGB", (8 * M.CW, M.CH + 22), (30, 30, 30))
        dr = ImageDraw.Draw(img)
        for i, c in enumerate(cells):
            img.paste(c, (i * M.CW, 22))
            dr.text((i * M.CW + 6, 4), "F%d" % (i + 1), fill=(255, 255, 0))
        p = os.path.join(out_dir, "unity-warrior-walk-%s-8.jpg" % DIRS[d])
        img.save(p, quality=92)
        bf = body_frames(d)
        b = Image.new("RGB", (4 * 200 * 2, 242 * 2 + 22), (255, 255, 255))
        dr = ImageDraw.Draw(b)
        for i, c in enumerate(bf):
            b.paste(c.resize((400, 484), Image.NEAREST), (i * 400, 22))
            dr.text((i * 400 + 6, 4), "unity body F%d" % (i + 1), fill=(0, 0, 0))
        p2 = os.path.join(out_dir, "unity-body-walk-%s-4.png" % DIRS[d])
        b.save(p2)
        print(p, p2)


if __name__ == "__main__":
    main(sys.argv[1], *(sys.argv[2:3]))
