using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The two skill timelines of Asterion, the Celestial Ballista (Celestial Archery Grounds boss, 05/12/2026; exactly 2 skills, WantedSkillTable.Asterion).
    /// V4 (user playtest: "cái skill mưa tên của boss sao giống nghèo kinh phí vậy, nhìn nó không có tí lực nào luôn"; ChatGPT redesign
    /// docs/reference/world-design/celestial-archery-grounds/asterion-skills-impact-redesign-chatgpt.txt): shaders / meshes / particles only, no sprite frames.
    /// Every beat is timed off `strike` (s) = local ms from now to the server's strike instant; the damage stays ONE hit at s, the later waves are visual aftershocks.
    ///  - Celestial Arrowfall: charge motes pulled into the ballista (s-1150..s-750), launch flash + 14 bolts streaking up off screen (s-750), a quiet beat, star glints
    ///    in the sky over the circle (s-300..s-150), then 12 + 16 + 12 heavy bolts with long trails (s, s+70, s+130) and one giant celestial bolt in the centre (s+150):
    ///    flashes, sparks, dust plumes and stone chips, cracks, a broken-edged shockwave, bolts left standing then dissolving, camera shake / hit-stop for the hero hit.
    ///  - Heaven's Piercer: motes pulled into the ballista (s-400), the core flares (s-150), launch flash + puff (s), a big star javelin (2H long, short tail) crosses the
    ///    corridor in 200 ms, then an impact at the corridor's end: sparks, chips, dust, shock ring.
    /// </summary>
    static class AsterionLightCasts
    {
        const float Round = 1f, H = 20f;
        const string Puff = "smoke-puff", Crack = "war-crack", Shock = "war-shock", Scorch = "war-scorch";
        static readonly L.Pal Soot = new L.Pal("AsterionSoot", 0x5A3A28, 0x79513A, 0x9C8672, 0x3A2418, new Color(0.02f, 0.01f, 0.01f));
        internal static readonly L.Pal Bronze = new L.Pal("AsterionBronze", 0xFFD76A, 0xFFE9A8, 0xFFF7E3, 0xB66A22, new Color(0.2f, 0.13f, 0.03f));   // bolt body #FFD76A, rim #B66A22, core #FFF7E3
        internal static readonly L.Pal Ember = new L.Pal("AsterionEmber", 0xFF9A2E, 0xFFC27A, 0xFFF1D6, 0x8A4A1E, new Color(0.3f, 0.14f, 0.03f));     // impact orange
        internal static readonly L.Pal Sky = new L.Pal("AsterionSky", 0x7ED8FF, 0xD2F1FF, 0xF6FCFF, 0x3F6F8D, new Color(0.05f, 0.11f, 0.16f));       // star glints
        static readonly L.Pal Stone = new L.Pal("AsterionStone", 0x9C8672, 0xC9B8A4, 0xE8DCCB, 0x79513A, new Color(0.04f, 0.03f, 0.02f));              // dust / cracks #79513A
        static readonly Color Chip = new Color(0.47f, 0.32f, 0.23f, 1f), SparkC = new Color(1f, 0.75f, 0.35f, 0.95f);

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            if (skill.Id == 0) Arrowfall(at, skill.RadiusTiles * u, strike);
            else Piercer(at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike);
        }

        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }

        /// <summary>Where Asterion's ballista is (its feet + the bow's height), or null when no Asterion is near (the circle is on a hunter, not on the boss).</summary>
        static Monster Boss(Vector2 near)
        {
            Monster best = null; float bd = float.MaxValue;
            foreach (Monster m in Monster.All)
            {
                if (m == null || m.Type != CaveBossLightFx.Asterion) continue;
                float d = (m.Feet - near).sqrMagnitude;
                if (d < bd) { bd = d; best = m; }
            }
            return best;
        }

        static bool Near(Vector2 at, float reach) { HeroController me = LocalPlayer.Hero; return me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach; }

        static void Dust(ClericLightFx fx, float t0, float life, Vector2 off, float size, float rise, float alpha)
        {
            fx.Upright(SkillLightMaterials.Smoke(Puff, Stone, alpha), ClericLightFx.Band.Over, true, t0, t0 + life, size * 0.5f, size * 1.4f, size * 0.5f, size * 1.2f, 1f, off)
              .Floor().Rise(rise).Env(60f, life * 0.6f);
        }

        /// <summary>One falling bolt landing on ground offset `o` at `tLand`: a sharp head with a long trail coming in steep from behind-left, then flash + sparks.</summary>
        static void Bolt(ClericLightFx fx, Vector2 o, float tLand, float fall, float len, float wid, float trail, bool big)
        {
            Vector2 drop = new Vector2(-0.28f, 1f) * (big ? 150f : 120f);
            fx.Upright(L.M(L.Streak, Ember, L.Role.Line), ClericLightFx.Band.Over, false, tLand - fall, tLand, wid * 1.9f, wid * 1.9f, len * 1.1f, len * 1.1f, 0.95f, o + drop, big ? 8 : 6)
              .Turn(15.6f).Move(-drop).Env(30f, 0f);                                                                     // dark orange rim #B66A22: the bolt reads on the beige paving
            fx.Upright(L.M(L.Streak, Bronze, L.Role.Flash), ClericLightFx.Band.Over, false, tLand - fall, tLand, wid, wid, len, len, 1f, o + drop, big ? 9 : 7)
              .Turn(15.6f).Move(-drop).Trail(Bronze, trail, big ? 0.16f : 0.12f).Env(30f, 0f);
            fx.Upright(L.M(L.Core, Bronze, L.Role.Flash), ClericLightFx.Band.Over, false, tLand - fall, tLand, wid * 1.6f, wid * 1.6f, wid * 1.6f, wid * 1.6f, 0.9f, o + drop - drop.normalized * len * 0.45f, big ? 10 : 8)
              .Move(-drop).Env(30f, 0f);                                                                                   // hot point at the head
            fx.Upright(WarriorLightLook.Flash(Ember), ClericLightFx.Band.Over, false, tLand, tLand + (big ? 90f : 55f), wid * 3f, wid * (big ? 14f : 8f), wid * 3f, wid * (big ? 14f : 8f), 0.95f, o + new Vector2(0f, 3f), 9);
            fx.Ground(SkillLightMaterials.Smoke(Scorch, Soot, 0.4f), tLand, tLand + 700f, wid * 2.5f, wid * (big ? 9f : 4.5f), 1f, Round, 0f, 2, o).Env(0f, 380f);   // a dark dent under every hit
            // the bolt left standing in the ground for 300-500 ms, then gone in gold motes
            float stay = big ? 520f : Random.Range(300f, 480f);
            fx.Upright(L.M(L.Streak, Bronze, L.Role.Glyph), ClericLightFx.Band.Over, true, tLand, tLand + stay, wid * 0.8f, wid * 0.8f, len * 0.55f, len * 0.5f, 0.95f, o + new Vector2(len * 0.06f, len * 0.22f), 6)
              .Turn(15.6f).Env(0f, 160f);
        }

        static void Arrowfall(Vector2 at, float r, float s)
        {
            ClericLightFx fx = ClericLightFx.Create("AsterionArrowfall", at, null, s + 900f, 1f);
            // --- the boss: charge, launch flash, volley up (drawn on its own host at the ballista)
            Monster boss = Boss(at);
            if (boss != null)
            {
                Vector2 bow = new Vector2(0f, boss.DrawnHeight * 0.55f);
                ClericLightFx b = ClericLightFx.Create("AsterionVolleyUp", boss.Feet, null, Mathf.Max(400f, s), 1f);
                float tCharge = Mathf.Max(0f, s - 1150f), tLaunch = Mathf.Max(60f, s - 750f);
                b.Upright(WarriorLightLook.Flash(Bronze), ClericLightFx.Band.Over, false, tCharge, tLaunch + 40f, 0.4f * H, 1.2f * H, 0.4f * H, 1.2f * H, 0.85f, bow, 4).Env((tLaunch - tCharge) * 0.7f, 30f);
                for (int i = 0; i < 7; i++)                                                                                   // 28 motes pulled into the ballista
                    b.At(tCharge + i * (tLaunch - tCharge) / 7f, f => { for (int k = 0; k < 4; k++) { Vector2 from = bow + Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.4f) * H; f.Emit(true, f.Anchor + from, (bow - from) * 4.5f, Random.Range(1.4f, 2.4f), L.A(Bronze.Light, 0.95f), 0.25f); } });
                b.Upright(WarriorLightLook.Flash(Bronze), ClericLightFx.Band.Over, false, tLaunch, tLaunch + 60f, 1.65f * H, 1.65f * H, 1.65f * H, 1.65f * H, 0.95f, bow, 8);   // launch flash (V4.1 +25 %)
                b.At(tLaunch, f => MechanicLightBursts.Sparks(f, boss.Feet + bow, 8, 120f, 270f, 140f, SparkC, 0.22f, 3f));   // 8 energy rays thrown back down on release
                b.Upright(SkillLightMaterials.Smoke(Puff, Stone, 0.5f), ClericLightFx.Band.Over, true, tLaunch, tLaunch + 380f, 0.6f * H, 1.6f * H, 0.5f * H, 1.1f * H, 1f, bow - new Vector2(0f, 4f), 3).Rise(14f).Env(40f, 220f);
                for (int i = 0; i < 14; i++)                                                                                  // 14 bolts streaking up off screen
                {
                    float t0 = tLaunch + i * 10f, x = Random.Range(-0.5f, 0.5f) * H;
                    b.Upright(L.M(L.Streak, Bronze, L.Role.Flash), ClericLightFx.Band.Over, false, t0, t0 + 320f, 0.3f * H, 0.3f * H, 1.4f * H, 1.8f * H, 1f, bow + new Vector2(x, 10f), 12)
                      .Move(new Vector2(x * 0.6f, 260f)).Trail(Bronze, 0.3f * H, 0.16f).Env(0f, 60f);
                }
                b.Upright(L.Column(Bronze), ClericLightFx.Band.Over, true, tLaunch, tLaunch + 240f, 0.6f * H, 0.3f * H, 4f * H, 5f * H, 0.85f, bow, 11).Phases(0f, 80f, 1f, 0.4f);   // launch light column
                b.At(tLaunch, f => { if (Near(boss.Feet, 7f * 16f)) CameraFollow.SkillShake(0.08f); });
            }
            // --- warning beat: star glints in the sky over the circle, a sight closing
            fx.Ground(L.M(L.RuneRing, Bronze, L.Role.Arc), 0f, s + 150f, r * 1.6f, r * 2.0f, 0.8f, Round, 30f).Reveal(s * 0.5f).Arc(2.4f, 0f, 2).Env(120f, 140f);
            for (int i = 0; i < 10; i++)
            {
                Vector2 o = Random.insideUnitCircle * r * 0.8f + new Vector2(0f, 70f + Random.Range(0f, 25f));
                float t0 = s - 320f + i * 15f;
                fx.Upright(L.M(L.Star, Sky, L.Role.Flash), ClericLightFx.Band.Over, false, t0, t0 + 200f, 3f, 11f, 3f, 11f, 0.95f, o, 8).Pop(80f).Env(20f, 80f);
            }
            // --- the rain: 12 + 16 + 12 bolts, then the giant celestial bolt in the centre
            int[] waves = { 12, 16, 12 }; float[] waveAt = { 0f, 70f, 130f };
            int bigImpacts = 0;
            for (int w = 0; w < 3; w++)
                for (int i = 0; i < waves[w]; i++)
                {
                    float a = Random.value * Mathf.PI * 2f, d = Mathf.Sqrt(Random.Range(0.04f, 1f)) * r * 0.92f;
                    Vector2 o = new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d;
                    float tLand = s + waveAt[w] + (w == 0 ? Random.Range(0f, 22f) : Random.Range(-18f, 18f));   // nothing lands before the damage instant
                    if (w == 0 && i < 5) tLand = s;   // V4.1: a whole cluster lands exactly on the damage instant                                                                          // the first lands exactly on the damage instant
                    Bolt(fx, o, tLand, Random.Range(100f, 150f), Random.Range(0.75f, 1f) * H, Random.Range(0.19f, 0.26f) * H, Random.Range(0.12f, 0.2f) * H, false);   // V4.1: heads +18 %
                    Vector2 world = at + o;
                    bool plume = bigImpacts < 12 && (i % 3 == 0);
                    if (plume) { bigImpacts++; Dust(fx, tLand + 10f, Random.Range(300f, 450f), o, Random.Range(0.4f, 0.8f) * H, 10f, Random.Range(0.35f, 0.55f)); }
                    fx.At(tLand, f =>
                    {
                        MechanicLightBursts.Sparks(f, world, 5, 70f, 90f, 160f, SparkC, Random.Range(0.12f, 0.22f), 2.4f);
                        if (plume) for (int k = 0; k < 3; k++) f.Emit(false, world, new Vector2(Random.Range(-40f, 40f), Random.Range(30f, 70f)), Random.Range(2f, 3f), Chip, 0.4f);
                    });
                }
            float tBig = s + 150f;
            Bolt(fx, Vector2.zero, tBig, 90f, 1.8f * H, 0.58f * H, 0.35f * H, true);   // V4.1: +30 % wider so it stands out from the plain bolts
            fx.Ground(SkillLightMaterials.Smoke(Crack, Soot, 0.8f), tBig, tBig + 750f, r * 1.3f, r * 1.4f, 1f, Round, 0f, 4).Turn(17f).Env(0f, 420f);   // dark cracks #5A3A28
            fx.Ground(SkillLightMaterials.M(Crack, Ember, L.Role.Flash), tBig, tBig + 260f, r * 1.25f, r * 1.35f, 0.9f, Round, 0f, 5).Turn(17f).Phases(0f, 90f, 1f, 0.3f);
            fx.Ground(SkillLightMaterials.M(Shock, Bronze, L.Role.Line), tBig, tBig + 220f, r * 0.2f, r * 2f / 0.867f, 0.64f, Round, 0f, 6).Env(0f, 120f);   // V4.1: -20 % (read as a buff ring)  // broken-edged shockwave to the rim
            fx.Ground(SkillLightMaterials.M(Shock, Stone, L.Role.Line), tBig + 30f, tBig + 300f, r * 0.3f, r * 2.3f / 0.867f, 0.5f, Round, 0f, 5).Env(0f, 160f);
            for (int i = 0; i < 6; i++) Dust(fx, tBig + 20f + i * 12f, 520f, ClericLightFx.GroundRing(i * 60f * Mathf.Deg2Rad, r * 0.45f), 1.0f * H, 16f, 0.5f);
            for (int i = 0; i < 8; i++) Dust(fx, tBig + 120f + i * 8f, 420f, ClericLightFx.GroundRing((i * 45f + 20f) * Mathf.Deg2Rad, r * 0.9f), 0.7f * H, 8f, 0.45f);   // dust riding the wave out
            fx.At(tBig, f =>
            {
                DungeonLights.Flash(at, new Color(1f, 0.82f, 0.5f), r * 3f, 1.3f, 420f);
                MechanicLightBursts.Sparks(f, at, f.Count(24), 110f, 90f, 360f, SparkC, 0.3f, 3f);
                for (int k = 0; k < 12; k++) { Vector2 d = Random.insideUnitCircle.normalized; f.Emit(false, at + d * 4f, d * Random.Range(50f, 110f) + new Vector2(0f, 40f), Random.Range(2.4f, 3.6f), Chip, 0.55f); }
                f.Puff(false, at, f.Count(18), r * 0.6f, 14f, 3f, 5f, L.A(Stone.Light, 0.6f), 0.7f);
                if (Near(at, r * 1.6f)) CameraFollow.SkillShake(0.22f);
            });
            fx.Upright(WarriorLightLook.Flash(Ember), ClericLightFx.Band.Over, false, s, s + 70f, 0.8f * H, 2.4f * H, 0.8f * H, 2.4f * H, 0.9f, new Vector2(0f, 4f), 9);   // the damage-instant flash
            fx.At(s, f =>
            {
                DungeonLights.Flash(at, new Color(1f, 0.86f, 0.55f), r * 2.2f, 1f, 260f);
                if (Near(at, r)) { CameraFollow.SkillShake(0.3f); GameClock.HitStop(55f); }                                  // the local hero got hit
                else if (Near(at, r * 2f)) CameraFollow.SkillShake(0.12f);
            });
        }

        static void Piercer(Vector2 at, float len, float wid, float dir, float s)
        {
            Vector2 d = Dir(dir), n = new Vector2(-d.y, d.x);
            ClericLightFx fx = ClericLightFx.Create("AsterionPiercer", at, null, s + 900f, 1f);
            Monster boss = Boss(at);
            Vector2 bow = new Vector2(0f, boss != null ? boss.DrawnHeight * 0.5f : 26f) + d * 10f;
            for (int i = 0; i < 8; i++) // star markers lighting up one by one away from the boss (the warning's rhythm)
            {
                float kk = (i + 0.5f) / 8f;
                fx.Ground(L.M(L.Star, Sky, L.Role.Line), s * 0.2f + kk * s * 0.6f, s + 80f, wid * 0.45f, wid * 0.7f, 0.9f, Round, 0f, 3, d * len * kk).Turn(dir).Env(100f, 60f);
            }
            float tPull = Mathf.Max(0f, s - 400f);
            for (int i = 0; i < 6; i++)
                fx.At(tPull + i * 45f, f => { for (int k = 0; k < 4; k++) { Vector2 from = bow + Random.insideUnitCircle.normalized * Random.Range(0.8f, 1.4f) * H; f.Emit(true, f.Anchor + from, (bow - from) * 5f, Random.Range(1.4f, 2.4f), L.A(Bronze.Light, 0.95f), 0.25f); } });
            fx.Upright(WarriorLightLook.Flash(Bronze), ClericLightFx.Band.Over, false, Mathf.Max(0f, s - 150f), s + 40f, 0.5f * H, 1.4f * H, 0.5f * H, 1.4f * H, 0.9f, bow, 6).Env(110f, 30f);   // core flare
            fx.Upright(WarriorLightLook.Flash(Ember), ClericLightFx.Band.Over, false, s, s + 60f, 1.5f * H, 1.5f * H, 1.5f * H, 1.5f * H, 0.95f, bow, 9);                                      // launch flash
            fx.Upright(SkillLightMaterials.Smoke(Puff, Stone, 0.5f), ClericLightFx.Band.Over, true, s, s + 380f, 0.6f * H, 1.6f * H, 0.5f * H, 1.1f * H, 1f, bow - d * 12f, 3).Rise(12f).Env(40f, 220f);
            // the javelin: a big ground-plane head 2H x 0.75H (rim / body / core) with a SHORT tail, crossing the corridor in 200 ms
            const float Fly = 200f;
            Vector2 start = d * 8f;
            Vector2 lift = new Vector2(0f, 8f);   // drawn as standing quads turned along the flight (ground quads of the streak mask read far thinner than their size)
            // a solid elongated star-diamond spearhead (the thin streak mask read as a laser even at 2H): rim #B66A22, body #FFD76A, then the hot streak inside
            fx.Upright(L.M(L.Diamond, Ember, L.Role.Glyph), ClericLightFx.Band.Over, false, s, s + Fly, 0.98f * H, 0.98f * H, 2.2f * H, 2.2f * H, 1f, start + lift, 8).Turn(dir - 90f).Move(d * (len - 8f)).Trail(Bronze, 0.45f * H, 0.1f);
            fx.Upright(L.M(L.Diamond, Bronze, L.Role.Glyph), ClericLightFx.Band.Over, false, s, s + Fly, 0.69f * H, 0.69f * H, 1.8f * H, 1.8f * H, 1f, start + lift, 9).Turn(dir - 90f).Move(d * (len - 8f));
            fx.Upright(L.M(L.Streak, Bronze, L.Role.Flash), ClericLightFx.Band.Over, false, s, s + Fly, 0.4f * H, 0.4f * H, 2.2f * H, 2.2f * H, 0.85f, start + lift, 10).Turn(dir - 90f).Move(d * (len - 8f));
            fx.Ground(L.M(L.Core, Bronze, L.Role.Flash), s, s + Fly, 0.8f * H, 0.8f * H, 1f, Round, 0f, 10, start + d * 1.2f * H).Move(d * (len - 8f));
            fx.Upright(WarriorLightLook.Flash(Bronze), ClericLightFx.Band.Over, false, s, s + Fly, 1.1f * H, 1.1f * H, 1.1f * H, 1.1f * H, 0.9f, start + d * 1.2f * H + new Vector2(0f, 6f), 11).Move(d * (len - 8f));   // the star head glows
            for (int e = -1; e <= 1; e += 2) // two thin sky air streaks along the flight
                fx.Ground(L.M(L.Streak, Sky, L.Role.Line), s, s + Fly + 150f, wid * 0.12f, wid * 0.12f, 0.4f, len / (wid * 0.12f), 0f, 5, d * len * 0.5f + n * wid * 0.45f * e).Turn(dir - 90f).Reveal(Fly).Env(0f, 150f);
            for (int i = 0; i < 6; i++)   // V4.1: short air streaks peeling off both sides as the javelin passes
            {
                float k = (i + 1) / 7f; Vector2 p = at + d * len * k;
                fx.At(s + k * Fly, f => { for (int e = -1; e <= 1; e += 2) f.Emit(false, p + n * e * 6f, n * e * Random.Range(50f, 80f) - d * 20f, Random.Range(1.6f, 2.4f), L.A(Sky.Light, 0.8f), 0.25f); });
            }
            Vector2 end = at + d * len, endOff = d * len;
            float tHit = s + Fly;
            fx.Ground(SkillLightMaterials.M(Shock, Bronze, L.Role.Line), tHit, tHit + 260f, wid * 0.3f, 2f * 16f * 1.4f / 0.867f, 0.9f, Round, 0f, 7, endOff).Env(0f, 140f);
            fx.Upright(WarriorLightLook.Flash(Ember), ClericLightFx.Band.Over, false, tHit, tHit + 90f, 0.8f * H, 2.2f * H, 0.8f * H, 2.2f * H, 0.95f, endOff + new Vector2(0f, 6f), 11);
            fx.Ground(SkillLightMaterials.Smoke(Scorch, Soot, 0.45f), tHit, tHit + 800f, wid * 0.8f, wid * 1.6f, 1f, Round, 0f, 2, endOff).Env(0f, 400f);
            fx.Ground(SkillLightMaterials.M(Crack, Stone, L.Role.Line), tHit, tHit + 600f, wid * 1.1f, wid * 1.2f, 0.6f, Round, 0f, 4, endOff).Turn(dir).Env(0f, 360f);
            for (int i = 0; i < 4; i++) Dust(fx, tHit + i * 15f, 450f, endOff + Random.insideUnitCircle * 8f, 0.8f * H, 14f, 0.5f);
            fx.At(s, f => { if (boss != null && Near(boss.Feet, 7f * 16f)) CameraFollow.SkillShake(0.1f); });
            fx.At(tHit, f =>
            {
                DungeonLights.Flash(end, new Color(1f, 0.85f, 0.55f), len * 0.5f, 1.2f, 360f);
                MechanicLightBursts.Sparks(f, end, f.Count(20), 100f, dir + 180f, 220f, SparkC, 0.28f, 2.8f);
                for (int k = 0; k < 10; k++) { Vector2 q = Random.insideUnitCircle.normalized; f.Emit(false, end, q * Random.Range(40f, 90f) + new Vector2(0f, 30f), Random.Range(2.2f, 3.4f), Chip, 0.5f); }
                f.Puff(false, end, f.Count(16), 14f, 12f, 3f, 5f, L.A(Stone.Light, 0.6f), 0.6f);
                if (Near(end, 3f * 16f)) CameraFollow.SkillShake(0.18f);
            });
            // the hero standing in the corridor at the strike: a heavier kick + hit-stop
            fx.At(s + 40f, f =>
            {
                HeroController me = LocalPlayer.Hero;
                if (me == null || me.IsDead) return;
                Vector2 rel = me.Position - at; float along = Vector2.Dot(rel, d), side = Mathf.Abs(Vector2.Dot(rel, n));
                if (along >= 0f && along <= len && side <= wid * 0.5f)
                {
                    CameraFollow.SkillShake(0.3f); GameClock.HitStop(55f);
                    f.Upright(WarriorLightLook.Flash(Ember), ClericLightFx.Band.Over, false, f.AgeMs, f.AgeMs + 55f, 0.8f * H, 1.8f * H, 0.8f * H, 1.8f * H, 0.95f, rel + new Vector2(0f, 12f), 12);   // pierce flash on the hero
                }
            });
        }
    }
}
