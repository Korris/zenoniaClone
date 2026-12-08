"""Warrior walk: force the shield (offhand) IN FRONT of the body in the three left views (d5 up-left, d6 left, d7 down-left).

Sprite rule (quy tắc tư thế cầm 4): turning left, the shield is in the NEAR hand and is drawn in front of the body. The automatic
front/behind test flipped it per frame on the 3D-template walk (04-12: user "lúc walk trái lúc có khiên lúc không").
Run AFTER `build-warrior-v6-layered-skin.py installwalk` and `unity-branch-hold-pose.py warrior` (both rewrite class.json):
  python Tools/warrior-walk-left-shield-front.py [RESOURCES_DIR]   (default D:/temp/zu-copy/Assets/Resources)
"""
import json
import os
import sys

RES = sys.argv[1] if len(sys.argv) > 1 else "D:/temp/zu-copy/Assets/Resources"
LEFT_DIRS = {5, 6, 7}

path = os.path.join(RES, "Data/classes/warrior/test-skins/trickster-baked/class.json")
with open(path, encoding="utf-8") as fh:
    cj = json.load(fh)
n = 0
for g in cj["grips"]:
    if g.get("anim") == "walk" and g.get("part") == "offhand" and g.get("dir") in LEFT_DIRS and g.get("behind"):
        g["behind"] = False
        n += 1
with open(path, "w", encoding="utf-8") as fh:
    json.dump(cj, fh, indent=1)
print("shield moved in front:", n, "walk frames ->", path)
