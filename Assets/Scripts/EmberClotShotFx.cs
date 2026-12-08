using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Pyrewing Moth's ranged attack "Ember Clot" (Aries Embermaw Caldera, 07/12/2026; each ranged monster has its own look, sprite-rules 05/12). ChatGPT design
    /// (docs/reference/world-design/aries-embermaw-caldera/embermaw-design-chatgpt.txt section 3): the moth folds its wings and throws one SOLID, lumpy, asymmetric clot of glowing
    /// coal ~0.42 H with a short black smoke tail (~0.6 tile); on a hit it breaks into embers. Hot MATTER, not magic energy: no ring, no ribbon, no glyph (apart from the Justicar seal,
    /// the windshot crescent, the needle, the pearl rings, the mirror shard and the glyph strip). A dark soot crust (smoke-puff mask) tumbling round an orange-gold core, two smaller
    /// lumps stuck on it, soot puffs dropped behind as it flies. Mesh quads + particles, no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's.
    /// </summary>
    public sealed class EmberClotShotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 12f;              // drawn at the moth's body height above the ground line it flies on
        const float TumbleDegPerSec = 300f;
        const float PuffEveryMs = 55f;
        static readonly ClericLightLook.Pal Coal = new ClericLightLook.Pal("ClotCoal", 0xF08A3A, 0xFFC45E, 0xFFF0C0, 0x8A3410, new Color(0.35f, 0.12f, 0.03f));
        static readonly ClericLightLook.Pal Crust = new ClericLightLook.Pal("ClotCrust", 0x2E2220, 0x4A3530, 0x6E4A3C, 0x140E0C, Color.black);
        static readonly ClericLightLook.Pal Soot = new ClericLightLook.Pal("ClotSoot", 0x2A2422, 0x423834, 0x5E524C, 0x120E0C, Color.black);
        static readonly Color Ember = new Color(1f, 0.6f, 0.2f, 1f), Spark = new Color(1f, 0.85f, 0.5f, 1f);

        Vector2 dir;
        float speed, maxTravel, flown, tumble, nextPuff;
        Transform rig;
        MeshRenderer heat, crust, lumpA, lumpB, core, glint;
        ClericLightFx host;

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }
        static Material CrustM(float a) { return SkillLightMaterials.Smoke("smoke-puff", Crust, a); }

        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.EmberClot; }

        public static EmberClotShotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<EmberClotShotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create("EmberClot", from, null, flightMs + 900f, 1f);
            s.rig = new GameObject("Clot").transform;
            s.rig.SetParent(go.transform, false);
            int order = FeelConfig.FxOrder - 12;
            s.heat = LightSkillAssets.Quad(s.rig, "Heat", WarriorLightLook.Flash(Coal), false, order - 1);       // soft heat glow round it (small: hot matter, not a magic orb)
            s.core = LightSkillAssets.Quad(s.rig, "Core", ClericLightLook.M(ClericLightLook.Core, Coal, ClericLightLook.Role.Glyph), false, order);
            s.crust = LightSkillAssets.Quad(s.rig, "Crust", CrustM(0.92f), false, order + 1);                      // the dark lumpy shell, the core shows through its gaps
            s.lumpA = LightSkillAssets.Quad(s.rig, "LumpA", CrustM(0.95f), false, order + 2);
            s.lumpB = LightSkillAssets.Quad(s.rig, "LumpB", CrustM(0.95f), false, order + 2);
            s.glint = LightSkillAssets.Quad(s.rig, "Crack", ClericLightLook.M(ClericLightLook.Core, Coal, ClericLightLook.Role.Flash), false, order + 3); // a hot crack flaring as it tumbles
            s.Place();
            return s;
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f)
            {
                flown = Mathf.Min(maxTravel, flown + speed * dt); tumble += TumbleDegPerSec * dt;
                if (host != null && host.AgeMs >= nextPuff) { nextPuff = host.AgeMs + PuffEveryMs; DropPuff(); }
            }
            Place();
        }

        /// <summary>The short black smoke tail: a soot puff left where the clot is, growing and fading in ~0.35 s (at 6 tiles / s that is ~0.6 tile of tail).</summary>
        void DropPuff()
        {
            Vector2 at = (Vector2)transform.position;
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift);
            float t = host.AgeMs, lift = ClericLightFx.Deep ? Lift : 0f, s = 0.3f * H;
            host.Upright(SkillLightMaterials.Smoke("smoke-puff", Soot, 0.6f), ClericLightFx.Band.Over, false, t, t + 340f, s * 0.7f, s * 1.5f, s * 0.6f, s * 1.3f, 0.85f, off + new Vector2(0f, lift) - dir * 0.08f * H, 2)
                .Floor(lift).Rise(5f).Env(20f, 260f);
        }

        void Place()
        {
            if (rig == null) return;
            Vector2 at = (Vector2)transform.position;
            if (ClericLightFx.Deep) { rig.position = ClericLightFx.PicturePoint(at, new Vector2(0f, Lift)); rig.rotation = View25D.Tilt; }
            else { rig.position = new Vector3(at.x, at.y + Lift, 0f); rig.rotation = Quaternion.identity; }
            // an asymmetric clot ~0.42 H: the crust is wider than tall and its two lumps orbit with the tumble, so the silhouette changes every frame
            float d = 0.42f * H, a = tumble * Mathf.Deg2Rad;
            Set(heat, Quaternion.identity, d * 1.9f, d * 1.9f, 0.45f, Vector2.zero);
            Set(core, Quaternion.Euler(0f, 0f, tumble * 0.5f), d * 1.25f, d * 1.1f, 1f, Vector2.zero);
            Set(crust, Quaternion.Euler(0f, 0f, tumble), d * 1.15f, d * 0.95f, 0.92f, Vector2.zero);
            Set(lumpA, Quaternion.Euler(0f, 0f, -tumble), d * 0.55f, d * 0.5f, 0.95f, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * d * 0.38f);
            Set(lumpB, Quaternion.Euler(0f, 0f, tumble * 1.3f), d * 0.42f, d * 0.4f, 0.95f, new Vector2(Mathf.Cos(a + 2.4f), Mathf.Sin(a + 2.4f)) * d * 0.42f);
            float flare = 0.5f + 0.5f * Mathf.Sin(a * 2f);
            Set(glint, Quaternion.Euler(0f, 0f, tumble), d * 0.45f, d * 0.2f, 0.85f * flare, new Vector2(Mathf.Cos(a + 1.1f), Mathf.Sin(a + 1.1f)) * d * 0.15f);
        }

        static void Set(MeshRenderer r, Quaternion q, float w, float h, float a, Vector2 offset)
        {
            r.transform.localRotation = q;
            r.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            r.transform.localScale = new Vector3(w, h, 1f);
            r.enabled = FeelConfig.FxOn;
            LightSkillAssets.Set(r, a);
        }

        /// <summary>The shot ended at world `at`: on a hit / wall the clot breaks (a short orange flash, 4 crust chunks thrown, 12 embers, a soot puff); out of reach it cools and crumbles.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null) return;
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift);
            float t = host.AgeMs, lift = ClericLightFx.Deep ? Lift : 0f;
            Vector2 o = off + new Vector2(0f, lift);
            if (how == MonsterShotEnd.Expired)
            {
                host.Upright(CrustM(0.9f), ClericLightFx.Band.Over, false, t, t + 220f, 0.45f * H, 0.3f * H, 0.4f * H, 0.25f * H, 0.9f, o, 4).Floor(lift).Dissolve();
                host.Upright(SkillLightMaterials.Smoke("smoke-puff", Soot, 0.5f), ClericLightFx.Band.Over, false, t, t + 400f, 0.3f * H, 0.6f * H, 0.3f * H, 0.5f * H, 0.8f, o, 3).Floor(lift).Rise(6f).Env(0f, 300f);
                return;
            }
            host.Upright(WarriorLightLook.Flash(Coal), ClericLightFx.Band.Over, false, t, t + 70f, 0.4f * H, 1.0f * H, 0.4f * H, 1.0f * H, 0.8f, o, 6).Floor(lift).Env(0f, 50f);
            host.Upright(SkillLightMaterials.Smoke("smoke-puff", Soot, 0.65f), ClericLightFx.Band.Over, false, t, t + 520f, 0.35f * H, 0.85f * H, 0.3f * H, 0.7f * H, 0.85f, o, 3).Floor(lift).Rise(8f).Env(0f, 380f);
            for (int i = 0; i < 4; i++) // crust chunks flung out, still glowing at the broken edge
            {
                float ang = i * 90f + Random.Range(-30f, 30f);
                Vector2 dd = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                host.Upright(CrustM(0.95f), ClericLightFx.Band.Over, false, t, t + 260f, 0.16f * H, 0.12f * H, 0.15f * H, 0.11f * H, 0.95f, o + dd * 0.15f * H, 7)
                    .Floor(lift).Turn(ang).Move(dd * 0.55f * H).Env(0f, 120f);
            }
            for (int i = 0; i < 12; i++)
            {
                float ang = Random.Range(0f, 360f);
                Vector2 dd = new Vector2(Mathf.Cos(ang * Mathf.Deg2Rad), Mathf.Sin(ang * Mathf.Deg2Rad));
                host.Emit(i % 3 == 0, host.Anchor + o, dd * Random.Range(35f, 75f) + new Vector2(0f, Random.Range(10f, 30f)), Random.Range(1.8f, 3f), i % 3 == 0 ? Spark : Ember, Random.Range(0.25f, 0.45f));
            }
        }

        /// <summary>Wind-up in front of the moth: embers drawn off its wing patterns into one point, the coal clot swells 0.1 -> 0.45 H with its crust closing over it. Ends `windupMs` later.</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 body, float windupMs)
        {
            if (!Ready) return null;
            var fx = ClericLightFx.Create("ClotCharge", feet, null, windupMs + 120f, 1f);
            fx.Upright(ClericLightLook.M(ClericLightLook.Core, Coal, ClericLightLook.Role.Glyph), ClericLightFx.Band.Over, false, 0f, windupMs, 0.08f * H, 0.5f * H, 0.08f * H, 0.45f * H, 0.95f, body, 4).Env(windupMs * 0.6f, 20f);
            fx.Upright(CrustM(0.9f), ClericLightFx.Band.Over, false, windupMs * 0.45f, windupMs, 0.05f * H, 0.48f * H, 0.05f * H, 0.4f * H, 0.9f, body, 5).Env(windupMs * 0.3f, 20f);
            fx.Upright(WarriorLightLook.Flash(Coal), ClericLightFx.Band.Over, false, windupMs - 60f, windupMs + 30f, 0.3f * H, 0.7f * H, 0.3f * H, 0.7f * H, 0.7f, body, 6).Env(0f, 40f);
            for (int k = 0; k < 3; k++)
                fx.At(windupMs * (0.1f + k * 0.25f), f =>
                {
                    for (int i = 0; i < 8; i++)
                    {
                        float a = i * 45f + 22f;
                        Vector2 o = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad) * 0.6f) * 0.7f * H;   // wider than tall: off the spread wings
                        f.Emit(i % 2 == 0, feet + body + o, -o * 2.2f, Random.Range(1.6f, 2.4f), i % 2 == 0 ? Spark : Ember, 0.3f);
                    }
                });
            return fx;
        }
    }
}
