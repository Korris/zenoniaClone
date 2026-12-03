"""V6.4 ATTACK drawing kit for ChatGPT (03/12/2026): Archer, Wizard, Cleric, Assassin.

User (verbatim): "attack của archer cho nó đứng dạng chân ra kéo cung đi đứng thẳng trông chán quá , làm attack cho wizard và cleric luôn.
assasin làm attack luôn nhưng chỉ đánh 1 cái và ko cần di chuyển tới như bản cũ". Recipe: docs/pending-tasks.md (03/12 ATTACK V6.4).

Writes into Assets/ArtLibrary/classes/<cls>/trickster-v6/attack-v64/ref/ (from the INSTALLED skin of the build copy):
  <cls>-idle-noweapon-d<d>-<dir>-x2.png   approved idle per dir as the game draws it, WITHOUT weapon, 2x, sand bg (character / size ref)
  <cls>-idle-8dir.png                      the same idle WITH the weapon (which weapon, which hand, how big)
  guide-1row.png                           V6.2 landmark lines, one row of 8 frame boxes (rule 11 of the ChatGPT art rules)
  v6-direction-guide-template.png          the V6.2 direction guide template (docs/reference/character-trickster-style/)
  unity-female/unity-attack-d<d>-<dir>.png female classes only: branch unity (1bc7ffb0) shared female body attack1 / attack2 / attack3,
                                           4 frames each, 1x (unity drew 5 dirs and MIRRORED the left ones: d5-d7 here are mirrors, motion only)
The prompt template (prompt-template.txt) is written by hand next to them.

usage: python Tools/attack-v64-ref-kit.py <archer|wizard|cleric|assassin|all>
env FEMALE_RES / MALE_RES = <copy>/Assets/Resources (default D:/temp/zu-copy/Assets/Resources)
"""
import io
import os
import shutil
import subprocess
import sys

import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
ROOT = os.path.dirname(HERE)
RES = os.environ.get("FEMALE_RES", os.environ.get("MALE_RES", "D:/temp/zu-copy/Assets/Resources"))
NAMES = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
FEMALE = ["wizard", "cleric", "assassin"]
UNITY = "1bc7ffb0"
# unity sheet row per dir (rows: down, down-right, right, up-right, up) and whether the left dir is that row mirrored
UNITY_ROW = {0: (0, False), 1: (1, False), 2: (2, False), 3: (3, False), 4: (4, False), 5: (3, True), 6: (2, True), 7: (1, True)}
BG = (214, 196, 160, 255)


def ref_dir(cls):
    return os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, "trickster-v6/attack-v64/ref")


def run(args, env_extra):
    env = dict(os.environ, **env_extra)
    print(">", " ".join(args))
    subprocess.check_call([sys.executable] + args, env=env, cwd=ROOT)


def female_refs(cls, out):
    env = {"FEMALE_ART_KIND": "trickster-v6", "FEMALE_RES": RES}
    run([os.path.join(HERE, "v63-walk-idle-noweapon-refs.py"), cls, out], env)
    os.environ.update(env)  # read by female_baked_write at import
    sys.path.insert(0, HERE)
    import female_v62_idle_ref as IR  # idle WITH weapon as the game draws it (same layout as that tool's <cls>-idle-8dir.png)
    cells = IR.idle_cells(cls)
    y0, y1 = 60, 505
    strip = Image.new("RGB", (406 * 8, y1 - y0 + 24), BG[:3])
    dr = ImageDraw.Draw(strip)
    for d, c in enumerate(cells):
        strip.paste(IR.on_bg(c, BG[:3]).crop((0, y0, 406, y1)).convert("RGB"), (d * 406, 24))
        dr.text((d * 406 + 8, 4), IR.NAMES[d], fill=(0, 0, 0))
    strip.save(os.path.join(out, "%s-idle-8dir.png" % cls), optimize=True)
    run([os.path.join(HERE, "female_v62_motion_guide.py"), cls, "1", os.path.join(out, "guide-1row.png")], {})
    unity_strips(out)


def archer_refs(out):
    env = {"MALE_RES": RES}
    run([os.path.join(HERE, "male-v64-walk-compose.py"), "refs", "archer", out], env)
    run([os.path.join(HERE, "male-v64-walk-compose.py"), "strip", "archer", "idle", os.path.join(out, "archer-idle-8dir.png")], env)
    run([os.path.join(HERE, "warrior_v62_walk_guide.py"), "1", os.path.join(out, "guide-1row.png")], {})


def git_png(path):
    raw = subprocess.check_output(["git", "show", "%s:%s" % (UNITY, path)], cwd=ROOT)
    return np.array(Image.open(io.BytesIO(raw)).convert("RGBA"))


def unity_strips(out):
    """One picture per dir: unity attack1 / attack2 / attack3 (rows) x 4 frames, cropped to the figures, sand bg, labelled."""
    sub = os.path.join(out, "unity-female")
    os.makedirs(sub, exist_ok=True)
    sheets = [git_png("Assets/Resources/Sprites/hero-layered/female/body/attack%d.png" % i) for i in (1, 2, 3)]
    cw, ch = 320, 256  # unity body.json cellW / cellH, 4 frames x 5 rows
    for d in range(8):
        row, mirror = UNITY_ROW[d]
        cells = [[s[row * ch:(row + 1) * ch, f * cw:(f + 1) * cw] for f in range(4)] for s in sheets]
        a = np.zeros((ch, cw), bool)
        for r in cells:
            for c in r:
                a |= c[..., 3] > 0
        ys, xs = np.nonzero(a)
        x0, x1, y0, y1 = max(0, xs.min() - 8), min(cw, xs.max() + 9), max(0, ys.min() - 8), min(ch, ys.max() + 9)
        w, h = x1 - x0, y1 - y0
        img = Image.new("RGBA", (w * 4 + 90, h * 3), BG)
        dr = ImageDraw.Draw(img)
        for i, r in enumerate(cells):
            dr.text((4, i * h + 4), "attack%d" % (i + 1), fill=(60, 40, 20, 255))
            for f, c in enumerate(r):
                c = c[y0:y1, x0:x1]
                if mirror:
                    c = c[:, ::-1]
                img.alpha_composite(Image.fromarray(np.ascontiguousarray(c)), (90 + f * w, i * h))
        img = img.convert("RGB")
        img.save(os.path.join(sub, "unity-attack-d%d-%s.png" % (d, NAMES[d])), optimize=True)
    print("unity strips ->", sub)


def make(cls):
    out = ref_dir(cls)
    os.makedirs(out, exist_ok=True)
    if cls == "archer":
        archer_refs(out)
    else:
        female_refs(cls, out)
    shutil.copy(os.path.join(ROOT, "docs/reference/character-trickster-style/v6-direction-guide-template.png"),
                os.path.join(out, "v6-direction-guide-template.png"))
    print(cls, "kit ->", out)


if __name__ == "__main__":
    for c in (["archer"] + FEMALE if sys.argv[1] == "all" else [sys.argv[1]]):
        make(c)
