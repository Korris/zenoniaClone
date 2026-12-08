using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Chronicle Guardian's ranged attack "Erased Scripture" (XIII Nullstar Wastes, 06/12/2026; each ranged monster has its own look, sprite-rules 05/12). ChatGPT design
    /// (docs/reference/world-design/xiii-forgotten-realm/xiii-region-design-chatgpt.txt 4): a slab of script is drawn out of its body and unfolds into a glowing STRIP of glyphs
    /// 1.1 H long, 0.35 H wide flying at the hero; the glyphs at its tail vanish one by one while the head flies on; on a hit three glyphs break loose and are erased from the
    /// middle out. No spiral tail / orb / arrow / laser. Silver-red #C28592 glyphs on a dim silver strip with a deep wine outline (reads on the pale ash ground).
    /// Mesh quads (rune mask) + particles, no sprite frames. Picture only: flight, hit box and damage stay MonsterProjectile's.
    /// </summary>
    public sealed class ErasedScriptureShotFx : MonoBehaviour
    {
        const float H = 20f;                 // hero height, the design's unit
        const float Lift = 14f;              // drawn at the Guardian's core height above the ground line it flies on
        const int Glyphs = 6;
        static readonly ClericLightLook.Pal Script = new ClericLightLook.Pal("ScriptGlyph", 0xC28592, 0xF0C4CE, 0xFFF4F6, 0x6E2E40, new Color(0.3f, 0.12f, 0.17f));
        static readonly ClericLightLook.Pal Strip = new ClericLightLook.Pal("ScriptStrip", 0x6E4A5A, 0x9A6A7E, 0xD8B4C2, 0x3A2230, new Color(0.18f, 0.08f, 0.12f));   // darker wine-silver band so the pale-red glyphs read on the ash ground
        static readonly ClericLightLook.Pal Wine = new ClericLightLook.Pal("ScriptWine", 0x4A1A2A, 0x6E2E40, 0x9A5468, 0x26101A, new Color(0.08f, 0.02f, 0.04f));

        Vector2 dir;
        float speed, maxTravel, flown, pictureAngle;
        Transform rig;
        MeshRenderer outline, band;
        readonly MeshRenderer[] glyph = new MeshRenderer[Glyphs];
        ClericLightFx host;

        static bool Ready { get { return NetMode.RendersFx && FeelConfig.FxOn && WarriorLightLook.Ready; } }
        static Material Rune(ClericLightLook.Pal p) { return ClericLightLook.M(ClericLightLook.Rune, p, ClericLightLook.Role.Glyph); }
        /// <summary>The strip: the even `beam-streaks` mask (long axis = the quad's local Y, so strips turn by angle - 90 and scale (width, length)).</summary>
        static Material Bar(ClericLightLook.Pal p, ClericLightLook.Role r) { return SkillLightMaterials.M("beam-streaks", p, r); }

        public static bool For(MonsterRangedProfile p) { return p == MonsterRangedProfile.ErasedScripture; }

        public static ErasedScriptureShotFx Create(GameObject go, MonsterRangedProfile profile, Vector2 from, float angleDeg)
        {
            if (!Ready) return null;
            var s = go.AddComponent<ErasedScriptureShotFx>();
            float rad = angleDeg * Mathf.Deg2Rad;
            s.dir = new Vector2(Mathf.Cos(rad), Mathf.Sin(rad));
            s.speed = profile.ProjectileSpeed; s.maxTravel = profile.MaxTravel;
            float flightMs = profile.MaxTravel / Mathf.Max(1f, profile.ProjectileSpeed) * 1000f;
            s.host = ClericLightFx.Create("ErasedScripture", from, null, flightMs + 900f, 1f);
            s.pictureAngle = Mathf.Atan2(s.dir.y * (ClericLightFx.Deep ? ClericLightFx.PictureRise * 0.62f : 1f), s.dir.x) * Mathf.Rad2Deg;
            s.rig = new GameObject("Scripture").transform;
            s.rig.SetParent(go.transform, false);
            int order = FeelConfig.FxOrder - 12;
            s.outline = LightSkillAssets.Quad(s.rig, "Outline", Bar(Wine, ClericLightLook.Role.Fill), false, order - 1);
            s.band = LightSkillAssets.Quad(s.rig, "Band", Bar(Strip, ClericLightLook.Role.Fill), false, order);
            for (int i = 0; i < Glyphs; i++) s.glyph[i] = LightSkillAssets.Quad(s.rig, "Glyph" + i, Rune(Script), false, order + 1);
            s.Place();
            return s;
        }

        void LateUpdate()
        {
            float dt = GameClock.Dt;
            if (dt > 0f) flown = Mathf.Min(maxTravel, flown + speed * dt);
            Place();
        }

        void Place()
        {
            if (rig == null) return;
            Vector2 at = (Vector2)transform.position;
            if (ClericLightFx.Deep) { rig.position = ClericLightFx.PicturePoint(at, new Vector2(0f, Lift)); rig.rotation = View25D.Tilt; }
            else { rig.position = new Vector3(at.x, at.y + Lift, 0f); rig.rotation = Quaternion.identity; }
            float a = pictureAngle * Mathf.Deg2Rad;
            Vector2 f = new Vector2(Mathf.Cos(a), Mathf.Sin(a));
            Quaternion along = Quaternion.Euler(0f, 0f, pictureAngle - 90f);
            float len = 1.1f * H, wide = 0.35f * H, travel = flown / Mathf.Max(1f, maxTravel);
            // the tail glyphs vanish one by one over the flight (the strip shortens from the back, its head stays on the projectile)
            int gone = Mathf.Min(Glyphs - 2, Mathf.FloorToInt(travel * (Glyphs - 1)));
            float shown = len * (Glyphs - gone) / Glyphs;
            Vector2 mid = -f * shown * 0.5f + f * 0.12f * H;
            Set(outline, along, wide * 1.45f, shown + 0.16f * H, 0.95f, mid);   // in-game shots 06/12: the strip vanished on the pale ash ground at 0.75 / 0.55
            Set(band, along, wide * 1.05f, shown, 0.85f, mid);
            for (int i = 0; i < Glyphs; i++)
            {
                float k = (i + 0.5f) / Glyphs;                   // 0 = head, 1 = tail
                bool visible = i < Glyphs - gone;
                float flicker = 0.85f + 0.15f * Mathf.Sin(Time.time * 14f + i * 1.7f);
                Set(glyph[i], Quaternion.Euler(0f, 0f, pictureAngle + i * 37f), wide * 1.15f, wide * 1.15f, visible ? flicker : 0f, f * 0.12f * H - f * len * k);
            }
        }

        static void Set(MeshRenderer r, Quaternion q, float w, float h, float a, Vector2 offset)
        {
            r.transform.localRotation = q;
            r.transform.localPosition = new Vector3(offset.x, offset.y, 0f);
            r.transform.localScale = new Vector3(w, h, 1f);
            r.enabled = FeelConfig.FxOn && a > 0.01f;
            LightSkillAssets.Set(r, a);
        }

        /// <summary>The shot ended at world `at`: on a hit / wall three glyphs break loose and are erased from the middle out (each shrinks to a line and fades); out of reach the strip fades.</summary>
        public void End(MonsterShotEnd how, Vector2 at)
        {
            if (host == null) return;
            Vector2 off = at - host.Anchor + new Vector2(0f, ClericLightFx.Deep ? 0f : Lift);
            float t = host.AgeMs, lift = ClericLightFx.Deep ? Lift : 0f;
            if (how == MonsterShotEnd.Expired)
            {
                host.Upright(Bar(Strip, ClericLightLook.Role.Fill), ClericLightFx.Band.Over, false, t, t + 160f, 0.2f * H, 0.6f * H, 0.1f * H, 0.3f * H, 0.6f, off + new Vector2(0f, lift), 4).Floor(lift).Dissolve();
                return;
            }
            host.Upright(WarriorLightLook.Flash(Script), ClericLightFx.Band.Over, false, t, t + 60f, 0.3f * H, 0.8f * H, 0.3f * H, 0.8f * H, 0.65f, off + new Vector2(0f, lift), 6).Floor(lift).Env(0f, 40f);
            for (int i = 0; i < 3; i++) // three glyphs break loose: drift apart, flatten to a line from the middle out, gone
            {
                Vector2 d = new Vector2(Mathf.Cos((i * 120f + 30f) * Mathf.Deg2Rad), Mathf.Sin((i * 120f + 30f) * Mathf.Deg2Rad));
                float t0 = t + i * 40f;
                host.Upright(Rune(Script), ClericLightFx.Band.Over, false, t0, t0 + 260f, 0.32f * H, 0.32f * H, 0.34f * H, 0.02f * H, 1f, off + new Vector2(0f, lift) + d * 0.25f * H, 7)
                    .Floor(lift).Turn(i * 37f).Env(0f, 90f);
                host.Emit(false, host.Anchor + off + new Vector2(0f, lift) + d * 0.25f * H, d * 26f, 2.2f, Script.Light, 0.2f);
            }
        }

        /// <summary>Wind-up at the Guardian's core: a slab of script lights up and slides out (a glowing strip growing in front of the core). Ends `windupMs` later.</summary>
        public static ClericLightFx Charge(Vector2 feet, Vector2 core, Vector2 facing, float windupMs)
        {
            if (!Ready) return null;
            var fx = ClericLightFx.Create("ScriptCharge", feet, null, windupMs + 120f, 1f);
            float deg = Mathf.Atan2(facing.y, facing.x) * Mathf.Rad2Deg;
            fx.Upright(Bar(Strip, ClericLightLook.Role.Fill), ClericLightFx.Band.Over, false, 0f, windupMs, 0.3f * H, 0.35f * H, 0.1f * H, 1.0f * H, 0.6f, core, 3).Turn(deg - 90f).Env(windupMs * 0.5f, 20f);
            for (int i = 0; i < 4; i++)
                fx.Upright(Rune(Script), ClericLightFx.Band.Over, false, windupMs * (0.2f + i * 0.15f), windupMs + 20f, 0.05f * H, 0.3f * H, 0.05f * H, 0.3f * H, 0.95f, core + facing * (0.15f + i * 0.22f) * H, 4).Turn(i * 37f);
            fx.Upright(WarriorLightLook.Flash(Script), ClericLightFx.Band.Over, false, windupMs - 60f, windupMs + 30f, 0.3f * H, 0.7f * H, 0.3f * H, 0.7f * H, 0.8f, core, 6).Env(0f, 40f);
            return fx;
        }
    }
}
