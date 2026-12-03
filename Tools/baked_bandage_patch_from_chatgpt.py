"""Cheek patch from ChatGPT's bandage-free edit (30/11). The inpaint of Tools/baked_remove_bandage.py fills the plaster with skin but cannot
redraw the jaw outline the plaster covered. ChatGPT's edit ("giữ nguyên mọi thứ, chỉ xoá miếng băng keo trên má") redraws cheek + jaw, but
also nudges the rest of the picture, so ONLY the plaster area (+ a ring) is taken from it: aligned locally (+-8 px, best colour match on the
ring around the plaster, where both pictures are the original drawing), feathered over the ring. Everything else stays the original.

usage: python Tools/baked_bandage_patch_from_chatgpt.py
"""
import os

import numpy as np
from PIL import Image
from scipy import ndimage

import baked_remove_bandage as rb

SRC = rb.SRC
EDITS = {  # source -> ChatGPT edit (same size); only left4: its jaw redraw was clean, down / up-left edits shifted the face (inpaint kept)
    "grey/left4.png": "nobandage-chatgpt/nb-h0-left4.png",
    "hair1/grey/left4.png": "nobandage-chatgpt/nb-h1-left4.png",
}
RING = 6


def patch(rel):
    im = np.array(Image.open(os.path.join(SRC, rel)).convert("RGB")).astype(np.float32)
    ed = np.array(Image.open(os.path.join(SRC, EDITS[rel])).convert("RGB").resize((im.shape[1], im.shape[0]), Image.LANCZOS)).astype(np.float32)
    out = im.copy()
    report = []
    for box in rb.BOXES[rel]:
        m = ndimage.binary_dilation(rb.bandage_hull(im.astype(np.uint8), box), iterations=3)
        ring = ndimage.binary_dilation(m, iterations=RING + 4) & ~m
        best = None
        for dy in range(-8, 9):
            for dx in range(-8, 9):
                sh = np.roll(np.roll(ed, dy, 0), dx, 1)
                e = np.abs(sh[ring] - im[ring]).sum(-1).mean()
                if best is None or e < best[0]:
                    best = (e, dx, dy)
        e, dx, dy = best
        sh = np.roll(np.roll(ed, dy, 0), dx, 1)
        # colour shift: the edit's ring vs the original ring (ChatGPT re-tones slightly)
        shift = (im[ring] - sh[ring]).mean(0)
        dist = ndimage.distance_transform_edt(~m)
        w = np.clip(1.0 - dist / RING, 0, 1)[..., None]
        out = out * (1 - w) + np.clip(sh + shift, 0, 255) * w
        report.append((box, dx, dy, round(float(e), 1)))
    d = os.path.join(os.path.dirname(os.path.join(SRC, rel)), "nobandage")
    os.makedirs(d, exist_ok=True)
    Image.fromarray(out.astype(np.uint8)).save(os.path.join(d, os.path.basename(rel)))
    return report


if __name__ == "__main__":
    for rel in EDITS:
        print(rel, patch(rel))
