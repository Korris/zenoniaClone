using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Warrior lock-target basic attack picture, RO3 Soft Fantasy V1 (2026-11-21; replaces the painted crescent WarriorLockSlashFx /
    /// fx/attack/lock-slash.png): one curved Mesh Trail (ArcRibbonFx, Blade palette) sweeping round the chest through the contact point on the
    /// locked monster, in the sword's swing direction, + a 4-point hit spark and 3 sparks where the blade meets the body. Plays at the combo Hit event
    /// (the blow, ComboConfigs.WarriorHits: windup 120 ms), so it is timed on the swing by construction: sweep 90 ms = 120-210 ms, the 8-frame
    /// attack art's f2 (blade over the top) -> f3 (at the target) -> start of f4 (low across), tail gone 150 ms later (rule 9). Ribbon 0.2 H wide over a soft underlay (WarriorLightSkills.Slash); smaller than every skill (basic attack). Up-screen slashes draw behind the
    /// hero like his sword. Crowd LOD from ClericLightFx (another player's: ribbon dimmer / thinner, no sparks).
    /// 4-hit cleave combo (2026-12-07, ComboHit.Cleave): the ribbon spans the step's real fan (100 / 120 / 100 / 160 degrees), hit 2 sweeps back the
    /// other way, and a faint RoSoftSector fan lies on the ground with its rim on the real cleave radius, so the player reads what got hit. It opens
    /// at the blow (this Spawn runs on the combo Hit event) and lives the step's active + half its recover (from ComboConfigs, so the timing always
    /// matches the table); hit 4 a wider, brighter ribbon, a brighter fan, a 1 H star and 8 sparkles flying out to the radius. Basic attack stays under skills.
    /// </summary>
    public static class WarriorSlashLightFx
    {
        static readonly float[] StepWidth = { 1f, 1.1f, 1.25f, 1.6f }, StepSpark = { 1f, 1.1f, 1.25f, 1.5f };
        // Combo hit 4 finisher fire (08/12, user: as bold as unityorigin's big orange-red finisher crescent): mesh ribbon + particles, no sprite
        static readonly ClericLightLook.Pal Fire = new ClericLightLook.Pal("WarComboFire", 0xFF7A2E, 0xFFC060, 0xFFF4D0, 0xD8452A, new Color(0.55f, 0.2f, 0.08f));
        static readonly int[] StepSparks = { 4, 5, 6, 9 };
        const float SweepMs = 70f, TailMs = 150f, Span = 62f, Squash = 0.62f, Width = 5.6f, ChestY = 10f; // grand pass 21/11: 0.28 H body (basic attack stays under every skill)

        /// <summary>`angleDeg` = toward the contact point (0 right, 90 up); `dist` = chest to it (0 = no target).</summary>
        public static void Spawn(HeroController owner, Vector2 feet, float angleDeg, float dist, float figureScale, ComboHit swing = null, int step = 1, bool finisher = false)
        {
            if (!WarriorLightLook.Ready) return;
            float k = Mathf.Max(0.5f, figureScale);
            ClericLightLook.Pal p = WarriorLightLook.Blade;
            CleaveDef cleave = swing != null ? swing.Cleave : null;
            float life = cleave != null ? Mathf.Max(SweepMs + TailMs, swing.ActiveMs + swing.RecoverMs * 0.5f) : SweepMs + TailMs;
            var fx = ClericLightFx.Create("WarSlash", feet, null, life + 60f, ClericLightFx.DimFor(owner, null));
            Vector2 chest = new Vector2(0f, ChestY * k);
            float span = cleave != null ? cleave.ArcDeg * 0.5f : Span;
            float mid = WarriorLightLook.ParamDeg(angleDeg, Squash), a0 = mid + span, a1 = mid - span;
            float reach = (dist > 0f ? Mathf.Clamp(dist + 3f, 11f, 28f) : 16f) * k;      // the arc's middle lands just past the contact point
            float norm = new Vector2(Mathf.Cos(mid * Mathf.Deg2Rad), Squash * Mathf.Sin(mid * Mathf.Deg2Rad)).magnitude;
            float rx = Mathf.Min(reach / Mathf.Max(0.3f, norm), 34f * k);
            // Sweep the way the painted sword swings (8-dir heavy slash art 22/11, Tools/ro_fantasy_attack8_grips.py SWORD): facing right / down-right /
            // up-right the blade goes clockwise on screen (over the top, down to the target); facing down, up and every left dir it goes counter-clockwise
            // (down: left shoulder -> toward the camera -> low right; up: high right -> over -> low left).
            if (Mathf.Cos(angleDeg * Mathf.Deg2Rad) <= 0.3f) { float s = a0; a0 = a1; a1 = s; }
            if (cleave != null && step == 2) { float s = a0; a0 = a1; a1 = s; } // combo hit 2: the backhand, the other way round
            bool up = Mathf.Sin(angleDeg * Mathf.Deg2Rad) > 0.35f;
            ArcRibbonFx.PathFn path = ArcRibbonFx.Arc(chest, rx, Squash, a0, a1);
            // Per-hit weight (combo feel pass 08/12, unityorigin's combo grew its trail + sparks every step): ribbon width / spark size / spark count
            // climb hit 1 -> 4, the finisher clearly the biggest. Timing unchanged (sweep from the Hit event, life from ComboConfigs).
            int tier = cleave != null ? Mathf.Clamp(step, 1, 4) - 1 : 0;
            float wMul = cleave != null ? StepWidth[tier] : 1f, sMul = cleave != null ? StepSpark[tier] : 1f;
            WarriorLightSkills.Slash(fx, path, 0f, finisher ? SweepMs + 20f : SweepMs, TailMs, Width * k * wMul, p, 0.95f, up ? RibbonSort.Behind : RibbonSort.Over, 0, owner);
            if (cleave != null)
            {
                // The ground fan on the real cleave area (radius in world units, from the hero; the rim is where the hits stop)
                float outMs = swing.RecoverMs * 0.5f;
                WarriorGrandFx.Sector(fx, 0f, finisher ? 70f : 55f, life, outMs, Vector2.zero, angleDeg, cleave.ArcDeg, cleave.Radius, p,
                    finisher ? 0.24f : 0.15f, finisher ? 0.75f : 0.55f, step == 2, 0.12f, 1);
                if (finisher)
                {
                    // big hot crescent around the gold one: wider, reaching the cleave rim, slightly longer tail
                    float fr = Mathf.Min(cleave.Radius * 0.8f / Mathf.Max(0.3f, norm), 36f * k);
                    ArcRibbonFx.PathFn fire = ArcRibbonFx.Arc(chest, fr, Squash, a0 + 10f * Mathf.Sign(a0 - a1), a1 - 10f * Mathf.Sign(a0 - a1));
                    WarriorLightSkills.Slash(fx, fire, 0f, SweepMs + 30f, TailMs + 90f, Width * k * 2.6f, Fire, 1f, up ? RibbonSort.Behind : RibbonSort.Over, 0, owner);
                    WarriorLightSkills.Slash(fx, fire, 0f, SweepMs + 30f, TailMs + 60f, Width * k * 1.6f, Fire, 1f, up ? RibbonSort.Behind : RibbonSort.Over, 1, owner); // 2nd pass: translucent layers stack so the crescent reads saturated on snow (first look 08/12 was pale)
                    Vector2 dir = WarriorLightSkills.Dir(angleDeg);
                    WarriorGrandFx.Impact(fx, 25f, chest + dir * cleave.Radius * 0.7f, WarriorLightLook.H * 1.4f, Fire, 16);
                    WarriorGrandFx.Impact(fx, 20f, chest + dir * cleave.Radius * 0.6f, WarriorLightLook.H * 1.25f, p, 10);
                    WarriorGrandFx.Shock(fx, 15f, 220f, Vector2.zero, cleave.Radius * 0.3f, cleave.Radius, p, 0.55f); // ground ring out to the cleave rim
                    float spread = cleave.Radius / 0.3f; // sparkles reach the rim in their 0.3 s life
                    fx.At(30f, f => { if (f.Own) f.Ring(true, f.Anchor, 8, spread, 1.4f, 2.4f, p.Light, 0.3f); });
                }
            }
            Vector3 hp = path(0.5f); // 2.5D / 3D maps: ground point (x, y) + height (z) of the arc's middle
            Vector2 hit = new Vector2(hp.x, hp.y + hp.z);
            fx.Upright(WarriorLightLook.Spark(p), ClericLightFx.Band.Over, false, 35f, 180f, 6f * k * sMul, 13f * k * sMul, 6f * k * sMul, 13f * k * sMul, 0.95f, hit, 2).Floor(hp.z);
            int ring = cleave != null ? StepSparks[tier] : 3;
            fx.At(40f, f => { if (f.Own) f.Ring(true, f.Anchor + hit, ring, 30f + 6f * tier, 1.4f, 2.2f, p.Light, 0.22f); });
            if (cleave != null && tier == 2) WarriorGrandFx.Impact(fx, 30f, hit, WarriorLightLook.H * 0.6f, p, 4); // hit 3: a smaller star, builds to the finisher
        }
    }
}
