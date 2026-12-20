"""Shared F8 paint corrections. Inputs are floating-point BGR, one cell at a time."""
import numpy as np


def soften_ink(c, luminance):
    weight = np.clip((151 - luminance) / 90, 0, 1)
    c += (np.array([81, 101, 143]) - c) * (.42 * weight[..., None] ** 1.5)


def sand_bounce(c, alpha):
    rows = np.flatnonzero((alpha > .25).any(axis=1))
    if not rows.size:
        return
    height = max(1, rows[-1] - rows[0])
    t = np.clip(1 - (rows[-1] - np.arange(len(alpha))) / (.42 * height), 0, 1)
    c += (np.array([137, 199, 255]) - c) * (.165 * (t*t*(3-2*t))[:, None, None])


def painted_tone(c):
    # Shared shadow and highlight curve for Warrior and the beach creatures.
    y = c @ np.array([.114, .587, .299], np.float32)
    tone = np.interp(y, [0, 42, 93, 132, 165, 201, 238, 255],
                        [5, 33, 80, 128, 171, 212, 240, 251])
    c += (tone-y)[..., None]
    c += .055 * (c-tone[..., None])
