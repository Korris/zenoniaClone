"""Install the 10 ChatGPT-designed Warrior weapon sets (02/12/2026) as the swappable sword / shield items of the V6.2 layered Warrior.

Run AFTER the standard install order on a BUILD COPY (never on the open project):
    build-warrior-v6-layered-skin.py install ROOT -> build-male-v62-skins.py -> build-archer-v62-skin.py -> build-male-v62-eyes.py
    python Tools/install-warrior-v62-weapon-sets.py install ROOT      (or `sheet OUT.png` = contact sheet of the installed art)

Source: Assets/ArtLibrary/classes/warrior/trickster-v6/weapons/set-NN/{sword,shield,meta}.png|json (Tools/warrior_v62_weapon_sets_art.py).
Writes ROOT/Assets/Resources/Sprites/classes/warrior/weapons/trickster-v6-sets/ (sword-tN, sword-tN-front, shield-N-dV, + .meta) and
replaces the weapon / offhand entries of ROOT/.../Data/classes/warrior/test-skins/trickster-baked/class.json "weapons" (grips untouched:
item N = set N+1, item 0 = set 1 Starward = default; X / Z cycle swords, Shift+X / Shift+Z shields; HeroLayeredSet counts items from json).

Size rules (docs/sprite-rules.md "Quy tac tu the cam" 3: one size per weapon): every sword = the current sword LENGTH (art 246 px tall,
244 px blade-to-pommel + 1 px pad, like trickster-baked sword-t0..t9), grip on the measured handle, >= GUARD_CLEAR below the guard
(the fist does not cover the guard); front view (view 1) clears FIST_BAND under the grip as baked_gear. Shield: one front picture per set,
scaled to the area of the current shield (98 x 145 at view 1) and squeezed per Dir8 view by the same ratios as the current per-view
boxes (trickster-baked shield-0-d0..d7), grip at the centre.
"""
import json
import os
import sys
import uuid

import numpy as np
from PIL import Image

ROOT = os.path.abspath(os.path.join(os.path.dirname(__file__), ".."))
SETS = os.path.join(ROOT, "Assets/ArtLibrary/classes/warrior/trickster-v6/weapons")
REL = "Sprites/classes/warrior/weapons/trickster-v6-sets/"
CLASS_JSON = "Data/classes/warrior/test-skins/trickster-baked/class.json"
META_REL = "Sprites/classes/warrior/weapons/trickster-baked/sword-t0.png.meta"  # texture import settings copied from the current sword (new guid)
META_FALLBACK = "D:/temp/zu-copy/Assets/Resources/"
SWORD_H = 244          # trimmed sword height (px) = the current sword length
GUARD_CLEAR = 23       # px from the grip point up to the guard (baked_gear)
FIST_BAND = 13         # px of the sword cleared under the grip in the front view (baked_gear)
# current per-view shield boxes (trickster-baked shield-0-d<v>.png sizes); view v + 1 in class.json
BOXES = [(98, 145), (45, 140), (42, 165), (45, 170), (60, 155), (75, 155), (103, 155), (105, 170)]
SHIELD_MAX_H = 160     # cap of the view-0 height for a tall shield


def resize(a, w, h):
    return np.array(Image.fromarray(a, "RGBA").resize((max(1, int(round(w))), max(1, int(round(h)))), Image.LANCZOS))


def pad1(a):
    out = np.zeros((a.shape[0] + 2, a.shape[1] + 2, 4), np.uint8)
    out[1:-1, 1:-1] = a
    return out


def sword_items(n):
    d = os.path.join(SETS, "set-%02d" % n)
    art = np.array(Image.open(os.path.join(d, "sword.png")).convert("RGBA"))
    with open(os.path.join(d, "meta.json"), encoding="utf-8") as fh:
        m = json.load(fh)
    k = SWORD_H / art.shape[0]
    a = pad1(resize(art, art.shape[1] * k, SWORD_H))
    top, bot = m["handle_top"] * k + 1, m["handle_bottom"] * k + 1
    gy = min(max((top + bot) / 2.0, top + GUARD_CLEAR), bot)
    gx = m["handle_x"] * k + 1
    fr = a.copy()
    fr[max(0, int(gy - GUARD_CLEAR + 1)):int(gy + FIST_BAND)] = 0
    return a, fr, (round(gx, 1), round(gy, 1))


def shield_views(n):
    art = np.array(Image.open(os.path.join(SETS, "set-%02d" % n, "shield.png")).convert("RGBA"))
    h, w = art.shape[:2]
    s = (BOXES[0][0] * BOXES[0][1] / float(w * h)) ** 0.5
    s = min(s, SHIELD_MAX_H / float(h))
    return [resize(art, w * s * bw / BOXES[0][0], h * s * bh / BOXES[0][1]) for bw, bh in BOXES]


def write_png(res, rel, a, metas):
    path = os.path.join(res, rel + ".png")
    Image.fromarray(a, "RGBA").save(path)
    if not os.path.exists(path + ".meta"):
        lines = metas.splitlines()
        lines[1] = "guid: " + uuid.uuid4().hex
        with open(path + ".meta", "w", encoding="utf-8", newline="\n") as fh:
            fh.write("\n".join(lines) + "\n")


def install(root):
    res = os.path.join(root, "Assets/Resources")
    os.makedirs(os.path.join(res, REL), exist_ok=True)
    src = next(p for p in (os.path.join(res, META_REL), os.path.join(ROOT, "Assets/Resources", META_REL), META_FALLBACK + META_REL) if os.path.exists(p))
    with open(src, encoding="utf-8") as fh:
        metas = fh.read()
    weapons = []
    for n in range(1, 11):
        item = n - 1
        a, fr, (gx, gy) = sword_items(n)
        write_png(res, REL + "sword-t%d" % item, a, metas)
        write_png(res, REL + "sword-t%d-front" % item, fr, metas)
        for view, sheet in ((0, "sword-t%d" % item), (1, "sword-t%d-front" % item)):
            weapons.append({"part": "weapon", "sheet": REL + sheet, "gx": gx, "gy": gy, "overHand": False, "view": view, "item": item})
        for v, sa in enumerate(shield_views(n)):
            write_png(res, REL + "shield-%d-d%d" % (item, v), sa, metas)
            # overHand as the current shield views (front-facing left hand views draw over the hand)
            weapons.append({"part": "offhand", "sheet": REL + "shield-%d-d%d" % (item, v), "gx": sa.shape[1] / 2.0, "gy": sa.shape[0] / 2.0,
                            "overHand": v in (0, 5, 6, 7), "view": v + 1, "item": item})
        print("set %d: sword %dx%d grip (%.1f, %.1f), shield view0 %dx%d" % (n, a.shape[1], a.shape[0], gx, gy, *shield_views(n)[0].shape[1::-1]))
    cj = os.path.join(res, CLASS_JSON)
    with open(cj, encoding="utf-8") as fh:
        c = json.load(fh)
    c["weapons"] = [w for w in c.get("weapons", []) if w.get("part") not in ("weapon", "offhand")] + weapons
    with open(cj, "w", encoding="utf-8") as fh:
        json.dump(c, fh, ensure_ascii=False, indent=1)
    print("class.json: %d weapon entries (10 swords x 2 views + 10 shields x 8 views)" % len(weapons))


def sheet(out, root=ROOT):
    """Contact sheet: per set the sword (game size) + shield views 0..7, on a dark and a light band."""
    res = os.path.join(root, "Assets/Resources")
    rows = []
    for item in range(10):
        ims = [Image.open(os.path.join(res, REL + "sword-t%d.png" % item))] + [Image.open(os.path.join(res, REL + "shield-%d-d%d.png" % (item, v))) for v in range(8)]
        w = sum(i.width + 8 for i in ims)
        r = Image.new("RGBA", (w, 250), (52, 50, 60, 255))
        x = 0
        for i in ims:
            r.alpha_composite(i.convert("RGBA"), (x, (250 - i.height) // 2))
            x += i.width + 8
        rows.append(r)
    W = max(r.width for r in rows)
    c = Image.new("RGBA", (W * 2 + 20, 250 * 5), (52, 50, 60, 255))
    for i, r in enumerate(rows):
        c.alpha_composite(r, ((i // 5) * (W + 20), (i % 5) * 250))
    c.save(out)


if __name__ == "__main__":
    if sys.argv[1] == "install":
        # 02/12: art V1 rejected (user wants MU-style distinct silhouettes); install only once the new sets are approved and cut
        if os.environ.get("WEAPON_SETS_GO") != "1":
            print("weapon sets: install paused (set WEAPON_SETS_GO=1 once the redesigned sets are approved and cut)")
            sys.exit(0)
        install(sys.argv[2])
    elif sys.argv[1] == "sheet":
        sheet(sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else ROOT)
