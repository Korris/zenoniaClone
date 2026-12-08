using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two skill timelines of Mooncarapace, the temple crab (Lunar Reef Temple boss, 05/12/2026; exactly 2 skills, WantedSkillTable.Mooncarapace; ChatGPT design
    /// docs/reference/world-design/lunar-reef-temple/lunar-reef-temple-design-chatgpt.txt E). Shaders / meshes / particles only, no sprite frames. Every beat is timed off `strike`
    /// (s) = local ms from now to the server's strike instant; the damage stays ONE hit at s, the second wave is a visual aftershock.
    ///  - Lunar Undertow: the shell pearl swells and flares over the last 250 ms, a claw-slam flash at s, two pearl-white pressure waves running out low over the floor
    ///    (s and s+100), sand puffs, a ring of bubbles bursting, shake / hit-stop for the hero caught.
    ///  - Moonclaw Eclipse: jade glints mark the safe corridor during the warning; at s two nacre sweeps (violet-rimmed crescents) run over the left and right fans in 180 ms,
    ///    each ending in sand, nacre flakes and sparks at the fan's rim; nothing is drawn over the safe corridor.
    /// </summary>
    static class MooncarapaceLightCasts
    {
        const float Round = 1f, H = 20f;
        const string Puff = "smoke-puff", Shock = "war-shock";
        internal static readonly L.Pal Pearl = new L.Pal("MoonPearl", 0xFFF0D0, 0xFFF8E8, 0xFFFFFF, 0xB6A27E, new Color(0.3f, 0.27f, 0.2f));
        internal static readonly L.Pal Nacre = new L.Pal("MoonNacreSweep", 0xE6DDF3, 0xF7F2FF, 0xFFFFFF, 0x8B79B3, new Color(0.25f, 0.2f, 0.36f));
        internal static readonly L.Pal Jade = new L.Pal("MoonJade", 0xA1E9C9, 0xD9FBEE, 0xF4FFFA, 0x3E8C76, new Color(0.08f, 0.22f, 0.18f));
        static readonly L.Pal Flash = new L.Pal("MoonWarnFlash", 0xFFF0B5, 0xFFF8DD, 0xFFFFFF, 0xC9A65A, new Color(0.3f, 0.25f, 0.1f));
        static readonly L.Pal Sand = new L.Pal("MoonSand", 0xC6BA98, 0xE3D9BE, 0xF4EEDD, 0x8A7D5E, new Color(0.05f, 0.05f, 0.03f));
        static readonly Color Flake = new Color(0.93f, 0.9f, 1f, 1f), Bubble = new Color(0.84f, 0.96f, 0.94f, 0.9f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Id == 0) Undertow(at, skill.RadiusTiles * u, strike);
            else Eclipse(at, skill.RadiusTiles * u, skill.AngleDeg, skill.TwinGapDeg, dir, strike);
        }

        static Monster Boss(Vector2 near)
        {
            Monster best = null; float bd = float.MaxValue;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.Type != CaveBossLightFx.Mooncarapace) continue;
                float d = (m.Feet - near).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        static bool Near(Vector2 at, float reach) { HeroController me = LocalPlayer.Hero; return me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach; }

        static void SandPuff(ClericLightFx fx, float t0, float life, Vector2 off, float size, float alpha)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, Sand, alpha), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.5f, size * 1.4f, size * 0.5f, size * 1.1f, 1f, off)
              .Floor().Rise(8f).Env(60f, life * 0.6f);
        }

        static void Undertow(Vector2 at, float r, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("MoonUndertow", at, null, s + 900f, 1f);
            Monster boss = Boss(at);
            Vector2 pearl = new Vector2(0f, boss != null ? boss.DrawnHeight * 0.78f : 50f);
            float tGlow = Mathf.Max(0f, s - 250f);
            // the shell pearl lights up in the last 250 ms (design), then the slam flash
            fx.Upright(WarriorLightLook.Flash(Pearl), ClericLightFx.Band.Over, false, Mathf.Max(0f, s - 700f), s + 40f, 0.3f * H, 1.1f * H, 0.3f * H, 1.1f * H, 0.7f, pearl, 6).Env(Mathf.Max(1f, s - tGlow), 40f);
            fx.Upright(WarriorLightLook.Flash(Pearl), ClericLightFx.Band.Over, false, tGlow, s + 30f, 0.8f * H, 1.8f * H, 0.8f * H, 1.8f * H, 0.95f, pearl, 8).Env(200f, 30f);
            for (int i = 0; i < 6; i++) // motes drawn into the pearl
                fx.At(Mathf.Max(0f, s - 600f) + i * 70f, f => { for (int k = 0; k < 3; k++) { Vector2 from = pearl + Random.insideUnitCircle.normalized * Random.Range(1f, 1.6f) * H; f.Emit(true, f.Anchor + from, (pearl - from) * 4f, Random.Range(1.4f, 2.2f), L.A(Pearl.Light, 0.9f), 0.25f); } });
            // the slam: a flash at the boss's front, two low pressure waves out to the rim (one hit at s; the second is an aftershock)
            fx.Upright(WarriorLightLook.Flash(Pearl), ClericLightFx.Band.Over, false, s, s + 90f, 1.4f * H, 3f * H, 1.4f * H, 3f * H, 0.95f, new Vector2(0f, 6f), 9);
            fx.Ground(SkillLightMaterials.M(Shock, Pearl, L.Role.Line), s, s + 260f, r * 0.2f, r * 2f / 0.867f, 0.95f, Round, 0f, 7).Env(0f, 120f);
            fx.Ground(SkillLightMaterials.M(Shock, Nacre, L.Role.Line), s + 100f, s + 380f, r * 0.2f, r * 2.1f / 0.867f, 0.7f, Round, 0f, 6).Env(0f, 160f);
            fx.Ground(L.M(L.Band, Jade, L.Role.Line), s, s + 300f, r * 0.4f, r * 1.7f, 0.45f, Round, 0f, 5).Env(0f, 180f);   // the jade undertow under the waves
            for (int i = 0; i < 8; i++) SandPuff(fx, s + 20f + i * 10f, 480f, ClericLightFx.GroundRing(i * 45f * Mathf.Deg2Rad, r * 0.55f), 0.9f * H, 0.45f);
            fx.At(s, f =>
            {
                DungeonLights.Flash(at, new Color(0.9f, 0.95f, 1f), r * 2f, 1f, 300f);
                for (int k = 0; k < 18; k++) // a ring of bubbles bursting off the floor
                {
                    float a = k * 20f * Mathf.Deg2Rad;
                    Vector2 p = at + new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * r * Random.Range(0.3f, 0.9f);
                    f.Emit(false, p, new Vector2(Random.Range(-6f, 6f), Random.Range(30f, 55f)), Random.Range(1.6f, 2.8f), Bubble, 0.5f);
                }
                if (Near(at, r)) { CameraFollow.SkillShake(0.28f); GameClock.HitStop(50f); }
                else if (Near(at, r * 1.8f)) CameraFollow.SkillShake(0.12f);
            });
        }

        static void Eclipse(Vector2 at, float r, float fanDeg, float gapDeg, float dir, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("MoonEclipse", at, null, s + 900f, 1f);
            Vector2 d = new Vector2(Mathf.Cos(dir * Mathf.Deg2Rad), Mathf.Sin(dir * Mathf.Deg2Rad));
            // warning beat: jade glints walk out along the safe corridor
            for (int i = 0; i < 6; i++)
            {
                float k = (i + 0.5f) / 6f;
                fx.Ground(L.M(L.Star, Jade, L.Role.Line), s * 0.25f + k * s * 0.5f, s + 60f, 0.25f * H, 0.45f * H, 0.9f, Round, 0f, 3, d * r * k).Env(100f, 60f);
            }
            // review 1: a last warning flash #FFF0B5 over both fans 180 ms before the hit
            for (int side = -1; side <= 1; side += 2)
            {
                float mid = (dir + side * (gapDeg * 0.5f + fanDeg * 0.5f)) * Mathf.Deg2Rad;
                fx.Ground(L.M(L.Core, Flash, L.Role.Flash), Mathf.Max(0f, s - 180f), s, r * 0.9f, r * 1.1f, 0.35f, Round, 0f, 4, new Vector2(Mathf.Cos(mid), Mathf.Sin(mid)) * r * 0.5f).Env(60f, 40f);
            }
            const float Sweep = 180f;
            for (int side = -1; side <= 1; side += 2)
            {
                float a0 = dir + side * (gapDeg * 0.5f + 2f), a1 = dir + side * (gapDeg * 0.5f + fanDeg);
                // three crescents per fan (outer violet rim, nacre body, white edge), swept from the corridor edge outward
                ArcRibbonFx.Add(fx, ArcRibbonFx.Arc(Vector2.zero, r * 0.72f, 1f, a0, a1), s, Sweep, 160f, 0.55f * H, Nacre, 0.55f, RibbonSort.Over, 5);
                ArcRibbonFx.Add(fx, ArcRibbonFx.Arc(Vector2.zero, r * 0.72f, 1f, a0, a1), s, Sweep, 130f, 0.3f * H, Pearl, 0.9f, RibbonSort.Over, 6);
                ArcRibbonFx.Add(fx, ArcRibbonFx.Arc(Vector2.zero, r * 0.45f, 1f, a0, a1), s + 20f, Sweep, 120f, 0.35f * H, Nacre, 0.45f, RibbonSort.Over, 5);
                Vector2 rim = new Vector2(Mathf.Cos(a1 * Mathf.Deg2Rad), Mathf.Sin(a1 * Mathf.Deg2Rad)) * r * 0.72f;
                float tEnd = s + Sweep;
                fx.Upright(WarriorLightLook.Flash(Nacre), ClericLightFx.Band.Over, false, tEnd, tEnd + 80f, 0.6f * H, 1.6f * H, 0.6f * H, 1.6f * H, 0.9f, rim + new Vector2(0f, 4f), 8);
                for (int i = 0; i < 3; i++) SandPuff(fx, s + 40f + i * 50f, 420f, new Vector2(Mathf.Cos(Mathf.Lerp(a0, a1, (i + 0.5f) / 3f) * Mathf.Deg2Rad), Mathf.Sin(Mathf.Lerp(a0, a1, (i + 0.5f) / 3f) * Mathf.Deg2Rad)) * r * 0.62f, 0.8f * H, 0.45f);
                Vector2 rimWorld = at + rim;
                fx.At(tEnd, f =>
                {
                    MechanicLightBursts.Sparks(f, rimWorld, f.Count(10), 80f, Mathf.Atan2(rim.y, rim.x) * Mathf.Rad2Deg, 140f, Flake, 0.25f, 2.4f);
                    for (int k = 0; k < 6; k++) f.Emit(false, rimWorld, Random.insideUnitCircle * 50f + new Vector2(0f, 30f), Random.Range(1.8f, 2.8f), Flake, 0.45f);
                });
            }
            fx.At(s, f =>
            {
                DungeonLights.Flash(at, new Color(0.92f, 0.88f, 1f), r * 1.8f, 1f, 300f);
                HeroController me = LocalPlayer.Hero;
                if (me == null || me.IsDead) return;
                Vector2 rel = me.Position - at;
                float off = Mathf.Abs(Mathf.DeltaAngle(Mathf.Atan2(rel.y, rel.x) * Mathf.Rad2Deg, dir));
                if (rel.magnitude <= r && off >= gapDeg * 0.5f && off <= gapDeg * 0.5f + fanDeg) { CameraFollow.SkillShake(0.3f); GameClock.HitStop(55f); }
                else if (rel.magnitude <= r * 1.5f) CameraFollow.SkillShake(0.12f);
            });
        }
    }
}
