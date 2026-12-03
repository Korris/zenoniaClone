"""Write walk-v64/src/sources.json from the files present: whole = v64walk-<cls>-<dir>-<n>.png (CHOSEN map overrides), hl = -hl-<n>."""
import json, os, re, sys
cls = sys.argv[1]
chosen = dict(a.split("=") for a in sys.argv[2:])  # dir=file overrides
S = f"D:/zenoniaClone/Assets/ArtLibrary/classes/{cls}/trickster-v6/walk-v64/src"
names = ["down", "downright", "right", "upright", "up", "upleft", "left", "downleft"]
fs = os.listdir(S)
src = []
for d, n in enumerate(names):
    w = sorted([f for f in fs if re.fullmatch(rf"v64walk-{cls}-{n}-\d+\.png", f)], key=lambda f: int(re.findall(r"(\d+)\.png", f)[0]))
    h = sorted([f for f in fs if re.fullmatch(rf"v64walk-{cls}-{n}-hl-\d+\.png", f)], key=lambda f: int(re.findall(r"(\d+)\.png", f)[0]))
    if not w or not h:
        continue
    src.append([d, chosen.get(n + ".w", w[-1]), 1, 0, chosen.get(n + ".h", h[-1]), 1, 0])
note = (f"{cls} V6.4 walk (03/12/2026, unity female walk poses as the motion model, ref/unity-female; Tools/female_v62_motion.py with "
        "FEMALE_MOTION_DIRS=walk=walk-v64): [dir, whole, rows, row, headless, rows, row]. whole = ChatGPT 1 row x 8 = ONE cycle, red = "
        "anatomical right leg, blue = left; hlm = headless keeping the markers (front dirs), hl = headless with leg colours back.")
json.dump({"note": note, "sources": src}, open(S + "/sources.json", "w", encoding="utf-8"), indent=1)
print([s[0] for s in src])
