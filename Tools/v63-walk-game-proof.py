"""Installed walk composed as the game draws it, 8 dirs x (idle + 8 frames): usage CLASS OUT.png (V6.3 Unity-style Walk, 03/12/2026; recipe docs/pending-tasks.md). env FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<copy>/Assets/Resources"""
# installed sheets + class.json grips composed as the game draws walk (back hair, staff behind, body, staff front, hand, head, iris, collar)
import json, sys
sys.path.insert(0, "D:/zenoniaClone/Tools")
import numpy as np
from PIL import Image
import female_baked_write as FW, baked_hair_dye as dye
cls, out = sys.argv[1], sys.argv[2]
R = FW.RES; b = FW._json("Data/classes/%s/test-skins/trickster-baked/body" % cls); c = FW._json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
cw, ch = b["cellW"], b["cellH"]
hd = next(h for h in c["hair"] if h["style"] == 0); tones = dye.ramp_tones(c["hairRamp"])
fe = next((e for e in c.get("face", []) if e.get("forHair") == 0), None)
W = np.array(Image.open(R + "/" + b["sheets"] + "walk.png").convert("RGBA"))
Cl = np.array(Image.open(R + "/" + b["sheets"] + "collar/walk.png").convert("RGBA"))
Hn = np.array(Image.open(R + "/" + b["sheets"] + "hand/walk.png").convert("RGBA"))
heads = {(h["dir"], h["f"]): h for h in b["head"] if h["anim"] == "walk"}
grips = {}
for g in c["grips"]:
    if g["anim"] == "walk": grips.setdefault((g["dir"], g["f"]), []).append(g)
def cellof(a, d, f): return a[d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
rows = []
for d in range(8):
    line = Image.new("RGB", (cw * 9, 450), (214, 196, 160))
    idle = FW.compose(cls, d, 0)
    t = Image.new("RGBA", (cw, ch), (214, 196, 160, 255)); t.alpha_composite(Image.fromarray(idle)); line.paste(t.crop((0, 55, cw, 505)).convert("RGB"), (0, 0))
    for f in range(8):
        h = heads[(d, f)]; ox, oy = int(round(h["x"] - hd["ax"])), int(round(h["y"] - hd["ay"]))
        sh = lambda a: np.roll(np.roll(a, oy, 0), ox, 1)
        cl = lambda rel: FW.strip_cell(FW._png(rel), d, cw, ch)
        cv = Image.new("RGBA", (cw, ch), (214, 196, 160, 255))
        cv.alpha_composite(Image.fromarray(dye.recolour(sh(cl(hd["backSheet"])), sh(cl(hd["backSheet"] + "-mask")), tones)))
        for g in grips.get((d, f), []):
            if g["behind"]:
                w = next(x for x in c["weapons"] if x["part"] == g["part"] and x["view"] == g["view"]); FW.place(cv, FW._png(w["sheet"]), w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
        cv.alpha_composite(Image.fromarray(cellof(W, d, f)))
        for g in grips.get((d, f), []):
            if not g["behind"]:
                w = next(x for x in c["weapons"] if x["part"] == g["part"] and x["view"] == g["view"]); FW.place(cv, FW._png(w["sheet"]), w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
        cv.alpha_composite(Image.fromarray(cellof(Hn, d, f)))
        cv.alpha_composite(Image.fromarray(dye.recolour(sh(cl(hd["sheet"])), sh(cl(hd["mask"])), tones)))
        if fe: cv.alpha_composite(Image.fromarray(dye.recolour(sh(cl(fe["sheet"])), sh(cl(fe["mask"])), dye.ramp_tones(fe["eyeRamp"]))))
        cv.alpha_composite(Image.fromarray(cellof(Cl, d, f)))
        line.paste(cv.crop((0, 55, cw, 505)).convert("RGB"), ((f + 1) * cw, 0))
    rows.append(line)
s = Image.new("RGB", (cw * 9, 450 * 8))
for i, r in enumerate(rows): s.paste(r, (0, i * 450))
s.resize((s.width // 2, s.height // 2), Image.LANCZOS).save(out); print(out)
