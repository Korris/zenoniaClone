using System.Collections.Generic;
using UnityEngine;
using static ZenoniaProto.ClericRiteArt;

namespace ZenoniaProto
{
    /// <summary>
    /// Divine Ascension's painted rite (ChatGPT "Phượng hoàng tái sinh", 19/12/2026 user: "nhìn skill Sanctuary mà học hỏi"), built like
    /// ForestSpirit: batched painted quads + ClericRite.shader. 2.9 s, release (heal + revive, SkillTable atMs 900) at 0.9 s:
    ///  pond    0-2.9  a sacred pond of light over the whole 5-tile circle, petal rim on the gameplay radius, rings gathering in, a wave out at 0.9;
    ///  lotuses 0.06-0.7 buds rise across the circle centre -> edge, bloom in a wave behind the release (0.9-1.25), sway, dissolve up 1.85-2.8;
    ///  phoenix 0-0.9  folded phoenix rises behind the Cleric; 0.74-0.95 crossfades to the deformable spread phoenix whose wings open, beat,
    ///                 glide; it climbs, then dissolves tail -> crest 1.55-2.4 with sparks along the edge (sound divine-ascension-phoenix at 0.88);
    ///  lights  0-0.9  ~200 golden motes / feathers / sparkles spiral into the raised hand, burst out at 0.9, orbit, rise, fade (PhoenixRebirth.Lights.cs);
    ///  fallen  every dead ally in the circle: a big lotus bud under them, blooming at the revive, a halo ring (ClericReviveFx adds its light).
    /// Crowd: own cast full, party ~half, strangers ~a quarter (clock.Lod), alpha * clock.Dim.
    /// </summary>
    public sealed partial class PhoenixRebirth : MonoBehaviour
    {
        // Atlas rects (left, bottom, right, top) from Tools/build-cleric-rite-atlas.py
        static readonly Vector4 SpreadUv = new Vector4(.0098f, .5117f, .4902f, .9883f), FoldedUv = new Vector4(.5723f, .5098f, .9277f, .9902f),
            BudUv = new Vector4(.0361f, .0098f, .4629f, .4902f), BloomUv = new Vector4(.5098f, .0850f, .9902f, .4150f);
        const float BudAspect = 437f / 492f, BloomAspect = 492f / 338f, FoldedAspect = 364f / 492f;
        const float H = 24f, Release = .9f, Squash = ClericLightFx.Squash, Reach = 1.18f;
        static readonly string[] WingSounds = { "skills/cleric/divine-ascension-phoenix-a", "skills/cleric/divine-ascension-phoenix-b" };

        ClericLightFx clock;
        Material mat;
        ClericRiteQuads pond, folded;
        Transform bird;
        Mesh birdMesh;
        MeshRenderer birdSkin;
        Vector2 center;
        Vector2[] fallen;
        Vector3[] plants;   // x, y = offset in radii (y already squashed), z = distance 0..1
        float radius;
        int lotuses;
        bool sang;

        /// <summary>Adds the rite to the Ascension light clock; false when the shader / atlas is missing (the caller keeps the old pictures).</summary>
        public static bool Attach(ClericLightFx fx, float radius, List<Vector2> fallenAllies)
        {
            Material m = Make("divine-ascension-atlas", new Color(1f, .86f, .5f), new Color(1f, .97f, .86f), new Color(.56f, .93f, .58f), new Color(1f, .95f, .7f));
            if (m == null) return false;
            var rite = fx.gameObject.AddComponent<PhoenixRebirth>();
            rite.clock = fx;
            rite.mat = m;
            rite.radius = radius;
            rite.center = fx.Anchor;
            rite.fallen = fallenAllies.ToArray();
            rite.Build();
            return true;
        }

        void Build()
        {
            lotuses = clock.Own ? 46 : clock.Lod == FxTier.Near ? 26 : 12;
            plants = new Vector3[lotuses];
            for (int j = 0; j < lotuses; j++)
            {
                float a = j * 2.39996f + Hash(j) * .6f;
                float d = .2f + .76f * Mathf.Sqrt((j + .5f) / lotuses) + .04f * (Hash(j + 50) - .5f);
                plants[j] = new Vector3(d * Mathf.Cos(a), d * Squash * Mathf.Sin(a), Mathf.Clamp01(d));
            }
            System.Array.Sort(plants, (p, q) => q.y.CompareTo(p.y)); // far (upper) plants first: the near ones paint over them
            pond = new ClericRiteQuads(transform, mat, 1 + 2 * lotuses + 3 * fallen.Length, UltimateFx.GroundFxOrder + 2);
            pond.Tile(0, Pool);
            for (int j = 0; j < lotuses; j++) { pond.Tile(1 + 2 * j, Painted, BudUv); pond.Tile(2 + 2 * j, Painted, BloomUv); }
            for (int k = 0; k < fallen.Length; k++)
            {
                int n = 1 + 2 * lotuses + 3 * k;
                pond.Tile(n, Ring); pond.Tile(n + 1, Painted, BudUv); pond.Tile(n + 2, Painted, BloomUv);
            }
            pond.Seal();
            int behind = GameConfig.OrderBase(clock.Anchor.y) - 2;
            folded = new ClericRiteQuads(transform, mat, 1, behind - 1);
            folded.Tile(0, Painted, FoldedUv);
            folded.Seal();
            bird = Creature(transform, mat, SpreadUv, Phoenix, 605f, 600f, new Vector2(302f, 0f), behind - 1, out birdMesh, out birdSkin);
            BuildLights(behind);
        }

        void LateUpdate()
        {
            float t = clock.AgeMs * .001f, hit = t - Release;
            float dim = clock.Dim;
            mat.SetVector("_Clock", new Vector4(t, hit, t - 2.9f, 1f / Reach));
            Pond(t, dim);
            Bird(t, hit, dim);
            Lights(t, hit, dim);
            if (!sang && t >= Release - .02f)
            {
                sang = true;
                if (clock.Lod != FxTier.Far) GameSfx.PlayAny(WingSounds, clock.Own ? .8f : .4f);
            }
        }

        void Pond(float t, float dim)
        {
            float r = radius, size = 2f * r * Reach;
            pond.Draw(0, center, size, size * Squash, 0f, dim * Ease(t / .25f) * (1f - Ease((t - 2.2f) / .65f)));
            for (int j = 0; j < lotuses; j++)
            {
                Vector3 pl = plants[j];
                float d = pl.z, seed = Hash(j + 9);
                float w = H * (.42f + .24f * seed);
                float t0 = .06f + d * .62f + .05f * seed, tb = Release + d * .34f, td = 1.85f + d * .45f + .1f * seed;
                float g = Out((t - t0) / .28f), pop = 1f + .2f * Mathf.Sin(Mathf.Clamp01((t - t0) / .34f) * Mathf.PI);
                float b = Ease((t - tb) / .14f), open = Mathf.Lerp(.55f, 1f, Out((t - tb) / .25f)) + .12f * Mathf.Sin(Mathf.Clamp01((t - tb) / .36f) * Mathf.PI);
                float sway = .07f * Mathf.Sin(t * 2.1f + j * 1.7f) + .03f * Mathf.Sin(t * 3.3f + j);
                float melt = Mathf.Clamp01((t - td) / .5f), wash = Mathf.Exp(-(t - tb) * (t - tb) * 40f);
                Vector2 foot = center + r * new Vector2(pl.x, pl.y);
                float bw = w * .62f * g * pop;
                pond.DrawFoot(1 + 2 * j, foot, bw, bw / BudAspect, sway, dim * g * (1f - b), 0f, .3f * Ease((t - tb + .3f) / .3f));
                float fw = w * open;
                pond.DrawFoot(2 + 2 * j, foot + Vector2.down * (.06f * w), fw, fw / BloomAspect, sway * .6f, dim * b, melt, wash);
            }
            for (int k = 0; k < fallen.Length; k++)
            {
                int n = 1 + 2 * lotuses + 3 * k;
                Vector2 at = fallen[k] + Vector2.down * (.12f * H);
                float g = Out((t - .12f) / .35f), b = Ease((t - Release) / .12f), wash = Mathf.Exp(-(t - Release) * (t - Release) * 25f);
                float halo = Ease((t - .3f) / .5f) * (1f - Ease((t - 2.2f) / .6f));
                pond.Draw(n, at + Vector2.up * (.1f * H), 1.9f * H * (1f + .08f * Mathf.Sin(t * 5f)), 1.9f * H * Squash, 0f, dim * halo * (.55f + .45f * wash), 0f, 0f, 0f);
                float bw = .72f * H * g;
                pond.DrawFoot(n + 1, at, bw, bw / BudAspect, .05f * Mathf.Sin(t * 2.4f + k), dim * g * (1f - b), 0f, Ease((t - .5f) / .4f));
                float fw = 1.25f * H * (Mathf.Lerp(.5f, 1f, Out((t - Release) / .3f)) + .1f * Mathf.Sin(Mathf.Clamp01((t - Release) / .4f) * Mathf.PI));
                pond.DrawFoot(n + 2, at + Vector2.down * (.08f * H), fw, fw / BloomAspect, 0f, dim * b * (1f - Ease((t - 2.4f) / .45f)), Mathf.Clamp01((t - 2.2f) / .6f), wash);
            }
            pond.Upload();
        }

        void Bird(float t, float hit, float dim)
        {
            Vector2 anchor = clock.Anchor;
            float bob = .04f * H * Mathf.Sin(t * 4.2f);
            float fh = 1.5f * H;
            Vector2 ffoot = anchor + new Vector2(.1f * H, Mathf.Lerp(.05f, .3f, Out(t / .75f)) * H + bob);
            float fa = dim * Ease(t / .25f) * (1f - Ease((t - .74f) / .14f));
            folded.DrawFoot(0, ffoot, fh * FoldedAspect, fh, .04f * Mathf.Sin(t * 3f), fa, 0f, Ease((t - .5f) / .3f));
            folded.Upload();

            float present = Ease((t - .72f) / .1f);
            float hs = 2.35f * H, s = hs / 600f, melt = Mathf.Clamp01((t - 1.55f) / .85f);
            birdSkin.enabled = present > .001f && t < 2.5f;
            if (!birdSkin.enabled) { if (t > 1f) Farewell(t, anchor, s, melt, dim); return; }
            float climb = Ease((t - 1.05f) / 1.5f);
            bird.localPosition = anchor + new Vector2(0f, (-.05f + .75f * climb) * H + bob); // capture r1: 2.7 H climbing 1 H left the close camera
            bird.localScale = new Vector3(s, s, 1f) * (1f + .06f * Mathf.Exp(-hit * hit * 30f));
            float fold = 1f - Out((t - .74f) / .21f);
            float since = Mathf.Max(0f, t - .95f);
            float lift = t < .95f ? 0f : .32f * Mathf.Cos(since * Mathf.PI * 2f / .56f) * Mathf.Exp(-since * 1.05f) + .05f * Mathf.Sin(t * 3f);
            float nod = .1f * Mathf.Sin(t * 2.6f) - .22f * Mathf.Exp(-hit * hit * 25f);
            mat.SetVector("_Pose", new Vector4(fold, lift, nod, 1f));
            float wash = Mathf.Max(Ease((t - .62f) / .28f) * (1f - Ease((t - .95f) / .5f)), .35f * Ease(melt * 3f));
            mat.SetVector("_Creature", new Vector4(melt, wash, dim * present, 0f));
            Farewell(t, anchor, s, melt, dim);
        }

        void OnDestroy()
        {
            if (pond != null) Destroy(pond.mesh);
            if (folded != null) Destroy(folded.mesh);
            if (lights != null) Destroy(lights.mesh);
            if (sparks != null) Destroy(sparks.mesh);
            if (halo != null) Destroy(halo.mesh);
            if (birdMesh != null) Destroy(birdMesh);
            if (mat) Destroy(mat);
        }
    }
}
