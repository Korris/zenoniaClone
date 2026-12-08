"""Turn template renders (render-chibi-walk-8dir-layers.py ... template) into the 1-row pose strip
sent to ChatGPT as the geometry guide for an 8-frame walk direction.

  python make-chatgpt-pose-template-strip.py RENDER_DIR DIR OUT.png

Layout matches the approved V6.4 walk sheets (2172 x 724, 8 cells, #FF00FF, sole on row 530,
scale 0.885 of the game cell so the figure height equals the approved Warrior pictures).
The mannequin is turned neutral grey so ChatGPT copies only pose / proportion, never colours;
leg "A" keeps the blue #0040FF marker of sprite rule 12 (F1 blue leg forward, F7 blue leg lifts);
sword arm (anatomical right) yellow #FFD200, shield arm (left) cyan #00DCDC.
"""
import os
import sys

from PIL import Image

W, H, FEET, SCALE = 2172, 724, 530, 0.885
CELL_FEET = 497  # sole row in the 406 x 510 render cell
KEY = (255, 0, 255, 255)
BLUE = (0, 64, 255)


def mannequin(img):
    img = img.convert("RGBA")
    px = img.load()
    for y in range(img.height):
        for x in range(img.width):
            r, g, b, a = px[x, y]
            if a < 128:
                px[x, y] = (0, 0, 0, 0)
                continue
            if b > r + 60 and b > g + 40:  # marker leg: flat rule-12 blue, keep shading a little
                k = 0.75 + 0.25 * b / 255
                px[x, y] = (int(BLUE[0] * k), int(BLUE[1] * k), int(BLUE[2] * k), 255)
                continue
            if r > 150 and g > 130 and b < 90:  # sword arm marker: flat yellow
                px[x, y] = (255, 210, 0, 255)
                continue
            if g > 120 and b > 120 and r < 90:  # shield arm marker: flat cyan
                px[x, y] = (0, 220, 220, 255)
                continue
            lum = int(0.3 * r + 0.59 * g + 0.11 * b)
            v = 70 + int(lum * 0.72)  # light grey body, dark outline stays dark
            px[x, y] = (v, v, v, 255)
    return img


def main():
    rd, d, out = sys.argv[1], int(sys.argv[2]), sys.argv[3]
    sheet = Image.new("RGBA", (W, H), KEY)
    cw = W / 8
    for f in range(8):
        im = mannequin(Image.open(os.path.join(rd, "tmpl", f"d{d}_f{f}.png")))
        im = im.resize((round(im.width * SCALE), round(im.height * SCALE)), Image.LANCZOS)
        # hard alpha so no pink fringe mixes into the grey
        im.putalpha(im.getchannel("A").point(lambda a: 255 if a >= 128 else 0))
        x = round(cw * f + cw / 2 - im.width / 2)
        y = FEET - round(CELL_FEET * SCALE)
        sheet.alpha_composite(im, (x, y))
    sheet.convert("RGB").save(out)
    print("wrote", out)


main()
