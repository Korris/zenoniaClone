using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Pictures of a weapon monster's basic attack (MonsterSwingStyle, 05/12/2026), reusing the hero light-FX kit (DRY): host ClericLightFx, trail
    /// ArcRibbonFx through WarriorGrandFx.Slash (veil + body + bright edge), WarriorGrandFx.Charge for the wind-up glint, WarriorGrandFx.Impact / Shock for the
    /// hit, smoke-puff quads (Dissolve) for the stone dust. No sprite frames (sprite-rules VFX, 20/11). Paths are offsets from the monster's feet: x, y on the
    /// ground, z = height (ArcRibbonFx.P), so they stand up right on the 2.5D maps and on the flat view alike.
    /// </summary>
    public static class MonsterSwingFx
    {
        const float Sq = 0.62f; // flat view: ground y squash (as the Warrior slashes)

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }

        /// <summary>Ground direction of a monster facing (0 down, 1 up, 2 left, 3 right).</summary>
        public static Vector2 Forward(int facing)
        {
            switch (facing) { case 0: return new Vector2(0f, -1f); case 1: return new Vector2(0f, 1f); case 2: return new Vector2(-1f, 0f); default: return new Vector2(1f, 0f); }
        }

        /// <summary>Which way the swing plane leans: toward screen right for a monster facing the camera / away, toward the camera for a side facing.</summary>
        static Vector2 LeanSide(int facing) { return facing <= 1 ? new Vector2(1f, 0f) : new Vector2(0f, -1f); }

        /// <summary>The trail path (u 0..1) of style `s` for a body `h` units tall; `side` shifts it sideways (claw rakes).</summary>
        public static ArcRibbonFx.PathFn Path(MonsterSwingStyle s, int facing, float h, float side = 0f)
        {
            Vector2 f = Forward(facing), across = new Vector2(-f.y, f.x) * side + f * (s.ForwardH * h);
            float r = s.ReachH * h, c = s.CentreH * h;
            if (s.Kind == MonsterSwingKind.Thrust)
                return ArcRibbonFx.Line3(ArcRibbonFx.P(f * (0.18f * r) + across, Sq, c), ArcRibbonFx.P(f * r + across, Sq, c * 0.88f));
            Vector2 dir = PlaneDir(s, facing);
            float a0 = s.FromDeg, a1 = s.ToDeg, rx = r * s.StretchX;
            // Facing the camera / away the chop plane is seen edge-on: bow the middle of the arc sideways (0.18 r; 0.3 drifted the end off the blade, review r2) so it reads as a curve, not a vertical bolt (ChatGPT review 05/12).
            Vector2 bow = facing <= 1 ? LeanSide(facing) * (0.18f * rx) : Vector2.zero;
            return u => OnArc(dir, across + bow * Mathf.Sin(u * Mathf.PI), rx, r, c, Mathf.Lerp(a0, a1, u));
        }

        /// <summary>Horizontal direction of the chop plane: the facing, leaned by LeanDeg (a quarter as much facing the camera / away, where the lean shows as a sideways drift).</summary>
        static Vector2 PlaneDir(MonsterSwingStyle s, int facing)
        {
            float lean = s.LeanDeg * (facing <= 1 ? 0.25f : 1f) * Mathf.Deg2Rad;
            return (Forward(facing) * Mathf.Cos(lean) + LeanSide(facing) * Mathf.Sin(lean)).normalized;
        }

        /// <summary>Point of a chop arc at `deg` (90 up, 0 forward): horizontal radius rx along `dir`, vertical radius r round the centre height c.</summary>
        static Vector3 OnArc(Vector2 dir, Vector2 across, float rx, float r, float c, float deg)
        {
            float a = deg * Mathf.Deg2Rad;
            return ArcRibbonFx.P(dir * (Mathf.Cos(a) * rx) + across, Sq, Mathf.Max(0.6f, c + Mathf.Sin(a) * r));
        }

        /// <summary>Where the wind-up glint sits: the raised blade of the wind-up pose (GlintBackH / GlintUpH), the drawn-back spear tip for a thrust.</summary>
        static Vector3 GlintPoint(MonsterSwingStyle s, int facing, float h)
        {
            if (s.Kind == MonsterSwingKind.Thrust) return Path(s, facing, h)(0f);
            return ArcRibbonFx.P(Forward(facing) * ((s.ForwardH - s.GlintBackH) * h), Sq, s.GlintUpH * h);
        }

        /// <summary>Ground offset (unsquashed) under the end of the swing: the blade's last point dropped to the ground.</summary>
        static Vector2 GroundEnd(MonsterSwingStyle s, int facing, float h)
        {
            Vector2 f = Forward(facing);
            float r = s.ReachH * h;
            if (s.Kind == MonsterSwingKind.Thrust) return f * r;
            return f * (s.ForwardH * h) + PlaneDir(s, facing) * (Mathf.Cos(s.ToDeg * Mathf.Deg2Rad) * r * s.StretchX);
        }

        /// <summary>Picture offset of a path point (ground + height), the form Upright layers take before Floor().</summary>
        static Vector2 Flat(Vector3 p) { return new Vector2(p.x, p.y + p.z); }

        /// <summary>Wind-up glint (if the style has one), the trail, and with `withImpact` the impact scheduled where the sweep ends (= the strike, same GameClock
        /// as the monster's windup timer, so it shows ON the damage frame). `sweepAt` = ms from now when the sweep starts (negative: an online proxy that only
        /// learnt of the swing late, the head already that far along). Returns the host so a cancelled windup can drop it (impact included).</summary>
        public static ClericLightFx Swing(Vector2 feet, int facing, float h, MonsterSwingStyle s, float sweepAt, bool withImpact)
        {
            if (!Ready || s == null) return null;
            float sweep = s.Timeline.SweepMs;
            var fx = ClericLightFx.Create("MonSwing", feet, null, Mathf.Max(0f, sweepAt + sweep) + (withImpact ? ImpactLifeMs : s.TailMs + 120f), 1f);
            bool deep = ClericLightFx.Deep;
            RibbonSort sort = deep ? RibbonSort.Split : facing == 1 ? RibbonSort.Behind : RibbonSort.Over; // 2.5D: the far half of the swing goes behind the body
            ArcRibbonFx.PathFn path = Path(s, facing, h);
            if (s.GlintMs > 0f && sweepAt > 40f)
                WarriorGrandFx.Charge(fx, Mathf.Max(0f, sweepAt - s.GlintMs), sweepAt, Flat(GlintPoint(s, facing, h)), s.GlintH * h, s.Pal);
            if (s.Kind == MonsterSwingKind.Claw)
            {
                for (int i = -1; i <= 1; i++)
                    WarriorGrandFx.Slash(fx, Path(s, facing, h, i * 0.09f * h), sweepAt + (i + 1) * 10f, sweep, s.TailMs, s.WidthH * h, s.Pal, s.Alpha, sort, i + 1);
            }
            else WarriorGrandFx.Slash(fx, path, sweepAt, sweep, s.TailMs, s.WidthH * h, s.Pal, s.Alpha, sort);
            if (withImpact) Impact(fx, Mathf.Max(0f, sweepAt + sweep), facing, h, s);
            return fx;
        }

        const float ImpactLifeMs = 720f;

        /// <summary>The blow lands now, on its own host (no windup host to carry it: FX were not ready, or an online proxy joined late).</summary>
        public static void Impact(Vector2 feet, int facing, float h, MonsterSwingStyle s)
        {
            if (!Ready || s == null) return;
            Impact(ClericLightFx.Create("MonImpact", feet, null, ImpactLifeMs, 1f), 0f, facing, h, s);
        }

        /// <summary>The blow lands at `t` on host `fx` (the damage frame): star + sparks where the blade ends, a ground glow and thin shock, stone dust and grey motes.</summary>
        static void Impact(ClericLightFx fx, float t, int facing, float h, MonsterSwingStyle s)
        {
            Vector3 tip = Path(s, facing, h)(1f), g3 = ArcRibbonFx.P(GroundEnd(s, facing, h), Sq, 0f);
            WarriorGrandFx.Impact(fx, t, Flat(tip), s.ImpactH * h, s.Pal, s.Sparks, ClericLightFx.Band.Over, tip.z);
            Vector2 g = new Vector2(g3.x, g3.y); // the ground under the blade's end (shock ring, dust)
            if (s.ShockH > 0f) WarriorGrandFx.Shock(fx, t, 180f, g, 1f, s.ShockH * h, s.Pal, 0.35f); // faint: a weapon blow, not a spell ring (ChatGPT review)
            fx.Ground(WarriorLightLook.Flash(s.Pal), t, t + 140f, s.ImpactH * h * 0.5f, s.ImpactH * h * 1.1f, 0.55f, 0.5f, 0f, 3, g).Env(0f, 90f); // ground glow under the blade
            Material puff = SkillLightMaterials.Smoke(MechanicLightLook.Puff, MonsterSwingStyle.DustPal, 0.85f);
            Vector2 side = new Vector2(-Forward(facing).y, Forward(facing).x);
            for (int i = 0; i < s.Dust; i++)
            {
                float size = h * Random.Range(0.34f, 0.46f), lift = size * 0.3f;
                Vector2 off = g + side * ((i - (s.Dust - 1) * 0.5f) * 0.16f * h) + Random.insideUnitCircle * 1.5f;
                fx.Upright(puff, ClericLightFx.Band.Over, false, t + i * 18f, t + 440f + i * 40f, size * 0.45f, size * 1.15f, size * 0.38f, size * 0.95f, 0.8f, off + new Vector2(0f, lift), 2)
                  .Floor(lift).Rise(h * 0.1f).Dissolve();
            }
            Color mote = MonsterSwingStyle.DustPal.Light;
            fx.At(t, f => f.Puff(false, f.Anchor + g, 6, 0.14f * h, 16f, 1.4f, 2.4f, new Color(mote.r, mote.g, mote.b, 0.6f), 0.5f));
            if (s.Chips > 0) fx.At(t, f => MechanicLightBursts.Sparks(f, f.Anchor + g, s.Chips, 75f, 90f, 150f, MechanicLightLook.Debris, 0.26f, 2.2f)); // stone chips thrown up
        }
    }
}
