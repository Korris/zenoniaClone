using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One star of BM07 Celestial Barrage coming down (phase 3 "Giáng sao"): a spinning gold 4-point star in a violet halo with a violet-white mesh
    /// trail, from the spot where it hung (BattlemageCelestialBarrageFx: landing point + sky shift, `skyH` up) onto its landing point in `fallMs`,
    /// speeding up as it falls, so it touches down exactly on the drop's damage step. Same placement as a ClericLightFx Floor() layer: on the
    /// 2.5D / 3D maps the height goes up the camera-facing picture above the real ground point. Lives under the cast's timeline host.
    /// </summary>
    public sealed class BattlemageCelestialBarrageFallingStar : MonoBehaviour
    {
        Vector2 from, to;
        float h0, fallMs, age, spin;
        MeshRenderer glyph, halo;
        TrailRenderer trail;
        bool done;

        /// <summary>Starts a star falling onto `land` (world) from `land + skyShift`, `skyH` units up. `dim` = the cast's crowd dim (ClericLightFx.DimFor).</summary>
        public static void Launch(Transform parent, Vector2 land, Vector2 skyShift, float skyH, float fallMs, float dim)
        {
            if (!FeelConfig.FxOn) return;
            float H = BattlemageLook.H, k = dim >= 0.99f ? 1f : dim >= 0.6f ? 0.85f : 0.6f;
            var go = new GameObject("BmBarrageFallingStar");
            go.transform.SetParent(parent, false);
            var s = go.AddComponent<BattlemageCelestialBarrageFallingStar>();
            s.from = land + skyShift; s.to = land; s.h0 = skyH; s.fallMs = Mathf.Max(1f, fallMs);
            s.halo = LightSkillAssets.Quad(go.transform, "Halo", BattlemageLook.Flash(BattlemageLook.Astral), false, FeelConfig.FxOrder - 12);
            s.halo.transform.localScale = new Vector3(1.4f * H, 1.4f * H, 1f);
            LightSkillAssets.Set(s.halo, 0.8f * k);
            s.glyph = LightSkillAssets.Quad(go.transform, "Star", BattlemageLook.Glyph(ClericLightLook.Star, BattlemageLook.Star), false, FeelConfig.FxOrder - 10);
            s.glyph.transform.localScale = new Vector3(0.9f * H, 0.9f * H, 1f);
            LightSkillAssets.Set(s.glyph, 0.95f * k);
            s.Place(0f);
            if (dim >= 0.6f) // strangers' casts: no trail (crowd LOD, like ClericLightFx.Trail)
            {
                s.trail = ClericAttackLightFx.MakeTrail(go.transform, 0.5f * H, 0.22f, k, BattlemageLook.Astral);
                s.trail.sortingOrder = FeelConfig.FxOrder - 14;
                s.trail.Clear();
            }
        }

        void Update()
        {
            if (done) return;
            float dt = GameClock.Dt;
            age += dt * 1000f;
            spin += dt * 420f;
            float p = Mathf.Clamp01(age / fallMs);
            Place(p);
            if (p < 1f) return;
            done = true; // landed: the impact burst (OnStar) takes over, the trail fades on its own
            glyph.enabled = halo.enabled = false;
            if (trail != null) trail.emitting = false;
            Destroy(gameObject, 0.3f);
        }

        /// <summary>Puts the star at fall progress p (0 = where it hung, 1 = on the ground), accelerating.</summary>
        void Place(float p)
        {
            float e = p * p * (0.55f + 0.45f * p);
            Vector2 g = Vector2.Lerp(from, to, e);
            float h = h0 * (1f - e);
            Quaternion face = Quaternion.identity;
            Vector3 pos;
            if (ClericLightFx.Deep)
            {
                face = View25D.Tilt;
                pos = new Vector3(g.x, g.y, 0f) + face * new Vector3(0f, h * ClericLightFx.PictureRise, 0f);
            }
            else pos = new Vector3(g.x, g.y + h, 0f);
            transform.position = pos;
            halo.transform.rotation = face;
            glyph.transform.rotation = face * Quaternion.Euler(0f, 0f, spin);
            float grow = 1f + 0.2f * e; // a touch bigger as it nears the ground
            glyph.transform.localScale = new Vector3(0.9f * BattlemageLook.H * grow, 0.9f * BattlemageLook.H * grow, 1f);
            glyph.enabled = halo.enabled = FeelConfig.FxOn;
        }
    }
}
