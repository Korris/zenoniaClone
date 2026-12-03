"""Write <cls>/trickster-v6/attack-v64/src/sources.json (female V6.4 attack: Wizard, Cleric, Assassin; 03/12/2026) from the files present:
whole = v64atk-<cls>-d<d>-<n>.png, headless = v64atk-<cls>-d<d>-hl-<n>.png (highest n wins; override with d<d>.w=FILE / d<d>.h=FILE).
Read by Tools/female_v62_motion.py with FEMALE_MOTION_DIRS=attack=attack-v64. The Archer does not use this (file names in
build-male-v62-anims.py, MALE_ATTACK_SET=v64). usage: python Tools/attack-v64-write-sources.py <cls> [d2.w=FILE ...]
"""
import json
import os
import re
import sys

cls = sys.argv[1]
chosen = dict(a.split("=", 1) for a in sys.argv[2:])
S = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), "Assets/ArtLibrary/classes", cls, "trickster-v6/attack-v64/src")
fs = os.listdir(S) if os.path.isdir(S) else []


def latest(pattern):
    m = [f for f in fs if re.fullmatch(pattern, f)]
    return sorted(m, key=lambda f: int(re.findall(r"(\d+)\.png$", f)[0]))[-1] if m else None


src = []
for d in range(8):
    w = chosen.get("d%d.w" % d) or latest(r"v64atk-%s-d%d-\d+\.png" % (cls, d))
    h = chosen.get("d%d.h" % d) or latest(r"v64atk-%s-d%d-hl-\d+\.png" % (cls, d))
    if w and h:
        src.append([d, w, 1, 0, h, 1, 0])
note = ("%s V6.4 attack (03/12/2026; user: \"... làm attack cho wizard và cleric luôn. assasin làm attack luôn nhưng chỉ đánh 1 cái và ko cần "
        "di chuyển tới như bản cũ\"): [dir, whole, rows, row, headless, rows, row]; whole = ChatGPT 1 row x 8 frames = ONE attack WITH the "
        "weapon (grips are fitted on it), hl = the same frames headless + weaponless." % cls)
os.makedirs(S, exist_ok=True)
with open(os.path.join(S, "sources.json"), "w", encoding="utf-8") as fh:
    json.dump({"note": note, "sources": src}, fh, indent=1, ensure_ascii=False)
print(cls, "dirs with both pictures:", [s[0] for s in src])
