using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Forest Spirit follows the Sanctuary ground zone and its real healing pulses.</summary>
    public static class ClericSanctuaryLightFx
    {
        internal static bool PreviewTide, PreviewBloom, PreviewHymn;

        public static void Cast(SkillContext ctx)
        {
            SkillEffect zone = null;
            foreach (SkillEffect e in ctx.Def.Effects) if (e.Kind == EffectKind.Zone) { zone = e; break; }
            if (zone == null) return;
            if (PreviewTide && !ReleaseBuild.IsRelease && NetMode.IsOffline)
            {
                CastTidePreview(ctx, zone);
                return;
            }

            if (!PreviewBloom || ReleaseBuild.IsRelease || !NetMode.IsOffline)
            {
                var hymn=ClericLightFx.Create("Sanctuary",ctx.Ground ?? ctx.Feet,null,zone.DurationMs+1600f,
                    ClericLightFx.DimFor(ctx.Body.Hero,null));
                if (PreviewHymn && !ReleaseBuild.IsRelease && NetMode.IsOffline)
                    MoonHymn.Attach(hymn,zone.Radius*ctx.Units,zone.DurationMs,zone.IntervalMs);
                else ForestSpirit.Attach(hymn,zone.Radius*ctx.Units,zone.DurationMs,zone.IntervalMs);
                return;
            }
            var p = ClericLightLook.Heal;
            float r = zone.Radius * ctx.Units, d = 2f * r, total = zone.DurationMs, ring = d / .955f;
            var outer = ClericLightLook.M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Arc);
            var inner = ClericLightLook.M(ClericLightLook.RuneRing, p, ClericLightLook.Role.Line);
            var grid = ClericLightLook.M(ClericLightLook.Grid, p, ClericLightLook.Role.Line);
            var pool = ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Fill);
            var fx = ClericLightFx.Create("Sanctuary", ctx.Ground ?? ctx.Feet, null, total + 1800f,
                ClericLightFx.DimFor(ctx.Body.Hero, null));
            ButtercupBloom.Attach(fx,r,total,zone.IntervalMs);
            float peak=2f*zone.IntervalMs;
            fx.Ground(outer,peak-230,peak+540,d*.12f,ring,1f).Env(160,450)
              .At(peak,f=>f.Ring(true,f.Anchor,26,r*.93f,1.7f,3.5f,new Color(1f,.92f,.48f),.84f));
            fx.Ground(outer, 0f, 900f, ring * .55f, ring, 1f, ClericLightFx.Squash, 0f, 6).Arc(3f, 0f, 2).Env(60f, 450f)
              .Ground(grid, 120f, 1000f, d * .75f, d * .92f, .85f, ClericLightFx.Squash, 0f, 4).Env(150f, 500f)
              .Ground(inner, 150f, 1000f, ring * .55f, ring * .7f, .8f, ClericLightFx.Squash, -14f, 5).Env(150f, 500f).Kind(LayerKind.Detail)
              .Ground(pool, 0f, 1100f, d * .6f, d * 1.25f, 1f).Env(450f, 500f).Kind(LayerKind.Glow);
            for (int n = 1; n < zone.Hits; n++)
                fx.At(n*zone.IntervalMs, f => f.Puff(false, f.Anchor, 9, r * .88f, 22f, 1.3f, 2.4f,
                    new Color(1f, .98f, .56f), .85f));
            Color mote = Color.Lerp(p.Main, p.Core, .4f);
            fx.At(120f, f => f.Puff(false, f.Anchor, 10, r * .8f, 16f, 1.6f, 2.6f, ClericLightLook.A(mote, .9f), .8f))
              .At(240f, f => f.Puff(true, f.Anchor, 4, r * .6f, 12f, 1.6f, 2.2f, ClericLightLook.A(p.Light, .95f), .6f));
        }

        static void CastTidePreview(SkillContext ctx, SkillEffect zone)
        {
            float radius=zone.Radius*ctx.Units;
            var fx=ClericLightFx.Create("Sanctuary",ctx.Ground ?? ctx.Feet,null,zone.DurationMs+700f,
                ClericLightFx.DimFor(ctx.Body.Hero,null));
            StarTide.Attach(fx,radius,zone.DurationMs,zone.IntervalMs);
            for(int n=0;n<zone.Hits;n++)
                fx.At(n*zone.IntervalMs,f=>f.Ring(true,f.Anchor,15,radius*.93f,1.3f,2.5f,
                    new Color(.68f,1f,.98f),.72f));
        }

        /// <summary>A hero healed by a pulse: a small green ring + soft flash at their feet, 260 ms (no extra circle per hero).</summary>
        public static void Tick(HeroController h, HeroController caster)
        {
            ClericLightLook.Pal p = ClericLightLook.Heal;
            ClericLightFx.Create("SanctuaryTick", h.Position, h, 280f, ClericLightFx.DimFor(caster, h))
                .Ground(ClericLightLook.M(ClericLightLook.Band, p, ClericLightLook.Role.Line), 0f, 260f, 8f, 20f, 0.75f)
                .Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Behind, false, 0f, 150f, 4f, 8f, 4f, 8f, 0.5f, new Vector2(0f, 8f))
                .At(0f, f => f.Puff(false, f.Anchor + new Vector2(0f, 3f), 2, 5f, 18f, 1.5f, 2.2f, ClericLightLook.A(p.Light, 0.9f), 0.4f));
        }
    }
}
