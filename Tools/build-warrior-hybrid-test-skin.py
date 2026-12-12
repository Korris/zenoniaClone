"""Warrior TEST skin "hybrid-test" (Soft Fantasy Hybrid V1.0, 12/12/2026): ChatGPT idle-down + 6-frame walk-down (chat Tan Pham "Vẽ Warrior
idle"), installed as a separate test skin on top of a copy of "greatsword"; no approved skin is written.

usage: python Tools/build-warrior-hybrid-test-skin.py fit|write|check [OUT.png] [RES]
  fit    key + split + re-centre + register + shoe fix + sword split (Tools/warrior_hybrid_fit.py) -> ArtLibrary/.../hybrid-test/fitted/
  write  copies Data/.../test-skins/greatsword + Sprites/.../body/greatsword to "hybrid-test", then:
         idle row 0 = fitted idle body (head painted in, no head anchor, collar / hand row cleared), sword = weapon view 90 in front, angle 0;
         walk = 6 frames on every row (other rows keep greatsword frames 0,1,3,4,5,7 with their heads / grips), row 0 = hybrid frames,
         sword per frame = weapon views 91-96. Every other dir / anim = greatsword.
  check  OUT.png: idle + 6 walk frames composed exactly like the game (warrior_greatsword_compose), 2x, centre + foot line; prints
         green / marker-blue fringe px and head x / sole per frame.
Select in game: dev-start.json "warriorTestSkin": "hybrid-test"; `--test-idle-down-only` keeps the hybrid down-facing idle / walk in every direction.
"""
import json, os, shutil, sys
import numpy as np
from PIL import Image, ImageDraw

HERE = os.path.dirname(os.path.abspath(__file__))
sys.path.insert(0, HERE)
import warrior_hybrid_fit as F  # noqa: E402
import warrior_greatsword_compose as WC  # noqa: E402

OLD, NEW = "greatsword", "hybrid-test"
CW, CH = F.CW, F.CH
SWORD_DIR = "Sprites/classes/warrior/weapons/%s/" % NEW
IDLE_VIEW, WALK_VIEW0 = 90, 91
OLD_WALK = [0, 1, 3, 4, 5, 7]  # greatsword walk has 8 frames; the skin's walk has 6 (one frame count per anim)


def _sheet_cols(path, cols, row0=None):
    """Rewrite a body / collar / hand sheet: new column i = old column cols[i]; row 0 replaced by row0 cells (None = cleared)."""
    im = Image.open(path).convert("RGBA")
    rows = im.height // CH
    out = Image.new("RGBA", (CW * len(cols), CH * rows))
    for r in range(1, rows):
        for i, c in enumerate(cols):
            out.paste(im.crop((c * CW, r * CH, (c + 1) * CW, (r + 1) * CH)), (i * CW, r * CH))
    for i in range(len(cols)):
        if row0 is not None:
            out.paste(row0[i], (i * CW, 0))
    out.save(path)


def write(res):
    fdir = os.path.join(F.SRC, "fitted")
    meta = json.load(open(os.path.join(fdir, "fit.json")))
    d_old, d_new = [os.path.join(res, "Data/classes/warrior/test-skins", s) for s in (OLD, NEW)]
    s_old, s_new = [os.path.join(res, "Sprites/classes/warrior/body", s) for s in (OLD, NEW)]
    for a, b in ((d_old, d_new), (s_old, s_new)):
        if os.path.exists(b):
            shutil.rmtree(b)
        shutil.copytree(a, b, ignore=shutil.ignore_patterns("*.meta"))
    # idle (1 frame): row 0 only
    _sheet_cols(os.path.join(s_new, "idle.png"), [0], [Image.open(os.path.join(fdir, "idle-body.png"))])
    for sub in ("collar", "hand"):
        p = os.path.join(s_new, sub, "idle.png")
        if os.path.exists(p):
            _sheet_cols(p, [0], [Image.new("RGBA", (CW, CH))])
    # walk: 6 columns everywhere
    walk0 = [Image.open(os.path.join(fdir, "walk-body-%d.png" % i)) for i in range(F.WALK_FRAMES)]
    _sheet_cols(os.path.join(s_new, "walk.png"), OLD_WALK, walk0)
    for sub in ("collar", "hand"):
        p = os.path.join(s_new, sub, "walk.png")
        if os.path.exists(p):
            _sheet_cols(p, OLD_WALK, [Image.new("RGBA", (CW, CH))] * F.WALK_FRAMES)
    # sword arts
    sdir = os.path.join(res, SWORD_DIR); os.makedirs(sdir, exist_ok=True)
    arts = [("sword-idle-down", "idle-sword.png", meta["idle"], IDLE_VIEW, "idle", 0)]
    arts += [("sword-walk-down-%d" % i, "walk-sword-%d.png" % i, meta["walk"][i], WALK_VIEW0 + i, "walk", i) for i in range(F.WALK_FRAMES)]
    for name, src, _, _, _, _ in arts:
        shutil.copy(os.path.join(fdir, src), os.path.join(sdir, name + ".png"))
    remap = lambda e: e["anim"] != "walk" or e["f"] in OLD_WALK
    # body.json
    b = json.load(open(os.path.join(d_new, "body.json"), encoding="utf-8"))
    b["note"] = ("HYBRID TEST (12/12/2026, Tools/build-warrior-hybrid-test-skin.py): idle + walk dir 0 = ChatGPT Soft Fantasy Hybrid V1.0, "
                 "head painted in (no head anchor); walk 6 frames; everything else = greatsword.")
    b["sheets"] = "Sprites/classes/warrior/body/%s/" % NEW
    for a in b["anims"]:
        if a["name"] == "walk":
            a["frames"] = F.WALK_FRAMES
    heads = []
    for h in b["head"]:
        if h["dir"] == 0 and h["anim"] in ("idle", "walk") or not remap(h):
            continue
        if h["anim"] == "walk":
            h["f"] = OLD_WALK.index(h["f"])
        heads.append(h)
    b["head"] = heads
    # class.json
    c = json.load(open(os.path.join(d_new, "class.json"), encoding="utf-8"))
    c["note"] = "Warrior hybrid test skin (dev-start warriorTestSkin \"%s\"): greatsword + Hybrid V1.0 idle / walk down, own sword views 90-96." % NEW
    c["body"] = "Data/classes/warrior/test-skins/%s/body" % NEW
    grips = []
    for g in c["grips"]:
        if g["dir"] == 0 and g["anim"] in ("idle", "walk") or not remap(g):
            continue
        if g["anim"] == "walk":
            g["f"] = OLD_WALK.index(g["f"])
        grips.append(g)
    for name, _, m, view, anim, f in arts:
        (x0, y0), (w, h) = m["art_xy"], m["art_wh"]
        gx, gy = w / 2.0, h / 2.0  # angle 0: any grip point reproduces the fitted placement; use the art centre
        c["weapons"] += [dict(part="weapon", sheet=SWORD_DIR + name, gx=gx, gy=gy, overHand=False, view=view, item=i) for i in range(10)]
        grips.append(dict(part="weapon", anim=anim, dir=0, f=f, x=x0 + gx, y=y0 + gy, angle=0.0, behind=False, flip=False, view=view))
    c["grips"] = grips
    for p, o in ((os.path.join(d_new, "body.json"), b), (os.path.join(d_new, "class.json"), c)):
        with open(p, "w", encoding="utf-8") as fh:
            json.dump(o, fh, indent=1, ensure_ascii=False)
    print("installed", d_new, s_new, sdir)


def check(res, out):
    pad, z = 140, 2
    frames = [("idle", 0)] + [("walk", i) for i in range(F.WALK_FRAMES)]
    cells = []
    for anim, f in frames:
        im = WC.compose(res, NEW, anim, 0, f, pad=pad)
        a = np.array(im)
        r, g, b = [a[..., i].astype(int) for i in range(3)]
        vis = a[..., 3] > 40
        green = int((vis & (g > np.maximum(r, b) + 30)).sum())
        marker = int((vis & (b > 200) & (r < 50) & (g < 70)).sum())
        body = np.array(WC.compose(res, NEW, anim, 0, f, weapon=False))
        print("%s %d: head x %.1f sole %d | green px %d, marker-blue px %d" % (anim, f, F.head_cx(body), F.top_sole(body)[1], green, marker))
        flat = Image.new("RGBA", im.size, (214, 196, 160, 255)); flat.alpha_composite(im)
        cells.append(flat.crop((pad - 40, pad + 60, pad + CW, pad + CH + 40)))
    W, H = cells[0].size
    sheet = Image.new("RGB", (W * z * len(cells), H * z))
    for i, cimg in enumerate(cells):
        sheet.paste(cimg.convert("RGB").resize((W * z, H * z), Image.NEAREST), (i * W * z, 0))
    d = ImageDraw.Draw(sheet)
    for i, (anim, f) in enumerate(frames):
        x = i * W * z + (40 + F.CX) * z
        d.line([(x, 0), (x, sheet.height)], fill=(220, 0, 0))
        d.text((i * W * z + 6, 6), "%s F%d" % (anim, f + 1), fill=(0, 0, 0))
    y = (F.FEET - 60) * z
    d.line([(0, y), (sheet.width, y)], fill=(0, 0, 220))
    sheet.save(out)
    print(out)


if __name__ == "__main__":
    cmd = sys.argv[1]
    res = os.path.join(F.REPO, "Assets/Resources")
    if cmd == "fit":
        F.fit()
    elif cmd == "write":
        write(sys.argv[2] if len(sys.argv) > 2 else res)
    else:
        check(sys.argv[3] if len(sys.argv) > 3 else res, sys.argv[2])
