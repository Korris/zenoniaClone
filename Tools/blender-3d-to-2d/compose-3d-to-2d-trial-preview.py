"""Contact sheets for the 3D-to-2D trial renders (see render-chibi-walk-8dir-layers.py).

  python compose-3d-to-2d-trial-preview.py RENDER_DIR OUT.png [frame]       layers x 8 dirs
  python compose-3d-to-2d-trial-preview.py RENDER_DIR OUT.png walk DIR      composite walk strip
  python compose-3d-to-2d-trial-preview.py RENDER_DIR OUT_DIR sheets        game-style sheets

Composite = body + eyes + hair stacked like the game draws them; hair / eyes dyed with a
5-tone ramp by grey luminance (same idea as HeroRecolor Ramp5).
"""
import os
import sys

from PIL import Image, ImageDraw

DYES = {  # dark -> light
    "silver": [(60, 62, 70), (110, 114, 125), (165, 170, 180), (215, 218, 225), (250, 250, 252)],
    "red": [(70, 18, 20), (130, 32, 30), (190, 60, 45), (230, 110, 80), (255, 190, 160)],
    "gold": [(90, 55, 20), (160, 105, 35), (215, 160, 60), (240, 205, 110), (255, 240, 190)],
    "blue": [(15, 30, 70), (30, 70, 140), (60, 120, 200), (120, 180, 235), (210, 235, 255)],
}


def dye(img, ramp):
    img = img.convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a == 0:
                continue
            if max(r, g, b) - min(r, g, b) > 24:  # coloured pixel (outline brown) stays
                continue
            t = (r + g + b) / 765 * (len(ramp) - 1)
            i = min(int(t), len(ramp) - 2)
            k = t - i
            c = [int(ramp[i][n] * (1 - k) + ramp[i + 1][n] * k) for n in range(3)]
            px[x, y] = (*c, a)
    return img


def load(rd, layer, d, f):
    return Image.open(os.path.join(rd, layer, f"d{d}_f{f}.png")).convert("RGBA")


def composite(rd, d, f, hair="hair0", hair_dye=None, eye_dye=None):
    base = load(rd, "body", d, f)
    eyes = load(rd, "eyes", d, f)
    h = load(rd, hair, d, f)
    if eye_dye:
        eyes = dye(eyes, DYES[eye_dye])
    if hair_dye:
        h = dye(h, DYES[hair_dye])
    base.alpha_composite(eyes)
    base.alpha_composite(h)
    return base


def grid(cells, labels, out, scale=0.5):
    w, h = int(406 * scale), int(510 * scale)
    rows = len(cells)
    sheet = Image.new("RGBA", (110 + w * 8, h * rows), (58, 66, 58, 255))
    dr = ImageDraw.Draw(sheet)
    for r, row in enumerate(cells):
        dr.text((6, r * h + h // 2), labels[r], fill=(255, 255, 255, 255))
        for c, im in enumerate(row):
            bg = Image.new("RGBA", im.size, (196, 186, 160, 255) if r % 2 else (96, 104, 92, 255))
            bg.alpha_composite(im)
            sheet.paste(bg.resize((w, h), Image.LANCZOS), (110 + c * w, r * h))
    sheet.save(out)
    print("wrote", out)


def main():
    rd, out = sys.argv[1], sys.argv[2]
    mode = sys.argv[3] if len(sys.argv) > 3 else "0"
    if mode == "walk":
        d = int(sys.argv[4])
        rows = [[composite(rd, d, f) for f in range(8)],
                [composite(rd, d, f, "hair1", "red", "blue") for f in range(8)]]
        grid(rows, [f"dir{d} hair0", f"dir{d} hair1 red"], out, 0.6)
        return
    if mode == "sheets":
        os.makedirs(out, exist_ok=True)
        for layer in ("body", "eyes", "hair0", "hair1"):
            sheet = Image.new("RGBA", (406 * 8, 510 * 8))
            for d in range(8):
                for f in range(8):
                    sheet.paste(load(rd, layer, d, f), (f * 406, d * 510))
            sheet.save(os.path.join(out, f"walk-{layer}.png"))
        print("wrote sheets", out)
        return
    f = int(mode)
    rows = [[load(rd, "body", d, f) for d in range(8)],
            [load(rd, "eyes", d, f) for d in range(8)],
            [load(rd, "hair0", d, f) for d in range(8)],
            [load(rd, "hair1", d, f) for d in range(8)],
            [composite(rd, d, f) for d in range(8)],
            [composite(rd, d, f, "hair0", "gold", "blue") for d in range(8)],
            [composite(rd, d, f, "hair1", "red", "silver") for d in range(8)],
            [load(rd, "full0", d, f) for d in range(8)]]
    grid(rows, ["body", "eyes", "hair0", "hair1", "ghep hair0", "hair0 vang",
                "hair1 do", "render lien"], out)


main()
