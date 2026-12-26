"""Mock of the Create Character camp layout, built from the game files with the numbers read out of the C# code, next to the concept.

Reads the CampHero table and the hearth / crab constants from Assets/Scripts/Net/Client/CharacterCampScreen.Scene.cs, places frame 0 of every
cut sheet (Assets/Resources/Sprites/character-camp/) on the cut beach exactly like CharacterCampScreen.Sheet (cell pivot 0.5, 0.1 on the ground
point, cell height = Figure / 0.9), draws the tap boxes and arrow points, and saves it beside concept-c5 at
plans/reports/character-camp/layout-preview.png. Used to tune the numbers before a Unity build; the real check is the in-game screenshot.

With --ui it also draws the title plate, back button and journal page (art + text in Crimson Text) at the numbers of
CharacterCampScreen.Build.cs, for one class (--class cleric).

Usage: python Tools/preview-character-camp-layout.py [frame] [--ui] [--class NAME]
"""
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
CS = (ROOT / "Assets/Scripts/Net/Client/CharacterCampScreen.Scene.cs").read_text(encoding="utf-8")
ART = ROOT / "Assets/Resources/Sprites/character-camp"
CONCEPT = ROOT / "docs/reference/character-camp/concept-c5-chatgpt.jpg"
OUT = ROOT / "plans/reports/character-camp/layout-preview.png"


def num(pattern, text=CS):
    m = re.search(pattern, text)
    return [float(v) for v in m.groups()] if m else None


def sheet_frame(name, cols, rows, i):
    p = ART / (name + ".png")
    if not p.exists():
        return None
    im = Image.open(p).convert("RGBA")
    cw, ch = im.width // cols, im.height // rows
    i = i % (cols * rows)
    return im.crop(((i % cols) * cw, (i // cols) * ch, (i % cols + 1) * cw, (i // cols + 1) * ch))


def place(canvas, cell, gx, gy, figure):
    h = figure / 0.9
    w = h * cell.width / cell.height
    c = cell.resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS)
    canvas.alpha_composite(c, (round(gx - w * 0.5), round(gy - h * 0.9)))


BUILD = (ROOT / "Assets/Scripts/Net/Client/CharacterCampScreen.Build.cs").read_text(encoding="utf-8")
UIART = ROOT / "Assets/Resources/Sprites/ui/character-camp"
FONT = ROOT / "Assets/Resources/Fonts/CrimsonText/CrimsonText-Bold.ttf"
ROLES = {"warrior": "Melee & Defense", "battlemage": "Frost Magic & Brawling", "archer": "Ranged & Precision",
         "assassin": "Speed & Critical Strikes", "cleric": "Healing & Support", "mechanic": "Gadgets & Turrets"}


def zone(name):
    return num(name + r" = new Rect\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)", BUILD)


def const(name):
    return num(r"\b" + name + r" = ([\d.]+)f?[,;]", BUILD)[0]  # word boundary: "NameSize" must not match "ClassNameSize"


def sliced(path, border_lr, w, h):
    """Horizontal 9-slice like Image.Sliced with pixelsPerUnitMultiplier = art height / h."""
    art = Image.open(path).convert("RGBA")
    k = h / art.height
    b = border_lr
    bw = max(1, round(b * k))
    left = art.crop((0, 0, b, art.height)).resize((bw, round(h)), Image.LANCZOS)
    right = art.crop((art.width - b, 0, art.width, art.height)).resize((bw, round(h)), Image.LANCZOS)
    mid = art.crop((b, 0, art.width - b, art.height)).resize((max(1, round(w) - 2 * bw), round(h)), Image.LANCZOS)
    out = Image.new("RGBA", (round(w), round(h)), (0, 0, 0, 0))
    out.alpha_composite(left, (0, 0)); out.alpha_composite(mid, (bw, 0)); out.alpha_composite(right, (round(w) - bw, 0))
    return out


def text(layer, box, s, size, colour, shadow=None):
    d = ImageDraw.Draw(layer)
    f = ImageFont.truetype(str(FONT), int(size))
    x0, y0, w, h = box
    l, t, r, b = d.textbbox((0, 0), s, font=f)
    x, y = x0 + (w - (r - l)) / 2 - l, y0 + (h - (b - t)) / 2 - t
    if shadow:
        d.text((x + 2, y + 2), s, font=f, fill=shadow)
    d.text((x, y), s, font=f, fill=colour)


def draw_ui(canvas, cls):
    # title + back (concept px)
    tx, ty, tw, th, pad_x, pad_y = (const(n) for n in ("TitleX", "TitleY", "TitleW", "TitleH", "TitlePadX", "TitlePadY"))
    if (UIART / "title.png").exists():
        canvas.alpha_composite(sliced(UIART / "title.png", 70, tw, th), (round(tx), round(ty)))
    text(canvas, (tx + pad_x, ty + pad_y, tw - 2 * pad_x, th - 2 * pad_y), "Create Character", const("TitleSize"), (255, 241, 214), (58, 30, 12))
    bx, by, bs = const("BackX"), const("BackY"), const("BackSize")
    if (UIART / "btn-back.png").exists():
        b = Image.open(UIART / "btn-back.png").convert("RGBA"); b.thumbnail((round(bs), round(bs)), Image.LANCZOS)
        canvas.alpha_composite(b, (round(bx + (bs - b.width) / 2), round(by + (bs - b.height) / 2)))
    # journal (its own px, shown at 940 / 1024 flush right)
    page = Image.new("RGBA", (768, 1024), (0, 0, 0, 0))
    if (UIART / "journal.png").exists():
        page.alpha_composite(Image.open(UIART / "journal.png").convert("RGBA"))
    z = zone("ClassArtZone")
    if (UIART / f"class-art-{cls}.png").exists():
        a = Image.open(UIART / f"class-art-{cls}.png").convert("RGBA"); a.thumbnail((round(z[2]), round(z[3])), Image.LANCZOS)
        page.alpha_composite(a, (round(z[0] + (z[2] - a.width) / 2), round(z[1] + (z[3] - a.height) / 2)))
    text(page, zone("ClassNameZone"), "Battlemage" if cls == "battlemage" else cls.capitalize(), const("ClassNameSize"), (90, 52, 28))
    text(page, zone("RoleZone"), ROLES[cls], const("RoleSize"), (110, 72, 44))
    for art, zname, keep in (("flower-strip", "FlowerZone", True), ("name-frame", "NameFrameZone", False)):
        if (UIART / f"{art}.png").exists():
            zz = zone(zname)
            a = Image.open(UIART / f"{art}.png").convert("RGBA")
            if keep:
                a.thumbnail((round(zz[2]), round(zz[3])), Image.LANCZOS)
            else:
                a = a.resize((round(zz[2]), round(zz[3])), Image.LANCZOS)
            page.alpha_composite(a, (round(zz[0] + (zz[2] - a.width) / 2), round(zz[1] + (zz[3] - a.height) / 2)))
    text(page, zone("NameLabelZone"), "Character Name", const("NameLabelSize"), (90, 52, 28))
    fz = zone("FieldZone")
    if (UIART / "name-field.png").exists():
        page.alpha_composite(sliced(UIART / "name-field.png", 48, fz[2], fz[3]), (round(fz[0]), round(fz[1])))
    text(page, fz, "Willow", const("NameSize"), (84, 43, 22))
    dz = zone("DiceZone")
    if (UIART / "btn-dice.png").exists():
        b = Image.open(UIART / "btn-dice.png").convert("RGBA"); b.thumbnail((round(dz[2]), round(dz[3])), Image.LANCZOS)
        page.alpha_composite(b, (round(dz[0] + (dz[2] - b.width) / 2), round(dz[1] + (dz[3] - b.height) / 2)))
    text(page, zone("HintZone"), "Tap a hero at camp to choose a class.", const("HintSize"), (94, 66, 46))
    cz = zone("CreateZone")
    if (UIART / "btn-create.png").exists():
        page.alpha_composite(sliced(UIART / "btn-create.png", 112, cz[2], cz[3]), (round(cz[0]), round(cz[1])))
    pad, pady = const("CreatePadX"), const("CreatePadY")
    text(page, (cz[0] + pad, cz[1] + pady, cz[2] - 2 * pad, cz[3] - 2 * pady), "Create Character", const("CreateSize"), (255, 241, 206), (70, 37, 20))
    shown = page.resize((705, 940), Image.LANCZOS)
    canvas.alpha_composite(shown, (1670 - 705, 0))


def main():
    args = [a for a in sys.argv[1:]]
    ui = "--ui" in args
    cls = args[args.index("--class") + 1] if "--class" in args else "cleric"
    nums = [a for a in args if a.isdigit()]
    frame = int(nums[0]) if nums else 0
    beach = ART / "beach.png"
    canvas = Image.open(beach).convert("RGBA") if beach.exists() else Image.new("RGBA", (1670, 941), (200, 180, 140, 255))
    heroes = []
    for line in CS.splitlines():
        if "new CampHero {" not in line:
            continue
        art = re.search(r'Art = "(\w+)"', line).group(1)
        cols, rows = num(r"Cols = (\d+), Rows = (\d+)", line)
        gx, gy = num(r"Ground = new Vector2\(([\d.]+)f, ([\d.]+)f\)", line)
        fig = num(r"Figure = ([\d.]+)f", line)[0]
        hx, hy = num(r"Head = new Vector2\(([\d.]+)f, ([\d.]+)f\)", line)
        tap = num(r"Tap = new Rect\(([\d.]+)f, ([\d.]+)f, ([\d.]+)f, ([\d.]+)f\)", line)
        heroes.append((art, int(cols), int(rows), gx, gy, fig, hx, hy, tap))
    hg = num(r"HearthGround = new Vector2\(([\d.]+)f, ([\d.]+)f\)")
    cg = num(r"CrabGround = new Vector2\(([\d.]+)f, ([\d.]+)f\)")
    hearth_h, flame_h, flame_rise, crab_h = num(r"HearthH = ([\d.]+)f, FlameH = ([\d.]+)f, FlameRise = ([\d.]+)f, CrabH = ([\d.]+)f")
    hearth_done = False
    for art, cols, rows, gx, gy, fig, hx, hy, tap in heroes:
        if not hearth_done and gy > hg[1]:
            hearth_done = True
            for name, c, r, y, hh in (("hearth", 1, 1, hg[1], hearth_h), ("flame", 4, 3, hg[1] - flame_rise, flame_h)):
                f = sheet_frame(name, c, r, frame)
                if f:
                    place(canvas, f, hg[0], y, hh)
        f = sheet_frame("hero-" + art, cols, rows, frame)
        if f:
            place(canvas, f, gx, gy, fig)
        if art == "archer":
            f = sheet_frame("crab", 4, 2, [0, 0, 0, 0, 1, 2, 3, 4, 5, 6, 7, 0][frame % 12])  # follows the Archer (CrabByArcherFrame)
            if f:
                place(canvas, f, cg[0], cg[1], crab_h)
    d = ImageDraw.Draw(canvas)
    for art, cols, rows, gx, gy, fig, hx, hy, tap in heroes:
        d.rectangle([tap[0], tap[1], tap[0] + tap[2], tap[1] + tap[3]], outline=(255, 40, 40, 255), width=2)
        d.ellipse([hx - 6, hy - 6, hx + 6, hy + 6], fill=(255, 220, 0, 255))
        d.ellipse([gx - 5, gy - 5, gx + 5, gy + 5], fill=(0, 120, 255, 255))
    if ui:
        draw_ui(canvas, cls)
    concept = Image.open(CONCEPT).convert("RGBA").resize(canvas.size)
    out = Image.new("RGBA", (canvas.width * 2 + 10, canvas.height), (0, 0, 0, 255))
    out.paste(canvas, (0, 0))
    out.paste(concept, (canvas.width + 10, 0))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    out.convert("RGB").save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
