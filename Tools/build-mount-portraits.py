"""Mount Shop portraits (06/12/2026): ChatGPT painted each mount whole, no rider, 3/4 facing right, on a flat key colour
(chat "Thiết kế pet cưỡi"): the 4 Legendary shop mounts in a 2 x 2 grid on #00FF00, the 3 free mounts in one row on #FF00FF.

Source  Assets/ArtLibrary/ui/mount-shop/src/mount-portraits-legendary-chatgpt-N.png / mount-portraits-free-chatgpt-N.png (highest N)
Output  Assets/Resources/Sprites/mounts/<folder>/portrait.png  (+ .meta, UI texture), cropped to the mount + MARGIN, height <= MAX_H
        docs/reference/mounts/shop-ui/mount-portraits-contact.png
The card and the preview stage of MountShopWindow draw these (MountShopArt.Portrait).

  python Tools/build-mount-portraits.py
"""
import glob, importlib.util, os, re
import numpy as np
from PIL import Image
from scipy import ndimage as ndi

ROOT = os.path.dirname(os.path.dirname(os.path.abspath(__file__))).replace("\\", "/")
SRC, OUT = f"{ROOT}/Assets/ArtLibrary/ui/mount-shop/src", f"{ROOT}/Assets/Resources/Sprites/mounts"
CONTACT = f"{ROOT}/docs/reference/mounts/shop-ui/mount-portraits-contact.png"
MAX_H, MARGIN = 512, 6
SHEETS = [("legendary", (0, 255, 0), 2, 2, ["imperius-leon", "frostfang-sovereign", "stormwing-drake", "voidfang-kirin"]),
          ("free", (255, 0, 255), 1, 3, ["brambleback-boar", "galebeak-runner", "moonblossom-stag"])]
# free-chatgpt-2 (redrawn 06/12 after ChatGPT's review: "lệch thiết kế trong game") came out facing LEFT: mirror it so every card faces right
FLIP = {"free": True}

_spec = importlib.util.spec_from_file_location("cut", f"{ROOT}/Tools/cut-ui-paper-sheet.py")
cut = importlib.util.module_from_spec(_spec); _spec.loader.exec_module(cut)


def latest(kind):
    paths = glob.glob(f"{SRC}/mount-portraits-{kind}-chatgpt-*.png")
    return max(paths, key=lambda p: int(re.findall(r"-(\d+)\.png$", p)[0])) if paths else None


def biggest_blob(rgba):
    """Keeps the largest opaque island (and anything touching it after a small close), drops stray specks."""
    solid = rgba[..., 3] > 40
    lab, n = ndi.label(ndi.binary_closing(solid, iterations=4))
    if n == 0:
        return rgba
    sizes = ndi.sum(solid, lab, range(1, n + 1))
    keep = lab == (int(np.argmax(sizes)) + 1)
    out = rgba.copy()
    out[~ndi.binary_dilation(keep, iterations=3)] = 0
    return out


def cut_sheet(path, key, rows, cols, folders, flip=False):
    img = cut.keyed(path, key, "all")  # "edge" keeps the key between the legs (enclosed ground)
    h, w = img.shape[:2]
    pieces = []
    for i, folder in enumerate(folders):
        r, c = divmod(i, cols)
        cell = biggest_blob(img[r * h // rows:(r + 1) * h // rows, c * w // cols:(c + 1) * w // cols])
        ys, xs = np.nonzero(cell[..., 3] > 20)
        y0, y1, x0, x1 = max(0, ys.min() - MARGIN), ys.max() + MARGIN + 1, max(0, xs.min() - MARGIN), xs.max() + MARGIN + 1
        pic = Image.fromarray(cell[y0:y1, x0:x1])
        if flip:
            pic = pic.transpose(Image.FLIP_LEFT_RIGHT)
        if pic.height > MAX_H:
            pic = pic.resize((round(pic.width * MAX_H / pic.height), MAX_H), Image.LANCZOS)
        os.makedirs(f"{OUT}/{folder}", exist_ok=True)
        dst = f"{OUT}/{folder}/portrait.png"
        pic.save(dst)
        cut.write_ui_meta(dst)
        pieces.append((folder, pic))
        print(f"{folder:22s} {pic.width}x{pic.height}")
    return pieces


def main():
    pieces = []
    for kind, key, rows, cols, folders in SHEETS:
        p = latest(kind)
        if p is None:
            print(f"no {kind} sheet yet")
            continue
        pieces += cut_sheet(p, key, rows, cols, folders, FLIP.get(kind, False) and not p.endswith("-1.png"))
    if not pieces:
        return
    W = sum(min(320, round(p.width * 300 / p.height)) for _, p in pieces) + 20 * len(pieces) + 20
    sheet = Image.new("RGBA", (W, 340), (40, 44, 56, 255))
    x = 20
    for _, p in pieces:
        t = p.copy(); t.thumbnail((320, 300))
        sheet.alpha_composite(t, (x, 20)); x += t.width + 20
    os.makedirs(os.path.dirname(CONTACT), exist_ok=True)
    sheet.convert("RGB").save(CONTACT)
    print(CONTACT)


if __name__ == "__main__":
    main()
