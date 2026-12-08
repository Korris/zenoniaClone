using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two Magmahide Ravager skill timelines (Embermaw Caldera field boss, Aries, 07/12/2026; user: a map boss gets exactly 2 skills, WantedSkillTable.MagmahideRavager):
    /// shaders / meshes / particles only (ClericLightFx toolkit, docs/sprite-rules.md: no sprite frames). Its own look, apart from Azrakhan's sun gold and the Worldbreaker's void:
    /// a living volcano. Molten magma orange (#F07A2A) with a yellow-white core, black basalt chunks and dark ash smoke, short spouts of magma out of the ground.
    /// ChatGPT design (embermaw-design-chatgpt.txt section 4): the warnings are hot pink #C82E69 / #FF447C (CaveBossLightFx: orange / gold melt into the magma lake), the calm
    /// centre of Heart of the Volcano carries NO effect (no confusion with the danger band). Every piece is timed off `strike` = local ms to the server's strike instant.
    ///  - Caldera Stampede: during the warning it scrapes its hind feet (ash kicked back, embers off the hooves), magma seams glow along the corridor edges; at the strike a bow wave
    ///    of basalt chunks and ground-hugging sparks follows the charge down the line in the table's ChargeMs, ash dragged low behind it (0.4 s), a shock of rock where it stops.
    ///  - Heart of the Volcano: it rears (heat rising off its back, embers sucked in from the band), the band darkens and its cracks warm up; at the strike the whole danger RING
    ///    erupts: short magma spouts on the band, a shock running out from the calm edge to the rim, molten rock and ash flung up. Nothing inside the calm centre.
    /// </summary>
    static class MagmahideRavagerLightCasts
    {
        const float Round = 1f, BackH = 30f; // its basalt-plated back sits ~30 units up the 3.1H body
        const string Crack = "war-crack", Shock = "war-shock", Scorch = "war-scorch", Puff = "smoke-puff";
        static readonly L.Pal Magma = new L.Pal("MrvMagma", 0xF07A2A, 0xFFB45A, 0xFFF0C0, 0x8A2E10, new Color(0.42f, 0.14f, 0.03f));
        static readonly L.Pal Molten = new L.Pal("MrvMolten", 0xFFC060, 0xFFE6A8, 0xFFFFF0, 0xA0481A, new Color(0.45f, 0.22f, 0.06f));
        static readonly L.Pal Ash = new L.Pal("MrvAsh", 0x3E3432, 0x5A4C48, 0x7E6E68, 0x1A1412, Color.black);
        static readonly L.Pal Basalt = new L.Pal("MrvBasalt", 0x2C2426, 0x463A3A, 0x685656, 0x120E0E, Color.black);
        static readonly Color Ember = new Color(1f, 0.55f, 0.18f, 1f), Spark = new Color(1f, 0.85f, 0.45f, 1f), RockChip = new Color(0.3f, 0.24f, 0.24f, 1f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Shape == WantedAreaShape.Line) Stampede(at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike, skill);
            else Eruption(at, skill.RadiusTiles * u, skill.InnerSafeTiles * u, strike);
        }

        static Material M(string mask, L.Pal p, L.Role role) { return SkillLightMaterials.M(mask, p, role); }
        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }

        static void Impact(Vector2 at, float reach, float lightRadius, float intensity, float shake, float hitStop)
        {
            DungeonLights.Flash(at, new Color(1f, 0.55f, 0.22f), lightRadius, intensity, 480f);
            HeroController me = LocalPlayer.Hero;
            if (me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach) { CameraFollow.SkillShake(shake); if (hitStop > 0f) GameClock.HitStop(hitStop); }
        }

        static void AshPuff(ClericLightFx fx, L.Pal p, float alpha, float t0, float life, Vector2 o, float size, float rise)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, p, alpha), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.6f, size * 1.5f, size * 0.5f, size * 1.15f, 1f, o)
              .Floor().Rise(rise).Env(60f, life * 0.6f);
        }

        /// <summary>Caldera Stampede: a len x wid corridor from the boss toward `dir`; the charge starts at the strike and covers the line in skill.ChargeMs.</summary>
        static void Stampede(Vector2 at, float len, float wid, float dir, float s, WantedSkillDef skill)
        {
            float dash = Mathf.Max(1f, skill.ChargeMs);
            ClericLightFx fx = ClericLightFx.Create("MagmahideStampede", at, null, s + dash + 900f, 1f);
            Vector2 d = Dir(dir), n = new Vector2(-d.y, d.x);
            // the warning: magma seams glowing along both corridor edges, hind feet scraping (ash kicked back, embers), heat haze off the horn
            for (int e = -1; e <= 1; e += 2)
                fx.Ground(M(Crack, Magma, L.Role.Line), s * 0.2f, s + 120f, wid * 0.22f, wid * 0.22f, 0.8f, len / (wid * 0.22f), 0f, 3, d * len * 0.5f + n * wid * 0.5f * e)
                  .Turn(dir - 90f).Reveal(s * 0.6f).Env(160f, 80f);
            for (int k = 0; k < 3; k++)   // three scrapes of the hind feet
            {
                float t = s * (0.3f + 0.2f * k);
                AshPuff(fx, Ash, 0.7f, t, 560f, -d * 14f + n * (k % 2 == 0 ? 7f : -7f), 15f, 8f);
                fx.At(t, f => { for (int i = 0; i < 8; i++) f.Emit(i % 2 == 0, at - d * 12f, -d * Random.Range(40f, 80f) + n * Random.Range(-30f, 30f) + new Vector2(0f, 20f), Random.Range(2f, 3.2f), L.A(i % 3 == 0 ? Spark : Ember, 0.92f), 0.4f); });
            }
            fx.Upright(M(L.Core, Magma, L.Role.Line), ClericLightFx.Band.Over, false, s * 0.5f, s + 60f, 10f, 22f, 10f, 22f, 0.7f, d * 18f + new Vector2(0f, 14f)).Env(s * 0.4f, 60f); // the horn glows

            // the charge: wake pieces at the boss's position along the line, timed by the linear travel
            const int Steps = 8;
            for (int i = 0; i < Steps; i++)
            {
                float k = (i + 0.5f) / Steps, t = s + dash * k;
                Vector2 o = d * WantedChargeRules.Travelled(skill, dash * k);
                fx.Ground(M(Shock, Magma, L.Role.Line), t - 30f, t + 160f, wid * 0.9f, wid * 1.15f, 0.85f, Round, 0f, 5, o + d * wid * 0.35f).Env(30f, 120f); // bow wave ahead of the chest
                for (int e = -1; e <= 1; e += 2)
                    fx.Upright(SkillLightMaterials.Smoke(Puff, Basalt, 0.95f), ClericLightFx.Band.Over, true, t, t + 280f, 5f, 4f, 5f, 4f, 1f, o + n * wid * 0.45f * e)
                      .Floor().Turn(e * 40f).Move(n * e * 16f + new Vector2(0f, 10f)).Env(0f, 140f);    // basalt chunks thrown aside
                AshPuff(fx, Ash, 0.75f, t, 640f, o - d * 6f + n * Random.Range(-0.3f, 0.3f) * wid, 19f, 5f);   // ash dragged LOW behind it (design: 0.4 s, no lasting area)
                if (i % 2 == 0) fx.At(t, f => { for (int j = 0; j < 6; j++) f.Emit(true, at + o + n * Random.Range(-0.4f, 0.4f) * wid, -d * Random.Range(40f, 90f) + new Vector2(0f, Random.Range(6f, 20f)), Random.Range(2f, 3.4f), L.A(Spark, 0.95f), 0.4f); });
            }
            fx.Ground(SkillLightMaterials.Smoke(Scorch, Basalt, 0.4f), s, s + dash + 500f, wid * 0.85f, wid * 0.95f, 1f, len / (wid * 0.9f), 0f, 2, d * len * 0.5f).Turn(dir - 90f).Reveal(dash).Env(40f, 300f); // trampled track, gone fast
            // the end: a shock of rock and a magma flash where the charge stops
            Vector2 end = d * len;
            fx.Ground(M(Shock, Molten, L.Role.Line), s + dash - 20f, s + dash + 340f, wid * 0.4f, wid * 2.6f, 0.95f, Round, 0f, 5, end).Phases(0f, 140f, 1f, 0.45f);
            fx.Upright(WarriorLightLook.Flash(Molten), ClericLightFx.Band.Over, false, s + dash, s + dash + 110f, wid * 0.7f, wid * 2f, wid * 0.7f, wid * 2f, 0.85f, end + new Vector2(0f, 8f), 8);
            for (int i = 0; i < 8; i++) AshPuff(fx, i % 2 == 0 ? Ash : Basalt, 0.7f, s + dash + i * 10f, 700f, end + n * (i - 3.5f) / 3.5f * wid * 0.55f, 18f, 14f);
            fx.At(s, f => Impact(at + d * len * 0.5f, len * 0.6f, len * 0.7f, 0.9f, 0.22f, 0f));
            fx.At(s + dash, f => { Impact(at + end, wid * 2f, wid * 2.5f, 1.1f, 0.3f, 60f); f.Ring(false, at + end, 16, 85f, 2.4f, 3.8f, L.A(RockChip, 0.95f), 0.5f); });
        }

        /// <summary>Heart of the Volcano: the danger ring between `inner` (calm centre, nothing drawn there) and `r` round the boss; it erupts at the strike.</summary>
        static void Eruption(Vector2 at, float r, float inner, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("MagmahideEruption", at, null, s + 1200f, 1f);
            // the rear: heat rising off its back, its lava seams brightening; embers drawn in from the band toward its back (stop at the calm edge)
            fx.Upright(M(L.Core, Magma, L.Role.Line), ClericLightFx.Band.Over, false, s * 0.2f, s + 140f, 16f, 40f, 16f, 40f, 0.75f, new Vector2(0f, BackH)).Floor(BackH).Env(s * 0.5f, 100f);
            fx.Upright(SkillLightMaterials.Smoke(Puff, Ash, 0.6f), ClericLightFx.Band.Over, false, s * 0.25f, s + 100f, 18f, 40f, 18f, 46f, 1f, new Vector2(0f, BackH + 10f)).Floor(BackH).Rise(20f).Env(s * 0.4f, 120f);
            // the band darkens and its cracks warm up (dark scorch + magma cracks turning slowly, only between inner and r)
            fx.Ground(SkillLightMaterials.Smoke(Scorch, Basalt, 0.32f), s * 0.25f, s + 500f, r * 1.8f, r * 2.0f, 1f, Round).Env(s * 0.4f, 400f);
            for (int i = 0; i < 3; i++)
                fx.Ground(M(Crack, Magma, L.Role.Line), s * (0.35f + 0.1f * i), s + 200f, r * 1.75f, r * 1.95f, 0.65f, Round, 0f, 3).Turn(i * 53f + 17f).Env(s * 0.3f, 140f);
            for (int k = 0; k < 7; k++)
                fx.At(s * (0.4f + k * 0.08f), f =>
                {
                    for (int i = 0; i < 10; i++)
                    {
                        Vector2 o = Dir(Random.Range(0f, 360f));
                        float from = Random.Range(inner + (r - inner) * 0.3f, r * 0.98f);
                        f.Emit(i % 2 == 0, at + o * from, new Vector2(0f, Random.Range(20f, 40f)) - o * 10f, Random.Range(2.2f, 3.6f), L.A(i % 3 == 0 ? Spark : Ember, 0.9f), 0.45f);
                    }
                });
            // the slam: a shock running OUT from the calm edge to the rim, short magma spouts all over the band, molten rock + ash flung up
            float q0 = inner * 2f / 0.867f, q1 = r * 2f / 0.867f;
            fx.Ground(M(Shock, Molten, L.Role.Line), s - 20f, s + 320f, q0, q1, 1f, Round).Phases(0f, 160f, 1f, 0.5f);
            fx.Ground(M(Shock, Magma, L.Role.Line), s + 60f, s + 420f, q0, q1 * 0.98f, 0.9f, Round).Phases(0f, 160f, 1f, 0.45f);
            const int Spouts = 14;
            for (int i = 0; i < Spouts; i++)
            {
                float a = (i * (360f / Spouts) + Random.Range(-10f, 10f)) * Mathf.Deg2Rad;
                Vector2 p = ClericLightFx.GroundRing(a, Random.Range(inner + (r - inner) * 0.25f, r * 0.92f));
                float t = s + (i % 3) * 25f, h = Random.Range(24f, 38f);
                fx.Upright(M(L.Streak, Magma, L.Role.Line), ClericLightFx.Band.Over, true, t, t + 380f, 9f, 11f, h * 0.4f, h, 0.95f, p).Floor().Phases(0f, 120f, 1f, 0.4f);   // a short spout of magma
                fx.Upright(M(L.Core, Molten, L.Role.Flash), ClericLightFx.Band.Over, true, t, t + 160f, 8f, 16f, 6f, 12f, 0.85f, p).Floor().Env(0f, 100f);
                AshPuff(fx, i % 2 == 0 ? Ash : Basalt, 0.6f, t + 40f, 720f, p, 15f, 20f);
            }
            fx.At(s, f =>
            {
                Impact(at, r * 1.05f, r * 2f, 1.2f, 0.34f, 70f);
                for (int i = 0; i < 24; i++) // molten rock flung up out of the band (none inside the calm centre)
                {
                    Vector2 dd = Dir(Random.Range(0f, 360f));
                    f.Emit(i % 2 == 0, at + dd * Random.Range(inner + 4f, r * 0.95f), dd * Random.Range(30f, 70f) + new Vector2(0f, Random.Range(40f, 90f)), Random.Range(2.4f, 4.2f),
                        L.A(i % 4 == 0 ? Spark : i % 2 == 0 ? Ember : RockChip, 0.95f), Random.Range(0.4f, 0.7f));
                }
            });
        }
    }
}
