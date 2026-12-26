# Battlemage Hybrid VFX V1.0 — redo BM02, BM04–BM08 (23/12/2026)

User: "làm lại các skill Astral Lance, Moon Prison, Phase Step, Rune Ward, Celestial Barrage, Eclipse Cataclysm; trước đây làm hoàn toàn bằng shader nên xấu quá, giờ làm theo hướng mới như C3: kết hợp sprite và shader".

Art director: ChatGPT pham tan. Full plan (per-skill sprite list, pivots, timelines, palette, rules):
`docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/sprites/bm-hybrid-plan-pham-tan.txt` — READ IT FIRST (your skill's section + sections II–V).
Concept boards (gameplay / look locked): `docs/reference/art-direction/Astral_Kin_All_Skills/Battlemage/BM0X_*.png`.

## Status

| Skill | Sheet (ChatGPT) | Pieces cut to | Code |
|---|---|---|---|
| BM02 Astral Lance | BM02_Astral_Lance_Hybrid_Sheet_V1-chatgpt.png | Resources/Sprites/classes/wizard/skills/astral-kin/astral-lance/hybrid/ | agent |
| BM04 Moon Prison | pending | .../moon-prison/hybrid/ | |
| BM05 Phase Step | pending | .../phase-step/hybrid/ | |
| BM06 Rune Ward | pending | .../rune-ward/hybrid/ | |
| BM07 Celestial Barrage | pending | .../celestial-barrage/hybrid/ | |
| BM08 Eclipse Cataclysm | pending | .../eclipse-cataclysm/hybrid/ | |

Sheets are cut by `python Tools/cut-green-key-vfx-sheet.py <sheet> <out_dir> name1 name2 ...` (reading order; check the printed boxes).

## The recipe (learned on BM01 Arcane Cleave A → C4, user-confirmed)

Reference implementation: `Assets/Scripts/Skills/Battlemage/BattlemageArcaneCleaveSpriteSwipe.cs` + `Assets/Resources/Shaders/ArcaneCleaveSpriteSwipe.shader`
(hybrid path), `BattlemageArcaneCleaveMeshLayer.cs` (`AttachTo`), `BattlemageArcaneCleaveMeshParticles.cs` (ParticleSystem fed by hand),
`BattlemageArcaneCleaveFx.cs` (wiring, flag).

- SHAPE = the painted sprite, RGB untouched, alpha blended (SrcAlpha OneMinusSrcAlpha / premultiplied). Never remap colours by luminance.
- MOTION = shader values / transform: reveal along the path, grow, turn, thickness, scroll a flow texture inside the coverage.
- HOLD the finished shape 120–180 ms so the player can see it, THEN dissolve with direction (along the motion first, noise second).
- LIGHT = short flash (20–30 ms, ultimate 35–40), small additive glows 0.15–0.30. Never burn the sand white (HDR body + Bloom = white blob).
- PARTICLES = painted stars / shards (from the sheet) on real ParticleSystems, sizes by the VISIBLE part of the texture
  (big star 10–14 % of hero height ≈ 38 units * 0.12, small 5–8 %, dust 1–3 %).
- Secondary layers ride on the main layer's transform (parent them) — never a second copy at another place / angle ("hai đường lệch nhau").
- Ground circles: painted as seen from above; squash y by `ClericLightFx.Squash` on the flat view (like the existing code does).
- Keep gameplay (SkillTable timings, damage, hitbox, statuses) and icons unchanged; sync to the existing hit / event callbacks.
- Keep the old picture behind a command-line flag (A/B), new = default. Pattern: `--<skill>-old` restores the old.
- Particle textures cut tight (a quad mostly empty = tiny star). Procedural mesh: guard Pow/Sqrt of negatives (NaN bounds cull the mesh).

## Engine facts

- Unity 6000.3.9f1 Built-in pipeline, orthographic 2D, BloomEffect (HDR camera). Host for a cast: `ClericLightFx` (AgeMs, Anchor, Lod, Deep)
  and `BattlemageFxTimeline` (ctx.BmFx: AgeMs, At(ms, action)). Skill dispatch: `BattlemageSkills.cs` (Cast / OnStrike / per-skill hooks).
- Sorting: `FeelConfig.FxOrder`, `GameConfig.OrderBase(y)`; 2.5D maps: `ClericLightFx.Deep`, `View25D.Tilt`, `ClericLightFx.PictureRise`.
- Shaders load with `Resources.Load<Shader>("Shaders/Name")` (put them in Assets/Resources/Shaders).
- Sounds already exist (BattlemageSfx) — keep the existing cues.

## Rules for agents

- Read `docs/sprite-rules.md` (VFX section + Sổ lỗi) and `docs/world-art-direction-rules.md` first (project CLAUDE.md).
- DO NOT run Unity / builds (the lead builds once; Unity can't run twice). Write compile-clean C# (C# 9, Unity API). No git commits.
- Own only your skill's files: `Assets/Scripts/Skills/Battlemage/Battlemage<Skill>*.cs`, new shaders named `<Skill>*.shader`.
  Shared files (BattlemageSkills.cs, BattlemageFxTimeline.cs, ArcaneCleave*): do not edit — tell the lead what hook you need.
- Report: files created / changed, the flag, the timeline you implemented, anything unsure.
