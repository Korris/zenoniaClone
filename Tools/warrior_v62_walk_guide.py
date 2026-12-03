"""Walk guide template for ChatGPT (02/12/2026, Warrior V6.2 walk redo): a 1536 x 1024 canvas with 8 frame boxes per row and the V6.2
landmark lines (hair top, eye, chin, shoulder, waist, crotch, knee, shoe top, sole; docs/sprite-rules.md "Chuẩn tỉ lệ V6.2", B = chin -> sole)
so every walk frame is drawn on the same body lines (rule 11 of the ChatGPT art rules).

usage: python Tools/warrior_v62_walk_guide.py <1|2> OUT.png [PICTURE.png]
  1 = one row of 8 frames (B = ROW1_B), 2 = two rows of 8 (B = ROW2_B each); PICTURE: draw the lines over a received picture (measuring).
The walk tool (Tools/warrior_v62_walk.py) reads the same layout (rows / lines) back.
"""
import sys

from PIL import Image, ImageDraw

W, H, COLS = 1536, 1024, 8
ROW1_B, ROW1_SOLE = 230, 800
ROW2_B, ROW2_SOLES = 200, (480, 992)
# V6.2 rows as fractions of B measured from the chin (negative = above); Warrior crotch 57 %, shoe 24 %
LINES = [("hair top", -0.60), ("eye", -0.12), ("chin", 0.0), ("shoulder", 0.09), ("waist", 0.30), ("crotch", 0.57), ("knee", 0.72),
         ("shoe top", 0.76), ("sole", 1.0)]
COLORS = [(255, 0, 0), (255, 140, 0), (200, 0, 200), (0, 120, 255), (0, 170, 0), (0, 160, 160), (120, 80, 0), (150, 75, 0), (0, 0, 0)]


def rows(n):
    """[(sole_y, B)] per row of an n-row picture."""
    return [(ROW1_SOLE, ROW1_B)] if n == 1 else [(s, ROW2_B) for s in ROW2_SOLES]


def lines(sole, b):
    chin = sole - b
    return [(name, int(round(chin + f * b))) for name, f in LINES]


def make(n, out, over=None):
    img = Image.open(over).convert("RGB") if over else Image.new("RGB", (W, H), (255, 255, 255))
    dr = ImageDraw.Draw(img)
    cw = W // COLS
    for r, (sole, b) in enumerate(rows(n)):
        top = sole - int(1.75 * b)
        for c in range(COLS):
            dr.rectangle([c * cw + 2, top, (c + 1) * cw - 3, sole + 12], outline=(170, 170, 170), width=1)
            dr.text((c * cw + 6, top + 3), "%d" % (c + 1), fill=(90, 90, 90))
        for (name, y), col in zip(lines(sole, b), COLORS):
            dr.line([(0, y), (W, y)], fill=col, width=1)
            dr.text((2, y - 11), name, fill=col)
    img.save(out)
    print("wrote", out, [lines(s, b) for s, b in rows(n)])


if __name__ == "__main__":
    make(int(sys.argv[1]), sys.argv[2], sys.argv[3] if len(sys.argv) > 3 else None)
