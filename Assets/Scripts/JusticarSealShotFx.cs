using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Veilbound Justicar's ranged attack "Seal of Condemnation" (05/12/2026; user: "cái tia đánh của nó nhìn bình thường quá có cách nào làm đẹp hơn ko", and
    /// "đòn đánh xa của các quái vật đánh xa không giống nhau nha": its own look, not the shared particle comet of the spore / thorn / cog shots). Design by ChatGPT
    /// (Tan Pham, chat "Review cảm giác đòn đánh"): a hollow gold-rimmed diamond seal with a violet rune, rolling about its flight line (540 deg/s) while it flies
    /// straight; two thin ribbons (violet + gold) twist round the line behind it (ArcRibbonFx, a helix path whose head follows the shot and stops where it ends);
    /// a few rune motes left behind. On a hit (or a wall) the seal shatters: white-violet flash, gold shards, rune motes; out of range it just dissolves.
    /// Wind-up at the hand (Charge): gold motes drawn in, the seal opens 0.1 -> 0.5 H, tightens to 0.4 H, white flash as it leaves. Shaders + mesh + particles,
    /// no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's. Client / offline only (the server never builds it).
    /// </summary>
    public sealed class JusticarSealShotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 11f;              // drawn at the height of her hands / the hero's chest above the ground line it flies on (the comet's 6 sat at her hem)
        const float SpinDegPerSec = 540f, HelixR = 0.18f * H, RibbonW = 3f, TailMs = 170f;
        static readonly ClericLightLook.Pal Violet = new ClericLightLook.Pal("JustVerdict", 0xA23DE0, 0xD9A8F5, 0xFFF4FF, 0x5E2A86, new Color(0.3f, 0.12f, 0.45f));
        static readonly ClericLightLook.Pal DeepViolet = new ClericLightLook.Pal("JustDeep", 0x4E2072, 0x7A3FA8, 0xB98CE0, 0x2E1145, new Color(0.08f, 0.02f, 0.12f)); // dark outline: the gold rim sank into the pale floor (review r1)
        static readonly ClericLightLook.Pal Bronze = new ClericLightLook.Pal("JustBronze", 0x8A6424, 0xB98A3A, 0xE8C766, 0x553A12, new Color(0.1f, 0.07f, 0.02f)); // dark rim under the gold strand (review r2)
        static readonly ClericLightLook.Pal Gold = new ClericLightLook.Pal("JustGold", 0xE8C766, 0xFFEBA8, 0xFFFDF0, 0x9A7A2E, new Color(0.38f, 0.3f, 0.1f));

        ClericLightFx host;
        Vector2 dir;
        float speed, maxTravel, flown, spin, moteDebt, pictureAngle;
        float endU = 1f;                     // ribbons stop here once the shot ends (the tail catches up and they fade)
        Transform rig;
        MeshRenderer halo, edge, rim, core, rune;

        /// <summary>Diamond seal material: ClericLightLook's Glyph recipe (the Holy Arrow head; the Warrior Glyph tone left the soft-edged diamond mask almost transparent).</summary>
        static Material Seal(ClericLightLook.Pal p) { return ClericLightLook.M(ClericLightLook.Diamond, p, ClericLightLook.Role.Glyph); }
        /// <summary>Gold outline of the diamond (Line tone keeps the mask's edge band: what makes the seal read hollow).</summary>
        static Material SealRim() { return ClericLightLook.M(ClericLightLook.Diamond, Gold, ClericLightLook.Role.Line); }

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }

        /// <summary>True for the profile this look belongs to.</summary>
        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.SoulVerdictBlade; }

        /// <summary>Builds the seal on the projectile object `go` (launched from `from`, flying `angleDeg`). Null when the light toolkit is unusable (the caller falls back).</summary>
        public static JusticarSealShotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<JusticarSealShotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create("JustSeal", from, null, flightMs + TailMs + 900f, 1f);
            // Flight angle as seen on screen (2.5D: depth on the ground is foreshortened).
            s.pictureAngle = Mathf.Atan2(s.dir.y * (ClericLightFx.Deep ? ClericLightFx.PictureRise * 0.62f : 1f), s.dir.x) * Mathf.Rad2Deg;
            // Twin helix ribbons, half a turn apart, swept at the shot's own speed (Linear) along the whole reach; endU clamps them where the shot ends.
            float turnsPerUnit = SpinDegPerSec / 360f / Mathf.Max(1f, s.speed);
            for (int k = 0; k < 2; k++)
            {
                float phase = k * Mathf.PI;
                Vector2 d = s.dir, side = new Vector2(-s.dir.y, s.dir.x);
                float reach = s.maxTravel;
                JusticarSealShotFx self = s;
                ArcRibbonFx.PathFn path = u =>
                {
                    float dist = Mathf.Min(u, self.endU) * reach, a = phase + dist * turnsPerUnit * Mathf.PI * 2f;
                    return ArcRibbonFx.P(d * dist + side * (Mathf.Cos(a) * HelixR), 1f, Lift + Mathf.Sin(a) * HelixR);
                };
                ArcRibbonFx r = ArcRibbonFx.Add(s.host, path, 0f, flightMs, TailMs, RibbonW, k == 0 ? Violet : Gold, 0.9f, RibbonSort.Over, k);
                if (r != null) r.Linear();
                if (k == 1) { ArcRibbonFx under = ArcRibbonFx.Add(s.host, path, 0f, flightMs, TailMs, RibbonW * 1.35f, Bronze, 0.6f, RibbonSort.Over, -1); if (under != null) under.Linear(); }
            }
            // The seal itself: gold diamond rim, violet inner diamond (reads hollow), small rune disc in the middle.
            s.rig = new GameObject("Seal").transform;
            s.rig.SetParent(go.transform, false);
            int order = FeelConfig.FxOrder - 12;
            s.halo = LightSkillAssets.Quad(s.rig, "Halo", WarriorLightLook.Flash(Violet), false, order - 1); // soft violet glow: keeps it readable on the pale temple floor
            s.edge = LightSkillAssets.Quad(s.rig, "Edge", ClericLightLook.M(ClericLightLook.Diamond, DeepViolet, ClericLightLook.Role.Line), false, order - 1);
            s.rim = LightSkillAssets.Quad(s.rig, "Rim", SealRim(), false, order);
            s.core = LightSkillAssets.Quad(s.rig, "Core", Seal(Violet), false, order + 1);
            s.rune = LightSkillAssets.Quad(s.rig, "Rune", ClericLightLook.M(ClericLightLook.Rune, Gold, ClericLightLook.Role.Line), false, order + 2);
            s.Place();
            return s;
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f)
            {
                flown = Mathf.Min(maxTravel, flown + speed * dt);
                spin += SpinDegPerSec * dt;
                moteDebt += 8f * dt; // ~8 rune motes a second (design)
                for (; moteDebt >= 1f && host != null; moteDebt -= 1f)
                    host.Emit(true, host.Anchor + Flat(dir * flown) + Random.insideUnitCircle * 1.5f, -dir * 6f + new Vector2(0f, 4f), Random.Range(1.4f, 2.2f), Violet.Light, 0.2f);
            }
            Place();
        }

        /// <summary>Ground offset + chest lift as a picture offset (Upright / particle form).</summary>
        static Vector2 Flat(Vector2 ground) { Vector3 p = ArcRibbonFx.P(ground, 1f, Lift); return new Vector2(p.x, p.y + p.z); }

        void Place()
        {
            if (rig == null) return;
            Vector2 at = (Vector2)transform.position;
            if (ClericLightFx.Deep) { rig.position = ClericLightFx.PicturePoint(at, new Vector2(0f, Lift)); rig.rotation = View25D.Tilt; }
            else { rig.position = new Vector3(at.x, at.y + Lift, 0f); rig.rotation = Quaternion.identity; }
            // Rolling about the flight line: the width across the line breathes with |cos| (never thinner than 40 %), the long axis stays on the line.
            float roll = Mathf.Max(0.4f, Mathf.Abs(Mathf.Cos(spin * Mathf.Deg2Rad))); // review r1: never thinner than 40 % (it read as a line)
            Quaternion turn = Quaternion.Euler(0f, 0f, pictureAngle - 90f); // the diamond mask is tall: its long axis along the flight
            float len = 0.8f * H, wide = 0.55f * H * roll; // first pass 0.45 x 0.3 H was a 17 px speck at the play zoom
            Set(halo, Quaternion.identity, 0.9f * H, 0.9f * H, 0.75f);
            Set(edge, turn, wide * 1.1f, len * 1.07f, 0.85f);
            Set(rim, turn, wide, len, 1f);
            Set(core, turn, wide * 0.6f, len * 0.62f, 0.72f);
            Set(rune, Quaternion.Euler(0f, 0f, spin * 0.5f), 0.42f * H, 0.42f * H, 1f);
        }

        static void Set(MeshRenderer r, Quaternion q, float w, float h, float a)
        {
            r.transform.localRotation = q;
            r.transform.localScale = new Vector3(w, h, 1f);
            r.enabled = FeelConfig.FxOn;
            LightSkillAssets.Set(r, a);
        }

        /// <summary>The shot ended at world `at`: shatter on a hit / wall, dissolve when it ran out of reach. The ribbons stop there and fade.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null) return;
            endU = Mathf.Clamp01(flown / Mathf.Max(1f, maxTravel));
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift);
            float t = host.AgeMs, lift = ClericLightFx.Deep ? Lift : 0f;
            if (how == MonsterShotEnd.Expired)
            {
                host.Upright(Seal(Gold), ClericLightFx.Band.Over, false, t, t + 140f, 0.3f * H, 0.36f * H, 0.45f * H, 0.5f * H, 0.8f, off + new Vector2(0f, lift), 4)
                    .Floor(lift).Dissolve();
                return;
            }
            host.Upright(WarriorLightLook.Flash(Violet), ClericLightFx.Band.Over, false, t, t + 50f, 0.4f * H, 0.8f * H, 0.4f * H, 0.8f * H, 0.7f, off + new Vector2(0f, lift), 6).Floor(lift).Env(0f, 30f); // short and softer: the shards must show (review r2)
            host.Upright(WarriorLightLook.Spark(Gold), ClericLightFx.Band.Over, false, t, t + 180f, 0.35f * H, 1f * H, 0.35f * H, 1f * H, 0.85f, off + new Vector2(0f, lift), 7).Floor(lift).Turn(Random.value * 45f);
            Vector2 world = host.Anchor + off + new Vector2(0f, lift);
            MechanicLightBursts.Sparks(host, world, 8, 50f, 0f, 360f, Gold.Light, 0.28f, 3.6f);   // the seal's gold shards (~0.65 H out, review r1)
            for (int i = 0; i < 6; i++)                                                       // its runes drifting away
                host.Emit(true, world + Random.insideUnitCircle * 2f, Random.insideUnitCircle * 14f + new Vector2(0f, 6f), Random.Range(1.6f, 2.4f), Violet.Light, 0.18f);
        }

        /// <summary>Wind-up at the Justicar's hand: starts now and ends `windupMs` later (the shot leaves at the end). `hand` = picture offset from her feet.</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 hand, float windupMs)
        {
            if (!Ready) return null;
            float k = windupMs / 550f; // the design's beats were laid on a 550 ms windup
            var fx = ClericLightFx.Create("JustCharge", feet, null, windupMs + 120f, 1f);
            for (int i = 0; i < 4; i++) // 0-250 ms: gold rune motes drawn into the palm (2 per burst x 4 = 8)
                fx.At(i * 62f * k, f =>
                {
                    for (int n = 0; n < 2; n++)
                    {
                        Vector2 d = WarriorLightSkills.Dir(Random.value * 360f) * 0.5f * H;
                        f.Emit(true, f.Anchor + hand + d, -d * 4f, Random.Range(1.6f, 2.4f), Gold.Light, 0.24f);
                    }
                });
            Material rim = SealRim(), inner = Seal(Violet);
            fx.Upright(WarriorLightLook.Flash(Violet), ClericLightFx.Band.Over, false, 0f, windupMs, 0.3f * H, 1f * H, 0.3f * H, 1f * H, 0.7f, hand, 3).Env(windupMs * 0.6f, 30f) // violet glow gathering
              .Upright(rim, ClericLightFx.Band.Over, false, 250f * k, 450f * k, 0.12f * H, 0.6f * H, 0.18f * H, 0.9f * H, 1f, hand, 4).Env(60f * k, 0f)   // the seal opens (x1.8 the design's size: read at the play zoom)
              .Upright(inner, ClericLightFx.Band.Over, false, 250f * k, 450f * k, 0.07f * H, 0.36f * H, 0.11f * H, 0.56f * H, 0.9f, hand, 5).Env(60f * k, 0f)
              .Upright(rim, ClericLightFx.Band.Over, false, 450f * k, windupMs, 0.6f * H, 0.48f * H, 0.9f * H, 0.72f * H, 1f, hand, 4).Env(0f, 20f)      // tightens
              .Upright(WarriorLightLook.Flash(Violet), ClericLightFx.Band.Over, false, windupMs - 50f, windupMs + 30f, 0.2f * H, 0.45f * H, 0.2f * H, 0.45f * H, 0.9f, hand, 6).Env(0f, 40f); // white flash as it leaves
            return fx;
        }
    }
}
