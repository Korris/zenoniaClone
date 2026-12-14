"""Soft Line Art V2.0 for the Beach 1 monster twins (14/12/2026, ChatGPT: docs/reference/art-direction/soft-cel-demo/soft-vs-hard-line-question-chatgpt.txt).
Runs after the locked "Grade Plus" colours (Tools/soft-cel-monster-anim-transfer.py). Pilot on Sandy Puffle: outer outline 10 % thinner, outer
outline contrast -10 %, eyes / mouth protected, silhouette and alpha untouched, shading untouched, no blur.

The outline is thinned from the INSIDE (its innermost part takes the body colour next to it), so the alpha edge, size and feet never move.
"""
import numpy as np
from scipy import ndimage

# per monster: thin = fraction of the outer outline width given back to the body, outer = contrast cut of what stays
LINE = {
    'sunSandyPuffle': dict(thin=.10, outer=.10),     # pilot 9.2 / 9.9 / 9.8, LOCK
    # ChatGPT rollout (by material): Coral 8-10 / 8-10 %, Jelly 6-8 / 8-10 % (already soft and bright), Hermit 5-7 / 6-8 % (hard shell, keep its punch)
    'sunCoralHopper': dict(thin=.09, outer=.09),
    'sunTideJelly': dict(thin=.07, outer=.09),
    'sunHermitBouncer': dict(thin=.06, outer=.07),
}


def _lum(rgb):
    return rgb @ np.array([.299, .587, .114])


def line_pass(rgba, p):
    """rgba float 0-1 (whole sheet; cells never touch so one pass is enough)."""
    if not p:
        return rgba
    rgb, a = rgba[..., :3], rgba[..., 3]
    solid = a > .5
    L = _lum(rgb)
    d = ndimage.distance_transform_edt(solid)                   # depth from the alpha edge
    dark = solid & (L < .35)
    lab, _ = ndimage.label(dark)
    rim_ids = np.unique(lab[dark & (d <= 2)])
    outer = np.isin(lab, rim_ids[rim_ids > 0]) & (d <= 9)        # the outline ring (not eyes / mouth deeper inside)
    # eyes / mouth: compact dark blobs away from the rim stay as they are
    blobs = ndimage.binary_opening(dark & (d > 6), iterations=2)
    outer &= ~ndimage.binary_dilation(blobs, iterations=2)
    # local outline width = deepest outline pixel nearby, smoothed so the new inner edge does not wobble
    width = ndimage.grey_dilation(np.where(outer, d, 0), size=7)
    width = ndimage.gaussian_filter(width, 2)
    body = solid & ~dark & (d > 1)
    _, (iy, ix) = ndimage.distance_transform_edt(~body, return_indices=True)
    near = rgb[iy, ix]                                            # body colour right inside the line
    # thinning from the inside, sub-pixel: pixels deeper than (1 - thin) * width turn into body colour
    keep_w = width * (1 - p['thin'])
    t = np.clip(d - keep_w + .5, 0, 1) * outer
    out = rgb + (near - rgb) * t[..., None]
    # outer contrast: what stays of the line moves `outer` towards the body colour beside it
    stay = outer & (t < 1)
    out = np.where(stay[..., None], out + (near - out) * p['outer'], out)
    res = rgba.copy()
    res[..., :3] = np.clip(out, 0, 1)
    return res
