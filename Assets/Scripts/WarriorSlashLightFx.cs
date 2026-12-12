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
        // Combo hit 4 finisher fire (08/12, user: as bold as unityorigin's big orange-red finisher crescent): mesh ribbon + particles, no sprite
        static readonly ClericLightLook.Pal Fire = new ClericLightLook.Pal("WarComboFire", 0xFF7A2E, 0xFFC060, 0xFFF4D0, 0xD8452A, new Color(0.55f, 0.2f, 0.08f));
        static readonly ClericLightLook.Pal FireRim = new ClericLightLook.Pal("WarComboFireRim", 0xC8321E, 0xF0642A, 0xFF9A40, 0x8A1E12, new Color(0.3f, 0.06f, 0.02f));
        static readonly ClericLightLook.Pal FireCore = new ClericLightLook.Pal("WarComboFireCore", 0xFFD070, 0xFFF0B0, 0xFFFFF0, 0xFF9A40, new Color(0.9f, 0.6f, 0.25f));
        static readonly float[] FireWidth = { 2.2f, 2.5f, 2.9f, 3.6f }, FireReach = { 0.65f, 0.72f, 0.8f, 0.9f };
        static readonly int[] StepSparks = { 4, 5, 6, 9 };
        const float SweepMs = 70f, TailMs = 150f, Span = 62f, Squash = 0.62f, Width = 5.6f, ChestY = 10f; // grand pass 21/11: 0.28 H body (basic attack stays under every skill)

        /// <summary>`angleDeg` = toward the contact point (0 right, 90 up); `dist` = chest to it (0 = no target).</summary>
        public static void Spawn(HeroController owner, Vector2 feet, float angleDeg, float dist, float figureScale, ComboHit swing = null, int step = 1, bool finisher = false)
        {
            if (!WarriorLightLook.Ready) return;
            float k = Mathf.Max(0.5f, figureScale);
            ClericLightLook.Pal p = WarriorLightLook.Blade;
            CleaveDef cleave = swing != null ? swing.Cleave : null;
            float life = cleave != null ? Mathf.Max(SweepMs + TailMs, swing.ActiveMs + swing.RecoverMs * 0.5f, 520f) : SweepMs + TailMs; // combo: room for the fire tail (hit 4 ~ 420 ms)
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
            RibbonSort rs = up ? RibbonSort.Behind : RibbonSort.Over;
            if (cleave == null)
            {
                // Plain lock slash (no combo table): the RO3 gold ribbon + sparks as before
                WarriorLightSkills.Slash(fx, path, 0f, SweepMs, TailMs, Width * k, p, 0.95f, rs, 0, owner);
                Vector3 hp = path(0.5f);
                Vector2 hit = new Vector2(hp.x, hp.y + hp.z);
                fx.Upright(WarriorLightLook.Spark(p), ClericLightFx.Band.Over, false, 35f, 180f, 6f * k, 13f * k, 6f * k, 13f * k, 0.95f, hit, 2).Floor(hp.z);
                fx.At(40f, f => { if (f.Own) f.Ring(true, f.Anchor + hit, 3, 30f, 1.4f, 2.2f, p.Light, 0.22f); });
                return;
            }
            // 4-hit combo (08/12, user: "only one red line"; like unityorigin's bold orange-red crescent EVERY hit): the pale gold ribbon / fan are
            // gone, each hit is a wide fire crescent standing in the screen plane (ArcRibbonFx.Upright: lying flat on the ground the 2.5D camera
            // squashed it into a thin line), growing hit 1 -> 4. Mesh ribbon + particles, no sprite. Timing: sweep from the Hit event, life from ComboConfigs.
            int tier = Mathf.Clamp(step, 1, 4) - 1;
            float fr = Mathf.Min(cleave.Radius * FireReach[tier] / Mathf.Max(0.3f, norm), 40f * k);
            float ext = 12f * Mathf.Sign(a0 - a1);
            ArcRibbonFx.PathFn fire = ArcRibbonFx.Arc(chest, fr, Squash, a0 + ext, a1 - ext);
            float w = Width * k * FireWidth[tier], sweep = SweepMs + 20f + 10f * tier, tail = TailMs + 60f + 20f * tier;
            FireSlash(fx, fire, sweep, tail, w, rs, owner);
            Vector3 fp = fire(0.5f);
            Vector2 fhit = new Vector2(fp.x, fp.y + fp.z);
            WarriorGrandFx.Impact(fx, 25f, fhit, WarriorLightLook.H * (0.8f + 0.2f * tier), Fire, StepSparks[tier] + 2);
            fx.At(40f, f => { if (f.Own) f.Ring(true, f.Anchor + fhit, StepSparks[tier], 34f + 8f * tier, 1.6f, 2.6f, Fire.Light, 0.25f); });
            if (finisher)
            {
                Vector2 dir = WarriorLightSkills.Dir(angleDeg);
                WarriorGrandFx.Impact(fx, 30f, chest + dir * cleave.Radius * 0.7f, WarriorLightLook.H * 1.5f, Fire, 16);
                WarriorGrandFx.Shock(fx, 15f, 240f, Vector2.zero, cleave.Radius * 0.3f, cleave.Radius, Fire, 0.7f); // ground ring out to the cleave rim
                float spread = cleave.Radius / 0.3f;
                fx.At(30f, f => { if (f.Own) f.Ring(true, f.Anchor, 10, spread, 1.6f, 2.8f, Fire.Light, 0.3f); });
            }
        }

        /// <summary>Opaque-ish fire ribbon in 3 layers (dark-red rim veil, solid orange body, hot core edge), upright in the screen plane.</summary>
        static void FireSlash(ClericLightFx fx, ArcRibbonFx.PathFn path, float sweepMs, float tailMs, float width, RibbonSort sort, HeroController owner)
        {
            Up(ArcRibbonFx.Add(fx, path, 0f, sweepMs, tailMs * 1.1f, width * 1.35f, FireRim, 0.9f, sort, -1, owner, 6f,
                WarriorLightLook.TrailLayer("WarComboFire|rim", ClericLightLook.A(FireRim.Main, 0.8f), new Color(0.35f, 0.08f, 0.02f), 0f)));
            Up(ArcRibbonFx.Add(fx, path, 0f, sweepMs, tailMs, width, Fire, 1f, sort, 0, owner, 6f,
                WarriorLightLook.TrailLayer("WarComboFire|body", ClericLightLook.A(Fire.Main, 0.92f), new Color(0.6f, 0.25f, 0.06f), 0.3f)));
            Up(ArcRibbonFx.Add(fx, path, 0f, sweepMs, tailMs * 0.8f, width * 0.35f, FireCore, 1f, sort, 1, owner, 6f,
                WarriorLightLook.TrailLayer("WarComboFire|core", ClericLightLook.A(FireCore.Main, 0.95f), new Color(0.9f, 0.6f, 0.25f), 0.9f)));
        }

        static void Up(ArcRibbonFx r) { if (r != null) r.Upright(); }
    }
}
