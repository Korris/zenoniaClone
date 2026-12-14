"""Sweet Citadel painted ground: paste ONE region of a ChatGPT edit (plaza flower motif, re-shaped farm clearing) into the approved window
painting; everything outside the region keeps the approved pixels (ChatGPT edits tend to recompose the whole window).
Usage: python Tools/sweet-citadel-region-patch.py <approved.png> <edit.png> <out.png> ellipse|rect x0 y0 x1 y1 [feather_px=10]
Coordinates in ChatGPT px (1536 x 1024); files inside Assets/ArtLibrary/sweet-citadel/ground-v2-painted/.
"""
import os, sys
import numpy as np
from PIL import Image
import cv2

D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/ArtLibrary/sweet-citadel/ground-v2-painted')
base = np.asarray(Image.open(os.path.join(D, sys.argv[1])).convert('RGB').resize((1536, 1024), Image.LANCZOS), np.float32)
edit = np.asarray(Image.open(os.path.join(D, sys.argv[2])).convert('RGB').resize((1536, 1024), Image.LANCZOS), np.float32)
shape = sys.argv[4]; x0, y0, x1, y1 = map(int, sys.argv[5:9]); fe = float(sys.argv[9]) if len(sys.argv) > 9 else 10
m = np.zeros((1024, 1536), np.float32)
if shape == 'ellipse': cv2.ellipse(m, ((x0 + x1) // 2, (y0 + y1) // 2), ((x1 - x0) // 2, (y1 - y0) // 2), 0, 0, 360, 1, -1)
else: m[y0:y1, x0:x1] = 1
m = cv2.GaussianBlur(m, (0, 0), fe)[..., None]
out = edit * m + base * (1 - m)
Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(D, sys.argv[3]))
print('patched ->', sys.argv[3])
