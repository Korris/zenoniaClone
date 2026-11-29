"""Warrior test skin "trickster-modular" (28/11/2026): the Trickster Online style Warrior idle as a MODULAR sprite, ChatGPT's plan
(docs/reference/character-trickster-style/modular-sprite-5-sheets-plan-chatgpt.txt): one-piece bald body (outfit, face, ears, empty fists) +
hair layer on the head anchor + sword (right fist) and shield layers + hair colour by the HeroRecolor 5-tone ramp. Idle only, 8 Dir8 rows.

Reuses the layered hero path (HeroLayeredSet / HeroLayeredView, the Knight V3 system): body.json head anchors, class.json hair strips (refW = w,
so hair is NEVER scaled per frame), weapon grips per Dir8 dir (+ `view` = which shield art), hand layer over the sword handle,
class.json `hairRamp` = the skin's own blond. Turned on by dev-start.json warriorTestSkin "trickster-modular".

Layers (all in the approved one-piece cell, Tools/build-warrior-trickster-test-skins.py, same cell size and bodyPx):
  body   Sprites/classes/warrior/body/trickster-modular/idle.png (+ hand/idle.png)    <- bald master fitted per dir (trickster_modular_body),
         its brows / eyes / mouth erased (BLANK face: the LOCKED head master of Paper Doll V3)
  hair / faces = ASTERIA PAPER DOLL V3 (29/11, ChatGPT's plan docs/reference/character-trickster-style/hair-face-without-cut-tool-answer-chatgpt.txt):
         ChatGPT draws ONLY the hair (grey hollow wig) / ONLY the features on flat #FF00FF, over flat #00FF00 placeholders of our exact master
         heads (trickster_paperdoll_refs); the tool only keys, mattes, aligns (alignment.json), validates (trickster_paperdoll_key / _align /
         _import / _layers). Nothing is cut out of a full sprite.
  hair   29/11: the MALE gender hair set (class.json hairGender "male", Data/hair/hair-styles.json, Tools/build-gender-hair.py); hair 0 / 1 here
         (trickster_paperdoll_layers.HAIRS) only feed check / paperdoll-preview; class.json hairRamp = approved blond
  face n Sprites/classes/warrior/faces/trickster-modular/<n>.png = FaceEyes (eyes + near-black brows, iris grey + <n>-mask.png R = iris) and
         <n>-mouth.png = FaceMouth (class.json face entry mouthSheet), 3 drawn dirs + 2 mirrored, back dirs empty.
         0 Original, 1 Mischievous, 2 Cheerful, 3 Cool, 4 Fierce, 5 Sleepy, 6 Innocent (trickster_paperdoll_layers.FACES)
  gear   Sprites/classes/warrior/weapons/trickster-modular/{sword,shield,shield-back,shield-edge}.png (trickster_modular_gear)

usage: python Tools/build-warrior-trickster-modular-skin.py fit     (slow: fits the bald strips, writes ArtLibrary .../fitted/bald-8dir.png)
       python Tools/build-warrior-trickster-modular-skin.py write   (sheets + json into Assets/Resources; prints the paper-doll import report)
       python Tools/build-warrior-trickster-modular-skin.py check OUT_DIR   (game-order composites, every dir, both hairstyles, vs the approved idle)
       python Tools/build-warrior-trickster-modular-skin.py paperdoll-refs  (geometry / master / design sheets sent to ChatGPT, src/paperdoll/ref/)
       python Tools/build-warrior-trickster-modular-skin.py paperdoll-preview OUT_DIR  (keyed assets on 3 bgs, every hair x face x 8 dirs, dyes, eye colours)
"""
import json
import os
import sys

import numpy as np
from PIL import Image

sys.path.insert(0, os.path.dirname(os.path.abspath(__file__)))
import trickster_modular_core as core  # noqa: E402
import trickster_modular_gear as gear  # noqa: E402
import trickster_modular_hair as hairmod  # noqa: E402
import trickster_modular_face as facemod  # noqa: E402
import trickster_modular_body as tbody  # noqa: E402

ART = os.path.join(core.ROOT, "Assets/ArtLibrary/classes/warrior/trickster-modular")
FITTED = os.path.join(ART, "fitted/bald-8dir.png")
RES = os.path.join(core.ROOT, "Assets/Resources")
BODY_DIR = "Sprites/classes/warrior/body/trickster-modular/"
HAIR_DIR = "Sprites/classes/warrior/hair/trickster-modular/"
GEAR_DIR = "Sprites/classes/warrior/weapons/trickster-modular/"
FACE_DIR = "Sprites/classes/warrior/faces/trickster-modular/"
DATA_DIR = "Data/classes/warrior/test-skins/trickster-modular/"
# ChatGPT Iris Palette V1.0 (docs/reference/character-trickster-style/modular-idle/eye-iris-palette-v1-chatgpt.txt), as line, deep, shadow, base, light
EYE_PALETTE = [("sapphire blue", "#15213F #20366B #315DA6 #459DE1 #96E3FF"), ("ruby red", "#401322 #70182F #B32946 #E94E60 #FFAA91"),
               ("emerald green", "#12382A #195B3D #268B58 #49C884 #A2F4B3"), ("amber gold", "#432817 #79471B #BB7825 #EFB341 #FFE6A1"),
               ("amethyst purple", "#2D1947 #4D286E #8050AD #B17BDE #E7BCFF"), ("chestnut brown", "#302019 #523321 #805337 #B78051 #E8BA88"),
               ("ice cyan", "#15333E #205C73 #358DA8 #65C9DD #C4F7FF"), ("silver gray", "#252631 #414653 #687380 #A0ADBA #E2ECF4")]


# the approved blond (deep, shadow, base, light, line) measured from the approved one-piece idle's hair: hair default colour (class.json hairRamp)
HAIR_RAMP = "#B7524F,#DF6B55,#FCCB7D,#FEEABC,#260112"


def eye_ramps():
    """class.json eyeRamps in the hairRamp order deep, shadow, base, light, line."""
    out = []
    for _, tones in EYE_PALETTE:
        ln, dp, sh, bs, lt = tones.split()
        out.append(",".join([dp, sh, bs, lt, ln]))
    return out


def load_fitted():
    refs, b = core.ref_cells()
    s = np.array(Image.open(FITTED).convert("RGBA"))
    return [s[i * b["cellH"]:(i + 1) * b["cellH"]] for i in range(8)], refs, b


def cmd_fit():
    import trickster_modular_body as tb
    out, refs, b, log = tb.fit_all()
    sheet = np.concatenate(out, axis=0)
    os.makedirs(os.path.dirname(FITTED), exist_ok=True)
    Image.fromarray(sheet, "RGBA").save(FITTED)
    print("\n".join(log))
    print("wrote", FITTED)


def save(rel, arr):
    p = os.path.join(RES, rel)
    os.makedirs(os.path.dirname(p), exist_ok=True)
    Image.fromarray(arr, "RGBA").save(p)
    return p


def build():
    """Everything the game reads: dict of arrays + json, shared by write and check.
    Hair + faces = Asteria Paper Doll V3 (29/11): isolated ChatGPT assets keyed + aligned onto these exact bodies (trickster_paperdoll_layers);
    nothing is cut out of a full sprite any more (the retired cut / diff paths: Tools/retired-trickster-cut-diff/, hairmod.default_hair / second_hair)."""
    painted, refs, b = load_fitted()
    anchors = [core.skull(c)[:2] for c in painted]  # head anchor = bald skull centre, the same point in body, face and hair cells
    bodies = []
    for d in range(8):  # blank face on the body (the painted face is erased; faces are their own layers)
        blank, _, _ = facemod.split_face(facemod.fill_pinholes(painted[d]))  # 29/11: no see-through key pinholes on the body
        bodies.append(tbody.fill_body_pinholes(blank))  # 29/11: and none on the trousers / shoes / lower jacket
    import trickster_paperdoll_layers as pdl
    master = (bodies, anchors)
    log = []
    hairs = {n: pdl.hair_cells(name, f, master, log) for n, name, f in pdl.HAIRS}
    face_out = {}
    for n, name, f in pdl.FACES:
        if all(os.path.exists(p) for p in (pdl.raw(f) if isinstance(f, tuple) else (pdl.raw(f),)) if isinstance(p, str)):
            face_out[n] = pdl.face_cells(name, f, master, log)  # (eye cells, iris mask cells, own iris tones, mouth cells)
    sword, sgrip, shields, shgrips = gear.cut_gear()
    hands = [gear.hand_cell(bodies[d], d) for d in range(8)]
    return dict(bodies=bodies, refs=refs, b=b, anchors=anchors, hairs=hairs, hair0=hairs.get(0), hair1=hairs.get(1), ramp=HAIR_RAMP.split(","),
                faces=face_out, eye_ramps=eye_ramps(), sword=sword, sgrip=sgrip, shields=shields, shgrips=shgrips, hands=hands, import_log=log)


def gender_hair_entries(gender):
    """The gender hair set's entries (Data/hair/hair-styles.json, Tools/build-gender-hair.py write), [] when not written yet."""
    p = os.path.join(RES, "Data/hair/hair-styles.json")
    if not os.path.exists(p):
        return []
    with open(p, encoding="utf-8") as fh:
        return json.load(fh).get(gender, [])


def cmd_write():
    m = build()
    b = m["b"]
    save(BODY_DIR + "idle.png", np.concatenate(m["bodies"], axis=0))
    save(BODY_DIR + "hand/idle.png", np.concatenate(m["hands"], axis=0))
    # 29/11 hair belongs to the GENDER (Tools/build-gender-hair.py: Warrior hair 0 Spiky Tousled / 1 Side Swept = male styles 0 / 1, moved to
    # Sprites/hair/male/<slug>/): class.json "hairGender": "male" makes HeroLayeredSet take Data/hair/hair-styles.json; "hair" = the same entries
    # as a fallback. The old per-class strips Sprites/classes/warrior/hair/trickster-modular/ are removed (m["hairs"] stays for check / preview).
    hair = gender_hair_entries("male")
    import glob
    for old in glob.glob(os.path.join(RES, "Sprites/classes/warrior/hair/trickster-modular/*.png*")):
        os.remove(old)
    faces = []
    keep = set()
    for style in m["faces"]:
        keep |= {"%d.png" % style, "%d-mask.png" % style, "%d-mouth.png" % style}
    for old in glob.glob(os.path.join(RES, FACE_DIR, "*.png")):  # retired cut / diff faces (old indexes 7-9, ...) must not linger
        if os.path.basename(old) not in keep:
            os.remove(old)
            if os.path.exists(old + ".meta"):
                os.remove(old + ".meta")
    for style, (cells, masks, own, mouth) in sorted(m["faces"].items()):
        save(FACE_DIR + "%d.png" % style, np.concatenate(cells, axis=1))
        save(FACE_DIR + "%d-mouth.png" % style, np.concatenate(mouth, axis=1))
        import trickster_paperdoll_layers as pdl
        e = {"style": style, "name": pdl.FACE_NAMES.get(style, "Face %d" % style), "sheet": FACE_DIR + str(style), "mouthSheet": FACE_DIR + "%d-mouth" % style, "cellW": hairmod.HCW, "cellH": hairmod.HCH,
             "ax": hairmod.HAX, "ay": hairmod.HAY, "refW": hairmod.REF_W}
        if style in pdl.FACE_GENDER:  # creation screen filters faces by the class's gender (HeroLayeredSet LayerEntry.gender)
            e["gender"] = pdl.FACE_GENDER[style]
        if masks is not None:  # iris mask (R) + the face's own iris tones: the eye colour is dyeable (HeroLayeredView.ApplyFaceBlock)
            save(FACE_DIR + "%d-mask.png" % style, np.concatenate(masks, axis=1))
            e.update(mask=FACE_DIR + "%d-mask" % style, eyeRamp=own)
        faces.append(e)
    save(GEAR_DIR + "sword.png", m["sword"])
    weapons = [{"part": "weapon", "sheet": GEAR_DIR + "sword", "gx": round(m["sgrip"][0], 1), "gy": round(m["sgrip"][1], 1), "overHand": False}]
    for view, name in enumerate(["shield", "shield-back", "shield-edge"]):
        save(GEAR_DIR + name + ".png", m["shields"][view])
        gx, gy = m["shgrips"][view]
        weapons.append({"part": "offhand", "sheet": GEAR_DIR + name, "gx": round(gx, 1), "gy": round(gy, 1), "overHand": True, "view": view})
    note = ("Warrior test skin 'trickster-modular' (Tools/build-warrior-trickster-modular-skin.py): idle only, 8 painted rows; bald body + "
            "face strips (brows + eyes + mouth; the body's face is blank) and hair strips on the head anchor (skull centre, never scaled: w = refW) + sword on the right fist + shield (view 0 front, 1 back, 2 edge); "
            "hairRamp = the skin's own blond (deep, shadow, base, light, line). Other anims draw the idle frame with the stand-in motion.")
    heads = [{"anim": "idle", "dir": d, "f": 0, "x": round(m["anchors"][d][0], 1), "y": round(m["anchors"][d][1], 1), "w": hairmod.REF_W, "angle": 0}
             for d in range(8)]
    body = {"note": note, "cellW": b["cellW"], "cellH": b["cellH"], "feetY": b["feetY"], "bodyPx": b["bodyPx"], "sheets": BODY_DIR,
            "anims": [{"name": "idle", "frames": 1}], "head": heads}
    for r in m["import_log"]:
        print(r)
    cls = {"note": note, "body": DATA_DIR + "body", "fixedOutfit": True, "hairGender": "male", "hairRamp": ",".join(m["ramp"]), "eyeRamps": eye_ramps(), "eyeRampNames": [n.title() for n, _ in EYE_PALETTE], "hair": hair, "face": faces, "defaultHairColor": 8, "headgear": [],
           "weapons": weapons, "grips": gear.grips_json()}
    os.makedirs(os.path.join(RES, DATA_DIR), exist_ok=True)
    with open(os.path.join(RES, DATA_DIR, "body.json"), "w", encoding="utf-8") as fh:
        json.dump(body, fh, indent=1)
    with open(os.path.join(RES, DATA_DIR, "class.json"), "w", encoding="utf-8") as fh:
        json.dump(cls, fh, indent=1)
    print("wrote body / hand / hair %s / face %s / gear / json; hairRamp %s" % ([h["style"] for h in hair], [f["style"] for f in faces], ",".join(m["ramp"])))


if __name__ == "__main__":
    cmd = sys.argv[1] if len(sys.argv) > 1 else "write"
    if cmd == "fit":
        cmd_fit()
    elif cmd == "write":
        cmd_write()
    elif cmd == "paperdoll-refs":
        import trickster_paperdoll_refs as pref
        pref.write_refs()
    elif cmd == "paperdoll-preview":
        import trickster_paperdoll_preview as pv
        pv.run(build(), sys.argv[2])
    elif cmd == "check":
        import trickster_modular_check as chk
        chk.run(build(), sys.argv[2] if len(sys.argv) > 2 else os.path.join(ART, "check"))
    else:
        raise SystemExit(__doc__)
