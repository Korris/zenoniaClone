using UnityEngine;
using ZenoniaProto.Rpg;
using Band = ZenoniaProto.ClericLightFx.Band;

namespace ZenoniaProto
{
    /// <summary>
    /// BM07 Celestial Barrage, Hybrid VFX cast (default; `--barrage-old` = the old light-toolkit picture in BattlemageCelestialBarrageFx).
    /// Called from BattlemageCelestialBarrageFx.Cast right after the cast timeline `t` starts: a small violet flash at the staff, ONE ground magic circle
    /// over the whole zone (BattlemageCelestialBarrageZoneFx), two shared particle
    /// systems (T07 shards, gold dust) and one BattlemageCelestialBarrageStarFx per star (6 = the 6 damage ticks), each placed on the landing point
    /// (StarPoint = SkillScatter.InDisc with the cast seed, same on server and clients) and timed on the REAL hit (ImpactMs).
    /// Sounds, damage and the per-star hit callback stay in BattlemageCelestialBarrageFx / BattlemageSkills (unchanged).
    /// </summary>
    public static class BattlemageCelestialBarrageHybridFx
    {
        const float SkyH = 3.2f; // hanging height of the stars, in hero heights (same as the old picture)

        public static void Cast(SkillContext ctx, BattlemageFxTimeline t, SkillEffect rain)
        {
            if (!FeelConfig.FxOn || rain == null) return;
            float H = BattlemageLook.H, u = ctx.Units, dim = ClericLightFx.DimFor(ctx.Body.Hero, null);
            float k = dim >= 0.99f ? 1f : dim >= 0.6f ? 0.85f : 0.6f;

            // caster: a small violet flash at the raised staff (as before)
            if (BattlemageEclipseCataclysmLook.Drawable)
                BattlemageEclipseCataclysmLook.Host(ctx, "BmBarrageCast", ctx.Feet, ctx.Body.Hero, 500f, dim)
                    .Upright(BattlemageLook.Flash(BattlemageLook.Astral), Band.Front, false, 0f, 450f, 0.4f * H, 1.1f * H, 0.4f * H, 1.1f * H, 0.6f, new Vector2(0.3f * H, 0.8f * H), 2).Kind(LayerKind.Glow);

            // crowd LOD: strangers' casts keep the shards but skip the dust trail
            ParticleSystem shards = BattlemageCelestialBarrageArt.Particles(t.transform, "BmBarrageShards", 60, -6);
            ParticleSystem dust = dim >= 0.6f ? BattlemageCelestialBarrageArt.Particles(t.transform, "BmBarrageDust", 220, -5) : null;
            // the ONE painted ground circle over the whole damage zone (3.5 tiles), there the whole time
            Vector2 centre = SkillAim.PlacedCentre(ctx, rain, ctx.Feet);
            BattlemageCelestialBarrageZoneFx.Spawn(t, centre, 2f * SkillTable.BmBarrageZoneTiles * u * 1.04f, k);
            float diameter = 2f * (SkillTable.BmBarrageZoneTiles - SkillTable.BmBarrageScatterTiles) * u; // the blast of one star = its impact ring size
            if (BattlemageCelestialBarrageArt.UseV2)
            {
                // V2 meteor storm: own fall angle / size per star; the 6th (finisher) lands in the centre of the seal (visual only: every monster
                // inside the circle is hit by every tick wherever the meteor lands)
                ParticleSystem frags = BattlemageCelestialBarrageArt.Particles(t.transform, "BmBarrageFragments", 60, -4);
                frags.GetComponent<ParticleSystemRenderer>().sharedMaterial = BattlemageCelestialBarrageArt.FragmentMat;
                int n = SkillTable.BmBarrageStars;
                for (int i = 0; i < n; i++)
                {
                    Vector2 land = i == n - 1 ? centre : BattlemageCelestialBarrageFx.StarPoint(ctx, rain, i);
                    BattlemageCelestialBarrageMeteorFx.Spawn(t, i, land, SkyH * H, diameter, k, frags, dust);
                }
                return;
            }
            for (int i = 0; i < SkillTable.BmBarrageStars; i++)
            {
                Vector2 skyShift = new Vector2((-0.85f + 0.15f * (i % 3 - 1)) * H, 0f); // up-left, as on the board
                BattlemageCelestialBarrageStarFx.Spawn(t, i, BattlemageCelestialBarrageFx.StarPoint(ctx, rain, i), skyShift, SkyH * H, diameter, k, shards, dust);
            }
        }
    }
}
