using UnityEngine;

namespace ZenoniaProto
{
    // Local human combo only. The animal skin uses its original steel trail below.
    internal static class HumanGreatswordFx
    {
        static readonly ClericLightLook.Pal Crimson = new ClericLightLook.Pal(
            "HumanCrimson", 0xBC001D, 0xFF1023, 0xFF3540, 0x820017, new Color(.29f, 0f, .01f));

        internal static void Spawn(HeroController owner, Vector2 feet, float angle, float distance,
            float scale, ComboHit swing, int step, bool last)
        {
            float k = Mathf.Clamp(scale, .7f, 1.4f);
            float squash = step == 3 ? .86f : .68f;
            float mid = WarriorLightLook.ParamDeg(angle, squash);
            float half = (swing?.Cleave?.ArcDeg ?? 100f) * .5f;
            if (Mathf.Cos(angle * Mathf.Deg2Rad) <= .3f) half = -half;
            if (step == 2) half = -half;
            float range = swing?.Cleave?.Radius ?? 24f;
            float reach = distance > 0 ? Mathf.Clamp(distance + 4f, range * .76f, range) : range;
            float radius = Mathf.Min(reach / WarriorLightSkills.Norm(mid, squash), range * 1.24f);
            float sweep = last ? 142f : 105f, tail = last ? 236f : 178f;
            float width = (last ? 10f : step == 3 ? 8f : 7f) * k;
            var fx = ClericLightFx.Create("HumanGreatsword", feet, null, sweep + tail + 30f, ClericLightFx.DimFor(owner, null));
            Vector2 center = Vector2.up * (10f * k);
            var sort = Mathf.Sin(angle * Mathf.Deg2Rad) > .35f ? RibbonSort.Behind : RibbonSort.Over;
            var path = ArcRibbonFx.Arc(center, radius, squash, mid + half, mid - half);
            // A solid crimson underpaint keeps the edge visible even on sunlit sand.
            ArcRibbonFx.Add(fx, path, 0, sweep, tail, width, Crimson, 1f, sort, 0, owner, 6f,
                WarriorLightLook.TrailLayer("human-red", new Color(.63f,0f,.065f,.99f), new Color(.16f,0f,0f), 0f));
            var edge = ArcRibbonFx.Arc(center, radius + width * .23f, squash, mid + half, mid - half);
            ArcRibbonFx.Add(fx, edge, 0, sweep, tail * .93f, width * .47f, Crimson, 1f, sort, 1, owner, 6f,
                WarriorLightLook.TrailLayer("human-scarlet", new Color(1f,.025f,.07f,1f), new Color(.35f,0f,0f), 0f));
            var echo = ArcRibbonFx.Arc(center, radius - width * .64f, squash, mid + half * .85f, mid - half);
            ArcRibbonFx.Add(fx, echo, 22f, sweep, tail * .76f, width * .18f, Crimson, .88f, sort, 2, owner, 6f,
                WarriorLightLook.TrailLayer("human-echo", new Color(.91f,0f,.07f,.85f), Crimson.Glow, 0f));
            if (distance <= 0) return;
            Vector3 point = path(.5f);
            Vector2 contact = new Vector2(point.x, point.y + point.z);
            fx.Upright(WarriorLightLook.Spark(Crimson), ClericLightFx.Band.Over, false, 24f, 137f,
                4f*k, 12f*k, 4f*k, 12f*k, .95f, contact, 3).Floor(point.z);
            fx.At(36f, f => MechanicLightBursts.Sparks(f, f.Anchor + contact, last ? 11 : 5,
                32f, 76f, 285f, Crimson.Light, .32f, 2f));
        }
    }

    /// <summary>
    /// Warrior basic slash: the body sheet carries the pose and sword motion; this layer adds a bold steel-blue crescent with a bright gold edge,
    /// then a clear contact flash. It should read at normal gameplay zoom without turning into a full-screen skill effect.
    /// </summary>
    public static class WarriorSlashLightFx
    {
        static readonly float[] StepWidth = { 1f, 1.04f, 1.1f, 1.28f };
        static readonly int[] StepSparks = { 5, 6, 7, 10 };
        const float SweepMs = 98f, TailMs = 132f, HalfSpan = 56f, Squash = 0.66f, Width = 7f, ChestY = 10f;

        /// <summary>`angleDeg` = toward the contact point (0 right, 90 up); `dist` = chest to it (0 = no target).</summary>
        public static void Spawn(HeroController owner, Vector2 feet, float angleDeg, float dist, float figureScale, ComboHit swing = null, int step = 1, bool finisher = false)
        {
            if (!WarriorLightLook.Ready) return;
            float k = Mathf.Max(0.5f, figureScale);
            CleaveDef cleave = swing != null ? swing.Cleave : null;
            int tier = cleave != null ? Mathf.Clamp(step, 1, 4) - 1 : 0;
            float life = SweepMs + TailMs;
            var fx = ClericLightFx.Create("WarSlash", feet, null, life + 40f, ClericLightFx.DimFor(owner, null));

            Vector2 chest = new Vector2(0f, ChestY * k);
            float mid = WarriorLightLook.ParamDeg(angleDeg, Squash);
            float span = HalfSpan + (tier == 3 ? 5f : tier == 2 ? 2f : 0f);
            float a0 = mid + span, a1 = mid - span;
            // Match the direction of the drawn sword cut; hit 2 is the backhand in the four-hit chain.
            if (Mathf.Cos(angleDeg * Mathf.Deg2Rad) <= 0.3f) { float swap = a0; a0 = a1; a1 = swap; }
            if (cleave != null && step == 2) { float swap = a0; a0 = a1; a1 = swap; }

            float reach = (dist > 0f ? Mathf.Clamp(dist + 2f, 10f, 26f) : 16f) * k;
            float norm = new Vector2(Mathf.Cos(mid * Mathf.Deg2Rad), Squash * Mathf.Sin(mid * Mathf.Deg2Rad)).magnitude;
            float radius = Mathf.Min(reach / Mathf.Max(0.3f, norm), 30f * k);
            ArcRibbonFx.PathFn path = ArcRibbonFx.Arc(chest, radius, Squash, a0, a1);
            bool upScreen = Mathf.Sin(angleDeg * Mathf.Deg2Rad) > 0.35f;
            RibbonSort sort = upScreen ? RibbonSort.Behind : RibbonSort.Over;
            float width = Width * k * StepWidth[tier];
            // Broad cool-metal body for visibility, followed by a narrow gold cutting edge for definition.
            WarriorLightSkills.Slash(fx, path, 0f, finisher ? SweepMs + 12f : SweepMs, TailMs,
                width, WarriorLightLook.Steel, 0.92f, sort, 0, owner);
            WarriorLightSkills.Slash(fx, path, 8f, finisher ? SweepMs + 18f : SweepMs + 6f, TailMs * 0.78f,
                width * 0.42f, WarriorLightLook.Blade, 1f, sort, 1, owner);

            // The impact lives at the arc's centre, close to the target's body edge; no large radial burst.
            Vector3 point = path(0.5f);
            Vector2 hit = new Vector2(point.x, point.y + point.z);
            ClericLightLook.Pal blade = WarriorLightLook.Blade;
            fx.Upright(WarriorLightLook.Flash(blade), ClericLightFx.Band.Over, false, 0f, 76f,
                4.2f * k, 10f * k, 4.2f * k, 10f * k, 0.78f, hit, 3).Floor(point.z);
            fx.Upright(WarriorLightLook.Spark(blade), ClericLightFx.Band.Over, false, 12f, 164f,
                4f * k, 11f * k * StepWidth[tier], 4f * k, 11f * k * StepWidth[tier], 0.92f, hit, 4).Floor(point.z);
            int sparks = StepSparks[tier];
            fx.At(20f, f =>
            {
                if (!f.Own) return;
                MechanicLightBursts.Sparks(f, f.Anchor + hit, sparks, 34f, 75f, 300f, blade.Light, 0.28f, 2f);
                f.Ring(true, f.Anchor + hit, 4, 15f, 1.1f, 2f, blade.Light, 0.34f);
            });
        }
    }
}
