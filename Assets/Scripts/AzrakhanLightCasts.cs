using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two Azrakhan, the Gilded Tyrant skill timelines (Gilded Dunes field boss, Leo, 07/12/2026; user: a map boss gets exactly 2 skills, WantedSkillTable.Azrakhan):
    /// shaders / meshes / particles only (ClericLightFx toolkit, docs/sprite-rules.md: no sprite frames). Its own look, apart from the Chieftain's wind and the Worldbreaker's void:
    /// a dying sun. Sun gold light (#F2C25A) with a white-hot core, black-flame violet smoke from its mane (#3A2A44), golden sand thrown up. The warnings themselves are deep
    /// crimson (CaveBossLightFx: gold / amber would vanish on the golden sand). Every piece is timed off `strike` = local ms to the server's strike instant (CaveBossLightFx).
    ///  - Tyrant's Charge: during the warning sun-gold arrows pulse down the corridor, the edges smoulder, the paws scrape sand; at the strike a bow wave of gold flame and a sand wake
    ///    follow the lion down the line (WantedChargeRules: the whole line in the table's ChargeMs), a shock of sand where it stops.
    ///  - Falling Suns: per marked circle (CaveBossLightFx spawns one per circle) a ring of sun runes draws in on the ground, a small sun drops in steep from the sky with a burning
    ///    trail, then a white-gold flash, a scorched dent, embers and sand.
    /// </summary>
    static class AzrakhanLightCasts
    {
        const float Round = 1f;
        const string Shock = "war-shock", Puff = "smoke-puff", Scorch = "war-scorch";
        static readonly L.Pal Sun = new L.Pal("AzrSun", 0xF2C25A, 0xFFE9A8, 0xFFFFF2, 0x9A5A1E, new Color(0.4f, 0.24f, 0.06f));
        static readonly L.Pal Flare = new L.Pal("AzrFlare", 0xFFD98A, 0xFFF6D8, 0xFFFFFF, 0xB0601E, new Color(0.45f, 0.3f, 0.1f));
        static readonly L.Pal Mane = new L.Pal("AzrMane", 0x3A2A44, 0x5A4668, 0x8C6FA0, 0x1A1222, Color.black);
        static readonly L.Pal Sand = new L.Pal("AzrSand", 0xB89660, 0xDEC290, 0xF4E6C6, 0x6A4E2C, Color.black);
        static readonly L.Pal Soot = new L.Pal("AzrSoot", 0x4A3A2E, 0x6A5644, 0x8E7A66, 0x221A14, Color.black);
        static readonly Color Ember = new Color(1f, 0.72f, 0.3f, 1f), SandC = new Color(0.86f, 0.72f, 0.46f, 1f), White = new Color(1f, 0.97f, 0.86f, 1f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Shape == WantedAreaShape.Line) Charge(at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike, skill);
            else FallingSun(at, skill.RadiusTiles * u, strike);
        }

        static Material M(string mask, L.Pal p, L.Role role) { return SkillLightMaterials.M(mask, p, role); }
        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }

        static void Impact(Vector2 at, float reach, float lightRadius, float intensity, float shake, float hitStop)
        {
            DungeonLights.Flash(at, new Color(1f, 0.82f, 0.45f), lightRadius, intensity, 450f);
            HeroController me = LocalPlayer.Hero;
            if (me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach) { CameraFollow.SkillShake(shake); if (hitStop > 0f) GameClock.HitStop(hitStop); }
        }

        static void SandPuff(ClericLightFx fx, L.Pal p, float alpha, float t0, float life, Vector2 o, float size, float rise)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, p, alpha), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.6f, size * 1.5f, size * 0.5f, size * 1.1f, 1f, o)
              .Floor().Rise(rise).Env(60f, life * 0.6f);
        }

        /// <summary>Tyrant's Charge: a len x wid corridor from the boss toward `dir`; the dash starts at the strike and covers the line in skill.ChargeMs.</summary>
        static void Charge(Vector2 at, float len, float wid, float dir, float s, WantedSkillDef skill)
        {
            float dash = Mathf.Max(1f, skill.ChargeMs);
            ClericLightFx fx = ClericLightFx.Create("AzrakhanCharge", at, null, s + dash + 800f, 1f);
            Vector2 d = Dir(dir), n = new Vector2(-d.y, d.x);
            // the warning: sun-gold arrows pulsing down the corridor twice, smouldering edges, black-flame smoke off the mane, paws scraping sand
            for (int pass = 0; pass < 2; pass++)
                for (int i = 0; i < 4; i++)
                {
                    float k = (i + 0.6f) / 4.4f, t0 = s * (0.15f + 0.4f * pass) + i * 120f;
                    fx.Ground(M(L.Arrow, Sun, L.Role.Line), t0, t0 + 360f, wid * 0.38f, wid * 0.45f, 0.9f, Round, 0f, 3, d * len * k).Turn(dir - 90f).Env(70f, 200f);
                }
            for (int e = -1; e <= 1; e += 2)
                fx.Ground(M(L.Streak, Sun, L.Role.Line), s * 0.25f, s + 80f, wid * 0.16f, wid * 0.16f, 0.85f, len / (wid * 0.16f), 0f, 3, d * len * 0.5f + n * wid * 0.5f * e).Turn(dir - 90f).Reveal(s * 0.5f).Env(120f, 60f);
            fx.Upright(SkillLightMaterials.Smoke(Puff, Mane, 0.75f), ClericLightFx.Band.Over, false, s * 0.2f, s + 120f, 26f, 48f, 22f, 40f, 1f, new Vector2(0f, 30f)).Floor(30f).Rise(18f).Env(s * 0.4f, 120f);
            SandPuff(fx, Sand, 0.65f, s - 520f, 520f, -d * 6f + n * 8f, 14f, 10f);
            SandPuff(fx, Sand, 0.65f, s - 280f, 520f, -d * 6f - n * 8f, 15f, 10f);
            fx.At(Mathf.Max(0f, s - 520f), f => f.Puff(false, at, 10, 12f, 14f, 1.8f, 3f, L.A(SandC, 0.9f), 0.5f));

            // the dash: wake pieces at the lion's position along the line, timed by the linear travel
            const int Steps = 8;
            for (int i = 0; i < Steps; i++)
            {
                float k = (i + 0.5f) / Steps, t = s + dash * k;
                Vector2 o = d * WantedChargeRules.Travelled(skill, dash * k);
                fx.Ground(M(Shock, Flare, L.Role.Line), t - 30f, t + 150f, wid * 1.0f, wid * 1.2f, 0.9f, Round, 0f, 5, o + d * wid * 0.35f).Env(30f, 110f); // bow wave of gold flame ahead of the chest
                for (int e = -1; e <= 1; e += 2)
                {
                    float va = dir + 180f + e * 35f;
                    fx.Ground(M(L.Streak, Sun, L.Role.Line), t - 20f, t + 200f, wid * 0.2f, wid * 0.24f, 0.9f, 5f, 0f, 5, o + d * wid * 0.25f + Dir(va) * wid * 0.48f).Turn(va + 90f).Env(20f, 130f);
                    fx.Upright(M(L.Streak, Flare, L.Role.Line), ClericLightFx.Band.Over, true, t, t + 300f, 7f, 9f, 26f, 34f, 0.9f, o + n * wid * 0.5f * e).Floor().Turn(e * 30f).Move(-d * 18f).Phases(0f, 140f, 1f, 0.4f);
                }
                SandPuff(fx, Sand, 0.75f, t, 760f, o - d * 6f + n * Random.Range(-0.3f, 0.3f) * wid, 19f, 6f);   // review 1: dust dragged LOW along the ground (weight)
                for (int e = -1; e <= 1; e += 2) SandPuff(fx, Sand, 0.6f, t + 15f, 620f, o - d * 10f + n * wid * 0.45f * e, 14f, 4f);
                if (i % 2 == 0) SandPuff(fx, Mane, 0.5f, t + 20f, 520f, o - d * 10f, 12f, 22f); // black-flame smoke torn off the mane
            }
            fx.Ground(M(L.Streak, Sun, L.Role.Line), s, s + dash + 320f, wid * 0.7f, wid * 0.75f, 0.85f, len / (wid * 0.72f), 0f, 4, d * len * 0.5f).Turn(dir - 90f).Reveal(dash).Env(40f, 260f); // the burning wake
            fx.Ground(SkillLightMaterials.Smoke(Scorch, Soot, 0.38f), s, s + dash + 900f, wid * 0.9f, wid * 1.0f, 1f, len / (wid * 0.95f), 0f, 2, d * len * 0.5f).Turn(dir - 90f).Reveal(dash).Env(40f, 500f); // scorched track
            for (int k = 0; k < 3; k++)
                fx.At(s + dash * (k + 0.5f) / 3f, f =>
                {
                    float done = (f.AgeMs - s) / dash;
                    Vector2 o = at + d * len * Mathf.Clamp01(done);
                    for (int i = 0; i < 10; i++) f.Emit(i % 2 == 0, o + n * Random.Range(-0.5f, 0.5f) * wid, -d * Random.Range(40f, 80f) + n * Random.Range(-40f, 40f) + new Vector2(0f, 30f), Random.Range(2f, 3.6f), L.A(i % 3 == 0 ? Ember : SandC, 0.92f), Random.Range(0.4f, 0.65f));
                });
            // the end: a shock of sand and a gold flash where the dash stops
            Vector2 end = d * len;
            fx.Ground(M(Shock, Sun, L.Role.Line), s + dash - 20f, s + dash + 340f, wid * 0.4f, wid * 2.7f, 0.95f, Round, 0f, 5, end).Phases(0f, 140f, 1f, 0.45f);
            fx.Upright(WarriorLightLook.Flash(Flare), ClericLightFx.Band.Over, false, s + dash, s + dash + 110f, wid * 0.8f, wid * 2.2f, wid * 0.8f, wid * 2.2f, 0.9f, end + new Vector2(0f, 8f), 8);
            for (int i = 0; i < 9; i++)
                SandPuff(fx, Sand, 0.7f, s + dash + i * 10f, 680f, end + n * (i - 4f) / 4f * wid * 0.55f + d * Random.Range(-4f, 4f), 18f, 16f);
            fx.At(s, f => Impact(at + d * len * 0.5f, len * 0.6f, len * 0.7f, 0.9f, 0.2f, 0f));
            fx.At(s + dash, f => { Impact(at + end, wid * 2f, wid * 2.5f, 1.1f, 0.28f, 60f); f.Ring(false, at + end, 16, 85f, 2.4f, 3.8f, L.A(SandC, 0.9f), 0.5f); });
        }

        /// <summary>Falling Suns: one marked circle of radius r centred on `at` (a hunter's locked spot); the sun lands at the strike.</summary>
        static void FallingSun(Vector2 at, float r, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("AzrakhanFallingSun", at, null, s + 1000f, 1f);
            // the warning: a ring of sun runes drawing in on the ground, heat shimmer, a speck of light high above that grows
            fx.Ground(L.M(L.RuneRing, Sun, L.Role.Arc), 0f, s + 140f, r * 1.7f, r * 2.05f, 0.85f, Round, 40f).Reveal(s * 0.5f).Arc(2.4f, 0f, 2).Env(120f, 140f);
            fx.Ground(M(L.Band, Sun, L.Role.Fill), s * 0.4f, s + 160f, r * 1.0f, r * 2.0f, 0.35f, Round).Env(s * 0.4f, 80f).Kind(LayerKind.Glow);
            // the sun: a FIREBALL (core ~0.85 tile across, ChatGPT in-game review 1: the first version read as a laser) drops in steep from behind-left during the last
            // ~450 ms, an orange-gold flame tail behind it; then the impact: white-gold flash 70 ms, a shock ring out to the circle's edge in ~300 ms, a scorched dent
            float fall = Mathf.Min(450f, s * 0.6f), u = WantedSkillArea.TileUnits, core = 1.9f * u; // quad size: the Core mask lights only ~45 % of its quad, so the visible ball is ~0.85 tile
            Vector2 drop = new Vector2(-0.3f, 1f) * 170f;
            fx.Upright(L.M(L.Core, Flare, L.Role.Flash), ClericLightFx.Band.Over, false, s - fall, s, core, core * 1.1f, core, core * 1.1f, 1f, drop, 10).Move(-drop).Env(40f, 0f);       // white-gold heart
            fx.Upright(L.M(L.Core, Sun, L.Role.Line), ClericLightFx.Band.Over, false, s - fall, s, core * 1.7f, core * 1.9f, core * 1.7f, core * 1.9f, 0.95f, drop, 9).Move(-drop).Env(40f, 0f); // burning shell
            fx.Upright(SkillLightMaterials.Smoke(Puff, Mane, 0.35f), ClericLightFx.Band.Over, false, s - fall, s, core * 1.4f, core * 1.6f, core * 1.4f, core * 1.6f, 1f, drop * 1.05f, 7).Move(-drop).Env(40f, 0f); // dark rim so it reads on the sand
            fx.Upright(L.M(L.Streak, Sun, L.Role.Line), ClericLightFx.Band.Over, false, s - fall, s, core * 0.9f, core * 0.9f, core * 3.2f, core * 3.2f, 0.75f, drop + drop.normalized * core * 1.6f, 8)
              .Turn(16.7f).Move(-drop).Trail(Sun, core * 0.8f, 0.18f).Env(40f, 0f);                                                                                                // flame tail
            fx.Upright(WarriorLightLook.Flash(Flare), ClericLightFx.Band.Over, false, s, s + 70f, r * 1.4f, r * 3.0f, r * 1.4f, r * 3.0f, 1f, new Vector2(0f, 6f), 10);
            fx.Upright(L.M(L.Core, Sun, L.Role.Flash), ClericLightFx.Band.Over, false, s, s + 260f, r * 1.2f, r * 2.2f, r * 0.9f, r * 1.6f, 0.9f, new Vector2(0f, 8f), 9).Phases(0f, 90f, 1f, 0.4f); // fire burst
            fx.Ground(M(Shock, Flare, L.Role.Line), s, s + 320f, r * 0.5f, r * 2f / 0.867f, 1f, Round).Phases(0f, 300f, 1f, 0.35f);
            fx.Ground(M(Shock, Sun, L.Role.Line), s + 40f, s + 360f, r * 0.4f, r * 1.9f / 0.867f, 0.85f, Round).Phases(0f, 300f, 1f, 0.3f);
            fx.Ground(SkillLightMaterials.Smoke(Scorch, Soot, 0.5f), s, s + 900f, r * 1.4f, r * 1.8f, 1f, Round, 0f, 2).Env(0f, 480f);
            fx.At(s, f => f.Ring(true, at, 10, 95f, 2.6f, 4f, L.A(Ember, 0.95f), 0.45f));   // 10 energy shards thrown out
            for (int i = 0; i < 5; i++)
                SandPuff(fx, i % 2 == 0 ? Sand : Soot, 0.6f, s + 20f + i * 12f, 650f, ClericLightFx.GroundRing(i * 72f * Mathf.Deg2Rad, r * 0.7f), 14f, 18f);
            fx.At(s, f =>
            {
                Impact(at, r * 1.2f, r * 3f, 1.0f, 0.18f, 40f);
                for (int i = 0; i < 18; i++)
                {
                    Vector2 dd = Dir(Random.Range(0f, 360f));
                    f.Emit(i % 2 == 0, at + dd * Random.Range(2f, r * 0.6f), dd * Random.Range(40f, 90f) + new Vector2(0f, Random.Range(30f, 70f)), Random.Range(2.2f, 4f), L.A(i % 4 == 0 ? White : i % 2 == 0 ? Ember : SandC, 0.95f), Random.Range(0.4f, 0.7f));
                }
            });
        }
    }
}
