using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two Clockwork Juggernaut skill timelines (Clockwork Outskirts field boss, 05/12/2026; user: "tạm thời boss map 2 skill", WantedSkillTable.ClockworkJuggernaut):
    /// shaders / meshes / particles only (ClericLightFx toolkit, docs/sprite-rules.md: no sprite frames). Its own look, apart from the Arbiter's gold / violet light and the
    /// Chieftain's wind: a machine overheating. Molten red-orange core light (the RO boss attack colour), brass cogs, cracked stone, white steam and soot.
    /// Every piece is timed off `strike` = local ms from now to the server's strike instant (CaveBossLightFx), so the hit always lands on the table's TelegraphMs.
    ///  - Piston Quake: a brass cog ring draws itself round the rim and turns, molten cracks spread from the feet, steam vents hiss on the rim and the core glows;
    ///    at the strike a double shockwave runs out to the rim (molten then brass), the cracks flare, a ring of dust and steam bursts up, brass shards and embers fly.
    ///  - Furnace Beam: the chest core charges (cog turning, sparks sucked in), a thin heat sight runs down the line, a lock reticle turns at its end; at the strike a
    ///    white-hot beam with a red-orange body fires its length, the ground under it is scorched, embers and soot rise along it.
    /// </summary>
    static class ClockworkJuggernautLightCasts
    {
        const float Round = 1f, ChestH = 30f; // the core sits ~30 units up the 4.5-tile body
        const string Cog = "tech-ring", Reticle = "tech-reticle", Crack = "war-crack", Shock = "war-shock", Scorch = "war-scorch", Puff = "smoke-puff", Flare = "muzzle-flare", Streaks = "beam-streaks";
        internal static readonly L.Pal Molten = new L.Pal("JugMolten", 0xFF7A3D, 0xFFC27A, 0xFFF1D6, 0x9C2A12, new Color(0.28f, 0.09f, 0.02f));
        internal static readonly L.Pal Brass = new L.Pal("JugBrass", 0xD9A84E, 0xF5DB98, 0xFFF6DC, 0x6E4A14, new Color(0.16f, 0.11f, 0.03f));
        static readonly L.Pal Body = new L.Pal("JugBeam", 0xFF7826, 0xFFC27A, 0xFFF4D6, 0xA8350F, new Color(0.3f, 0.1f, 0.02f));
        static readonly L.Pal Halo = new L.Pal("JugHalo", 0xD93B16, 0xFF7A40, 0xFFD0A0, 0x7A1A08, new Color(0.2f, 0.04f, 0.01f));
        static readonly L.Pal WhiteHot = new L.Pal("JugWhiteHot", 0xFFF4D6, 0xFFFFFF, 0xFFFFFF, 0xFFB070, new Color(0.3f, 0.22f, 0.12f));
        static readonly L.Pal Burnt = new L.Pal("JugBurnt", 0x79351D, 0x9A5A3A, 0xC08060, 0x3A1A0C, Color.black);
        static readonly L.Pal Steam = new L.Pal("JugSteam", 0xE4E0D8, 0xFFFFFF, 0xFFFFFF, 0x7C756C, Color.black);
        static readonly L.Pal Soot = new L.Pal("JugSoot", 0x5A4C44, 0x8A7A6E, 0xB0A090, 0x2A211C, Color.black);
        static readonly Color Ember = new Color(1f, 0.62f, 0.25f, 1f), BrassSpark = new Color(1f, 0.85f, 0.45f, 1f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Shape == WantedAreaShape.Line) Beam(at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike);
            else Quake(at, skill.RadiusTiles * u, strike);
        }

        static Material M(string mask, L.Pal p, L.Role role) { return SkillLightMaterials.M(mask, p, role); }
        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }

        static void Impact(Vector2 at, float reach, Color light, float lightRadius, float intensity, float shake)
        {
            DungeonLights.Flash(at, light, lightRadius, intensity, 520f);
            HeroController me = LocalPlayer.Hero;
            if (me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach) CameraFollow.SkillShake(shake);
        }

        /// <summary>A puff of steam (or soot) standing on ground point `p`, rising `rise` units while it grows and thins out.</summary>
        static void Vapour(ClericLightFx fx, L.Pal p, float alpha, float t0, float life, Vector2 at, float size, float rise)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, p, alpha), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.6f, size * 1.4f, size * 0.6f, size * 1.3f, 1f, at)
              .Floor().Rise(rise).Env(80f, life * 0.6f);
        }

        /// <summary>Piston Quake: ring of r round the boss. Shock quads are sized so their painted band lands exactly on the rim (war-shock band at 86.7 %, cog band at 93.4 %).</summary>
        static void Quake(Vector2 at, float r, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("JuggernautQuake", at, null, s + 900f, 1f);
            fx.Ground(M(Cog, Brass, L.Role.Line), 0f, s + 140f, r * 2f / 0.934f * 0.92f, r * 2f / 0.934f, 0.85f, Round, 26f).Reveal(s * 0.45f).Env(120f, 120f);
            fx.Ground(M(Cog, Brass, L.Role.Arc), s * 0.25f, s + 120f, r * 1.0f, r * 1.1f, 0.75f, Round, -48f).Arc(4f, 0f, 3).Env(120f, 100f);
            for (int i = 0; i < 2; i++) // molten cracks spreading from the feet to the rim during the warning
                fx.Ground(M(Crack, Molten, L.Role.Line), s * 0.3f, s + 650f, r * 0.5f, r * 2.1f, 0.85f, Round, 0f, 3).Turn(i * 47f).Env(150f, 380f);
            fx.Ground(M(L.Band, Molten, L.Role.Fill), s * 0.5f, s + 160f, r * 0.6f, r * 1.6f, 0.4f, Round).Env(200f, 80f).Kind(LayerKind.Glow); // heat under the body
            fx.Upright(M(L.Core, Molten, L.Role.Flash), ClericLightFx.Band.Over, false, s - 450f, s + 120f, 6f, 22f, 6f, 22f, 0.9f, new Vector2(0f, ChestH)).Floor(ChestH); // core charging
            for (int i = 0; i < 6; i++) // steam vents hissing on the rim, one after another
            {
                float t0 = s * 0.3f + i * s * 0.09f;
                Vapour(fx, Steam, 0.55f, t0, 700f, ClericLightFx.GroundRing((i * 60f + 15f) * Mathf.Deg2Rad, r * 0.92f), 12f, 18f);
            }
            fx.At(s * 0.45f, f => f.Puff(false, at, 10, r * 0.8f, 18f, 1.8f, 3f, L.A(Ember, 0.85f), 0.6f)); // embers seeping out of the cracks

            // the strike: double shockwave (molten, then brass 70 ms later), cracks flare, dust + steam wall on the rim
            float q0 = 0.5f * WantedSkillArea.TileUnits * 2f / 0.867f; // ChatGPT review: two waves 90 ms apart, 0.5 tile -> the rim
            fx.Ground(M(Shock, Molten, L.Role.Line), s, s + 320f, q0, r * 2f / 0.867f, 1f, Round).Phases(0f, 150f, 1f, 0.5f);
            fx.Ground(M(Shock, Brass, L.Role.Line), s + 90f, s + 410f, q0, r * 2f / 0.867f * 0.96f, 0.95f, Round).Phases(0f, 150f, 1f, 0.45f);
            fx.Ground(M(Crack, Molten, L.Role.Flash), s, s + 520f, r * 2f, r * 2.15f, 0.95f, Round, 0f, 5).Turn(23f).Phases(0f, 130f, 1f, 0.4f);
            fx.Ground(M(L.Band, Molten, L.Role.Fill), s, s + 380f, r * 1.2f, r * 2.3f, 0.55f, Round).Env(40f, 260f).Kind(LayerKind.Glow);
            fx.Upright(M(L.Core, Molten, L.Role.Flash), ClericLightFx.Band.Over, false, s, s + 220f, 26f, 60f, 18f, 40f, 0.67f, Vector2.zero).Floor(); // review 2: 25 % less white at the centre
            for (int i = 0; i < 12; i++) // the dust / steam wall bursting up all round the rim
            {
                Vector2 p = ClericLightFx.GroundRing((i * 30f + Random.Range(-8f, 8f)) * Mathf.Deg2Rad, r * Random.Range(0.7f, 0.95f));
                Vapour(fx, i % 3 == 0 ? Steam : Soot, i % 3 == 0 ? 0.6f : 0.5f, s + 40f + i * 6f, 650f, p, 16f, 22f);
            }
            fx.At(s, f =>
            {
                Impact(at, r * 1.1f, new Color(1f, 0.55f, 0.25f), r * 2f, 1.3f, 0.3f);
                for (int i = 0; i < 26; i++) // brass shards and embers flung out
                {
                    Vector2 d = Dir(Random.Range(0f, 360f));
                    f.Emit(i % 2 == 0, at + d * r * Random.Range(0.2f, 0.7f), d * Random.Range(60f, 120f), Random.Range(2.4f, 4.4f), L.A(i % 3 == 0 ? BrassSpark : Ember, 0.95f), Random.Range(0.35f, 0.6f));
                }
                f.Ring(false, at, 16, 90f, 2.6f, 4f, L.A(BrassSpark, 0.9f), 0.45f);
            });
        }

        /// <summary>Furnace Beam: a len x wid line from the boss toward `dir`.</summary>
        static void Beam(Vector2 at, float len, float wid, float dir, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("JuggernautBeam", at, null, s + 1100f, 1f);
            Vector2 d = Dir(dir), n = new Vector2(-d.y, d.x), mid = d * len * 0.5f;
            // the charge: chest cog turning, core swelling, sparks drawn into it
            fx.Upright(M(Cog, Brass, L.Role.Arc), ClericLightFx.Band.Over, false, 0f, s + 80f, 18f, 26f, 18f, 26f, 0.85f, new Vector2(0f, ChestH)).Floor(ChestH).Arc(7f, 0f, 2).Env(150f, 60f);
            fx.Upright(M(L.Core, Molten, L.Role.Flash), ClericLightFx.Band.Over, false, s * 0.35f, s + 160f, 6f, 26f, 6f, 26f, 0.95f, new Vector2(0f, ChestH)).Floor(ChestH).Env(s * 0.5f, 120f);
            fx.Upright(M(L.Core, Body, L.Role.Flash), ClericLightFx.Band.Over, false, s - 200f, s + 80f, 14f, 34f, 14f, 34f, 1f, new Vector2(0f, ChestH)).Floor(ChestH).Env(180f, 60f); // the core flares over the last 200 ms
            for (int k = 0; k < 4; k++)
                fx.At(s * (0.3f + k * 0.15f), f =>
                {
                    for (int i = 0; i < 6; i++) // sparks sucked into the core
                    {
                        Vector2 o = Dir(Random.Range(0f, 360f)) * Random.Range(22f, 34f);
                        f.Emit(true, at + new Vector2(0f, ChestH * 0.6f) + o, -o * 2.2f, Random.Range(2f, 3.2f), L.A(Ember, 0.9f), 0.4f);
                    }
                });
            // heat sight down the line + lock reticle at its far end + faint heat haze over the corridor
            fx.Ground(M(L.Streak, Molten, L.Role.Line), s * 0.2f, s + 60f, wid * 0.22f, wid * 0.22f, 0.8f, len / (wid * 0.22f), 0f, 3, mid).Turn(dir - 90f).Reveal(s * 0.4f).Env(120f, 40f);
            fx.Ground(M(Reticle, Molten, L.Role.Glyph), s * 0.3f, s + 80f, wid * 1.2f, wid * 0.9f, 0.85f, Round, 90f, 4, d * len * 0.92f).Env(120f, 60f);
            fx.Ground(M(L.Streak, Molten, L.Role.Fill), s * 0.5f, s + 40f, wid * 1.6f, wid * 1.6f, 0.35f, len / (wid * 1.6f), 0f, 2, mid).Turn(dir - 90f).Env(200f, 40f).Kind(LayerKind.Glow);

            // the strike: muzzle flare at the chest, a beam of body + white-hot core running its length in 60 ms, held ~300 ms
            fx.Upright(M(Flare, Molten, L.Role.Flash), ClericLightFx.Band.Over, false, s - 20f, s + 260f, 34f, 46f, 22f, 28f, 1f, new Vector2(0f, ChestH)).Floor(ChestH).Turn(dir);
            // ChatGPT review 05/12 (8,5): three layers over the 2.4-tile hit box, all beam-streaks (even along the length; holy-streak fades toward its far end):
            // white-hot core #FFF4D6 0.65 tile a0.95, body #FF7826 1.6 tiles a0.85, halo #D93B16 2.4 tiles a0.30; full length in 60 ms, held 180 ms, gone 150 ms later
            fx.Ground(M(Streaks, Halo, L.Role.Fill), s - 40f, s + 390f, wid * 1.1f, wid * 1.15f, 0.3f, len / (wid * 1.12f), 0f, 4, mid).Turn(dir - 90f).Env(60f, 150f).Kind(LayerKind.Glow);
            fx.Ground(M(Streaks, Body, L.Role.Line), s - 40f, s + 430f, wid * 0.67f, wid * 0.7f, 0.95f, len / (wid * 0.68f), 0f, 5, mid).Turn(dir - 90f).Reveal(60f).Phases(60f, 280f, 1f, 0.6f).Env(0f, 150f);
            fx.Ground(M(Streaks, WhiteHot, L.Role.Glyph), s - 30f, s + 430f, wid * 0.33f, wid * 0.35f, 1f, len / (wid * 0.34f), 0f, 6, mid).Turn(dir - 90f).Reveal(60f).Phases(60f, 280f, 1f, 0.5f).Env(0f, 150f); // review 2: solid white-hot core 0.8 tile, peak held 220 ms
            for (int e = -1; e <= 1; e += 2) // brass sparks crackling along both edges
                fx.Ground(M(L.Streak, Brass, L.Role.Line), s, s + 300f, wid * 0.18f, wid * 0.18f, 0.9f, len / (wid * 0.18f), 0f, 6, mid + n * wid * 0.5f * e).Turn(dir - 90f).Reveal(80f).Phases(0f, 180f, 1f, 0.4f);
            for (int i = 0; i < 6; i++) // scorch marks along the line, left glowing then dark
            {
                Vector2 o = d * len * (0.12f + i * 0.155f);
                fx.Ground(SkillLightMaterials.Smoke(Scorch, Burnt, 0.35f), s + i * 12f, s + 700f + i * 12f, wid * 0.9f, wid * 1.1f, 1f, Round, 0f, 3, o).Env(60f, 350f); // vệt cháy #79351D a0.35, 700 ms
                Vapour(fx, Soot, 0.45f, s + 120f + i * 30f, 700f, o + n * Random.Range(-0.3f, 0.3f) * wid, 14f, 24f);
            }
            fx.At(s, f =>
            {
                Impact(at + mid, len * 0.6f, new Color(1f, 0.5f, 0.2f), len * 0.7f, 1.3f, 0.26f);
                for (int i = 0; i < 24; i++) // embers rising along the beam
                {
                    Vector2 p = at + d * len * Random.Range(0.08f, 1f) + n * Random.Range(-0.5f, 0.5f) * wid;
                    f.Emit(i % 3 == 0, p, n * Random.Range(-30f, 30f) + new Vector2(0f, Random.Range(20f, 50f)), Random.Range(2.2f, 3.8f), L.A(i % 4 == 0 ? BrassSpark : Ember, 0.95f), Random.Range(0.4f, 0.7f));
                }
                f.Ring(true, at + d * len, 10, 70f, 2.4f, 3.8f, L.A(Ember, 0.95f), 0.45f); // splash at the end
            });
        }
    }
}
