using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Memory Devourer's ranged attack "Memory Shard" (XIII Ruins of the First World, 06/12/2026; each ranged monster has its own look, sprite-rules 05/12). ChatGPT design
    /// (docs/reference/world-design/xiii-forgotten-realm/xiii-region-design-chatgpt.txt 4): the six mirror arms close in front of the mask and form a SOLID distorted rhombus of
    /// mirror glass ~0.65 H long that spins flat as it flies and shatters into 5-7 mirror chips on a hit; a reflective object, not an orb / beam / arrow (and not the Justicar's hollow
    /// rolling seal: this one is filled, silver, spins in the picture plane and leaves two faint mirror after-images instead of ribbons). Silver-ivory #D6CFD4 body, cold violet
    /// #8674B1 edge, a white glint sweeping across. Mesh quads + particles, no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's.
    /// </summary>
    public sealed class MemoryShardShotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 13f;              // drawn at the Devourer's mask height above the ground line it flies on
        const float SpinDegPerSec = 620f;
        static readonly ClericLightLook.Pal Glass = new ClericLightLook.Pal("ShardGlass", 0xD6CFD4, 0xF2EEF2, 0xFFFFFF, 0x7E7690, new Color(0.25f, 0.23f, 0.3f));
        static readonly ClericLightLook.Pal Edge = new ClericLightLook.Pal("ShardEdge", 0x5E4F8A, 0x8674B1, 0xC9BCEB, 0x2E2546, new Color(0.08f, 0.06f, 0.14f));   // dark rim: reads on the pale paving
        static readonly ClericLightLook.Pal Cold = new ClericLightLook.Pal("ShardCold", 0x8674B1, 0xB8AADB, 0xF0EAFF, 0x4A3E70, new Color(0.15f, 0.12f, 0.25f));

        Vector2 dir;
        float speed, maxTravel, flown, spin, pictureAngle;
        Transform rig;
        MeshRenderer halo, edge, body, glint, ghostA, ghostB;
        ClericLightFx host;

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }
        static Material Solid(ClericLightLook.Pal p) { return ClericLightLook.M(ClericLightLook.Diamond, p, ClericLightLook.Role.Glyph); }

        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.MemoryShard; }

        public static MemoryShardShotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<MemoryShardShotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create("MemoryShard", from, null, flightMs + 900f, 1f);
            s.pictureAngle = Mathf.Atan2(s.dir.y * (ClericLightFx.Deep ? ClericLightFx.PictureRise * 0.62f : 1f), s.dir.x) * Mathf.Rad2Deg;
            s.rig = new GameObject("Shard").transform;
            s.rig.SetParent(go.transform, false);
            int order = FeelConfig.FxOrder - 12;
            s.ghostB = LightSkillAssets.Quad(s.rig, "GhostB", Solid(Cold), false, order - 3);   // two mirror after-images trailing behind
            s.ghostA = LightSkillAssets.Quad(s.rig, "GhostA", Solid(Cold), false, order - 2);
            s.halo = LightSkillAssets.Quad(s.rig, "Halo", WarriorLightLook.Flash(Cold), false, order - 1);
            s.edge = LightSkillAssets.Quad(s.rig, "Edge", ClericLightLook.M(ClericLightLook.Diamond, Edge, ClericLightLook.Role.Line), false, order);
            s.body = LightSkillAssets.Quad(s.rig, "Body", Solid(Glass), false, order + 1);
            s.glint = LightSkillAssets.Quad(s.rig, "Glint", WarriorLightLook.Flash(Glass), false, order + 2);
            s.Place();
            return s;
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f) { flown = Mathf.Min(maxTravel, flown + speed * dt); spin += SpinDegPerSec * dt; }
            Place();
        }

        void Place()
        {
            if (rig == null) return;
            Vector2 at = (Vector2)transform.position;
            if (ClericLightFx.Deep) { rig.position = ClericLightFx.PicturePoint(at, new Vector2(0f, Lift)); rig.rotation = View25D.Tilt; }
            else { rig.position = new Vector3(at.x, at.y + Lift, 0f); rig.rotation = Quaternion.identity; }
            // a flat spin in the picture plane, the rhombus distorted (long 0.75 H, wide 0.4 H)
            float len = 0.75f * H, wide = 0.4f * H;
            Quaternion turn = Quaternion.Euler(0f, 0f, pictureAngle - 90f + spin);
            Vector2 back = new Vector2(Mathf.Cos(pictureAngle * Mathf.Deg2Rad), Mathf.Sin(pictureAngle * Mathf.Deg2Rad));
            Set(halo, Quaternion.identity, 0.85f * H, 0.85f * H, 0.55f, Vector2.zero);
            Set(edge, turn, wide * 1.15f, len * 1.08f, 0.95f, Vector2.zero);
            Set(body, turn, wide, len, 1f, Vector2.zero);
            float sweep = Mathf.Repeat(spin / 360f, 1f);   // a white glint crossing the glass once per turn
            Set(glint, turn, wide * 0.35f, len * 0.5f, 0.9f * Mathf.Sin(sweep * Mathf.PI), Vector2.zero);
            Set(ghostA, Quaternion.Euler(0f, 0f, pictureAngle - 90f + spin - 40f), wide * 0.9f, len * 0.9f, 0.35f, -back * 0.45f * H);
            Set(ghostB, Quaternion.Euler(0f, 0f, pictureAngle - 90f + spin - 80f), wide * 0.8f, len * 0.8f, 0.18f, -back * 0.85f * H);
        }

        static void Set(MeshRenderer r, Quaternion q, float w, float h, float a, Vector2 offset)
        {
            r.transform.localRotation = q;
            r.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            r.transform.localScale = new Vector3(w, h, 1f);
            r.enabled = FeelConfig.FxOn;
            LightSkillAssets.Set(r, a);
        }

        /// <summary>The shot ended at world `at`: on a hit / wall the glass shatters into 6 mirror chips (spinning silver quads + violet glints); out of reach it fades.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null) return;
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift);
            float t = host.AgeMs, lift = ClericLightFx.Deep ? Lift : 0f;
            if (how == MonsterShotEnd.Expired)
            {
                host.Upright(Solid(Glass), ClericLightFx.Band.Over, false, t, t + 160f, 0.4f * H, 0.3f * H, 0.7f * H, 0.5f * H, 0.7f, off + new Vector2(0f, lift), 4).Floor(lift).Dissolve();
                return;
            }
            host.Upright(WarriorLightLook.Flash(Glass), ClericLightFx.Band.Over, false, t, t + 60f, 0.3f * H, 0.9f * H, 0.3f * H, 0.9f * H, 0.7f, off + new Vector2(0f, lift), 6).Floor(lift).Env(0f, 40f);
            for (int i = 0; i < 6; i++) // the mirror chips: small filled diamonds flying out and spinning, then gone
            {
                float a = i * 60f + Random.Range(-20f, 20f);
                Vector2 d = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad));
                host.Upright(Solid(Glass), ClericLightFx.Band.Over, false, t, t + 220f, 0.18f * H, 0.1f * H, 0.3f * H, 0.16f * H, 0.95f, off + new Vector2(0f, lift) + d * 0.2f * H, 7)
                    .Floor(lift).Turn(a).Rise(4f).Env(0f, 120f);
                host.Emit(false, host.Anchor + off + new Vector2(0f, lift), d * Random.Range(40f, 70f) + new Vector2(0f, 8f), Random.Range(2f, 3f), i % 2 == 0 ? Glass.Core : Cold.Light, 0.22f);
            }
        }

        /// <summary>Wind-up at the mask: silver motes drawn in from the six arms, the rhombus grows 0.1 -> 0.7 H, a cold flash as it leaves. Ends `windupMs` later.</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 mask, float windupMs)
        {
            if (!Ready) return null;
            var fx = ClericLightFx.Create("ShardCharge", feet, null, windupMs + 120f, 1f);
            fx.Upright(Solid(Glass), ClericLightFx.Band.Over, false, 0f, windupMs, 0.05f * H, 0.38f * H, 0.1f * H, 0.7f * H, 0.95f, mask, 4).Env(windupMs * 0.7f, 20f);
            fx.Upright(WarriorLightLook.Flash(Cold), ClericLightFx.Band.Over, false, windupMs - 60f, windupMs + 30f, 0.3f * H, 0.8f * H, 0.3f * H, 0.8f * H, 0.8f, mask, 6).Env(0f, 40f);
            for (int k = 0; k < 3; k++)
                fx.At(windupMs * (0.15f + k * 0.22f), f =>
                {
                    for (int i = 0; i < 6; i++)
                    {
                        float a = i * 60f + 30f;
                        Vector2 o = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * 0.6f * H;
                        f.Emit(true, feet + mask + o, -o * 2.4f, Random.Range(1.6f, 2.4f), Glass.Light, 0.3f);
                    }
                });
            return fx;
        }
    }
}
