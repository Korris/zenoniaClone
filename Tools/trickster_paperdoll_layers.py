"""Asteria Paper Doll V3 (29/11/2026): game strips of the Warrior Trickster modular idle from the isolated ChatGPT sheets.

HAIRS / FACES list every installed style (index = game style, Ctrl+H / H order) with its raw ChatGPT sheet under
Assets/ArtLibrary/classes/warrior/trickster-modular/src/paperdoll/raw/ (prompts + verdicts: docs/reference/character-trickster-style/paperdoll-v3/).
  hair_cells(name, raw)   8 grey cells (HeroRecolor Ramp5) + source tones
  face_cells(name, raw)   FaceEyes 8 cells (iris grey) + iris mask cells (R) + own iris tones, FaceMouth 8 cells; back dirs empty
"""
import os

import numpy as np

import trickster_modular_face_eyes as eyes
import trickster_paperdoll_import as imp

# (style index, alignment key, raw file) -- hair 0 = the approved default (spiky), 1 = the side-swept short style
HAIRS = [(0, "hair0", ("pd-hair0-v2.png", "pd-hair0-v3.png", (512, 0, 1024, 512))), (1, "hair1", "pd-hair1-v1.png")]
HAIR_NAMES = {0: "Spiky Tousled", 1: "Side Swept"}  # class.json hair[].name (character-creation UI later)
# face index -> design. 29/11 LINEUP-2 DEFAULTS (user: "mấy cái mắt dị hợm quá, nó ko hề đẹp như trickster-lineup-chatgpt-2.png"; then "làm trước 1
# khuôn mặt thôi của nam và nữ"): ONE male + ONE female face in the eye style of docs/reference/character-trickster-style/trickster-lineup-chatgpt-2.png,
# ChatGPT Tay chat "Art Direction Comparison" https://chatgpt.com/c/6b0be41c-af84-83ec-825f-a4df8c5bf328, raw under src/paperdoll/lineup2/.
# The new male face TAKES STYLE 0 (faceStyle 0 = what new characters / old saves / dev-start show for male classes); the old approved
# "Original" moves to 12 (still selectable); the new female face is 13 = class.json defaultFace of the female classes (FEMALE_DEFAULT_FACE).
# 1 Mischievous, 2 Cheerful, 3 Cool, 4 Fierce, 5 Sleepy, 6 Innocent (male), 7-11 female (below) keep their indexes.
L2_DIR = "../lineup2/"
L2_MALE = (L2_DIR + "ml2-male-v1.png", L2_DIR + "ml2-male-v1.png")
L2_FEMALE = (L2_DIR + "fl2-female-v2.png", L2_DIR + "fl2-female-v2.png")
FACES = [(0, "face-l2-male", L2_MALE), (1, "face-mischievous", ("pd-face-mischievous-v1.png", "pd-face-mischievous-v2.png")),
         (2, "face-cheerful", ("pd-face-cheerful-v1.png", "pd-face-cheerful-v2.png")), (3, "face-cool", ("pd-face-cool-v1.png", "pd-face-cool-v2.png")),
         (4, "face-fierce", ("pd-face-fierce-v1.png", "pd-face-fierce-v2.png")), (5, "face-sleepy", ("pd-face-sleepy-v1.png", "pd-face-sleepy-v2.png")),
         (6, "face-innocent", ("pd-face-innocent-v1.png", "pd-face-innocent-v2.png"))]
FACE_NAMES = {0: "Gentle", 1: "Mischievous", 2: "Cheerful", 3: "Cool", 4: "Fierce", 5: "Sleepy", 6: "Innocent"}
# 29/11 FEMALE faces (for Wizard / Assassin / Cleric; look test on the Warrior head): ChatGPT Tay chat "Thiết kế khuôn mặt nữ"
# https://chatgpt.com/c/6b0bb35c-861c-83ec-95ef-1cc3726c736f, raw under src/paperdoll/female/. One sheet per face drawn in one go: passed
# as (sheet, sheet) so 3/4 + side use the sheet's own front scale with the near eye / mouth pinned (redraw_front_transform).
FEMALE_DIR = "../female/"
FEMALE_FACES = [(7, "face-f-radiant", ("ff-radiant-v1-2.png", "ff-radiant-v1-2.png"), "Radiant"),
                (8, "face-f-graceful", ("ff-graceful-v3-1.png", "ff-graceful-v3-1.png"), "Graceful"),
                (9, "face-f-bold", ("ff-bold-v1-1.png", "ff-bold-v1-1.png"), "Bold"),
                (10, "face-f-dreamy", ("ff-dreamy-v1-1.png", "ff-dreamy-v2-1.png"), "Dreamy"),  # v2 = side eye softened (verdict 1)
                (11, "face-f-playful", ("ff-playful-v1-1.png", "ff-playful-v2-1.png"), "Playful")]  # v2 = winking side eye (verdict 1)
FACES += [(n, key, tuple(FEMALE_DIR + f for f in pair)) for n, key, pair, _ in FEMALE_FACES]
FACE_NAMES.update({n: name for n, _, _, name in FEMALE_FACES})
FEMALE_DEFAULT_FACE = 13
FACES += [(12, "face-original", ("pd-face-original-v1.png", "pd-face-original-v2.png")), (FEMALE_DEFAULT_FACE, "face-l2-female", L2_FEMALE)]
FACE_NAMES.update({12: "Original", FEMALE_DEFAULT_FACE: "Sweet"})
# class.json face[].gender (creation screen offers a face only to classes of that gender, GenderHair.GenderOf)
FACE_GENDER = {n: "male" for n in (0, 1, 2, 3, 4, 5, 6, 12)}
FACE_GENDER.update({n: "female" for n, _, _, _ in FEMALE_FACES})
FACE_GENDER[FEMALE_DEFAULT_FACE] = "female"


def raw(fname):
    """Path of a raw sheet; a (front, side) pair = v1 front column + v2 3/4 / side columns (trickster_paperdoll_import.load_raw)."""
    if isinstance(fname, (tuple, list)):  # str parts = files under raw/, a tuple part = a slot box (load_raw)
        return tuple(os.path.join(imp.RAW, f) if isinstance(f, str) else f for f in fname)
    return os.path.join(imp.RAW, fname)


def eight(cells_by_dir, shape):
    return [cells_by_dir.get(d, np.zeros(shape, np.uint8)) for d in range(8)]


def hair_cells(name, fname, master=None, log=None):
    cells, _ = imp.import_sheet("hair", name, raw(fname), master, log)
    grey = imp.grey_hair(cells)
    return grey


def face_cells(name, fname, master=None, log=None):
    shape = (imp.hairmod.HCH, imp.hairmod.HCW, 4)
    e, _ = imp.import_sheet("face", name + "/eyes", raw(fname), master, log, row=0)
    m, _ = imp.import_sheet("face", name + "/mouth", raw(fname), master, log, row=1)
    cells = eight(e, shape)
    blue = sum(int(eyes.BLUE_IRIS(c[..., :3])[c[..., 3] > 128].sum()) for c in cells)
    red = sum(int(eyes.RED_IRIS(c[..., :3])[c[..., 3] > 128].sum()) for c in cells)
    band = eyes.TALL_EYE_BAND if name.startswith("face-l2-") else eyes.EYE_BAND  # lineup-2 faces: tall irises
    eye_cells, masks, own = eyes.dye_iris(cells, eyes.BLUE_IRIS if blue >= red else eyes.RED_IRIS, carries_skin=False, eye_band=band)
    return eye_cells, masks, own, eight(m, shape)
