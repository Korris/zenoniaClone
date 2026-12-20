# Warrior Lion sword attack sheets

These are full-figure attack sheets for the blue-maned Warrior Lion in
`Assets/Resources/Sprites/astral-kin/warrior-lion.png`. The four directions are
loaded by the dev `--astral-hero warrior-lion` renderer during basic attacks.

## Final sheets

- `warrior-lion-swordattack-left-3x2-v3.png`
- `warrior-lion-swordattack-right-3x2-v3.png`
- `warrior-lion-swordattack-down-3x2-v1.png`
- `warrior-lion-swordattack-up-3x2-v1.png`
- `warrior-lion-swordattack-anchors-v3.json`

Each sheet is RGBA 1536x1024, with six 512x512 cells in row-major order. The
four directions were visually checked one frame at a time for facing, sword
hand, frame bounds, and feet baseline. The up/down sheets' empty corners and
gaps were also checked for alpha zero. The Lion's sword is drawn into each
full-figure frame, so hide the separate runtime sword renderer during these
frames to avoid a duplicate. The anchor JSON records approximate grip/hand and
blade-tip positions for later separation or alignment work.

The up/down sheets are aligned to sole row y=460 in each cell. The down sheet
received a small uniform scale adjustment (about 3%) to match that baseline
without clipping the raised sword. The approved left/right sheets are unchanged.
Runtime slices each 3x2 sheet into six sprites, selects the sheet from the
hero's 4-way facing, and maps attack progress across the six poses. While an
attack pose is shown, the layered walk figure and separate runtime sword are
hidden so the painted sword is not drawn twice. The normal layered walk and
combat hit logic continue unchanged.

Frame order: guard, draw-back, wind-up, diagonal slash, follow-through, recover.
The slash artwork contains no trail, impact, particles, or other VFX. Follow
the current particle / mesh-trail / shader conventions for those effects.

## Sword and integration limits

The source weapon was inspected at
`Assets/Resources/Sprites/astral-kin/weapons/warrior-sword.png` (75x192 px;
runtime grip pivot `[37.5, 148.58]`). The generated sword follows its blue
crystal, gold guard, star, and approximate runtime scale, but is a painted
interpretation, not a pixel-exact composite of that texture. The sheets are
therefore usable as full-figure pose art and the anchors are visual guides, not
production-precision runtime pivots. Replace the painted sword with the exact
texture and recheck hand occlusion before implementing a separate sword layer.

The frame art is full figure, including mane, tail, cape, and sword. The runtime
integration is limited to the dev `--astral-hero warrior-lion` path; the normal
layered HeroRenderer does not use these sheets. No gameplay hit timing or VFX
was changed for this deliverable.

## Superseded drafts

`warrior-lion-attack-*-4x2-v1.png` are the previously reviewed unarmed punch
poses and do not represent sword attacks. The `*-body-v2-*` files are
intermediate weaponless pose experiments; do not use them as final attack art.
