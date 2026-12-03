"""TEMPORARY silhouette test (01/12/2026, user: "cứ bê vào game nguyên con đi, tui chủ yếu test dáng"): the Wizard trickster-baked skin's
idle sheet becomes ONE whole ChatGPT drawing (same cell in all 8 dirs), with no head / hair / iris / back / weapon / collar layers.

usage: python Tools/wizard-whole-test-skin.py install <whole.png>   back up the real skin files to %TEMP% and install the test
       python Tools/wizard-whole-test-skin.py restore                put the real skin files back
Scale: the figure (hair top -> sole) gets the same height as the approved old Wizard down figure in the game cell, feet on feetY.
"""
import json
import os
import shutil
import sys
import tempfile

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import female_baked_figures as F  # noqa: E402

RES = os.path.join(F.ROOT, "Assets/Resources")
FILES = ["Sprites/classes/wizard/body/trickster-baked/idle.png", "Sprites/classes/wizard/body/trickster-baked/collar/idle.png",
         "Data/classes/wizard/test-skins/trickster-baked/class.json", "Data/classes/wizard/test-skins/trickster-baked/body.json"]
BAK = os.path.join(tempfile.gettempdir(), "zenonia-wizard-whole-test-backup")


def install(path):
    os.makedirs(BAK, exist_ok=True)
    for f in FILES:
        dst = os.path.join(BAK, f.replace("/", "__"))
        if not os.path.exists(dst):  # never overwrite the first (real) backup
            shutil.copy2(os.path.join(RES, f), dst)
    fr = F.male_frame()
    cw, ch, feet = fr["cellW"], fr["cellH"], fr["feetY"]
    old = F.figures(os.path.join(F.ROOT, "Assets/ArtLibrary/classes/wizard/trickster-baked/whole-old/down.png"), 1)[0]
    old_cell, info = F.to_cell(old, 0, fr)
    ys = np.nonzero(old_cell[..., 3].max(1) > 128)[0]
    target_h = ys.max() - ys.min()
    fig = F.figures(path, 1)[0]
    k = target_h / float(fig.shape[0])
    f = F.resize(fig, k)
    cell = np.zeros((ch, cw, 4), np.uint8)
    y0 = feet - f.shape[0] + 1
    x0 = (cw - f.shape[1]) // 2
    ys0, xs0 = max(0, y0), max(0, x0)
    cell[ys0:y0 + f.shape[0], xs0:x0 + f.shape[1]] = f[ys0 - y0:, xs0 - x0:][:ch - ys0, :cw - xs0]
    Image.fromarray(np.concatenate([cell] * 8, 0)).save(os.path.join(RES, FILES[0]))
    Image.fromarray(np.zeros((ch * 8, cw, 4), np.uint8)).save(os.path.join(RES, FILES[1]))
    cpath = os.path.join(RES, FILES[2])
    with open(cpath, encoding="utf-8") as fh:
        c = json.load(fh)
    c.update(hair=[], face=[], weapons=[], grips=[])
    c["note"] = "TEMP silhouette test (Tools/wizard-whole-test-skin.py): whole drawing only, no layers. Restore with 'restore'."
    with open(cpath, "w", encoding="utf-8") as fh:
        json.dump(c, fh, indent=1)
    print("installed", path, "height", target_h, "scale", round(k, 3))


def restore():
    for f in FILES:
        shutil.copy2(os.path.join(BAK, f.replace("/", "__")), os.path.join(RES, f))
    shutil.rmtree(BAK)
    print("restored")


if __name__ == "__main__":
    install(sys.argv[2]) if sys.argv[1] == "install" else restore()
