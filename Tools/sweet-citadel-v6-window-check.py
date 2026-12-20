"""Layout check for a Sweet Citadel V6 STYLE window (16/12/2026): the repaint must keep every edge of the request.

python Tools/sweet-citadel-v6-window-check.py REQUEST.png RESULT.png [OUT.jpg]
Prints the ECC shift and the share of the request's material edges with a result edge within 4 px (only a rough hint: the
softer repaint has fewer edges). OUT.jpg = the result with the REQUEST's edges drawn in red on top: every red line must sit on
the matching border of the result (road, field, plaza, ring edges) -> look at it."""
import sys
import cv2
import numpy as np
from PIL import Image

req = cv2.cvtColor(np.asarray(Image.open(sys.argv[1]).convert('RGB')), cv2.COLOR_RGB2GRAY)
res = cv2.cvtColor(np.asarray(Image.open(sys.argv[2]).convert('RGB').resize((req.shape[1], req.shape[0]))), cv2.COLOR_RGB2GRAY)
warp = np.eye(2, 3, dtype=np.float32)
try:
    _, warp = cv2.findTransformECC(req.astype(np.float32), res.astype(np.float32), warp, cv2.MOTION_TRANSLATION,
                                   (cv2.TERM_CRITERIA_EPS | cv2.TERM_CRITERIA_COUNT, 100, 1e-5), None, 5)
    res = cv2.warpAffine(res, warp, (req.shape[1], req.shape[0]), flags=cv2.INTER_LINEAR | cv2.WARP_INVERSE_MAP, borderMode=cv2.BORDER_REFLECT)
except cv2.error:
    pass
def edges(g):
    return cv2.Canny(cv2.GaussianBlur(g, (0, 0), 8), 6, 16) > 0
eo, en = edges(req), edges(res)
near = cv2.dilate(en.astype(np.uint8), np.ones((9, 9), np.uint8)) > 0
hit = eo & near
share = hit.sum() / max(1, eo.sum())
worst = (1.0, None)
for y in range(0, req.shape[0] - 127, 128):
    for x in range(0, req.shape[1] - 127, 128):
        n = eo[y:y+128, x:x+128].sum()
        if n > 150:
            s = hit[y:y+128, x:x+128].sum() / n
            if s < worst[0]:
                worst = (s, (x, y))
print('edge keep %.2f  worst block %.2f at %s  shift %.1f,%.1f' % (share, worst[0], worst[1], warp[0, 2], warp[1, 2]))
if len(sys.argv) > 3:
    v = cv2.cvtColor(res, cv2.COLOR_GRAY2RGB) // 2 + 60
    v[eo] = (255, 0, 0)
    Image.fromarray(v).resize((1152, 768)).save(sys.argv[3], quality=85)
