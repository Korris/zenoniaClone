"""Mock of the beach Select Character screen, built from the cut game files at the numbers read out of the C# code, next to the concept.

Reads the Rect zones and constants of Assets/Scripts/Net/Client/CharacterListScreen.Beach.cs, places every piece like the screen does on a
16:9 screen (1670 x 941 concept px: beach, sunshade, crab, ring, hero, foliage, name plate + delete, title + back, the journal shown 705 x 940 flush
right with its header, six cards and Play; text in Crimson Text Bold) and saves it beside concept-c1 at
plans/reports/character-camp/select-layout-preview.png. Used to tune numbers before a Unity build; the real check is the in-game shot.

Usage: python Tools/preview-select-character-layout.py [--heroes warrior:Sol:32,archer:Maple:24,...] [--pick N] [--empty]
"""
import re
import sys
from pathlib import Path

from PIL import Image, ImageDraw, ImageFont

ROOT = Path(__file__).resolve().parents[1]
CS = (ROOT / "Assets/Scripts/Net/Client/CharacterListScreen.Beach.cs").read_text(encoding="utf-8")
SCENE = ROOT / "Assets/Resources/Sprites/character-camp"
UI = ROOT / "Assets/Resources/Sprites/ui/character-camp"
CONCEPT = ROOT / "docs/reference/character-camp/concept-c1-chatgpt.jpg"
OUT = ROOT / "plans/reports/character-camp/select-layout-preview.png"
FONT = ROOT / "Assets/Resources/Fonts/CrimsonText/CrimsonText-Bold.ttf"
TITLES = {"warrior": "Warrior", "battlemage": "Battlemage", "archer": "Archer", "assassin": "Assassin", "cleric": "Cleric", "mechanic": "Mechanic"}

RECTS = {m.group(1): [float(v) for v in m.groups()[1:]] for m in
         re.finditer(r"(\w+) = new Rect\(([-\d.]+)f, ([-\d.]+)f, ([-\d.]+)f, ([-\d.]+)f\)", CS)}
NUMS = {m.group(1): float(m.group(2)) for m in re.finditer(r"\b([A-Z]\w*) = ([-\d.]+)f?\b(?![.\d])", CS)}


def art(folder, name):
    p = folder / (name + ".png")
    return Image.open(p).convert("RGBA") if p.exists() else None


def paste(canvas, im, r, keep=False):
    """Draws im into rect r = (x, y, w, h); keep = fit inside, aspect kept, centred."""
    if im is None:
        return
    x, y, w, h = r
    if keep:
        k = min(w / im.width, h / im.height)
        nw, nh = max(1, round(im.width * k)), max(1, round(im.height * k))
        canvas.alpha_composite(im.resize((nw, nh), Image.LANCZOS), (round(x + (w - nw) / 2), round(y + (h - nh) / 2)))
    else:
        canvas.alpha_composite(im.resize((max(1, round(w)), max(1, round(h))), Image.LANCZOS), (round(x), round(y)))


def sliced(im, b, w, h):
    """Horizontal 9-slice like Image.Sliced with the whole art height fitting the box."""
    k = h / im.height
    bw = max(1, round(b * k))
    left = im.crop((0, 0, b, im.height)).resize((bw, round(h)), Image.LANCZOS)
    right = im.crop((im.width - b, 0, im.width, im.height)).resize((bw, round(h)), Image.LANCZOS)
    mid = im.crop((b, 0, im.width - b, im.height)).resize((max(1, round(w) - 2 * bw), round(h)), Image.LANCZOS)
    out = Image.new("RGBA", (round(w), round(h)), (0, 0, 0, 0))
    out.alpha_composite(left, (0, 0)); out.alpha_composite(mid, (bw, 0)); out.alpha_composite(right, (round(w) - bw, 0))
    return out


def text(canvas, r, s, size, colour, italic=False, shadow=None, outline=None):
    d = ImageDraw.Draw(canvas)
    x0, y0, w, h = r
    size = int(size)
    while size > 6:
        f = ImageFont.truetype(str(FONT), size)
        l, t, rr, b = d.textbbox((0, 0), s, font=f)
        if rr - l <= w and b - t <= h * 1.05:
            break
        size -= 1
    x, y = x0 + (w - (rr - l)) / 2 - l, y0 + (h - (b - t)) / 2 - t
    if outline:
        for dx, dy in ((-2, 0), (2, 0), (0, -2), (0, 2), (2, 2)):
            d.text((x + dx, y + dy), s, font=f, fill=outline)
    if shadow:
        d.text((x + 2, y + 2), s, font=f, fill=shadow)
    d.text((x, y), s, font=f, fill=colour)


def scale(r, k):
    return [v * k for v in r]


def portrait(cls):
    hero = art(SCENE, "select-hero-" + cls)
    if hero is None:
        return None
    k = hero.width / 960.0
    return hero.crop((round(160 * k), round(48 * k), round(800 * k), round(688 * k)))


def main():
    args = sys.argv[1:]
    spec = args[args.index("--heroes") + 1] if "--heroes" in args else "warrior:Sol:32,archer:Maple:24,mechanic:Pip:18,warrior:Leo:7"
    heroes = [] if "--empty" in args else [tuple(h.split(":")) for h in spec.split(",")]
    pick = int(args[args.index("--pick") + 1]) if "--pick" in args else 0
    ink, soft, white = (0x50, 0x29, 0x14), (0x68, 0x41, 0x26), (0xFF, 0xF1, 0xCE)
    canvas = art(SCENE, "select-beach") or Image.new("RGBA", (1670, 941), (220, 190, 140, 255))
    canvas = canvas.resize((1670, 941))
    paste(canvas, art(SCENE, "select-foliage-right"), RECTS["FoliageRightZone"])
    paste(canvas, art(SCENE, "select-sunshade"), RECTS["SunshadeZone"])
    crab = art(SCENE, "crab")
    if crab:
        paste(canvas, crab.crop((0, 0, crab.width // 4, crab.height // 2)), RECTS["CrabZone"], keep=True)
    picked = heroes[pick] if heroes else None
    if picked:
        ring = art(UI, "select-ring")
        paste(canvas, ring, RECTS["RingZone"])
        paste(canvas, art(SCENE, "select-hero-" + picked[0]), RECTS["HeroZone"])
    paste(canvas, art(SCENE, "select-foliage-left"), RECTS["FoliageLeftZone"])
    # name plate + delete
    pz = RECTS["PlateZone"]
    k = pz[2] / 768.0
    plate = Image.new("RGBA", canvas.size, (0, 0, 0, 0))
    paste(plate, art(UI, "select-nameplate"), pz)
    off = lambda r: [r[0] * k + pz[0], r[1] * k + pz[1], r[2] * k, r[3] * k]
    if picked:
        paste(plate, art(UI, "select-gear"), off(RECTS["PlateGear"]), keep=True)
        text(plate, off(RECTS["PlateName"]), picked[1], NUMS["PlateNameSize"], ink, True)
        paste(plate, art(UI, "select-divider"), off(RECTS["PlateDivider"]))
        text(plate, off(RECTS["PlateClass"]), f"{TITLES[picked[0]]} · Lv. {picked[2]}", NUMS["PlateClassSize"], soft)
        paste(plate, art(UI, "select-delete-progress"), RECTS["DeleteRingZone"], keep=True)
        paste(plate, art(UI, "select-delete"), RECTS["DeleteZone"], keep=True)
    else:
        text(plate, off(RECTS["PlateName"]), "Your adventure begins here!", NUMS["PlateNameSize"], ink, True)
        text(plate, off(RECTS["PlateClass"]), "Create your first hero", NUMS["PlateClassSize"], soft)
    canvas.alpha_composite(plate)
    # journal (its own px)
    page = Image.new("RGBA", (768, 1024), (0, 0, 0, 0))
    paste(page, art(UI, "journal"), (0, 0, 768, 1024))
    paste(page, art(UI, "select-gear"), RECTS["HeadGear"], keep=True)
    text(page, RECTS["HeadTitle"], "Characters", NUMS["HeadTitleSize"], ink, True)
    badge = art(UI, "select-count-badge")
    if badge:
        hb = RECTS["HeadBadge"]
        page.alpha_composite(sliced(badge, 36, hb[2], hb[3]), (round(hb[0]), round(hb[1])))
    text(page, RECTS["HeadCount"], f"{len(heroes)}/6", NUMS["CountSize"], ink)
    paste(page, art(UI, "select-divider"), RECTS["HeadUnderline"])
    paste(page, art(UI, "select-divider"), RECTS["HeadDivider"])
    cw, ch, ck = NUMS["SlotCardW"], NUMS["SlotCardH"], NUMS["SlotCardW"] / 640.0
    for i in range(6):
        x = NUMS["GridX"] + (i % 2) * (cw + NUMS["CardGapX"])
        y = NUMS["GridY"] + (i // 2) * (ch + NUMS["CardGapY"])
        o = lambda r: [r[0] * ck + x, r[1] * ck + y, r[2] * ck, r[3] * ck]
        if i < len(heroes):
            cls, name, lv = heroes[i]
            paste(page, art(UI, "select-card-selected" if i == pick else "select-card-normal"), (x, y, cw, ch))
            paste(page, portrait(cls), o(RECTS["CardPortrait"]), keep=True)
            text(page, o(RECTS["CardNamePicked" if i == pick else "CardName"]), name, NUMS["CardNameSize"], ink, True)
            paste(page, art(UI, "select-divider"), o(RECTS["CardDivider"]))
            text(page, o(RECTS["CardClass"]), f"{TITLES[cls]} · Lv. {lv}", NUMS["CardClassSize"], soft)
            if i == pick:
                paste(page, art(UI, "select-tick"), o(RECTS["CardTick"]), keep=True)
        else:
            paste(page, art(UI, "select-card-empty"), (x, y, cw, ch))
            paste(page, art(UI, "select-plus"), o(RECTS["CardPlus"]), keep=True)
            text(page, o(RECTS["CardCreate"]), "Create New", NUMS["CreateNewSize"], ink)
    btn = art(UI, "btn-create")
    pz2 = RECTS["PlayZone"]
    if btn:
        page.alpha_composite(sliced(btn, 112, pz2[2], pz2[3]), (round(pz2[0]), round(pz2[1])))
    text(page, RECTS["PlayTextZone"], "Play" if heroes else "Create Character", NUMS["PlaySize"] * (1 if heroes else 0.75), white, outline=(0x46, 0x25, 0x14))
    canvas.alpha_composite(page.resize((705, 940), Image.LANCZOS), (1670 - 705, 0))
    # title + back
    title = art(UI, "title")
    tz = RECTS["TitleZone"]
    if title:
        canvas.alpha_composite(sliced(title, 70, tz[2], tz[3]), (round(tz[0]), round(tz[1])))
    paste(canvas, art(UI, "btn-back"), RECTS["BackZone"], keep=True)
    text(canvas, RECTS["TitleTextZone"], "Select Character", NUMS["TitleSize"], (255, 241, 214), shadow=(58, 30, 12))
    concept = Image.open(CONCEPT).convert("RGBA").resize(canvas.size)
    out = Image.new("RGB", (canvas.width * 2 + 10, canvas.height), (0, 0, 0))
    out.paste(canvas.convert("RGB"), (0, 0))
    out.paste(concept.convert("RGB"), (canvas.width + 10, 0))
    OUT.parent.mkdir(parents=True, exist_ok=True)
    out.save(OUT)
    print(OUT)


if __name__ == "__main__":
    main()
