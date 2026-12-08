using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two Worldbreaker Abomination skill timelines (Nullstar Wastes field boss, XIII Ophiuchus, 06/12/2026; user: a map boss gets exactly 2 skills, WantedSkillTable.Worldbreaker):
    /// shaders / meshes / particles only (ClericLightFx toolkit, docs/sprite-rules.md: no sprite frames). Its own look, apart from the Juggernaut's molten brass and the Chieftain's
    /// wind: a dead star. Void wine-red light (#9F5368), near-black core matter, silver-grey rock, red-white "space cracks". ChatGPT design: Worldfracture must feel like the ground
    /// TORN OPEN with matter bursting up from inside (not energy flying over the ground); Death of a Star: core darkens, rocks orbit and fall inward, the ring collapses.
    /// Every piece is timed off `strike` = local ms to the server's strike instant (CaveBossLightFx), so the hit lands on the table's TelegraphMs.
    /// </summary>
    static class WorldbreakerLightCasts
    {
        const float Round = 1f, CoreH = 34f; // the dead-star core sits ~34 units up the 6.3-tile body
        const string Crack = "war-crack", Shock = "war-shock", Scorch = "war-scorch", Puff = "smoke-puff", Streaks = "beam-streaks";
        static readonly L.Pal Void = new L.Pal("WbVoid", 0x9F5368, 0xD08EA0, 0xFFE8EE, 0x4A1426, new Color(0.24f, 0.06f, 0.12f));
        static readonly L.Pal Rift = new L.Pal("WbRift", 0xE07A8E, 0xFFD2DA, 0xFFFFFF, 0x7A1E36, new Color(0.3f, 0.08f, 0.14f));
        static readonly L.Pal Core = new L.Pal("WbCore", 0x262432, 0x494354, 0x9F5368, 0x0E0C14, Color.black);
        static readonly L.Pal Ash = new L.Pal("WbAsh", 0x6A6474, 0x8E8898, 0xB4AEBE, 0x2E2A36, Color.black);
        static readonly L.Pal Burnt = new L.Pal("WbBurnt", 0x3D394B, 0x575363, 0x898491, 0x191820, Color.black);
        static readonly Color Ember = new Color(0.88f, 0.42f, 0.52f, 1f), RockChip = new Color(0.64f, 0.62f, 0.7f, 1f), White = new Color(1f, 0.9f, 0.93f, 1f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Shape == WantedAreaShape.Line) Fracture(skill, at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike);
            else Collapse(at, skill.RadiusTiles * u, skill.InnerSafeTiles * u, strike);
        }

        static Material M(string mask, L.Pal p, L.Role role) { return SkillLightMaterials.M(mask, p, role); }
        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }

        static void Impact(Vector2 at, float reach, float lightRadius, float shake)
        {
            DungeonLights.Flash(at, new Color(0.85f, 0.35f, 0.5f), lightRadius, 1.2f, 520f);
            HeroController me = LocalPlayer.Hero;
            if (me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach) { CameraFollow.SkillShake(shake); GameClock.HitStop(70f); }   // review: 60-80 ms hit-stop when it lands near your hero
        }

        static void Dust(ClericLightFx fx, L.Pal p, float alpha, float t0, float life, Vector2 at, float size, float rise)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, p, alpha), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.6f, size * 1.4f, size * 0.6f, size * 1.3f, 1f, at)
              .Floor().Rise(rise).Env(80f, life * 0.6f);
        }

        /// <summary>Worldfracture: FanLines cracks of len x wid from the boss, FanSpreadDeg apart round `dir`.</summary>
        static void Fracture(WantedSkillDef skill, Vector2 at, float len, float wid, float dir, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("WorldbreakerFracture", at, null, s + 1000f, 1f);
            // the wind-up: both fore-claws raised, the core pulses, dark matter seeps from the ground under the claws
            fx.Upright(M(L.Core, Void, L.Role.Flash), ClericLightFx.Band.Over, false, s * 0.3f, s + 120f, 6f, 24f, 6f, 24f, 0.9f, new Vector2(0f, CoreH)).Floor(CoreH).Env(s * 0.5f, 100f);
            fx.Ground(M(L.Band, Void, L.Role.Fill), s * 0.4f, s + 160f, wid, wid * 2.4f, 0.4f, Round).Env(200f, 80f).Kind(LayerKind.Glow);
            int lines = Mathf.Max(1, skill.FanLines);
            for (int k = 0; k < lines; k++)
            {
                float deg = dir + (k - (lines - 1) * 0.5f) * skill.FanSpreadDeg;
                Vector2 d = Dir(deg), n = new Vector2(-d.y, d.x), mid = d * len * 0.5f;
                // hairline cracks run out along each line during the warning, glowing faintly
                fx.Ground(M(Crack, Void, L.Role.Line), s * 0.35f, s + 80f, wid * 0.9f, wid * 0.9f, 0.75f, len / (wid * 0.9f), 0f, 3, mid).Turn(deg - 90f).Reveal(s * 0.45f).Env(150f, 40f);
                // the strike: the crack tears open (dark core band + wine-red lips + white-hot seam), the ground bursts up along it
                fx.Ground(SkillLightMaterials.Smoke(Streaks, Core, 0.9f), s - 20f, s + 800f, wid * 0.7f, wid * 0.75f, 1f, len / (wid * 0.72f), 0f, 4, mid).Turn(deg - 90f).Reveal(70f).Env(0f, 380f);   // the torn chasm: dark alpha-blended so it reads on the pale ash ground (first shots: additive core vanished)
                fx.Ground(M(Streaks, Void, L.Role.Line), s - 20f, s + 560f, wid * 1.0f, wid * 1.1f, 1f, len / (wid * 0.9f), 0f, 5, mid).Turn(deg - 90f).Reveal(70f).Phases(70f, 240f, 1f, 0.55f).Env(0f, 200f);
                fx.Ground(M(Streaks, Rift, L.Role.Glyph), s - 10f, s + 340f, wid * 0.3f, wid * 0.32f, 1f, len / (wid * 0.31f), 0f, 6, mid).Turn(deg - 90f).Reveal(70f).Env(0f, 160f);
                fx.Ground(M(Crack, Rift, L.Role.Flash), s, s + 450f, wid * 1.3f, wid * 1.5f, 0.9f, len / (wid * 1.4f), 0f, 5, mid).Turn(deg - 90f).Phases(0f, 120f, 1f, 0.4f);
                for (int i = 0; i < 5; i++) // rock and dust thrown up all along the crack, the far end last
                {
                    Vector2 o = d * len * (0.14f + i * 0.19f) + n * Random.Range(-0.35f, 0.35f) * wid;
                    Dust(fx, i % 2 == 0 ? Ash : Burnt, 0.6f, s + 30f + i * 22f, 750f, o, 19f, 30f);
                    fx.Ground(SkillLightMaterials.Smoke(Scorch, Burnt, 0.4f), s + i * 20f, s + 900f, wid * 0.9f, wid * 1.1f, 1f, Round, 0f, 3, o).Env(60f, 420f);
                }
                Vector2 end = at + d * len;
                fx.At(s + 60f, f =>
                {
                    for (int i = 0; i < 14; i++) // rock chips burst up out of the crack, black-violet matter flecks with them
                    {
                        Vector2 p = at + d * len * Random.Range(0.1f, 1f) + n * Random.Range(-0.4f, 0.4f) * wid;
                        f.Emit(i % 3 != 0, p, n * Random.Range(-35f, 35f) + new Vector2(0f, Random.Range(40f, 85f)), Random.Range(2.6f, 4.6f), L.A(i % 3 == 0 ? Ember : RockChip, 0.95f), Random.Range(0.45f, 0.7f));
                    }
                    f.Ring(true, end, 8, 60f, 2.4f, 3.6f, L.A(Ember, 0.9f), 0.4f);
                });
            }
            fx.At(s, f => Impact(at + Dir(dir) * len * 0.5f, len * 0.7f, len * 0.8f, 0.32f));
        }

        /// <summary>Death of a Star: a ring between `inner` and `r` round the boss collapses into the core; the calm eye stays clear (no burst drawn over it).</summary>
        static void Collapse(Vector2 at, float r, float inner, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("WorldbreakerCollapse", at, null, s + 1200f, 1f);
            // 0 .. ~0.3 s: the core darkens; then rocks start orbiting the boss
            fx.Upright(SkillLightMaterials.Smoke(Puff, Core, 0.9f), ClericLightFx.Band.Over, false, 0f, s + 200f, 10f, 34f, 10f, 34f, 1f, new Vector2(0f, CoreH)).Floor(CoreH).Env(s * 0.3f, 120f);
            fx.Upright(M(L.Core, Void, L.Role.Line), ClericLightFx.Band.Over, false, s * 0.25f, s + 160f, 18f, 44f, 18f, 44f, 0.85f, new Vector2(0f, CoreH)).Floor(CoreH).Env(s * 0.3f, 100f);
            // the ring band glows dark on the ground, with a wine-red edge turning slowly
            fx.Ground(M(L.Band, Void, L.Role.Fill), s * 0.28f, s + 140f, r * 1.7f, r * 2.05f, 0.35f, Round).Env(s * 0.3f, 80f).Kind(LayerKind.Glow);
            fx.Ground(M(Shock, Void, L.Role.Arc), s * 0.3f, s + 120f, r * 2f / 0.867f, r * 2f / 0.867f, 0.7f, Round, 30f).Arc(5f, 0f, 3).Env(150f, 60f);
            // 0.6 .. 1.0 of the warning: rock and ash drawn inward from the rim toward the core (stopping at the calm eye's edge)
            for (int k = 0; k < 9; k++)   // ChatGPT in-game review: the pull into the core must read (rock + ash running in from the rim, gone at the calm eye's edge)
                fx.At(s * (0.4f + k * 0.065f), f =>
                {
                    for (int i = 0; i < 12; i++)
                    {
                        Vector2 o = Dir(Random.Range(0f, 360f));
                        float from = r * Random.Range(0.85f, 1.05f);
                        f.Emit(i % 2 == 0, at + o * from, -o * (from - inner) * 1.8f, Random.Range(3f, 5f), L.A(i % 3 == 0 ? Ember : RockChip, 0.95f), 0.5f);
                    }
                });
            // the strike: the ring collapses (two shock rings running IN from the rim to the eye), red-white space cracks flash over the band, ash bursts on the rim
            float q1 = inner * 2f / 0.867f, q0 = r * 2f / 0.867f;
            fx.Ground(M(Shock, Rift, L.Role.Line), s - 40f, s + 300f, q0, q1, 1f, Round).Phases(0f, 160f, 1f, 0.5f);
            fx.Ground(M(Shock, Void, L.Role.Line), s + 60f, s + 420f, q0 * 0.98f, q1, 0.95f, Round).Phases(0f, 160f, 1f, 0.45f);
            for (int i = 0; i < 4; i++)
                fx.Ground(M(Crack, Rift, L.Role.Flash), s, s + 560f, r * 1.9f, r * 2.05f, 0.9f, Round, 0f, 5).Turn(i * 41f + 12f).Phases(0f, 140f, 1f, 0.4f);
            for (int i = 0; i < 12; i++)
            {
                Vector2 p = ClericLightFx.GroundRing((i * 30f + Random.Range(-8f, 8f)) * Mathf.Deg2Rad, Random.Range(inner + (r - inner) * 0.35f, r * 0.95f));
                Dust(fx, i % 3 == 0 ? Ash : Burnt, 0.55f, s + 30f + i * 8f, 700f, p, 16f, 24f);
            }
            fx.Upright(M(L.Core, Rift, L.Role.Flash), ClericLightFx.Band.Over, false, s - 10f, s + 200f, 20f, 50f, 14f, 36f, 0.75f, new Vector2(0f, CoreH)).Floor(CoreH);
            fx.At(s, f =>
            {
                Impact(at, r * 1.05f, r * 2f, 0.36f);
                for (int i = 0; i < 22; i++) // shards flung back out over the band once it has collapsed
                {
                    Vector2 d = Dir(Random.Range(0f, 360f));
                    f.Emit(i % 2 == 0, at + d * Random.Range(inner + 4f, r * 0.9f), d * Random.Range(50f, 110f), Random.Range(2.4f, 4.4f), L.A(i % 4 == 0 ? White : i % 2 == 0 ? Ember : RockChip, 0.95f), Random.Range(0.35f, 0.6f));
                }
            });
        }
    }
}
