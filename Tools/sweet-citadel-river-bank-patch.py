"""Sweet Citadel painted ground: take ONLY the river band (natural cookie-stone banks, P0-03 / P0-04) from a ChatGPT river-bank edit of a
column-1 window and paste it into the approved window painting, so the rest of the window (roads, checker, clearings) keeps its approved
layout (the r1c1 edit re-composed the window and dropped the top road).
Band = ChatGPT px x 540-1000 (river 'w' tiles x 42-49 = px 597-939 in every column-1 window), 14 px feather.
Usage: python Tools/sweet-citadel-river-bank-patch.py <approved chunk.png> <river edit.png> <out.png> [bridge_y0 bridge_y1]   (paths inside ground-v2-painted/)
"""
import os, sys
import numpy as np
from PIL import Image
import cv2

D = os.path.join(os.path.dirname(os.path.dirname(os.path.abspath(__file__))), 'Assets/ArtLibrary/sweet-citadel/ground-v2-painted')
base = np.asarray(Image.open(os.path.join(D, sys.argv[1])).convert('RGB').resize((1536, 1024), Image.LANCZOS), np.float32)
edit = np.asarray(Image.open(os.path.join(D, sys.argv[2])).convert('RGB').resize((1536, 1024), Image.LANCZOS), np.float32)
# bank band x 562-972; across a bridge (rows given as ChatGPT px y0-y1 in argv[4:]) only the chocolate (600-938) so the road keeps
# meeting the bridge abutments
m = np.zeros((1024, 1536), np.float32); m[:, 562:972] = 1
for k in range(4, len(sys.argv), 2):
    y0, y1 = int(sys.argv[k]), int(sys.argv[k + 1]); m[y0:y1] = 0; m[y0:y1, 600:938] = 1
m = cv2.GaussianBlur(m, (0, 0), 6)[..., None]
out = edit * m + base * (1 - m)
Image.fromarray(np.clip(out + 0.5, 0, 255).astype(np.uint8)).save(os.path.join(D, sys.argv[3]))
print('patched ->', sys.argv[3])
