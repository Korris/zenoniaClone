using UnityEngine;
using ZenoniaProto.Rpg;
using L = ZenoniaProto.ClericLightLook;

namespace ZenoniaProto
{
    /// <summary>
    /// The five Aegis Arbiter skill timelines (Hall of Judgement boss, 05/12/2026; user: "làm skill boss luôn", WantedSkillTable.AegisArbiter): shaders / meshes / particles
    /// only (ClericLightFx toolkit, docs/sprite-rules.md: no sprite frames), the hall's own palette: judgement gold + verdict violet with an ivory core. Every piece is timed off
    /// `strike` = local ms from now to the server's strike instant (CaveBossLightFx), so the impact always lands on the skill table's TelegraphMs, never on a number of its own.
    ///  - Verdict Slash: gold rune strokes gather over the cone, then a fan of light blades sweeps across it in 90 ms (left to right, a mesh trail on the leading edge).
    ///  - Divine Sentence: judgement diamonds light up along the line away from the boss; at the strike a white-gold blade of light runs its length, sword glyphs stab up along it.
    ///  - Weight of Sin: a scale sigil turns over the boss while the judged half glows violet; at the strike violet columns crash down over that half and a shockwave runs out.
    ///  - Rain of Judgement (one timeline per circle): a rune seal draws itself, a sword of light drops out of the sky and lands at the strike, ring burst + sparks.
    ///  - Final Verdict: three rune rings + a star sigil fill the hall; at the strike gold / violet columns burst everywhere outside the safe lane, double shockwave, camera kick.
    /// </summary>
    static class AegisArbiterLightCasts
    {
        const float Round = 1f;
        internal static readonly L.Pal Gold = new L.Pal("ArbiterGold", 0xF2CF74, 0xFFEDB8, 0xFFFBEB, 0x9A7330, new Color(0.18f, 0.13f, 0.03f));
        internal static readonly L.Pal Lane = new L.Pal("ArbiterLane", 0x16C9AE, 0x9FF2E2, 0xEFFFFB, 0x0D7A6A, new Color(0.02f, 0.14f, 0.12f));
        internal static readonly L.Pal Verdict = new L.Pal("ArbiterVerdict", 0xB98CF5, 0xE6D6FF, 0xFFF9FF, 0x5E3F9A, new Color(0.13f, 0.07f, 0.22f));

        public static void Play(WantedSkillDef skill, Vector2 at, float dir, float strike)
        {
            float u = WantedSkillArea.TileUnits;
            switch (skill.Id)
            {
                case 0: Slash(at, skill.RadiusTiles * u, dir, skill.AngleDeg, strike); break;
                case 1: Sentence(at, skill.LengthTiles * u, skill.WidthTiles * u, dir, strike); break;
                case 2: WeightOfSin(at, skill.RadiusTiles * u, dir, strike); break;
                case 3: RainSword(at, skill.RadiusTiles * u, strike); break;
                default: FinalVerdict(at, skill.RadiusTiles * u, dir, skill.SafeArcDeg, strike); break;
            }
        }

        static Vector2 Dir(float deg) { return new Vector2(Mathf.Cos(deg * Mathf.Deg2Rad), Mathf.Sin(deg * Mathf.Deg2Rad)); }

        /// <summary>Particles flying out over an arc of `spanDeg` round `centerDeg` only (never over a safe half / lane).</summary>
        static void Sparks(ClericLightFx f, Vector2 at, float centerDeg, float spanDeg, float r, L.Pal p)
        {
            for (int i = 0; i < 28; i++)
            {
                Vector2 d = Dir(centerDeg + Random.Range(-0.5f, 0.5f) * spanDeg);
                f.Emit(true, at + d * r * Random.Range(0.2f, 0.85f), d * Random.Range(50f, 100f), Random.Range(2.8f, 4.6f), L.A(p.Light, 0.95f), Random.Range(0.4f, 0.65f));
            }
        }

        static void Impact(Vector2 at, float reach, Color light, float lightRadius, float intensity, float shake)
        {
            DungeonLights.Flash(at, light, lightRadius, intensity, 520f);
            HeroController me = LocalPlayer.Hero;
            if (me != null && !me.IsDead && (me.Position - at).sqrMagnitude <= reach * reach) CameraFollow.SkillShake(shake);
        }

        /// <summary>Verdict Slash: the sweep crosses the cone in the 90 ms around the strike, blade by blade, the leading blade dragging a gold mesh trail.</summary>
        static void Slash(Vector2 at, float r, float dir, float angle, float s)
        {
            L.Pal g = Gold, v = Verdict;
            ClericLightFx fx = ClericLightFx.Create("ArbiterSlash", at, null, s + 700f, 1f);
            for (int i = 0; i < 5; i++) // rune strokes gathering over the cone during the warning
            {
                float a = dir + (i - 2f) * angle / 5f;
                fx.Ground(L.M(L.Streak, v, L.Role.Line), s * 0.3f + i * 40f, s + 40f, r * 0.1f, r * 0.14f, 0.7f, 6f, 0f, 3, Dir(a) * r * 0.55f).Turn(a - 90f).Env(140f, 50f);
            }
            const int Blades = 15; // ChatGPT review 7,4: "a big gold-white sword arc over the whole 120 deg, dark violet edge, 0.25-0.35 s"
            for (int i = 0; i < Blades; i++) // the sweep: each blade flashes in turn from one edge to the other and holds ~320 ms
            {
                float k = i / (Blades - 1f), a = dir - angle * 0.5f + angle * k, t0 = s - 45f + k * 90f;
                fx.Ground(L.M(L.Streak, g, L.Role.Flash), t0, t0 + 320f, r * 0.22f, r * 0.26f, 1f, 4.2f, 0f, 6, Dir(a) * r * 0.52f).Turn(a - 90f).Phases(0f, 160f, 1f, 0.5f);
                fx.Ground(L.M(L.Streak, v, L.Role.Line), t0 + 10f, t0 + 300f, r * 0.08f, r * 0.1f, 0.95f, 3f, 0f, 7, Dir(a) * r * 0.93f).Turn(a).Phases(0f, 140f, 1f, 0.5f); // violet crescent rim
            }
            fx.Upright(L.M(L.Core, g, L.Role.Flash), ClericLightFx.Band.Over, false, s - 50f, s + 120f, 6f, 10f, 6f, 10f, 0.9f, Dir(dir - angle * 0.5f) * r * 0.85f)
              .Move(Dir(dir + angle * 0.5f) * r * 0.85f - Dir(dir - angle * 0.5f) * r * 0.85f).Trail(g, 9f, 0.18f); // the sword tip, trailing the arc
            fx.Ground(L.M(L.Band, g, L.Role.Fill), s - 60f, s + 360f, r * 0.9f, r * 1.9f, 0.3f, Round, 0f, 2, Dir(dir) * r * 0.6f).Env(80f, 220f).Kind(LayerKind.Glow); // ChatGPT V2: 30 % less glare at the source
            fx.At(s, f =>
            {
                Impact(at + Dir(dir) * r * 0.5f, r * 1.1f, new Color(1f, 0.9f, 0.6f), r * 1.8f, 1.1f, 0.2f);
                for (int i = 0; i < 18; i++)
                {
                    Vector2 d = Dir(dir + Random.Range(-angle * 0.5f, angle * 0.5f));
                    f.Emit(true, at + d * r * Random.Range(0.4f, 0.95f), d * Random.Range(40f, 90f), Random.Range(2.6f, 4.2f), L.A(Random.value < 0.6f ? g.Light : v.Light, 0.95f), Random.Range(0.3f, 0.5f));
                }
            });
        }

        /// <summary>Divine Sentence: diamonds light up along the 2 x 12 line; at the strike a long blade of light runs out and sword glyphs stab up along it.</summary>
        static void Sentence(Vector2 at, float len, float wid, float dir, float s)
        {
            L.Pal g = Gold, v = Verdict;
            ClericLightFx fx = ClericLightFx.Create("ArbiterSentence", at, null, s + 900f, 1f);
            Vector2 d = Dir(dir);
            for (int i = 0; i < 10; i++)
            {
                float k = (i + 0.5f) / 10f;
                fx.Ground(L.M(L.Diamond, g, L.Role.Line), s * 0.25f + k * s * 0.6f, s + 80f, wid * 0.5f, wid * 0.75f, 0.85f, Round, 0f, 3, d * len * k).Turn(dir).Env(110f, 60f);
            }
            fx.Ground(L.M(L.Streak, v, L.Role.Line), s * 0.3f, s + 160f, wid * 0.4f, wid * 0.4f, 0.65f, len / (wid * 0.4f), 0f, 2, d * len * 0.5f).Turn(dir - 90f).Reveal(s * 0.6f).Env(100f, 120f);
            fx.Ground(L.M(L.Streak, g, L.Role.Flash), s - 60f, s + 300f, wid * 1.5f, wid * 1.7f, 1f, len / (wid * 1.6f), 0f, 6, d * len * 0.5f).Turn(dir - 90f).Reveal(60f).Phases(60f, 240f, 1f, 0.45f); // core ~55 % of the width (ChatGPT review)
            fx.Ground(L.M(L.Streak, g, L.Role.Fill), s - 40f, s + 360f, wid * 2.6f, wid * 2.8f, 0.6f, len / (wid * 2.7f), 0f, 5, d * len * 0.5f).Turn(dir - 90f).Env(60f, 200f).Kind(LayerKind.Glow);   // glow over the whole 2 tiles
            Vector2 n = new Vector2(-d.y, d.x);
            for (int e = -1; e <= 1; e += 2) // violet energy running along both edges
                fx.Ground(L.M(L.Streak, v, L.Role.Line), s - 30f, s + 280f, wid * 0.35f, wid * 0.35f, 0.95f, len / (wid * 0.35f), 0f, 6, d * len * 0.5f + n * wid * 0.5f * e).Turn(dir - 90f).Reveal(90f).Phases(0f, 200f, 1f, 0.45f);
            for (int i = 0; i < 6; i++)
            {
                float k = 0.15f + i * 0.15f, t0 = s + i * 35f;
                Vector2 o = d * len * k;
                fx.Upright(L.M(L.Sword, g, L.Role.Glyph), ClericLightFx.Band.Over, true, t0, t0 + 460f, 7f, 10f, 10f, 24f, 1f, o).Pop(120f).Phases(0f, 170f, 1f, 0.6f);
                fx.At(t0 + 20f, f => f.Ring(false, at + o, 6, 36f, 2.2f, 3.6f, L.A(g.Light, 0.95f), 0.4f));
            }
            fx.At(s, f => Impact(at + d * len * 0.5f, len * 0.6f, new Color(1f, 0.92f, 0.7f), len * 0.8f, 1.25f, 0.24f));
        }

        /// <summary>Weight of Sin: a scale sigil turns over the boss while the judged half (opposite the safe half, `dir` = the safe half's centre) glows violet;
        /// at the strike violet columns crash down over the judged half and a shockwave runs out to the rim.</summary>
        static void WeightOfSin(Vector2 at, float r, float dir, float s)
        {
            L.Pal g = Gold, v = Verdict;
            ClericLightFx fx = ClericLightFx.Create("ArbiterWeightOfSin", at, null, s + 1000f, 1f);
            float judged = dir + 180f;
            fx.Ground(L.M(L.Compass, g, L.Role.Line), 0f, s + 150f, r * 0.3f, r * 0.42f, 0.85f, Round, 35f).Reveal(500f).Env(150f, 150f);
            fx.Ground(L.M(L.SigilHex, v, L.Role.Line), s * 0.3f, s + 150f, r * 0.18f, r * 0.26f, 0.85f, Round, -50f).Env(200f, 120f);
            for (int i = 0; i < 7; i++) // violet glyphs lighting over the judged half, nearer first
            {
                float a = judged + (i - 3f) * 24f, rr = r * (0.35f + 0.08f * (i % 3));
                fx.Ground(L.M(L.Rune, v, L.Role.Glyph), s * 0.35f + i * 50f, s + 80f, r * 0.08f, r * 0.11f, 0.8f, Round, 0f, 3, Dir(a) * rr).Env(160f, 60f);
            }
            for (int i = 0; i < 27; i++) // the verdict: columns over the whole judged half (3 rings x 9), ChatGPT review: the half must blaze 0.3-0.5 s
            {
                float a = judged + ((i % 9) - 4f) * 20f, rr = r * (0.25f + 0.3f * (i / 9));
                fx.Upright(L.Column(i % 3 == 0 ? g : v), ClericLightFx.Band.Over, true, s + (i % 9) * 8f, s + 460f + (i % 9) * 8f, 10f, 14f, 46f, 38f, 0.95f, Dir(a) * rr).Phases(0f, 220f, 1f, 0.45f);
            }
            for (int i = 0; i < 5; i++) // ground flashes spread over the judged half
                fx.Upright(L.M(L.Core, i % 2 == 0 ? v : g, L.Role.Flash), ClericLightFx.Band.Over, false, s + i * 25f, s + 380f, 30f, 80f, 20f, 50f, 0.85f, Dir(judged + (i - 2f) * 36f) * r * 0.55f);
            fx.Upright(L.M(L.Core, v, L.Role.Flash), ClericLightFx.Band.Over, false, s, s + 260f, 18f, 60f, 18f, 60f, 0.9f, Dir(judged) * r * 0.5f);
            // no full ring / particle burst: the safe half must show nothing that looks like damage (ChatGPT review); sparks fly only over the judged half
            fx.At(s, f => { Impact(at + Dir(judged) * r * 0.5f, r * 1.05f, new Color(0.75f, 0.6f, 1f), r * 2f, 1.4f, 0.3f); Sparks(f, at, judged, 170f, r, v); });
        }

        /// <summary>Rain of Judgement, one circle: a rune seal draws itself and turns; a sword of light drops from the sky and lands exactly at the strike.</summary>
        static void RainSword(Vector2 at, float r, float s)
        {
            L.Pal g = Gold, v = Verdict;
            ClericLightFx fx = ClericLightFx.Create("ArbiterRain", at, null, s + 800f, 1f);
            fx.Ground(L.M(L.RuneRing, g, L.Role.Arc), 0f, s + 120f, r * 0.6f, r * 2.05f, 0.85f, Round, 45f).Reveal(400f).Arc(2.6f, 0f, 2).Env(120f, 140f);
            fx.Ground(L.M(L.SigilStar, v, L.Role.Line), s * 0.3f, s + 100f, r * 0.8f, r * 1.3f, 0.75f, Round, -70f).Env(200f, 100f);
            const float Fall = 260f, Drop = 90f; // the sword falls the last 260 ms, from 90 units above its landing spot
            fx.Upright(L.M(L.Sword, g, L.Role.Glyph), ClericLightFx.Band.Over, true, s - Fall, s, 19f, 19f, 48f, 48f, 1f, new Vector2(0f, Drop))
              .Move(new Vector2(0f, -Drop)).Trail(g, 7f, 0.12f).Env(60f, 0f);                    // falling: its life ends on the ground at the strike
            fx.Upright(L.M(L.Sword, g, L.Role.Glyph), ClericLightFx.Band.Over, true, s, s + 380f, 19f, 19f, 48f, 42f, 1f, Vector2.zero).Env(0f, 220f); // planted (60 % bigger after ChatGPT's review)
            fx.At(s + 10f, f => { for (int i = 0; i < 10; i++) { Vector2 dd = Random.insideUnitCircle.normalized; f.Emit(false, at + dd * r * 0.3f, dd * Random.Range(40f, 80f), Random.Range(2.4f, 4f), L.A(i % 2 == 0 ? g.Light : v.Light, 0.95f), Random.Range(0.3f, 0.5f)); } }); // shards
            fx.Upright(L.Column(v), ClericLightFx.Band.Over, true, s - 80f, s + 240f, 10f, 14f, 60f, 50f, 0.9f, Vector2.zero).Phases(80f, 220f, 0.5f, 0.4f);
            fx.Upright(L.M(L.Core, g, L.Role.Flash), ClericLightFx.Band.Over, false, s, s + 180f, 12f, 32f, 12f, 32f, 0.9f, new Vector2(0f, 8f));
            fx.Ground(L.M(L.Band, g, L.Role.Line), s, s + 360f, r * 0.4f, r * 2.4f, 1f, Round).Phases(0f, 150f, 1f, 0.5f);
            fx.At(s, f => { Impact(at, r * 1.2f, new Color(1f, 0.88f, 0.6f), r * 3f, 1f, 0.14f); f.Ring(true, at, 12, 60f, 2.4f, 4f, L.A(g.Light, 0.95f), 0.5f); });
        }

        /// <summary>Final Verdict (enrage): rune rings and a star sigil fill the hall while sword glyphs circle; at the strike columns burst everywhere outside the
        /// safe lane, a double shockwave runs past the rim, the hall flashes, the camera kicks.</summary>
        static void FinalVerdict(Vector2 at, float r, float dir, float safeDeg, float s)
        {
            L.Pal g = Gold, v = Verdict;
            ClericLightFx fx = ClericLightFx.Create("ArbiterFinalVerdict", at, null, s + 1200f, 1f);
            fx.Ground(L.M(L.RuneRing, g, L.Role.Arc), 0f, s + 200f, r * 1.5f, r * 1.95f, 0.85f, Round, 18f).Reveal(800f).Arc(1.8f, 0f, 3).Env(150f, 160f);
            fx.Ground(L.M(L.RuneRing, v, L.Role.Line), 150f, s + 200f, r * 0.95f, r * 1.3f, 0.75f, Round, -30f).Reveal(700f).Env(150f, 160f);
            fx.Ground(L.M(L.Compass, g, L.Role.Line), 300f, s + 200f, r * 0.45f, r * 0.65f, 0.75f, Round, 45f).Reveal(600f).Env(150f, 160f);
            fx.Ground(L.M(L.SigilStar, v, L.Role.Line), s * 0.45f, s + 240f, r * 0.2f, r * 0.4f, 0.9f, Round, -55f).Env(250f, 150f);
            for (int i = 0; i < 10; i++) // sword glyphs circling over the rings while it charges
            {
                Vector2 o = Dir(i * 36f) * r * 0.5f;
                fx.Upright(L.M(L.Sword, g, L.Role.Glyph), ClericLightFx.Band.Over, true, s * 0.35f + i * 30f, s + 60f, 5f, 6f, 12f, 15f, 0.85f, o).Pop(160f).Env(160f, 60f).Kind(LayerKind.Detail);
            }
            for (int i = 0; i < 64; i++) // columns over the WHOLE danger area outside the safe lane (4 rings x 16), ChatGPT review: the rim alone read as a buff
            {
                int ring = i / 16, j = i % 16;
                float a = dir + 180f + (j - 7.5f + (ring % 2) * 0.5f) * (360f - safeDeg) / 16f;
                if (Mathf.Abs(Mathf.DeltaAngle(a, dir)) < safeDeg * 0.5f + 6f) continue;
                float rr = r * (0.18f + 0.24f * ring);
                fx.Upright(L.Column(j % 2 == 0 ? g : v), ClericLightFx.Band.Over, true, s + ring * 30f + j * 4f, s + 420f + ring * 30f + j * 4f, 12f, 17f, 57f, 47f, 0.95f, Dir(a) * rr).Phases(0f, 200f, 1f, 0.45f); // 30 % bigger than Weight of Sin's (ChatGPT V2)
            }
            fx.Ground(L.M(L.Band, v, L.Role.Line), s + 120f, s + 650f, r * 0.6f, r * 2.5f, 0.65f, Round).Phases(0f, 120f, 1f, 0.4f);
            fx.Upright(L.M(L.Core, g, L.Role.Flash), ClericLightFx.Band.Over, false, s, s + 280f, 20f, 70f, 20f, 70f, 0.95f, new Vector2(0f, 20f));
            L.Pal teal = Lane;
            for (int e = -1; e <= 1; e += 2) // the safe lane's two borders in teal, held from mid-warning until after the hit (ChatGPT V2)
            {
                float a = dir + e * safeDeg * 0.5f;
                fx.Ground(L.M(L.Streak, teal, L.Role.Line), s * 0.5f, s + 320f, r * 0.08f, r * 0.08f, 0.95f, 12f, 0f, 7, Dir(a) * r * 0.5f).Turn(a).Env(160f, 120f);
            }
            fx.At(s, f => { Impact(at, r * 1.1f, new Color(1f, 0.9f, 0.7f), r * 2.6f, 1.6f, 0.38f); Sparks(f, at, dir + 180f, 360f - safeDeg - 12f, r, g); }); // nothing over the safe lane
            fx.At(s + 90f, f => Sparks(f, at, dir + 180f, 360f - safeDeg - 12f, r, v));
        }
    }
}
