"""Neck strips: chin / nape / collar 2x, fixed window on the idle head anchor, idle + 8 walk frames, 8 dirs, no weapon: usage CLASS OUT.png (V6.3 Unity-style Walk, 03/12/2026; recipe docs/pending-tasks.md). env FEMALE_ART_KIND=trickster-v6 FEMALE_RES=<copy>/Assets/Resources"""
# installed sheets + class.json grips composed as the game draws walk (back hair, staff behind, body, staff front, hand, head, iris, collar)
import json, os, sys
A = os.environ.get("NECK_ANIM", "walk")  # 03/12 V6.4 attack: NECK_ANIM=attack strips the installed attack sheet
sys.path.insert(0, "D:/zenoniaClone/Tools")
import numpy as np
from PIL import Image
import female_baked_write as FW, baked_hair_dye as dye
FW.place = lambda *a, **k: None
cls, out = sys.argv[1], sys.argv[2]
R = FW.RES; b = FW._json("Data/classes/%s/test-skins/trickster-baked/body" % cls); c = FW._json("Data/classes/%s/test-skins/trickster-baked/class" % cls)
cw, ch = b["cellW"], b["cellH"]
hd = next(h for h in c["hair"] if h["style"] == 0); tones = dye.ramp_tones(c["hairRamp"])
fe = next((e for e in c.get("face", []) if e.get("forHair") == 0), None)
W = np.array(Image.open(R + "/" + b["sheets"] + A + ".png").convert("RGBA"))
Cl = np.array(Image.open(R + "/" + b["sheets"] + "collar/" + A + ".png").convert("RGBA"))
Hn = np.array(Image.open(R + "/" + b["sheets"] + "hand/" + A + ".png").convert("RGBA"))
heads = {(h["dir"], h["f"]): h for h in b["head"] if h["anim"] == A}
grips = {}
for g in c["grips"]:
    if g["anim"] == A: grips.setdefault((g["dir"], g["f"]), []).append(g)
def cellof(a, d, f): return a[d * ch:(d + 1) * ch, f * cw:(f + 1) * cw]
rows = []
for d in range(8):
    line = Image.new("RGB", (140 * 9, 100), (214, 196, 160)); ih = next(h for h in b['head'] if h['anim']=='idle' and h['dir']==d)
    idle = FW.compose(cls, d, 0)
    t = Image.new("RGBA", (cw, ch), (214, 196, 160, 255)); t.alpha_composite(Image.fromarray(idle)); X=int(ih['x']); Y=int(ih['y'])+int(round(255-255/2.0)); line.paste(t.crop((X-70, Y-30, X+70, Y+70)).convert("RGB"), (0, 0))
    for f in range(8):
        h = heads[(d, f)]; ox, oy = int(round(h["x"] - hd["ax"])), int(round(h["y"] - hd["ay"]))
        sh = lambda a: np.roll(np.roll(a, oy, 0), ox, 1)
        cl = lambda rel: FW.strip_cell(FW._png(rel), d, cw, ch)
        cv = Image.new("RGBA", (cw, ch), (214, 196, 160, 255))
        cv.alpha_composite(Image.fromarray(dye.recolour(sh(cl(hd["backSheet"])), sh(cl(hd["backSheet"] + "-mask")), tones)))
        for g in []:
            if g["behind"]:
                w = next(x for x in c["weapons"] if x["part"] == g["part"] and x["view"] == g["view"]); FW.place(cv, FW._png(w["sheet"]), w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
        cv.alpha_composite(Image.fromarray(cellof(W, d, f)))
        for g in []:
            if not g["behind"]:
                w = next(x for x in c["weapons"] if x["part"] == g["part"] and x["view"] == g["view"]); FW.place(cv, FW._png(w["sheet"]), w["gx"], w["gy"], g["x"], g["y"], g["angle"], g["flip"])
        cv.alpha_composite(Image.fromarray(cellof(Hn, d, f)))
        cv.alpha_composite(Image.fromarray(dye.recolour(sh(cl(hd["sheet"])), sh(cl(hd["mask"])), tones)))
        if fe: cv.alpha_composite(Image.fromarray(dye.recolour(sh(cl(fe["sheet"])), sh(cl(fe["mask"])), dye.ramp_tones(fe["eyeRamp"]))))
        cv.alpha_composite(Image.fromarray(cellof(Cl, d, f)))
        X=int(ih['x']); Y=int(ih['y'])+int(round(255-255/2.0)); line.paste(cv.crop((X-70, Y-30, X+70, Y+70)).convert("RGB"), ((f + 1) * 140, 0))
    rows.append(line)
from PIL import ImageDraw
s = Image.new("RGB", (140 * 9, 104 * 8), (255,255,255))
for i, r in enumerate(rows): s.paste(r, (0, i * 104))
s = s.resize((s.width * 2, s.height * 2), Image.NEAREST); dr = ImageDraw.Draw(s)
for i in range(8):
    for y in range(0, 100, 10): dr.line([(0, (i*104+y)*2), (8, (i*104+y)*2)], fill=(255,0,0) if y==30 else (0,0,0))
    dr.text((20, i*208+4), 'd%d' % i, fill=(255,0,0))
s.save(out); print(out)
