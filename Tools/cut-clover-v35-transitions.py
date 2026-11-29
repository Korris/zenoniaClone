"""Clover Meadows V3.5 "Meadow Access Pass": cut the 7 tier-link pieces A1-A7 from ChatGPT's sheet
(Assets/ArtLibrary/maps/taurus/clover-v3/clover-v35-transitions-sheet-chatgpt-1.png) into props/cut/<name>.png.

    python Tools/cut-clover-v35-transitions.py          # A1-A7 (V4.0)
    python Tools/cut-clover-v35-transitions.py --v41    # terraced flights / landing / band (V4.1)

The sheet carries a name plate under every piece: the plates are painted over with #FF00FF first (LABELS), then the usual
Tools/cut-magenta-prop-sheet.py --strict cuts the blobs row by row (names in the order of tau_clover_v3_layout.TRANSITIONS).
"""
import os, subprocess, sys
from PIL import Image, ImageDraw

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
SRC = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "clover-v3", "clover-v35-transitions-sheet-chatgpt-1.png")
CLEAN = SRC.replace("-chatgpt-1.png", "-chatgpt-1-nolabels.png")
LABELS = [(40, 362, 1530, 452), (90, 872, 1420, 965)]   # px boxes of the two rows of name plates
sys.path.insert(0, os.path.join(ROOT, "Tools"))
import tau_clover_v3_layout as CL   # noqa: E402


def main():
    im = Image.open(SRC).convert("RGB")
    d = ImageDraw.Draw(im)
    for box in LABELS: d.rectangle(box, fill=(255, 0, 255))
    im.save(CLEAN)
    names = [v[3] for v in CL.TRANSITIONS.values()]
    subprocess.check_call([sys.executable, os.path.join(ROOT, "Tools", "cut-magenta-prop-sheet.py"), CLEAN] + names +
                          ["--strict", "--out", os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut")])


if __name__ == "__main__" and "--v41" not in sys.argv:
    main()


# V4.1 terraced pieces (clover-v41-terraced-sheet-chatgpt-1.png): T01 stone flight climbing right, [T02 drawn the same way: skipped],
# T03 landing, T04 log-step flight climbing right, T05 terrace band; the *L variants are mirrors (climb to the left).
SRC41 = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "clover-v3", "clover-v41-terraced-sheet-chatgpt-1.png")
LABELS41 = [(190, 310, 560, 392), (980, 310, 1350, 392), (565, 610, 940, 690), (195, 920, 595, 1005), (875, 920, 1390, 1005)]


def main41():
    from PIL import ImageOps
    im = Image.open(SRC41).convert("RGB")
    d = ImageDraw.Draw(im)
    for box in LABELS41: d.rectangle(box, fill=(255, 0, 255))
    clean = SRC41.replace("-chatgpt-1.png", "-chatgpt-1-nolabels.png"); im.save(clean)
    cut = os.path.join(ROOT, "Assets", "ArtLibrary", "maps", "taurus", "props", "cut")
    names = ["tauCloverT01StoneFlightRInlay", "tauCloverT02Unused", "tauCloverT03LandingInlay", "tauCloverT04LogFlightRInlay", "tauCloverT05TerraceBandInlay"]
    subprocess.check_call([sys.executable, os.path.join(ROOT, "Tools", "cut-magenta-prop-sheet.py"), clean] + names + ["--strict", "--out", cut])
    os.remove(os.path.join(cut, "tauCloverT02Unused.png"))
    for n in ("tauCloverT01StoneFlight", "tauCloverT04LogFlight"):
        ImageOps.mirror(Image.open(os.path.join(cut, n + "RInlay.png"))).save(os.path.join(cut, n + "LInlay.png"))


if __name__ == "__main__" and "--v41" in sys.argv:
    main41()
