using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two Tempest Chieftain skill timelines (Galecrest Frontier field boss, 05/12/2026; user: "tạm thời boss map 2 skill", WantedSkillTable.TempestChieftain):
    /// shaders / meshes / particles only (ClericLightFx toolkit, docs/sprite-rules.md: no sprite frames). ChatGPT's design brief for its wind skills
    /// (galecrest-frontier-design-chatgpt.txt): long mesh bands, air, dust and grass torn up; NO gold / violet light columns like the Hall of Judgement.
    /// Pale storm teal with a dark slate rim (reads on the golden grass), earth-brown dust, grass flecks. Every piece is timed off `strike` = local ms from now
    /// to the server's strike instant (CaveBossLightFx); the Stampede wake follows the dash itself (WantedChargeRules: the whole line in the table's ChargeMs).
    ///  - Gale Prison: wind currents start to circle in the ring band (running arcs, dust and grass swirling round), the calm eye at the feet glows jade; at the
    ///    strike slanted wind walls tear round the whole band, a pressure wave runs from the eye's edge to the rim, dust and grass are flung outward.
    ///  - Stampede: arrows of wind pulse down the corridor, its edges stream, the hooves kick up dust; when the dash starts a bow wave of wind and a dust wake
    ///    follow the boss down the line, the edges tear, and a shock of dust bursts where it ends.
    /// </summary>
    static class TempestChieftainLightCasts
    {
        const float Round = 1f;
        const string Shock = "war-shock", Puff = "smoke-puff", WindArc = "archer-wind-arc";
        internal static readonly L.Pal Gale = new L.Pal("ChfGale", 0x8FE3E0, 0xE6FFFB, 0xFFFFFF, 0x2F6F7A, new Color(0.05f, 0.13f, 0.14f));
        internal static readonly L.Pal Calm = new L.Pal("ChfCalm", 0x4FE0A8, 0xC8FFE8, 0xF4FFFA, 0x1D7A57, new Color(0.03f, 0.14f, 0.09f));
        static readonly L.Pal Dust = new L.Pal("ChfDust", 0x9C8462, 0xD8CBB0, 0xF2EADA, 0x5A4630, Color.black);
        static readonly Color Grass = new Color(0.72f, 0.82f, 0.36f, 1f), Air = new Color(0.86f, 1f, 0.98f, 1f), Earth = new Color(0.62f, 0.52f, 0.38f, 1f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Shape == WantedAreaShape.Line) Stampede(at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike, skill);
            else GalePrison(at, skill.RadiusTiles * u, skill.InnerSafeTiles * u, strike);
        }

        static Material M(string mask, L.Pal p, L.Role role) { return SkillLightMaterials.M(mask, p, role); }
        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }
        static float BandQuad(float r) { return 2f * r / 0.758f; } // burst-ring's band sits at 75.8 % of its quad radius

        static void Impact(Vector2 at, float reach, float lightRadius, float intensity, float shake)
        {
            DungeonLights.Flash(at, new Color(0.75f, 1f, 0.95f), lightRadius, intensity, 450f);
            HeroController me = LocalPlayer.Hero;
            if (me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach) CameraFollow.SkillShake(shake);
        }

        static void DustPuff(ClericLightFx fx, float t0, float life, Vector2 p, float size, float rise)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, Dust, 0.62f), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.6f, size * 1.5f, size * 0.5f, size * 1.1f, 1f, p)
              .Floor().Rise(rise).Env(60f, life * 0.6f);
        }

        /// <summary>Gale Prison: danger band between the calm eye (radius `inner`) and the rim (radius r) round the boss.</summary>
        static void GalePrison(Vector2 at, float r, float inner, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("ChieftainGalePrison", at, null, s + 900f, 1f);
            float mid = (r + inner) * 0.5f, band = r - inner;
            // wind currents circling in the band: 3 rings, bright arcs running round (outer clockwise, middle counter, inner clockwise), faster as it builds
            for (int i = 0; i < 3; i++) // thin war-shock bands (band at 86.7 % of the quad): the v1 burst-ring bands washed the whole warning out (in-game shots)
            {
                float rr = inner + band * (0.2f + 0.33f * i);
                fx.Ground(M(Shock, Gale, L.Role.Arc), s * 0.15f + i * 60f, s + 120f, rr * 2f / 0.867f * 0.97f, rr * 2f / 0.867f, 0.6f, Round, (i % 2 == 0 ? -1f : 1f) * 70f)
                  .Arc((i % 2 == 0 ? -1f : 1f) * (3.5f + i), i * 1.3f, 3, 0.1f).Env(160f, 100f);
            }
            fx.Ground(M(L.Band, Calm, L.Role.Line), 0f, s + 220f, BandQuad(inner) * 0.9f, BandQuad(inner), 0.9f, Round).Reveal(s * 0.4f).Env(120f, 160f); // the calm eye's edge
            fx.Ground(M(L.Band, Calm, L.Role.Fill), s * 0.3f, s + 260f, inner * 1.2f, inner * 2.2f, 0.35f, Round).Env(200f, 160f).Kind(LayerKind.Glow);
            for (int k = 0; k < 5; k++) // dust and grass swirling round the band (tangential, anticlockwise), more as it builds
                fx.At(s * (0.2f + 0.16f * k), f =>
                {
                    for (int i = 0; i < 10; i++)
                    {
                        float a = Random.Range(0f, 360f), rr = inner + band * Random.Range(0.1f, 0.95f);
                        Vector2 rad = Dir(a), tan = new Vector2(-rad.y, rad.x);
                        f.Emit(i % 3 == 0, at + rad * rr, tan * Random.Range(70f, 120f) + rad * 10f, Random.Range(2f, 3.4f), L.A(i % 3 == 0 ? Air : i % 3 == 1 ? Grass : Earth, 0.9f), Random.Range(0.5f, 0.8f));
                    }
                });
            for (int i = 0; i < 8; i++) // gusts: wind crescents sliding round the band during the warning
            {
                float a = i * 45f, t0 = s * 0.35f + i * s * 0.06f;
                Vector2 p = Dir(a) * mid;
                fx.Ground(M(WindArc, Gale, L.Role.Line), t0, t0 + 420f, band * 0.7f, band * 0.9f, 0.85f, Round, 0f, 4, p).Turn(a).Move(Dir(a + 90f) * mid * 0.5f).Env(120f, 200f);
            }

            // the strike: slanted wind walls all round the band, pressure wave from the eye to the rim, dust flung out (nothing inside the eye)
            for (int i = 0; i < 28; i++)
            {
                float a = i * 360f / 28f + Random.Range(-5f, 5f), rr = inner + band * (0.35f + 0.45f * (i % 2));
                Vector2 rad = Dir(a), tan = new Vector2(-rad.y, rad.x);
                fx.Upright(M(L.Streak, Gale, L.Role.Line), ClericLightFx.Band.Over, true, s + (i % 5) * 10f, s + 360f + (i % 5) * 10f, 10f, 13f, 28f, 38f, 1f, ClericLightFx.GroundRing(a * Mathf.Deg2Rad, rr))
                  .Floor().Turn(tan.x >= 0f ? -22f : 22f).Move(tan * 14f).Phases(0f, 180f, 1f, 0.45f);
            }
            fx.Ground(M(Shock, Gale, L.Role.Line), s, s + 340f, inner * 2f / 0.867f, r * 2f / 0.867f, 1f, Round).Phases(0f, 160f, 1f, 0.5f);
            fx.Ground(M(L.Band, Gale, L.Role.Fill), s, s + 360f, BandQuad(mid), BandQuad(r) * 1.05f, 0.45f, Round).Env(40f, 240f).Kind(LayerKind.Glow);
            for (int i = 0; i < 10; i++)
                DustPuff(fx, s + 30f + i * 8f, 600f, ClericLightFx.GroundRing((i * 36f + 18f) * Mathf.Deg2Rad, r * Random.Range(0.75f, 0.95f)), 16f, 18f);
            fx.At(s, f =>
            {
                Impact(at, r * 1.05f, r * 1.8f, 1.1f, 0.26f);
                for (int i = 0; i < 30; i++)
                {
                    float a = Random.Range(0f, 360f);
                    Vector2 rad = Dir(a), tan = new Vector2(-rad.y, rad.x);
                    f.Emit(i % 2 == 0, at + rad * (inner + band * Random.Range(0.2f, 0.9f)), rad * Random.Range(60f, 110f) + tan * 50f, Random.Range(2.2f, 3.8f), L.A(i % 3 == 0 ? Air : i % 3 == 1 ? Grass : Earth, 0.95f), Random.Range(0.4f, 0.65f));
                }
            });
        }

        /// <summary>Stampede: a len x wid corridor from the boss toward `dir`; the dash starts at the strike and covers the line in skill.ChargeMs.</summary>
        static void Stampede(Vector2 at, float len, float wid, float dir, float s, WantedSkillDef skill)
        {
            float dash = Mathf.Max(1f, skill.ChargeMs);
            ClericLightFx fx = ClericLightFx.Create("ChieftainStampede", at, null, s + dash + 800f, 1f);
            Vector2 d = Dir(dir), n = new Vector2(-d.y, d.x);
            // the warning: wind arrows pulsing down the corridor (twice), streaming edges, hooves kicking up dust
            for (int pass = 0; pass < 2; pass++) // ChatGPT review: 4 arrows, 120 ms apart, twice
                for (int i = 0; i < 4; i++)
                {
                    float k = (i + 0.6f) / 4.4f, t0 = s * (0.15f + 0.4f * pass) + i * 120f;
                    fx.Ground(M(L.Arrow, Gale, L.Role.Line), t0, t0 + 360f, wid * 0.38f, wid * 0.45f, 0.85f, Round, 0f, 3, d * len * k).Turn(dir - 90f).Env(70f, 200f);
                }
            for (int e = -1; e <= 1; e += 2)
                fx.Ground(M(L.Streak, Gale, L.Role.Line), s * 0.25f, s + 80f, wid * 0.16f, wid * 0.16f, 0.85f, len / (wid * 0.16f), 0f, 3, d * len * 0.5f + n * wid * 0.5f * e).Turn(dir - 90f).Reveal(s * 0.5f).Env(120f, 60f);
            DustPuff(fx, s - 480f, 500f, -d * 4f + n * 6f, 12f, 10f); // pawing the ground
            DustPuff(fx, s - 260f, 500f, -d * 4f - n * 6f, 13f, 10f);
            fx.At(s - 480f, f => f.Puff(false, at, 8, 10f, 12f, 1.8f, 3f, L.A(Earth, 0.9f), 0.5f));

            // the dash: wake pieces at the boss's position along the line, timed by the linear travel (Travelled / length = elapsed / ChargeMs)
            const int Steps = 8;
            for (int i = 0; i < Steps; i++)
            {
                float k = (i + 0.5f) / Steps, t = s + dash * k;
                Vector2 o = d * WantedChargeRules.Travelled(skill, dash * k);
                fx.Ground(M(WindArc, Gale, L.Role.Line), t - 30f, t + 140f, wid * 1.1f, wid * 1.25f, 0.95f, Round, 0f, 5, o + d * wid * 0.3f).Turn(dir).Env(30f, 100f); // bow wave ahead of the chest
                for (int e = -1; e <= 1; e += 2) // V-shaped wind wave peeling off the chest (ChatGPT review) + flank trails ~1.7 tiles, a0.55, gone in 180 ms
                {
                    float va = dir + 180f + e * 35f;
                    fx.Ground(M(L.Streak, Gale, L.Role.Line), t - 20f, t + 180f, wid * 0.2f, wid * 0.24f, 0.85f, 5f, 0f, 5, o + d * wid * 0.25f + Dir(va) * wid * 0.48f).Turn(va + 90f).Env(20f, 120f);
                    fx.Ground(M(L.Streak, Gale, L.Role.Line), t, t + 180f, wid * 0.12f, wid * 0.12f, 0.55f, 35f / (wid * 0.12f), 0f, 4, o - d * 12f + n * wid * 0.32f * e).Turn(dir + 90f).Env(20f, 180f);
                }
                DustPuff(fx, t, 650f, o - d * 6f + n * Random.Range(-0.3f, 0.3f) * wid, 15f, 16f);
                for (int e = -1; e <= 1; e += 2) // wind tearing off both flanks
                    fx.Upright(M(L.Streak, Gale, L.Role.Line), ClericLightFx.Band.Over, true, t, t + 300f, 7f, 9f, 26f, 34f, 0.9f, o + n * wid * 0.5f * e).Floor().Turn(e * 30f).Move(-d * 18f).Phases(0f, 140f, 1f, 0.4f);
            }
            fx.Ground(M(L.Streak, Gale, L.Role.Line), s, s + dash + 320f, wid * 0.7f, wid * 0.75f, 0.85f, len / (wid * 0.72f), 0f, 4, d * len * 0.5f).Turn(dir - 90f).Reveal(dash).Env(40f, 260f); // the wake
            fx.Ground(M(L.Streak, Gale, L.Role.Fill), s, s + dash + 380f, wid * 1.8f, wid * 1.9f, 0.45f, len / (wid * 1.85f), 0f, 3, d * len * 0.5f).Turn(dir - 90f).Reveal(dash).Env(60f, 280f).Kind(LayerKind.Glow);
            for (int k = 0; k < 3; k++)
                fx.At(s + dash * (k + 0.5f) / 3f, f =>
                {
                    float done = (f.AgeMs - s) / dash;
                    Vector2 o = at + d * len * Mathf.Clamp01(done);
                    for (int i = 0; i < 8; i++) f.Emit(i % 2 == 0, o + n * Random.Range(-0.5f, 0.5f) * wid, -d * Random.Range(40f, 80f) + n * Random.Range(-40f, 40f), Random.Range(2f, 3.4f), L.A(i % 3 == 0 ? Air : i % 3 == 1 ? Grass : Earth, 0.9f), Random.Range(0.4f, 0.6f));
                });
            // the end: a shock of dust where the dash stops
            Vector2 end = d * len;
            fx.Ground(M(Shock, Gale, L.Role.Line), s + dash - 20f, s + dash + 320f, wid * 0.4f, wid * 2.6f, 0.95f, Round, 0f, 5, end).Phases(0f, 140f, 1f, 0.45f);
            for (int i = 0; i < 8; i++) // dust bursting sideways ~3 tiles wide where it stops
                DustPuff(fx, s + dash + i * 10f, 620f, end + n * (i - 3.5f) / 3.5f * wid * 0.5f + d * Random.Range(-4f, 4f), 17f, 16f);
            fx.At(s, f => Impact(at + d * len * 0.5f, len * 0.6f, len * 0.7f, 0.9f, 0.18f));
            fx.At(s + dash, f => { Impact(at + end, wid * 2f, wid * 2.5f, 1f, 0.24f); f.Ring(false, at + end, 14, 80f, 2.4f, 3.8f, L.A(Earth, 0.9f), 0.5f); });
        }
    }
}
