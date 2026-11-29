"""Trickster-style MODULAR idle of the other classes (29/11/2026, user: "them 1 agent ve idle cho cac nhan vat con lai"): wizard, assassin,
mechanic, cleric, archer, built like the Warrior test skin "trickster-modular" (Tools/build-warrior-trickster-modular-skin.py).

Every class SHARES the Warrior head master (bald, blank face, same skull, same HeadAnchor), so all Paper Doll V3 hair / faces fit with no new
art: ChatGPT draws each class body over the Warrior bald body (trickster_class_idle_refs), the fit puts each figure's head on the Warrior head
(trickster_class_idle_fit) and the class reuses the Warrior body.json head anchors and the Warrior class.json face / eye entries
(copied at write time: rerun `write` after the Warrior faces change); hair = the per-gender set (class.json hairGender, GenderHair), Warrior hair as stand-in. Weapons / offhands are separate layers with grips
(trickster_class_idle_gear). Idle only; walk / attack draw the idle frame with the code stand-in motion.

usage: python Tools/build-class-trickster-modular-skin.py refs   <class|all>     reference sheets sent to ChatGPT
       python Tools/build-class-trickster-modular-skin.py fit    <class|all>     fitted bald cells -> ArtLibrary .../fitted/bald-8dir.png
       python Tools/build-class-trickster-modular-skin.py write  <class|all>     sheets + json into Assets/Resources (needs fit)
       python Tools/build-class-trickster-modular-skin.py check  <class|all> OUT  game-order composites (trickster_class_idle_check)
Outputs per class: Sprites/classes/<c>/body/trickster-modular/idle.png (+ hand/idle.png, empty), Sprites/classes/<c>/weapons/trickster-modular/,
Data/classes/<c>/test-skins/trickster-modular/{body,class}.json. Turned on by dev-start.json classTestSkin "trickster-modular".
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import trickster_class_idle_classes as cfg  # noqa: E402
import trickster_class_idle_fit as fit  # noqa: E402

ROOT = fit.ROOT
RES = os.path.join(ROOT, "Assets/Resources")
SKIN = "trickster-modular"


def art(cls, *p):
    return os.path.join(ROOT, "Assets/ArtLibrary/classes", cls, SKIN, *p)


def figures_of(cls):
    """8 Dir8 figures from the class's ChatGPT sources (None where a source is missing)."""
    c = cfg.CLASSES[cls]
    figs = [None] * 8
    if os.path.exists(art(cls, "src", c["down"])):
        figs[0] = fit.figures(art(cls, "src", c["down"]), 1)[0]
    for name, dirs in (("left4", cfg.LEFT4_DIRS), ("right3", cfg.RIGHT3_DIRS)):
        p = art(cls, "src", c[name])
        if os.path.exists(p):
            for d, f in zip(dirs, fit.figures(p, len(dirs))):
                figs[d] = f
    return figs


def cmd_fit(cls):
    cells, anchors, b, log = fit.fit_class(figures_of(cls))
    dropped = 0
    for d in range(8):
        if cells[d] is not None:
            cells[d], n = fit.drop_key_hue(cells[d], cfg.CLASSES[cls]["key"])
            dropped += n
    log.append("key-hue specks dropped: %d px" % dropped)
    blank = np.zeros((b["cellH"], b["cellW"], 4), np.uint8)
    sheet = np.concatenate([c if c is not None else blank for c in cells], axis=0)
    os.makedirs(art(cls, "fitted"), exist_ok=True)
    Image.fromarray(sheet, "RGBA").save(art(cls, "fitted", "bald-8dir.png"))
    print(cls + ":\n  " + "\n  ".join(log))


def load_fitted(cls):
    master, b = fit.warrior_master()
    s = np.array(Image.open(art(cls, "fitted", "bald-8dir.png")).convert("RGBA"))
    cells = [s[i * b["cellH"]:(i + 1) * b["cellH"]] for i in range(8)]
    anchors = [(h["x"], h["y"]) for h in sorted(b["head"], key=lambda h: h["dir"])]
    # 29/11: skull top = the Warrior master's exactly. The fitted Wizard / Archer / Assassin skulls stick 1-2 px out of the master skull
    # (Wizard "up": a 66 px arc above the head anchor - 40 px) and the gender hair, fitted on the master head, leaves that rim showing
    # (thin skin / outline arc above Soft Bob). Pixels above anchor - 40 that the master head does not cover are erased.
    for d, c in enumerate(cells):
        top = int(anchors[d][1]) - 40
        c[:top][master[d][:top, :, 3] <= 128] = 0
    return cells, anchors, b


def save(rel, arr):
    p = os.path.join(RES, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    Image.fromarray(arr, "RGBA").save(p)


def cmd_write(cls):
    import trickster_class_idle_gear as gear
    import trickster_class_idle_compose as comp
    cells, anchors, b = load_fitted(cls)
    body_dir = "Sprites/classes/%s/body/%s/" % (cls, SKIN)
    data_dir = "Data/classes/%s/test-skins/%s/" % (cls, SKIN)
    save(body_dir + "idle.png", np.concatenate(cells, axis=0))
    save(body_dir + "hand/idle.png", np.zeros_like(np.concatenate(cells, axis=0)))  # the layered path reads a hand sheet; the painted fists hold the gear
    weapons, grips = gear.write_gear(cls, save)
    note = ("%s test skin '%s' (Tools/build-class-trickster-modular-skin.py): idle only, 8 painted rows; bald blank-face body on the shared "
            "Warrior head master (same head anchors), Warrior Paper Doll V3 hair / faces, class weapons on grips; walk / attack = idle stand-in." % (cls.title(), SKIN))
    wb = dict(b)
    body = {"note": note, "cellW": wb["cellW"], "cellH": wb["cellH"], "feetY": wb["feetY"], "bodyPx": wb["bodyPx"], "sheets": body_dir,
            "anims": [{"name": "idle", "frames": 1}], "head": wb["head"]}
    wj = comp.warrior_class_json()
    hair = wj["hair"]  # stand-in until the per-gender Paper Doll hair (GenderHair, Data/hair/hair-styles.json) exists
    gp = os.path.join(RES, "Data/hair/hair-styles.json")
    if os.path.exists(gp):  # 29/11: the Warrior strips moved into the gender set (Sprites/hair/<gender>/<slug>/): fallback = this gender's entries
        with open(gp, encoding="utf-8") as fh:
            hair = json.load(fh).get(cfg.CLASSES[cls]["gender"], []) or hair
    clsj = {"note": note, "body": data_dir + "body", "fixedOutfit": True, "hairRamp": cfg.CLASSES[cls]["hairRamp"], "eyeRamps": wj["eyeRamps"],
            "eyeRampNames": wj["eyeRampNames"], "hair": hair, "face": wj["face"], "headgear": [], "weapons": weapons, "grips": grips}
    if os.path.exists(os.path.join(RES, "Data/hair/hair-styles.json")):  # HeroLayeredSet then IGNORES "hair": only opt in once the gender set exists
        clsj["hairGender"] = cfg.CLASSES[cls]["gender"]
    import trickster_paperdoll_layers as pdl
    c = cfg.CLASSES[cls]
    if c["gender"] == "female":  # faceStyle 0 (dev-start / old saves / new character) shows the female default, not the male face 0 (HeroLayeredSet.DefaultFace)
        clsj["defaultFace"] = pdl.FEMALE_DEFAULT_FACE
    # 29/11 class default look like lineup 2: the class eye colour is every face's own iris colour (eye colour -1), hair style 0 = defaultHair
    ramp = wj["eyeRamps"][c["eye"]]
    clsj["face"] = [dict(f, eyeRamp=ramp) if "mask" in f else f for f in wj["face"]]
    clsj["defaultHair"] = c["defaultHair"]
    clsj["defaultHairColor"] = c["hairColor"]
    os.makedirs(os.path.join(RES, data_dir), exist_ok=True)
    for name, obj in (("body.json", body), ("class.json", clsj)):
        with open(os.path.join(RES, data_dir, name), "w", encoding="utf-8") as fh:
            json.dump(obj, fh, indent=1)
    print("%s: wrote body / hand / gear %s / json (hair %d, faces %d)" % (cls, [w["sheet"].split("/")[-1] for w in weapons], len(hair), len(wj["face"])))


def run(cmd, which, rest):
    names = list(cfg.CLASSES) if which == "all" else [which]
    if cmd == "check" and which == "all":  # + the all-classes lineup (down + down-right)
        import trickster_class_idle_check as chk
        out = rest[0] if rest else art("wizard", "check")
        chk.lineup([(c, chk.run(c, load_fitted(c), out)) for c in names], os.path.join(out, "classes-idle-lineup.png"))
        return
    for cls in names:
        if cmd == "refs":
            import trickster_class_idle_refs as refs
            print(refs.write_refs(cls, cfg.CLASSES[cls]["key"]))
        elif cmd == "fit":
            cmd_fit(cls)
        elif cmd == "write":
            cmd_write(cls)
        elif cmd == "check":
            import trickster_class_idle_check as chk
            chk.run(cls, load_fitted(cls), rest[0] if rest else art(cls, "check"))
        else:
            raise SystemExit(__doc__)


if __name__ == "__main__":
    if len(sys.argv) < 3:
        raise SystemExit(__doc__)
    run(sys.argv[1], sys.argv[2], sys.argv[3:])
