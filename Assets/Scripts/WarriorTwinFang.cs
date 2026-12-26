using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Warrior Twin Fang V4 "Song Trảm Xé Không Gian" (21/12/2026, replaces Flame Cleave in slot 3; concept
    /// docs/reference/warrior-twin-fang/twin-fang-v3-concept-user.png): a swordsman who cuts space itself. 0 crouch, blade to the hip; 1 a rising
    /// cut tears space open (gold-rimmed rift, painted galaxy inside); 2 the reverse cut crosses it into an X (blue rim); 3 space splits into four
    /// pieces that slide apart, a short silence; 4 the blade is down, space snaps shut and every monster of the pack shows its own X at once
    /// (sharp snap sound, light shake). No pull, no black hole. Rifts / shift / shards = TwinFangRiftFx (shaders), the rest on the ClericLightFx
    /// toolkit. Beats sit on the SkillTable step times (cut A, cut B, snap; shift = cut B + 0.2 s); the Animal greatsword plays the pose on the
    /// same times (HeroController.PlayTwinFang). Sound: ElevenLabs cues from the concept board (rift cut / cross cut / shift / snap cut). Render only.
    /// </summary>
    public static class WarriorTwinFang
    {
        public const string Id = "warrior.twin-fang";
        // Hero body height as DRAWN on this map (Sunshore / Sweet Citadel draw units 1.5x, MapUnitScale): FX sizes follow the hero.
        static float H { get { return WarriorLightLook.H * MapUnitScale.Current; } }

        // Concept colours: honey gold first cut, sapphire blue second cut, near-white cores.
        public static readonly ClericLightLook.Pal Gold = new ClericLightLook.Pal("TwinGold", 0xF2B13C, 0xFFD978, 0xFFFBEA, 0xB8791F, new Color(0.5f, 0.33f, 0.08f));
        public static readonly ClericLightLook.Pal Blue = new ClericLightLook.Pal("TwinBlue", 0x4C9BF5, 0xA8DCFF, 0xF3FBFF, 0x2F5FB8, new Color(0.12f, 0.25f, 0.5f));

        const string Sfx = "skills/warrior/twin-fang-";
        static readonly string[] Cues = { "rift-cut", "cross-cut", "shift", "snap-cut" };
        static readonly float[] CueVolume = { 0.85f, 0.9f, 0.6f, 1f };

        /// <summary>Decodes the 8 clips ahead of the first cast (no hitch on the first slash).</summary>
        public static void Preload()
        {
            foreach (string c in Cues) { GameSfx.Warm(Sfx + c + "-a"); GameSfx.Warm(Sfx + c + "-b"); }
        }

        public static void Cast(SkillContext ctx)
        {
            HeroController hero = ctx.Body.Hero;
            var fin = new List<bool>();
            List<float> hits = WarriorLightSkills.StrikeTimes(ctx.Def, fin);
            float tA = At(hits, 0, 320f), tB = At(hits, 1, 520f), tSnap = At(hits, 2, 970f), tShift = tB + 200f;
            SkillEffect snapFx = ctx.Def.Effects[ctx.Def.Effects.Length - 1];
            float dim = ClericLightFx.DimFor(hero, null);
            if (hero != null) hero.PlayTwinFang(tA, tB, tSnap);

            var fx = ClericLightFx.Create("TwinFang", ctx.Feet, null, tSnap + 700f, dim);
            Vector2 dir = ctx.Dir;
            // The X stands in the SCREEN plane in front of the hero (concept panels 1-2): span along the screen horizontal toward the facing,
            // height from the ground to above the head. Facing up / down: span to the right.
            Vector2 ax = new Vector2(Mathf.Abs(dir.x) < 0.35f ? 1f : Mathf.Sign(dir.x), 0f);
            Vector2 cg = dir * SkillTable.TwinFangCrossTiles * ctx.Units;      // ground point of the crossing = centre of the snap's circle (gameplay)
            float half = 1.85f * H, lowH = 0.05f * H, highH = 3f * H, midH = (lowH + highH) * 0.5f;
            Vector2 hitAt = Flat(cg, midH);
            Vector2 aFrom = Flat(cg - ax * half, lowH), aTo = Flat(cg + ax * half, highH);
            Vector2 bFrom = Flat(cg - ax * half, highH), bTo = Flat(cg + ax * half, lowH);
            float snapR = snapFx.Radius * ctx.Units;

            // Rifts with the galaxy inside, the four-piece shift, the hanging shards (shader pieces, TwinFangRiftFx)
            TwinFangRiftFx.Play(ctx.Feet,
                new TwinFangRiftFx.Cut { From = aFrom, To = aTo, Rim = new Color(1f, 0.72f, 0.24f), Open0 = 0.35f, Open1 = 1f },
                new TwinFangRiftFx.Cut { From = bFrom, To = bTo, Rim = new Color(0.36f, 0.66f, 1f), Open0 = 0.35f, Open1 = 1f },
                1.3f * H, tA, tB, tShift, tSnap, dim);

            // 0. Ready: crouch + blade drawn to the hip (combo swings, HeroController.Animation); gold light gathers on the blade, dust at the feet
            fx.At(0f, f => UltimateFx.Dust(f.Anchor - ax * 4f, f.Own ? 6 : 2, 8f));
            WarriorGrandFx.Charge(fx, 30f, tA - 60f, Flat(-ax * 0.35f * H, 0.3f * H), 1f * H, Gold);

            // 1. Rift cut (0.00 s): the blade's bright gold edge runs up the diagonal, tearing space open behind it
            fx.At(tA - 60f, f => Play(0, dim));
            WarriorGrandFx.Slash(fx, Cut3(cg - ax * half, lowH, cg + ax * half, highH), tA - 90f, 90f, 200f, 0.2f * H, Gold, 1f, RibbonSort.Over, 6, upright: true);
            StarsAlong(fx, tA, aFrom, aTo, Gold, 10);
            WarriorGrandFx.Impact(fx, tA, hitAt, 1.2f * H, Gold, 10);
            fx.At(tA, f =>
            {
                MechanicLightBursts.Sparks(f, f.Anchor + hitAt, f.Own ? 16 : 4, 190f, ax.x > 0 ? 35f : 145f, 70f, Gold.Light, 0.34f, 1.9f);
                WarriorLightLook.Punch(ctx.Body.IsLocal, 40f, 0.22f, 0.2f);
            });
            WarriorLightSkills.SplitPulses(fx, Id, tA, Fin(fin, 0), hitAt, Gold, 14f);

            // 2. Cross cut (+0.20 s): the blue edge comes down across it, a white flare where the two rifts cross
            fx.At(tB - 60f, f => Play(1, dim));
            WarriorGrandFx.Slash(fx, Cut3(cg - ax * half, highH, cg + ax * half, lowH), tB - 90f, 90f, 220f, 0.22f * H, Blue, 1f, RibbonSort.Over, 7, upright: true);
            StarsAlong(fx, tB, bFrom, bTo, Blue, 12);
            WarriorGrandFx.Impact(fx, tB, hitAt, 1.7f * H, Blue, 12);
            fx.Upright(WarriorLightLook.Flash(Blue), ClericLightFx.Band.Over, false, tB, tB + 200f, 0.5f * H, 1.3f * H, 0.5f * H, 1.3f * H, 0.95f, hitAt, 8);
            fx.At(tB, f =>
            {
                MechanicLightBursts.Sparks(f, f.Anchor + hitAt, f.Own ? 18 : 5, 210f, ax.x > 0 ? -35f : 215f, 80f, Blue.Light, 0.34f, 2f);
                WarriorLightLook.Punch(ctx.Body.IsLocal, 55f, 0.32f, 0.3f, 0.03f);
            });
            WarriorLightSkills.SplitPulses(fx, Id, tB, Fin(fin, 1), hitAt, Blue, 16f);

            // 3. Shift (+0.40 s): space splits into four pieces that slide apart (TwinFangRiftFx) - a short silence, only the glass creak
            fx.At(tShift - 20f, f => Play(2, dim));

            // 4. Residual cut (+0.65 s): the blade is down, space snaps shut and every monster of the pack shows its own gold / blue X at once.
            //    Targets are picked just before the damage step (a monster killed by it would already be dying).
            var marked = new List<Monster>();
            fx.At(tSnap - 30f, f =>
            {
                Vector2 c = ctx.Feet + cg;
                foreach (Monster m in Monster.All)
                    if (m != null && !m.IsDying && (m.Feet - c).sqrMagnitude <= snapR * snapR) marked.Add(m);
                Play(3, dim);
            });
            fx.At(tSnap, f =>
            {
                foreach (Monster m in marked) if (m != null) ResidualX(m.Feet, dim);
                WarriorLightLook.Punch(ctx.Body.IsLocal, 50f, 0.28f, 0.15f, 0.03f);   // a light shake (V4: "rung màn hình nhẹ")
            });
            WarriorLightSkills.SplitPulses(fx, Id, tSnap, Fin(fin, 2), hitAt, Gold, 14f);
        }

        /// <summary>The residual X on one monster: a gold and a blue cut crossing over its body, a white star at the crossing, sparks.</summary>
        static void ResidualX(Vector2 feet, float dim)
        {
            var fx = ClericLightFx.Create("TwinFangMark", feet, null, 520f, dim);
            float s = 1.05f * H, h = 0.6f * H;
            Vector2 at = new Vector2(0f, h);
            WarriorGrandFx.Slash(fx, Cut3(new Vector2(-s, 0f), h - s * 0.8f, new Vector2(s, 0f), h + s * 0.8f), 0f, 45f, 260f, 0.26f * H, Gold, 1f, RibbonSort.Over, 2, upright: true);
            WarriorGrandFx.Slash(fx, Cut3(new Vector2(-s, 0f), h + s * 0.8f, new Vector2(s, 0f), h - s * 0.8f), 20f, 45f, 270f, 0.26f * H, Blue, 1f, RibbonSort.Over, 3, upright: true);
            fx.Upright(WarriorLightLook.Flash(Gold), ClericLightFx.Band.Over, false, 20f, 190f, 0.3f * H, 1f * H, 0.3f * H, 1f * H, 0.95f, at, 5);
            fx.At(25f, f =>
            {
                MechanicLightBursts.Sparks(f, f.Anchor + at, f.Own ? 10 : 3, 160f, 90f, 360f, Gold.Light, 0.3f, 1.7f);
                MechanicLightBursts.Sparks(f, f.Anchor + at, f.Own ? 6 : 2, 140f, 90f, 360f, Blue.Light, 0.28f, 1.5f);
            });
        }

        /// <summary>A straight cut between two (ground point, height) ends as a ribbon path (ground + height on the 2.5D / 3D maps).</summary>
        static ArcRibbonFx.PathFn Cut3(Vector2 g0, float h0, Vector2 g1, float h1) { return ArcRibbonFx.Line3(ArcRibbonFx.P(g0, 1f, h0), ArcRibbonFx.P(g1, 1f, h1)); }

        static float At(List<float> t, int i, float fallback) { return t.Count > i ? t[i] : fallback; }
        static bool Fin(List<bool> f, int i) { return f.Count > i && f[i]; }

        /// <summary>A path point in the flat "ground + height" offset the Upright quads / impacts use.</summary>
        static Vector2 Flat(Vector2 ground, float height) { return new Vector2(ground.x, ground.y * ClericLightFx.Squash + height); }

        /// <summary>4-point twinkles strewn along a cut right after it passes (the concept's sparkle stars).</summary>
        static void StarsAlong(ClericLightFx fx, float t, Vector2 from, Vector2 to, ClericLightLook.Pal p, int n)
        {
            n = fx.Count(n);
            for (int i = 0; i < n; i++)
            {
                float u = (i + Random.value) / n;
                Vector2 at = Vector2.Lerp(from, to, u) + Random.insideUnitCircle * 0.3f * H;
                float t0 = t - 40f + u * 90f, s = Random.Range(0.14f, 0.32f) * H;
                fx.Upright(WarriorLightLook.Spark(p), ClericLightFx.Band.Over, false, t0, t0 + Random.Range(300f, 560f), s * 0.3f, s, s * 0.3f, s, 0.95f, at, 6).Kind(LayerKind.Detail);
            }
        }

        /// <summary>`n` twinkles popping at random spots within `spread` of `at` between t0 and t1.</summary>
        static void Stars(ClericLightFx fx, float t0, float t1, Vector2 at, float spread, ClericLightLook.Pal p, int n, float minS, float maxS)
        {
            n = fx.Count(n);
            for (int i = 0; i < n; i++)
            {
                float ts = Mathf.Lerp(t0, t1, Random.value), s = Random.Range(minS, maxS) * H;
                Vector2 q = at + Random.insideUnitCircle * spread;
                fx.Upright(WarriorLightLook.Spark(p), ClericLightFx.Band.Over, false, ts, ts + Random.Range(260f, 420f), s * 0.3f, s, s * 0.3f, s, 0.9f, q, 6).Kind(LayerKind.Detail);
            }
        }

        static readonly float[] LastAt = new float[4];
        static readonly int[] LastVariant = new int[4];

        /// <summary>One cue, a / b alternating; strangers silent, party quieter, 120 ms lock so two Warriors do not stack the same clip.</summary>
        static void Play(int cue, float dim)
        {
            if (!NetMode.RendersFx || dim < 0.6f) return;
            if (Time.unscaledTime - LastAt[cue] < 0.12f) return;
            LastAt[cue] = Time.unscaledTime;
            int v = LastVariant[cue] = 1 - LastVariant[cue];
            GameSfx.Play(Sfx + Cues[cue] + (v == 0 ? "-a" : "-b"), CueVolume[cue] * (dim >= 0.99f ? 1f : 0.5f), 0.05f);
        }
    }
}
