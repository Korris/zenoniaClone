using System.Collections.Generic;
using UnityEngine;
using static ZenoniaProto.ClericRiteArt;

namespace ZenoniaProto
{
    /// <summary>
    /// Purification's painted rite (ChatGPT "Chuông Thánh Thanh Tẩy", 19/12/2026 user: learn from Sanctuary), built like ForestSpirit:
    /// batched painted quads + ClericRite.shader. Cleanse (SkillTable atMs 300) at 0.3 s, immunity 3 s:
    ///  bell     0-1.1   the crystal holy bell (deformable mesh) pops in over the Cleric, swings back, strikes at 0.3 (mouth rings, clapper
    ///                   lags, glow), swings out damped, dissolves up 0.78-1.1 with sparks;
    ///  pool     0-1.2   a pure water pool over the 3-tile circle (caustics, boundary line), ripples running out from 0.3;
    ///  sound    0.3-0.8 3 sound rings leaving the bell + a soft white-teal burst;
    ///  ribbons  0.26-1  water ribbons pouring from the bell and spiralling out to the circle's edge;
    ///  drops    0-1.3   motes gather into the bell, at 0.3 droplets fly out in arcs and splash on the ground, motes orbit and rise
    ///                   (HolyBellRite.Drops.cs);
    ///  allies   every afflicted ally: a cursed chain round the chest strains, snaps at 0.3 into its two halves that fly apart and crumble
    ///                   into light (+ lilac specks, sound purification-chain-break); every cleansed ally: 3 crystal seals orbit 0.3-3.3 s
    ///                   (immunity) over a faint ring (HolyBellRite.Allies.cs).
    /// Crowd: own cast full, party ~half, strangers ~a fifth and no seals (clock.Lod), alpha * clock.Dim.
    /// </summary>
    public sealed partial class HolyBellRite : MonoBehaviour
    {
        static readonly Vector4 BellUv = new Vector4(.0098f, .5527f, .3232f, .9473f), RibbonUv = new Vector4(.3428f, .0928f, .6562f, .4082f);
        const float H = 24f, Strike = .3f, Squash = ClericLightFx.Squash, Reach = 1.18f, BellH = 1.3f, Hang = 2.45f, Rest = 16.6f, MeltAt = 1.25f; // 19/12 user: "nhìn ko rõ": bell .95 H -> 1.3 H, held to 1.25 s (was .78)
        const float BellW = 447f, BellPx = 563f;
        static readonly Vector2 BellPivot = new Vector2(.75f * 447f, .88f * 563f);

        ClericLightFx clock;
        Material mat;
        ClericRiteQuads pool, air;
        Transform bell;
        Mesh bellMesh;
        MeshRenderer bellSkin;
        Vector2 center;
        float radius;
        int ribbons;

        public static bool Attach(ClericLightFx fx, float radius, HeroController caster, List<HeroController> afflicted, List<HeroController> cleansed)
        {
            Material m = Make("purification-atlas", new Color(.5f, .9f, .84f), new Color(.88f, .99f, .95f), new Color(.7f, .56f, .8f), new Color(.86f, 1f, .96f));
            if (m == null) return false;
            var rite = fx.gameObject.AddComponent<HolyBellRite>();
            rite.clock = fx;
            rite.mat = m;
            rite.radius = radius;
            rite.center = fx.Anchor;
            rite.Build(afflicted, cleansed);
            return true;
        }

        void Build(List<HeroController> afflicted, List<HeroController> cleansed)
        {
            ribbons = clock.Own ? 8 : clock.Lod == FxTier.Near ? 5 : 3;
            BuildDrops();
            pool = new ClericRiteQuads(transform, mat, 1 + drops, UltimateFx.GroundFxOrder + 2);
            pool.Tile(0, Pool);
            for (int i = 0; i < drops; i++) pool.Tile(1 + i, Ring);
            pool.Seal();
            air = new ClericRiteQuads(transform, mat, 4 + ribbons + drops + embers, FeelConfig.FxOrder - 25);
            air.Tile(0, Burst);
            for (int k = 0; k < 3; k++) air.Tile(1 + k, Ring);
            for (int k = 0; k < ribbons; k++) air.Tile(4 + k, Painted, RibbonUv);
            TileDrops(air, 4 + ribbons);
            air.Seal();
            bell = Creature(transform, mat, BellUv, Bell, BellW, BellPx, BellPivot, FeelConfig.FxOrder - 26, out bellMesh, out bellSkin);
            BuildAllies(afflicted, cleansed);
        }

        /// <summary>Bell angle (degrees from hanging straight): drawn back, struck at 0.3 s, then a damped swing.</summary>
        static float Swing(float t)
        {
            if (t < .18f) return 26f * Out(t / .18f);
            if (t < Strike) { float u = (t - .18f) / (Strike - .18f); return Mathf.Lerp(26f, -20f, u * u); }
            float s = t - Strike;
            return -20f * Mathf.Cos(s * Mathf.PI * 2f / .44f) * Mathf.Exp(-s * 2.6f);
        }

        void LateUpdate()
        {
            float t = clock.AgeMs * .001f, hit = t - Strike, dim = clock.Dim;
            mat.SetVector("_Clock", new Vector4(t, hit, t - 1.2f, 1f / Reach));
            Vector2 anchor = clock.Anchor;
            float size = 2f * radius * Reach;
            pool.Draw(0, center, size, size * Squash, 0f, dim * Ease(t / .2f) * (1f - Ease((t - 1.5f) / .6f)));

            // the bell
            float s = BellH * H / BellPx * (.6f + .4f * Out(t / .15f)) * (1f + .05f * Mathf.Exp(-hit * hit * 200f));
            Vector2 pivot = anchor + new Vector2(.12f * H, Hang * H + .04f * H * Mathf.Sin(t * 5f));
            float angle = Rest + Swing(t);
            bell.localPosition = pivot;
            bell.localRotation = Quaternion.Euler(0f, 0f, angle);
            bell.localScale = new Vector3(s, s, 1f);
            float melt = Mathf.Clamp01((t - MeltAt) / .35f);
            bellSkin.enabled = t < MeltAt + .37f;
            mat.SetVector("_Pose", new Vector4(0f, 0f, 0f, (Swing(t - .05f) - Swing(t)) * Mathf.Deg2Rad * .9f));
            float ring = hit > 0f ? Mathf.Exp(-hit * 5.5f) : 0f;
            mat.SetVector("_Creature", new Vector4(melt, .1f + .45f * Mathf.Exp(-hit * hit * 60f), dim * Ease(t / .1f), ring));
            Vector2 mouth = pivot + Rotate(new Vector2(.49f * BellW, .19f * BellPx) - BellPivot, angle) * s;

            // the strike: a soft burst + 3 sound rings leaving the bell
            air.Draw(0, mouth, 2f * H, 2f * H, 0f, dim * .7f * (.25f * Ease(t / .3f) + Ease((t - .27f) / .04f)) * (1f - Ease((hit - .05f) / .4f)));
            for (int k = 0; k < 3; k++)
            {
                float u = (hit - .08f * k) / .55f;
                float w = H * (.4f + 2.6f * Out(u));
                if (u < 0f || u > 1f) air.Hide(1 + k);
                else air.Draw(1 + k, mouth, w, w * .6f, 0f, dim * .7f * (1f - u) * Ease(u / .08f), 0f, 0f, .5f); // r2: .85 rings piled over the Cleric
            }
            Ribbons(t, mouth, dim);
            Drops(t, hit, mouth, dim);
            BellSparks(t, pivot, angle, s, melt, dim);
            air.Upload();
            pool.Upload();
            Allies(t, hit, dim);
        }

        /// <summary>Water ribbons pouring from the bell, spiralling down and out to the circle's edge, turning as they go.</summary>
        void Ribbons(float t, Vector2 mouth, float dim)
        {
            for (int k = 0; k < ribbons; k++)
            {
                float t0 = .28f + .035f * (k % 3), u = (t - t0) / 1f;
                if (u < 0f || u > 1f) { air.Hide(4 + k); continue; }
                float e = Out(u), a0 = k * Mathf.PI * 2f / ribbons + .3f, ang = a0 + 1.9f * e;
                Vector2 ground = center + radius * (.08f + .92f * e) * new Vector2(Mathf.Cos(ang), Squash * Mathf.Sin(ang));
                Vector2 pos = Vector2.Lerp(mouth + (ground - center).normalized * (1.4f * H), ground, e) + Vector2.up * (H * (.15f + .35f * Mathf.Sin(Mathf.PI * u)));
                float w = H * (.45f + .7f * e);
                air.Draw(4 + k, pos, w, w * .9f, ang + 1.2f + 2.6f * u, dim * .8f * Ease((u - .1f) / .2f) * (1f - Ease((u - .55f) / .45f)), Mathf.Clamp01((u - .6f) / .4f), .2f * (1f - u)); // r1: opaque ribbons piled on the Cleric at the start
            }
        }

        static Vector2 Rotate(Vector2 v, float deg)
        {
            float a = deg * Mathf.Deg2Rad, c = Mathf.Cos(a), s = Mathf.Sin(a);
            return new Vector2(c * v.x - s * v.y, s * v.x + c * v.y);
        }

        void OnDestroy()
        {
            if (pool != null) Destroy(pool.mesh);
            if (air != null) Destroy(air.mesh);
            if (front != null) Destroy(front.mesh);
            if (floor != null) Destroy(floor.mesh);
            if (bellMesh != null) Destroy(bellMesh);
            if (mat) Destroy(mat);
        }
    }
}
