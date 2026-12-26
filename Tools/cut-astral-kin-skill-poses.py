"""Key and cut a ChatGPT skill pose sheet pair (Astral Kin hero, e.g. BM01 Arcane Cleave V2.0 of the Battlemage cat) for the game.

Usage:
  python Tools/cut-astral-kin-skill-poses.py <skill-id> <sheetA.png> <sheetB.png> <out-prefix> <json-out> <frame-end-ms,...> <standPx> [preview.png]

  BM01 (22/12/2026): ... wizard.arcane-cleave bm01-pose-a-v2-chatgpt.png bm01-pose-b-v2-chatgpt.png
      Assets/Resources/Sprites/astral-kin/skill-poses/battlemage-cat-bm01 Assets/Resources/Data/astral-kin/skill-poses/battlemage-cat-bm01-arcane-cleave.json
      65,125,170,215,255,345,465,660 316

  skill-id      e.g. wizard.arcane-cleave (SkillDef.Id, the key AstralKinSkillPoses plays)
  sheetA/B      raw ChatGPT sheets on #00FF00: 4 columns (F1-F4 / F5-F8) x 3 rows (down, right, up); left = right mirrored in game
  out-prefix    Resources path prefix of the keyed sheets, e.g. Assets/Resources/Sprites/astral-kin/skill-poses/battlemage-cat-bm01
                (writes <prefix>-a.png / -b.png; copies a .meta template with a fresh guid the first time)
  json-out      e.g. Assets/Resources/Data/astral-kin/skill-poses/battlemage-cat-bm01-arcane-cleave.json

- Keying / per-figure boxes = Tools/astral-cat-battlemage-sheet-cut.py (8-connected components, fragments to the NEAREST figure,
  box = union + 4 px, foot = centroid of the lowest 22 % of the main figure, sole = its lowest row).
- StaffTip = centre of the staff crystal: the largest blob of bright saturated violet pixels (lighter than the hair) in the figure.
- standPx = idle height (ear tip -> sole) at the pose sheet's pixel scale. BM01: ChatGPT's first 1448 px images matched the actions
  sheet 1:1 (idle 267 px, checked on a strip), its normalised 2048 px files are 1.183x those (median over F1-F7 of both sheets) -> 316.
- F8 = the idle of battlemage-cat-actions.png itself, copied into <prefix>-idle.png (sheet index 2, standPx 267): ChatGPT pasted that idle
  into F8 4 % too big. Re-run after the actions sheet is redrawn so F8 matches the new idle.
- Preview: every frame on sand, foot (red) and tip (cyan) marked, idle of the actions sheet in column 0, to LOOK at.
"""
import importlib.util
import json
import os
import shutil
import sys
import uuid

import numpy as np
from PIL import Image, ImageDraw
from scipy import ndimage

HERE = os.path.dirname(os.path.abspath(__file__))
_spec = importlib.util.spec_from_file_location("catcut", os.path.join(HERE, "astral-cat-battlemage-sheet-cut.py"))
catcut = importlib.util.module_from_spec(_spec)
_spec.loader.exec_module(catcut)

STAND_PX = 282.0  # idle height of battlemage-cat-actions.png (rabbit-style R6 22/12; Mechanic-style V3 275; old soft sheet 267)
ACTIONS = os.path.join(HERE, "..", "Assets", "Resources", "Sprites", "astral-kin", "battlemage-cat-actions.png")
META_TEMPLATE =os.path.join(HERE, "..", "Assets", "Resources", "Sprites", "astral-kin", "battlemage-cat-attack.png.meta")


def crystal_tip(rgba, mask):
    """Centre of the staff crystal inside `mask`: bright, saturated violet (B high, G low, lighter than the hair)."""
    rgb = rgba[..., :3].astype(np.float32)
    r, g, b = rgb[..., 0], rgb[..., 1], rgb[..., 2]
    bright = (b > 200) & (r > 130) & (g < 0.62 * b) & (b - g > 110) & (rgba[..., 3] > 200) & mask
    lab, n = ndimage.label(bright, structure=np.ones((3, 3)))
    if n == 0:
        return None
    sizes = ndimage.sum(bright, lab, range(1, n + 1))
    k = int(np.argmax(sizes)) + 1
    ys, xs = np.nonzero(lab == k)
    return [float(xs.mean()), float(ys.mean())], int(sizes[k - 1])


def write_meta(png):
    meta = png + ".meta"
    if os.path.exists(meta):
        return
    text = open(META_TEMPLATE, encoding="utf-8").read()
    old = [l for l in text.splitlines() if l.startswith("guid:")][0]
    text = text.replace(old, "guid: " + uuid.uuid4().hex)
    open(meta, "w", encoding="utf-8", newline="\n").write(text)


def main():
    skill, a, b, prefix, json_out, ends, stand = sys.argv[1:8]
    ends = [float(x) for x in ends.split(",")]
    # "<standA>" or "<standA>,<standB>" (22/12/2026 anime redraw: ChatGPT drew sheet B ~9 % smaller than sheet A)
    stands = [float(x) for x in stand.split(",")]
    stands = stands if len(stands) == 2 else stands * 2
    preview = sys.argv[8] if len(sys.argv) > 8 else None
    os.makedirs(os.path.dirname(prefix), exist_ok=True)
    os.makedirs(os.path.dirname(json_out), exist_ok=True)
    keyed, results, names = [], [], []
    for i, src in enumerate((a, b)):
        # soft key (un-mix + olive clean-up): the rabbit-style sheets have a thick maroon outline (Sổ lỗi 22/12/2026)
        rgba = catcut.key_green_soft(np.asarray(Image.open(src).convert("RGB")))
        out = prefix + ("-a.png" if i == 0 else "-b.png")
        Image.fromarray(rgba).save(out)
        write_meta(out)
        keyed.append(rgba)
        results.append(catcut.measure(rgba, 3, 4))
        names.append(out.replace("\\", "/").split("Assets/Resources/")[1][:-4])
    # F8 "back to idle" = the idle of the actions sheet itself (sheet 2): ChatGPT pasted that idle into F8 at a slightly different scale
    # (+4 %), so the game uses the real idle and the pose ends exactly on it.
    act = np.asarray(Image.open(ACTIONS).convert("RGBA"))
    ra = catcut.measure(act, 4, 4)
    # each facing's own idle stand (anime actions sheet: 375 / 358 / 375) -> per-frame "stand" on the F8 frames
    idle_stand = [float(ra[(r, 0)][2] - ra[(r, 0)][0][1] - 4) for r in range(3)]
    print("idle stand per row", idle_stand)
    # copy the 3 idle figures into this skill's own sheet (<prefix>-idle.png): the pose set must not break when the actions sheet is
    # redrawn (22/12/2026 the cat moved to the Mechanic line style); re-run this tool with the new idle after such a redraw
    idle_w = sum(ra[(r, 0)][0][2] - ra[(r, 0)][0][0] for r in range(3)) + 16
    idle_h = max(ra[(r, 0)][0][3] - ra[(r, 0)][0][1] for r in range(3)) + 8
    idle = np.zeros((idle_h, idle_w, 4), np.uint8)
    x = 4
    for r in range(3):
        box, foot, sole, m = ra[(r, 0)]
        w, h = box[2] - box[0], box[3] - box[1]
        idle[4:4 + h, x:x + w] = act[box[1]:box[3], box[0]:box[2]]
        dx, dy = x - box[0], 4 - box[1]
        mm = np.zeros(idle.shape[:2], bool)
        mm[4:4 + h, x:x + w] = m[box[1]:box[3], box[0]:box[2]]
        ra[(r, 0)] = ([box[0] + dx, box[1] + dy, box[2] + dx, box[3] + dy], foot + dx, sole + dy, mm)
        x += w + 4
    out_idle = prefix + "-idle.png"
    Image.fromarray(idle).save(out_idle)
    write_meta(out_idle)
    act = idle
    keyed.append(idle)
    names.append(out_idle.replace("\\", "/").split("Assets/Resources/")[1][:-4])
    frames = []
    for row in range(3):
        for f in range(8):
            if f == 7:
                s = 2
                box, foot, sole, m = ra[(row, 0)]
            else:
                s, col = f // 4, f % 4
                box, foot, sole, m = results[s][(row, col)]
                # Root = a FIXED ground point per cell (ChatGPT anchors CSV: the figures are drawn round the cell's root, a lunge moves a
                # foot, not the body): the cell x of the F8 idle's foot centroid (= the actions idle foot, so F7 -> F8 never jumps), its sole.
                cw = keyed[1].shape[1] / 4.0
                _, f8foot, f8sole, _ = results[1][(row, 3)]
                foot = col * cw + (f8foot - 3 * cw)
                sole = f8sole
            tip = crystal_tip(keyed[s], m)
            if tip is None:
                print("WARN no crystal row %d F%d" % (row, f + 1))
            frames.append({"sheet": s, "box": [int(v) for v in box], "foot": [float(foot), float(sole)],
                           "tip": tip[0] if tip else [float(foot), float(sole) - 180.0]})
            print("row %d F%d sheet %d box %s foot %d,%d tip %s" % (row, f + 1, s, [int(v) for v in box], foot, sole, tip))
    data = {"skill": skill, "sheets": names, "standPx": [stands[0], stands[1], idle_stand[0]], "frameEndMs": ends, "frames": frames}
    motion = os.environ.get("POSE_MOTION")  # optional JSON with motionMs / motionShift (tiles along the aim) / motionSX / motionSY
    if motion:
        mo = json.load(open(motion, encoding="utf-8"))
        for k in ("motionMs", "motionShift", "motionSX", "motionSY"):
            data[k] = mo[k]
    with open(json_out, "w", encoding="utf-8", newline="\n") as fh:
        json.dump(data, fh, indent=1)
    if preview:
        W, H = 270, 350
        out = Image.new("RGBA", (W * 9, H * 3), (225, 205, 165, 255))
        d = ImageDraw.Draw(out)
        for row in range(3):
            box, foot, sole, _ = ra[(row, 0)]
            out.alpha_composite(Image.fromarray(act[box[1]:box[3], box[0]:box[2]]), (W // 2 - (foot - box[0]), row * H + H - 25 - (sole - box[1])))
            for f in range(8):
                fr = frames[row * 8 + f]
                k = fr.get("stand", data["standPx"][fr["sheet"]]) / idle_stand[0]       # sheet px per actions px: everything previewed at the actions scale
                box = fr["box"]
                crop = Image.fromarray(keyed[fr["sheet"]][box[1]:box[3], box[0]:box[2]])
                crop = crop.resize((max(1, round(crop.width / k)), max(1, round(crop.height / k))), Image.LANCZOS)
                ox, oy = (f + 1) * W + W // 2 - (fr["foot"][0] - box[0]) / k, row * H + H - 25 - (fr["foot"][1] - box[1]) / k
                out.alpha_composite(crop, (int(max(0, ox)), int(max(0, oy))))
                fx, fy = (f + 1) * W + W // 2, row * H + H - 25
                d.line([(fx - 10, fy), (fx + 10, fy)], fill=(255, 0, 0, 255), width=2)
                tx, ty = fx + (fr["tip"][0] - fr["foot"][0]) / k, fy + (fr["tip"][1] - fr["foot"][1]) / k
                d.ellipse([tx - 6, ty - 6, tx + 6, ty + 6], outline=(0, 230, 255, 255), width=2)
                d.text(((f + 1) * W + 6, row * H + 4), "F%d %dms" % (f + 1, ends[f]), fill=(60, 40, 20, 255))
        out.save(preview)


if __name__ == "__main__":
    main()
