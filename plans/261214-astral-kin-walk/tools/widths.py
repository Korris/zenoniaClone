"""Widths (game px) at fixed heights above the sole: fur mantle (rows 20-40 below the neck row) and cape (max width between neck+60 and neck+130).
Idle-down: lion idle sprite (tail excluded by masking the tail-free side? -> use the body-only walk cells for walk; for idle mask out tail by colour is hard,
so idle cape width is read on the half without the tail: 2 x (right extent - feet centre))."""
import json, numpy as np
from PIL import Image
R = 'D:/zenoniaClone/Assets/Resources/'
data = json.load(open(R + 'Data/astral-kin/warrior-walk.json'))
SOLE, CW = 460, 420
def rows_w(a, y0, y1, cx=None, half=None):
    ws = []
    for y in range(int(y0), int(y1)):
        xs = np.where(a[y])[0]
        if len(xs) == 0: continue
        if half == 'right': ws.append(2 * (xs.max() - cx))
        else: ws.append(xs.max() - xs.min())
    return np.median(ws), max(ws)
# idle: sprite bottom = sole, centred on feet
im = np.asarray(Image.open(R + 'Sprites/astral-kin/warrior-lion.png'))[..., 3] > 128
H, W = im.shape
neck_y = H - 1 - (777 - 452) * 400 / 552  # chin row in the sprite
cx = W / 2
print('idle-down (right half x2, tail on the left)  mantle', rows_w(im, neck_y + 20, neck_y + 40, cx, 'right'), 'cape', rows_w(im, neck_y + 60, neck_y + 130, cx, 'right'))
for d in ['down', 'up', 'left', 'right']:
    b = np.asarray(Image.open(R + data['dirs'][d]['body'] + '.png'))[..., 3] > 128
    m, c = [], []
    for f, fr in enumerate(data['dirs'][d]['frames']):
        cell = b[(f // 4) * 470:(f // 4 + 1) * 470, (f % 4) * 420:(f % 4 + 1) * 420]
        ny = fr['neck'][1]
        m.append(rows_w(cell, ny + 20, ny + 40)[0]); c.append(rows_w(cell, ny + 60, ny + 130)[1])
    print('walk-%-5s mantle median %.0f  cape max %.0f' % (d, np.median(m), np.median(c)))
