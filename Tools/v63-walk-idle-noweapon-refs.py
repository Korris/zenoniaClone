"""Approved idle per dir as the game draws it WITHOUT weapons, 2x, sand bg: usage CLASS OUT_DIR (V6.3 Unity-style Walk, 03/12/2026; recipe docs/pending-tasks.md). env FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<copy>/Assets/Resources"""
# idle as game draws it but WITHOUT weapons, per dir, 2x nearest, sand bg
import os, sys
sys.path.insert(0, "D:/zenoniaClone/Tools")
import female_baked_write as FW
from PIL import Image
FW.place = lambda *a, **k: None
cls, out = sys.argv[1], sys.argv[2]
os.makedirs(out, exist_ok=True)
NAMES = ["down", "down-right", "right", "up-right", "up", "up-left", "left", "down-left"]
for d in range(8):
    c = FW.compose(cls, d, 0)
    im = Image.new("RGBA", (406, 510), (214, 196, 160, 255)); im.alpha_composite(Image.fromarray(c))
    im = im.crop((0, 60, 406, 505)).convert("RGB")
    im.resize((im.width * 2, im.height * 2), Image.NEAREST).save(os.path.join(out, "%s-idle-noweapon-d%d-%s-x2.png" % (cls, d, NAMES[d])))
print("ok")
