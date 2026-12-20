"""Walk-down refs: guide template (2x4 cells, V-lines from the approved lion idle) + idle lion with the same lines."""
import os
from PIL import Image, ImageDraw, ImageFont
ROOT = 'D:/zenoniaClone'
OUT = ROOT + '/plans/261214-astral-kin-walk/ref'
SHEET = ROOT + '/Assets/ArtLibrary/astral-kin/sheets/warrior.png'
# lion idle landmarks in the sheet (px): measured on ruler crops
L = [('HAIR TOP', 226), ('EYES', 400), ('CHIN', 452), ('COLLAR STAR', 485), ('BELT', 572), ('TABARD HEM', 668), ('KNEE GUARD', 705), ('SOLE', 777)]
FEET_X, SOLE = 334.5, 777
K = 460 / (777 - 226)
CW, CH, SOLE_ROW = 384, 512, 500
COL = {'HAIR TOP': (0, 160, 255), 'EYES': (0, 200, 0), 'CHIN': (255, 0, 0), 'COLLAR STAR': (255, 140, 0), 'BELT': (140, 0, 255),
       'TABARD HEM': (0, 120, 120), 'KNEE GUARD': (120, 80, 0), 'SOLE': (0, 0, 0)}
try:
    font = ImageFont.truetype('arial.ttf', 14); big = ImageFont.truetype('arialbd.ttf', 22)
except Exception:
    font = big = ImageFont.load_default()

def lines(d, ox, oy, w, label=True):
    for name, v in L:
        y = oy + SOLE_ROW - (SOLE - v) * K
        d.line([(ox + 4, y), (ox + w - 4, y)], fill=COL[name], width=2)
        if label: d.text((ox + 6, y - 15), name, fill=COL[name], font=font)
    d.line([(ox + w / 2, oy + 10), (ox + w / 2, oy + SOLE_ROW + 6)], fill=(90, 90, 90), width=1)

def template():
    im = Image.new('RGB', (1536, 1024), (255, 255, 255))
    d = ImageDraw.Draw(im)
    for i in range(8):
        ox, oy = (i % 4) * CW, (i // 4) * CH
        d.rectangle([ox, oy, ox + CW - 1, oy + CH - 1], outline=(180, 180, 180), width=2)
        lines(d, ox, oy, CW, label=(i % 4 == 0))
        d.text((ox + CW - 50, oy + 8), 'F%d' % (i + 1), fill=(0, 0, 0), font=big)
    im.save(OUT + '/walk-down-guide-template.png')

def idle_lines():
    sh = Image.open(SHEET).convert('RGB')
    crop = sh.crop((int(FEET_X - 260), 0, int(FEET_X + 260), 1024))
    crop = crop.resize((round(crop.width * K), round(crop.height * K)), Image.LANCZOS)
    im = Image.new('RGB', (CW, CH), (255, 0, 255))
    # place so sole lands on SOLE_ROW and feet centre at CW/2
    im.paste(crop, (round(CW / 2 - 260 * K), round(SOLE_ROW - SOLE * K)))
    d = ImageDraw.Draw(im)
    lines(d, 0, 0, CW)
    im = im.resize((CW * 2, CH * 2), Image.NEAREST)
    im.save(OUT + '/lion-idle-down-with-lines-x2.png')

template(); idle_lines()
