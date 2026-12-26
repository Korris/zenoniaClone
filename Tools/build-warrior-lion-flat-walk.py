"""Warrior lion: flat walk sheets (body + lion head + lion tail in one picture, like the Mechanic rabbit), 24/12/2026.
User: "ko thay đầu theo mỗi loài nữa, ghép như mechanic". The layered rig (AstralKinWalkFigure) draws a shared body cell, the race head on
the frame neck and the race tail on the frame hip; the sword + gripping hand stay separate code-driven layers (swing / skills rotate them).

  python Tools/build-warrior-lion-flat-walk.py compose
      -> docs/reference/art-direction/astral-kin-style-bible/warrior-r5/walk-src/lion-walk-<dir>-magenta.png
         (the current in-game composite on #FF00FF, same 4x2 grid / cell size as the body sheet) = what ChatGPT repaints.
  python Tools/build-warrior-lion-flat-walk.py register <dir> <chatgpt.png>
      -> Assets/Resources/Sprites/astral-kin/walk/flat/warrior-lion-walk-<dir>-r5.png (+ .meta from the body sheet),
         every cell re-registered onto the composite (top .. soles height, feet centre), check strip next to the sources.
Draw order (warrior-walk.json note): tail (unless tailFront), body, head, tail if front. No sway / no idle breathing (runtime adds none to the flat cell).
"""
import importlib.util, json, os, sys, uuid
import numpy as np
from PIL import Image

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__)))
RES = os.path.join(ROOT, "Assets/Resources")
SRC = os.path.join(ROOT, "docs/reference/art-direction/astral-kin-style-bible/warrior-r5/walk-src")
OUT = os.path.join(RES, "Sprites/astral-kin/walk/flat")
DATA = json.load(open(os.path.join(RES, "Data/astral-kin/warrior-walk.json"), encoding="utf-8"))
MAGENTA = (255, 0, 255, 255)

spec = importlib.util.spec_from_file_location("m4", os.path.join(ROOT, "Tools", "build-mechanic-r4-sheets.py"))
m4 = importlib.util.module_from_spec(spec); spec.loader.exec_module(m4)   # measure(), v4.key()


def png(path):
    return Image.open(os.path.join(RES, path + ".png")).convert("RGBA")


def compose_dir(d):
    """In-game lion composite for one direction, cell px = json px (the source PNG may be larger: k)."""
    body = png(d["body"])
    cw, chh = DATA["cellW"], DATA["cellH"]
    k = body.width / (cw * 4)
    lion = next(r for r in d["races"] if r["race"] == "lion")
    head, tail = png(lion["headSprite"]), png(lion["tailSprite"])
    sheet = Image.new("RGBA", (cw * 4, chh * 2), (0, 0, 0, 0))
    for f, fr in enumerate(d["frames"]):
        cell = Image.new("RGBA", (cw, chh), (0, 0, 0, 0))
        b = body.crop((round((f % 4) * cw * k), round((f // 4) * chh * k), round(((f % 4) + 1) * cw * k), round(((f // 4) + 1) * chh * k)))
        b = b.resize((cw, chh), Image.LANCZOS)
        hp, tp = lion["headPivot"], lion["tailPivot"]
        hx, hy = fr["neck"][0] + lion.get("headDx", 0) - hp[0], fr["neck"][1] - hp[1]
        tx, ty = fr["hip"][0] - tp[0], fr["hip"][1] - tp[1]
        if not lion.get("tailFront"): cell.alpha_composite(tail, (round(tx), round(ty))) if tx > -tail.width else None
        cell.alpha_composite(b)
        layer = Image.new("RGBA", (cw, chh), (0, 0, 0, 0)); layer.paste(head, (round(hx), round(hy)), head); cell.alpha_composite(layer)
        if lion.get("tailFront"):
            layer = Image.new("RGBA", (cw, chh), (0, 0, 0, 0)); layer.paste(tail, (round(tx), round(ty)), tail); cell.alpha_composite(layer)
        sheet.alpha_composite(cell, ((f % 4) * cw, (f // 4) * chh))
    return sheet


def safe_paste(dst, im, x, y):
    layer = Image.new("RGBA", dst.size, (0, 0, 0, 0)); layer.paste(im, (x, y), im); dst.alpha_composite(layer)


def compose():
    os.makedirs(SRC, exist_ok=True)
    for d in DATA["dirList"]:
        s = compose_dir(d)
        s.save(os.path.join(SRC, f"lion-walk-{d['dir']}-alpha.png"))
        bg = Image.new("RGBA", s.size, MAGENTA); bg.alpha_composite(s)
        bg.convert("RGB").save(os.path.join(SRC, f"lion-walk-{d['dir']}-magenta.png"))
        print("composed", d["dir"], s.size)


def register(dname, path):
    old = Image.open(os.path.join(SRC, f"lion-walk-{dname}-alpha.png")).convert("RGBA")
    W, H = old.size
    cw, chh = DATA["cellW"], DATA["cellH"]
    new = Image.fromarray(m4.v4.key(path)).resize((W, H), Image.LANCZOS)
    oa, na = np.asarray(old), np.asarray(new)
    out = Image.new("RGBA", (W, H), (0, 0, 0, 0))
    strip = Image.new("RGBA", (cw * 8, chh * 2), (236, 206, 150, 255))
    for f in range(8):
        x0, y0 = (f % 4) * cw, (f // 4) * chh
        mo, mn = m4.measure(oa[y0:y0 + chh, x0:x0 + cw, 3]), m4.measure(na[y0:y0 + chh, x0:x0 + cw, 3])
        if mo is None or mn is None: print("cell", f, "empty"); continue
        k = (mo[2] - mo[0]) / max(1, mn[2] - mn[0])
        fig = new.crop((x0, y0, x0 + cw, y0 + chh)); fig = fig.resize((max(1, round(cw * k)), max(1, round(chh * k))), Image.LANCZOS)
        cell = Image.new("RGBA", (cw, chh), (0, 0, 0, 0))
        safe_paste(cell, fig, round(mo[3] - mn[3] * k), round(mo[2] - mn[2] * k))
        out.alpha_composite(cell, (x0, y0))
        strip.alpha_composite(old.crop((x0, y0, x0 + cw, y0 + chh)), ((f % 4) * 2 * cw, (f // 4) * chh))
        strip.alpha_composite(cell, (((f % 4) * 2 + 1) * cw, (f // 4) * chh))
        print(f"cell {f}: scale {k:.3f} move ({mo[3] - mn[3] * k:.0f}, {mo[2] - mn[2] * k:.0f})")
    os.makedirs(OUT, exist_ok=True)
    dst = os.path.join(OUT, f"warrior-lion-walk-{dname}-r5.png")
    out.save(dst)
    if not os.path.exists(dst + ".meta"):
        body = next(d["body"] for d in DATA["dirList"] if d["dir"] == dname)
        txt = open(os.path.join(RES, body + ".png.meta"), encoding="utf-8").read().split("\n")
        open(dst + ".meta", "w", encoding="utf-8").write("\n".join("guid: " + uuid.uuid4().hex if l.startswith("guid:") else l for l in txt))
    strip.convert("RGB").save(os.path.join(SRC, f"check-{dname}.png"))
    print("saved", dst)


def walk(dname, path, cols=4, rows=2, name=None):
    """NEW walk drawn from the new idle (user 24/12: "sửa walk theo dáng đứng đó"): the 4x2 picture is cut in 8 equal cells, one figure each;
    one scale for the whole sheet (median top..soles = the V4 idle height of that direction, so standing <-> walking keeps the size), every
    figure's soles on soleRow and feet centre on feetX of a cellW x cellH cell (same layout the runtime cuts, AstralKinWalkFigure.Flat.cs)."""
    v4 = json.load(open(os.path.join(RES, "Data/astral-kin/v4-idle.json"), encoding="utf-8"))
    fig = "warrior-lion" if dname == "down" else "warrior-lion-" + dname
    target = next(e["height"] for e in v4["figures"] if e["figure"] == fig)
    art = Image.fromarray(m4.v4.key(path))
    a = np.asarray(art)[..., 3]
    gw, gh = art.width / cols, art.height / rows
    cw, chh, fx, sole = DATA["cellW"], DATA["cellH"], DATA["feetX"], DATA["soleRow"]
    cells = []
    for f in range(cols * rows):
        x0, y0 = round((f % cols) * gw), round((f // cols) * gh)
        x1, y1 = round(x0 + gw), round(y0 + gh)
        m = m4.measure(a[y0:y1, x0:x1])
        cells.append((art.crop((x0, y0, x1, y1)), m, a[y0:y1, x0:x1]))
    k = target / float(np.median([c[1][2] - c[1][0] for c in cells if c[1]]))
    # Horizontal anchor = the head (median x of the top 30 % of the figure): feet runs mix with the cape / sword and jumped by up to ~180 px.
    # The head sits at the same offset from the feet as in the idle of this direction, so standing <-> walking does not slide.
    def head_x(alpha, m):
        top, bot = m[0], m[2]
        ys, xs = np.where(alpha[top:top + max(1, int(.3 * (bot - top)))] > 40)
        return float(np.median(xs))
    idle = np.asarray(Image.fromarray(m4.v4.key(os.path.join(ROOT, "docs/reference/art-direction/astral-kin-style-bible/warrior-r5",
        "warrior-lion-r5-idle-chatgpt.png" if dname == "down" else
        "warrior-lion-r5-idle-up-chatgpt.png" if dname == "up" else f"warrior-lion-r5-idle-{dname}-profile-chatgpt.png"))))[..., 3]
    mi = m4.measure(idle)
    head_off = (head_x(idle, mi) - mi[3]) * target / (mi[2] - mi[0])   # head - feet, hero px
    out = Image.new("RGBA", (cw * cols, chh * rows), (0, 0, 0, 0))
    for f, (im, m, al) in enumerate(cells):
        if m is None: print("cell", f, "empty"); continue
        im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
        cell = Image.new("RGBA", (cw, chh), (0, 0, 0, 0))
        safe_paste(cell, im, round(fx + head_off - head_x(al, m) * k), round(sole - m[2] * k))
        out.alpha_composite(cell, ((f % cols) * cw, (f // cols) * chh))
        print(f"cell {f}: h {(m[2] - m[0]) * k:.0f} (idle {target:.0f})")
    os.makedirs(OUT, exist_ok=True)
    name = name or f"warrior-lion-walk-{dname}-r5"   # tricks: warrior-lion-trick-<name>-r5, 3x2 (MechanicV4IdleTest.Overlay)
    dst = os.path.join(OUT, name + ".png")
    out.save(dst)
    if not os.path.exists(dst + ".meta"):
        body = next(d["body"] for d in DATA["dirList"] if d["dir"] == dname)
        txt = open(os.path.join(RES, body + ".png.meta"), encoding="utf-8").read().split("\n")
        open(dst + ".meta", "w", encoding="utf-8").write("\n".join("guid: " + uuid.uuid4().hex if l.startswith("guid:") else l for l in txt))
    prev = Image.new("RGBA", out.size, (236, 206, 150, 255)); prev.alpha_composite(out)
    prev.convert("RGB").save(os.path.join(SRC, f"{name}-check.png"))
    print("saved", dst, "scale", round(k, 3))


TRICK_CELL = (520, 560, 260, 550)   # trick cell w, h, feet x, sole row: roomier than a walk cell (a sword held overhead was clipped)


def trick8(name, *paths_grids):
    """Idle trick made of several ChatGPT pictures (path, cols, rows), cells in reading order, each picture scaled so its median
    figure = the idle-down height; written as a 4 x 2 sheet of TRICK_CELL cells (MechanicV4IdleTest.Overlay reads the same layout)."""
    v4 = json.load(open(os.path.join(RES, "Data/astral-kin/v4-idle.json"), encoding="utf-8"))
    target = next(e["height"] for e in v4["figures"] if e["figure"] == "warrior-lion")
    cw, chh, fx, sole = TRICK_CELL
    def head_x(alpha, m):
        ys, xs = np.where(alpha[m[0]:m[0] + max(1, int(.3 * (m[2] - m[0])))] > 40)
        return float(np.median(xs))
    idle = np.asarray(Image.fromarray(m4.v4.key(os.path.join(ROOT, "docs/reference/art-direction/astral-kin-style-bible/warrior-r5/warrior-lion-r5-idle-chatgpt.png"))))[..., 3]
    mi = m4.measure(idle)
    head_off = (head_x(idle, mi) - mi[3]) * target / (mi[2] - mi[0])
    cells = []
    for path, cols, rows in paths_grids:
        art = Image.fromarray(m4.v4.key(path)); a = np.asarray(art)[..., 3]
        gw, gh = art.width / cols, art.height / rows
        part = []
        for f in range(cols * rows):
            x0, y0 = round((f % cols) * gw), round((f // cols) * gh)
            sub = a[y0:round(y0 + gh), x0:round(x0 + gw)]
            part.append((art.crop((x0, y0, round(x0 + gw), round(y0 + gh))), m4.measure(sub), sub))
        k = target / float(np.median([c[1][2] - c[1][0] for c in part if c[1]]))
        cells += [(im, m, al, k) for im, m, al in part]
    cols = (len(cells) + 1) // 2   # 2 rows (sword: 6 + 2 + 2 = 10 keys -> 5 x 2)
    out = Image.new("RGBA", (cw * cols, chh * 2), (0, 0, 0, 0))
    for f, (im, m, al, k) in enumerate(cells):
        if m is None: continue
        im = im.resize((max(1, round(im.width * k)), max(1, round(im.height * k))), Image.LANCZOS)
        cell = Image.new("RGBA", (cw, chh), (0, 0, 0, 0))
        safe_paste(cell, im, round(fx + head_off - head_x(al, m) * k), round(sole - m[2] * k))
        out.alpha_composite(cell, ((f % cols) * cw, (f // cols) * chh))
    dst = os.path.join(OUT, f"warrior-lion-trick-{name}-r5.png")
    out.save(dst)
    if not os.path.exists(dst + ".meta"):
        txt = open(os.path.join(RES, DATA["dirList"][0]["body"] + ".png.meta"), encoding="utf-8").read().split("\n")
        open(dst + ".meta", "w", encoding="utf-8").write("\n".join("guid: " + uuid.uuid4().hex if l.startswith("guid:") else l for l in txt))
    prev = Image.new("RGBA", out.size, (236, 206, 150, 255)); prev.alpha_composite(out)
    prev.convert("RGB").save(os.path.join(SRC, f"warrior-lion-trick-{name}-r5-check.png"))
    print("saved", dst, len(cells), "cells")


if __name__ == "__main__":
    if sys.argv[1] == "trick8":   # trick8 <name> <png6 3x2> <png2 2x1> [<png2 2x1> ...]
        trick8(sys.argv[2], (sys.argv[3], 3, 2), *[(p, 2, 1) for p in sys.argv[4:]]); sys.exit()
    {"compose": lambda: compose(), "register": lambda: register(sys.argv[2], sys.argv[3]), "walk": lambda: walk(sys.argv[2], sys.argv[3]),
     # trick <name> <png>: 3x2 key poses of an idle trick, scaled / anchored like the idle down
     "trick": lambda: walk("down", sys.argv[3], 3, 2, f"warrior-lion-trick-{sys.argv[2]}-r5")}[sys.argv[1]]()
