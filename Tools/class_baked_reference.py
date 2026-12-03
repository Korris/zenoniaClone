"""Warrior `trickster-baked` reference cells for the baked class skins (Tools/build-class-baked-skins.py, 30/11/2026).

The Mechanic / Archer bodies are drawn by ChatGPT ON the Warrior's weaponless bald template body (same pose, same bald head), so the shared
Warrior heads fit them. This module rebuilds, exactly like Tools/build-warrior-trickster-test-skins.py (read only, its functions imported),
the Warrior cell grid (406 x 510, feet 498) and `Bd` = the Warrior weaponless bald body registered in each Dir8 cell: the class figures are
registered onto Bd. Cached in %TEMP% (the Warrior registration takes ~1 min).
"""
import importlib.util
import os
import tempfile

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
CACHE = os.path.join(tempfile.gettempdir(), "zenonia-class-baked-reference.npz")


def warrior_module():
    p = os.path.join(ROOT, "Tools", "build-warrior-trickster-test-skins.py")
    spec = importlib.util.spec_from_file_location("warrior_trickster_test_skins", p)
    m = importlib.util.module_from_spec(spec)
    spec.loader.exec_module(m)
    return m


def reference(refresh=False):
    """dict: cell_w, cell_h, feet_y, Bd (8 x cell RGBA, Warrior weaponless bald body), T (bald template with gear), cuts (8)."""
    if not refresh and os.path.exists(CACHE):
        z = np.load(CACHE)
        return {k: z[k] for k in z.files}
    import baked_template_head as bth
    W = warrior_module()
    cfg = W.SKINS["trickster-baked"]
    rows = W.split_rows(cfg, cfg["split_src"], "trickster-baked")
    m = cfg["margin"]
    tallest = max(f.shape[0] for f in rows)
    if (tallest + 2 * m) * 8 > W.MAX_TEX:  # same shrink as the Warrior build
        k = (W.MAX_TEX / 8.0 - 2 * m - 2) / tallest
        rows = [np.array(Image.fromarray(f, "RGBA").resize((max(1, round(f.shape[1] * k)), max(1, round(f.shape[0] * k))), Image.LANCZOS))
                for f in rows]
    anchor = W.head_center_x
    half_w = max(max(anchor(f), f.shape[1] - anchor(f)) for f in rows)
    cell_w = int(np.ceil(half_w + m)) * 2
    cell_h = max(f.shape[0] for f in rows) + 2 * m
    feet_y = cell_h - m
    sheet = Image.new("RGBA", (cell_w, cell_h * 8), (0, 0, 0, 0))
    for i, f in enumerate(rows):
        sheet.alpha_composite(Image.fromarray(f, "RGBA"), (int(round(cell_w / 2.0 - anchor(f))), i * cell_h + feet_y - f.shape[0]))
    sheet0 = np.array(sheet)
    tcfg = cfg["template"]
    T, Bd, cuts = bth.template_cells(sheet0, cell_h, W.split_rows(cfg, tcfg["template"], "t"), W.split_rows(cfg, tcfg["body"], "b"))
    out = {"cell_w": np.array(cell_w), "cell_h": np.array(cell_h), "feet_y": np.array(feet_y), "Bd": np.stack(Bd), "T": np.stack(T),
           "cuts": np.array(cuts)}
    np.savez_compressed(CACHE, **out)
    return out


def _sheet_cell(path, d, cw=406, ch=510):
    a = np.array(Image.open(path).convert("RGBA"))
    return a[:, d * cw:(d + 1) * cw] if a.shape[1] >= 8 * cw else a[d * ch:(d + 1) * ch]


def shared_head_cells(style=0):
    """The 8 cells of the shared head `style` as listed in the Warrior class.json (wherever the heads live)."""
    import json
    with open(os.path.join(ROOT, "Assets/Resources/Data/classes/warrior/test-skins/trickster-baked/class.json"), encoding="utf-8") as fh:
        hd = next(h for h in json.load(fh)["hair"] if h["style"] == style)
    return [_sheet_cell(os.path.join(ROOT, "Assets/Resources", hd["sheet"] + ".png"), d) for d in range(8)]


def warrior_cells():
    """The in-game Warrior idle cells: body + shared head 0 + collar overlay (the base ChatGPT drew the class outfits on, 30/11 v2)."""
    b = os.path.join(ROOT, "Assets/Resources/Sprites/classes/warrior/body/trickster-baked/")
    head = shared_head_cells(0)
    out = []
    for d in range(8):
        c = Image.fromarray(_sheet_cell(b + "idle.png", d))
        c.alpha_composite(Image.fromarray(head[d]))
        if os.path.exists(b + "collar/idle.png"):
            c.alpha_composite(Image.fromarray(_sheet_cell(b + "collar/idle.png", d)))
        out.append(np.array(c))
    return out


if __name__ == "__main__":
    r = reference(refresh=True)
    print("cell %dx%d feet %d cuts %s" % (r["cell_w"], r["cell_h"], r["feet_y"], list(r["cuts"])))
