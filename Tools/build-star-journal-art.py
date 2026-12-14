"""Cuts the Asteria Star Journal (book menu) art painted by ChatGPT into the pieces StarJournalArt loads.

Sources: Assets/ArtLibrary/ui/star-journal/src/ (ChatGPT sheets on a flat #FF00FF / #00FF00 ground).
Output:  Assets/Resources/Sprites/ui/star-journal/<piece>.png, 9-slice borders in Assets/Resources/Data/ui/star-journal-borders.json,
         a contact sheet in docs/reference/ui/star-journal/art-contact/.

  py Tools/build-star-journal-art.py master      Sheet 01 (blank open book): book-cover (whole book), paper-left / paper-right
                                                  (top sheet of each page, for the page turn), book-spine, book-compass, book-bookmark
  py Tools/build-star-journal-art.py glow <src.png> <piece> <px>    light line art on pure black -> alpha from brightness (zodiac)
  py Tools/build-star-journal-art.py shade <src.png> <piece> <px>   soft shadow on pure white -> alpha from darkness (turn / ground shadows)
  py Tools/build-star-journal-art.py sheet <config.json>
                                                  any other sheet through Tools/cut-ui-paper-sheet.py (configs in Tools/ui-star-journal-sheets/)

The book is placed in the 1280 x 720 frame by StarJournalLayout (C#); the numbers printed by `master` are the master's rects in source px.
"""
import importlib.util, json, os, sys
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC = f"{ROOT}/Assets/ArtLibrary/ui/star-journal/src"
OUT = f"{ROOT}/Assets/Resources/Sprites/ui/star-journal"
BORDERS = f"{ROOT}/Assets/Resources/Data/ui/star-journal-borders.json"
CONTACT = f"{ROOT}/docs/reference/ui/star-journal/art-contact"

spec = importlib.util.spec_from_file_location("cutsheet", f"{ROOT}/Tools/cut-ui-paper-sheet.py")
cutsheet = importlib.util.module_from_spec(spec)
spec.loader.exec_module(cutsheet)

SPINE_X = 834          # spine line of the master (source px)
COMPASS = (836, 72)    # compass centre


def save(name, rgba):
    os.makedirs(OUT, exist_ok=True)
    Image.fromarray(rgba).save(f"{OUT}/{name}.png")
    print(f"  {name}: {rgba.shape[1]}x{rgba.shape[0]}")


def page_mask(img, left):
    """Top paper sheet of one page: bright paper flooded from the page centre, every row filled from its outer edge to the spine."""
    rgb = img[..., :3].astype(int)
    lum = rgb.mean(-1)
    bright = (lum > 196) & (rgb[..., 0] > 215) & (img[..., 3] > 200)
    h, w = bright.shape
    x0, x1 = (0, SPINE_X - 4) if left else (SPINE_X + 5, w)
    region = np.zeros_like(bright)
    region[:, x0:x1] = bright[:, x0:x1]
    lab, _ = ndi.label(region)
    seed = lab[460, (SPINE_X - 300) if left else (SPINE_X + 300)]
    m = lab == seed
    m = ndi.binary_closing(m, iterations=4)
    m = ndi.binary_fill_holes(m)
    out = np.zeros_like(m)
    for y in range(h):
        xs = np.where(m[y])[0]
        if len(xs) < 20: continue
        if left: out[y, xs.min():SPINE_X + 1] = True
        else: out[y, SPINE_X:xs.max() + 1] = True
    out = ndi.binary_opening(out, iterations=2)
    return out


def clean_sheet(img, left, name):
    """
    A whole rectangular paper sheet for the page turn: the page's robust extents (rows / columns at least 55 % paper), every non-paper
    pixel inside (brass corners, compass, spine rings, cover) inpainted from the paper around it (OpenCV Telea), opaque, edges kept soft.
    """
    import cv2
    m = page_mask(img, left)
    flood = m.copy()
    cols = np.where(m.mean(0) > 0.2 * m.mean(0).max())[0]
    rows = np.where(m.mean(1) > 0.2 * m.mean(1).max())[0]
    x0, x1 = (cols.min(), SPINE_X + 1) if left else (SPINE_X, cols.max() + 1)
    y0, y1 = rows.min() + 7, rows.max() + 1          # the top rows still catch the cover's rim
    rgb = np.ascontiguousarray(img[..., :3])
    rgbs = img[..., :3].astype(int)
    paper = (rgbs.mean(-1) > 170) & (rgbs[..., 0] > 200) & (rgbs[..., 2] < 235) & (img[..., 3] > 200)
    goldish = (rgbs[..., 0] > 160) & (rgbs[..., 1] > 90) & (rgbs[..., 2] < 140) & (img[..., 3] > 200)
    thin = goldish & ~ndi.binary_opening(goldish, iterations=4)        # the drawn page border, not the brass corners
    keep = paper | thin | ndi.binary_fill_holes(flood)
    hole = np.zeros(m.shape, np.uint8)
    hole[y0:y1, x0:x1] = (~keep[y0:y1, x0:x1]).astype(np.uint8) * 255
    band = slice(SPINE_X - 24, SPINE_X + 25)
    near = np.zeros_like(hole); near[y0:y1, band] = 255
    ring = ((rgbs[..., 0] > 150) & (rgbs[..., 2] < 120) | (rgbs.sum(-1) < 300)) & (near > 0)
    hole[ndi.binary_dilation(ring, iterations=2)] = 255
    yy, xx = np.mgrid[0:m.shape[0], 0:m.shape[1]]
    hole[((xx - COMPASS[0]) ** 2 + (yy - COMPASS[1]) ** 2 <= 64 ** 2) | (np.abs(xx - COMPASS[0]) / 92.0 + np.abs(yy - COMPASS[1]) / 80.0 <= 1.0)] = 255
    hole[:y0] = 0; hole[y1:] = 0
    fixed = cv2.inpaint(cv2.cvtColor(rgb, cv2.COLOR_RGB2BGR), hole, 7, cv2.INPAINT_TELEA)
    fixed = cv2.cvtColor(fixed, cv2.COLOR_BGR2RGB)
    piece = np.dstack([fixed, np.full(m.shape, 255, np.uint8)])[y0:y1, x0:x1].copy()
    piece[..., 3] = (soft(np.ones(piece.shape[:2], bool) & np.pad(np.ones((piece.shape[0] - 2, piece.shape[1] - 2), bool), 1)) * 255).astype(np.uint8)
    save(name, piece)
    return (int(x0), int(y0), int(x1 - x0), int(y1 - y0))


def soft(mask, px=1.2):
    a = ndi.gaussian_filter(mask.astype(np.float32), px)
    return np.clip(a * 1.3 - 0.15, 0, 1)


def crop_masked(img, mask, name):
    a = img.copy()
    a[..., 3] = (a[..., 3] * soft(mask)).astype(np.uint8)
    ys, xs = np.where(a[..., 3] > 4)
    y0, y1, x0, x1 = ys.min(), ys.max() + 1, xs.min(), xs.max() + 1
    save(name, a[y0:y1, x0:x1])
    return (int(x0), int(y0), int(x1 - x0), int(y1 - y0))


def master():
    src = f"{SRC}/sj-sheet01-master-raw.png"
    img = cutsheet.keyed(src, (255, 0, 255), "edge")
    h, w = img.shape[:2]
    rects = {}
    ys, xs = np.where(img[..., 3] > 8)
    bx = (int(xs.min()), int(ys.min()), int(xs.max() + 1 - xs.min()), int(ys.max() + 1 - ys.min()))
    save("book-cover", img[bx[1]:bx[1] + bx[3], bx[0]:bx[0] + bx[2]])
    rects["book-cover"] = bx
    rects["paper-left"] = clean_sheet(img, True, "paper-left")
    rects["paper-right"] = clean_sheet(img, False, "paper-right")

    yy, xx = np.mgrid[0:h, 0:w]
    gold = (img[..., 0] > 170) & (img[..., 1] > 110) & (img[..., 2] < 130)
    dark = img[..., :3].astype(int).sum(-1) < 160                       # the ink outline of the brass
    blue = (img[..., 2] > 140) & (img[..., 0] < 120)
    cx, cy = COMPASS
    disc = (xx - cx) ** 2 + (yy - cy) ** 2 <= 60 ** 2
    star = (np.abs(xx - cx) / 88.0 + np.abs(yy - cy) / 76.0 <= 1.0) & (gold | dark)
    compass = ndi.binary_closing(disc | star, iterations=2) & (img[..., 3] > 8)
    rects["book-compass"] = crop_masked(img, compass, "book-compass")

    band = (np.abs(xx - SPINE_X) <= 20) & (yy > 140) & (yy < 815)
    ring = band & (gold | dark | (img[..., :3].astype(int).sum(-1) < 420) & (np.abs(xx - SPINE_X) <= 3))
    ring = ndi.binary_dilation(ndi.binary_closing(ring, iterations=2), iterations=1)
    rects["book-spine"] = crop_masked(img, ring, "book-spine")

    box = (xx > 788) & (xx < 880) & (yy > 826)
    teal = (img[..., 1] > 140) & (img[..., 2] > 120) & (img[..., 0] < 140)
    mark = box & (teal | gold | dark | blue & (np.abs(xx - SPINE_X) < 36))
    mark = ndi.binary_fill_holes(ndi.binary_closing(mark, iterations=3)) & box & (img[..., 3] > 8)
    rects["book-bookmark"] = crop_masked(img, mark, "book-bookmark")
    print(json.dumps({"master_size": [w, h], "rects": rects}, indent=1))
    os.makedirs(CONTACT, exist_ok=True)
    with open(f"{CONTACT}/master-rects.json", "w") as f: json.dump({"master_size": [w, h], "rects": rects}, f, indent=1)


def glow(src, name, size):
    """Light line art painted on pure black (the zodiac ring): alpha = brightness, colour = un-premultiplied; cropped, resized to `size`."""
    a = np.asarray(Image.open(f"{SRC}/{src}").convert("RGB")).astype(np.float32) / 255.0
    alpha = np.clip((a.max(-1) - 0.04) / 0.96, 0, 1)
    rgb = np.clip(a / np.maximum(alpha[..., None], 1e-3), 0, 1)
    out = np.dstack([rgb, alpha])
    ys, xs = np.where(alpha > 0.03)
    out = out[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    im = Image.fromarray((out * 255).astype(np.uint8), "RGBA")
    s = size / max(im.size)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    os.makedirs(OUT, exist_ok=True)
    im.save(f"{OUT}/{name}.png")
    print(f"  {name}: {im.width}x{im.height}")


PEAK = 0.55


def shade(src, name, size, peak=PEAK):
    """A soft shadow painted dark on pure white: alpha = darkness, colour = the darkest tone of the painting."""
    a = np.asarray(Image.open(f"{SRC}/{src}").convert("RGB")).astype(np.float32) / 255.0
    dark = 1.0 - a.min(-1)
    alpha = np.clip((dark - 0.02) / 0.98, 0, 1)
    alpha = alpha * (peak / max(alpha.max(), 1e-3))                 # ChatGPT paints it lighter than asked: peak 55 % (the edge then reads ~45 %) (spec 4.6 / review R2 F01)
    ys, xs = np.where(alpha > 0.02)
    tone = np.array([0x39, 0x27, 0x2E]) / 255.0                         # #39272E, the spec's plum-brown shadow
    out = np.dstack([np.broadcast_to(tone, a.shape), alpha])[ys.min():ys.max() + 1, xs.min():xs.max() + 1]
    im = Image.fromarray((out * 255).astype(np.uint8), "RGBA")
    s = size / max(im.size)
    im = im.resize((round(im.width * s), round(im.height * s)), Image.LANCZOS)
    im.save(f"{OUT}/{name}.png")
    print(f"  {name}: {im.width}x{im.height}")


def sheet(cfg_path):
    cfg = json.load(open(cfg_path))
    cfg.setdefault("out", OUT.replace(ROOT + "/", "") + "/")
    cfg.setdefault("borders_file", BORDERS.replace(ROOT + "/", ""))
    cfg.setdefault("contact_dir", CONTACT.replace(ROOT + "/", ""))
    cutsheet.write(cfg, os.path.splitext(os.path.basename(cfg_path))[0])


if __name__ == "__main__":
    if sys.argv[1] == "master": master()
    elif sys.argv[1] == "sheet": sheet(sys.argv[2])
    elif sys.argv[1] == "glow": glow(sys.argv[2], sys.argv[3], int(sys.argv[4]))    # glow <src.png> <piece> <max px>
    elif sys.argv[1] == "shade": shade(sys.argv[2], sys.argv[3], int(sys.argv[4]), float(sys.argv[5]) if len(sys.argv) > 5 else PEAK)  # shade <src> <piece> <px> [peak]; turn-shadow uses 0.72, ground-shadow 0.55
