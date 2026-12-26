using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM06 Rune Ward end of the picture (plan pham tan "Phản lực", hybrid): at the reflect pulse (SkillTable.BmWardPulseMs, OnStrike) the painted
    /// T06 rebound ring bursts out on the ground round the caster (0.45 -> 1.0 of the pulse diameter in 360 ms ease-out, full for 150 ms then
    /// fading to 380 ms; the art is already elliptical, so it is sized by width and squashed to the view: flat x0.7, 2.5D round), a T04 flash +
    /// shards on each monster the wave reaches, and T07 shards (3 painted sizes, real ParticleSystems) fly out from the shell's rim: Shards() is also
    /// called when the shell breaks / times out. Self-destroys after ~1.2 s. Sprite size by the VISIBLE part: big shard ~7 % of the hero height.
    /// </summary>
    sealed class BattlemageRuneWardRebound : MonoBehaviour
    {
        const float RingMs = 380f, GrowMs = 360f, LifeMs = 1200f, HeroH = 1.85f;
        static readonly int GlowId = Shader.PropertyToID("_Glow"), TexId = Shader.PropertyToID("_MainTex");
        static readonly string[] ShardArt = { BattlemageRuneWardArt.Shard, BattlemageRuneWardArt.ShardSmall, BattlemageRuneWardArt.ShardTiny };
        static readonly float[] ShardSize = { 0.07f, 0.045f, 0.025f };

        struct Spark { public SpriteRenderer R; public float At; }
        SpriteRenderer ring;
        readonly List<Spark> sparks = new List<Spark>(8);
        readonly MaterialPropertyBlock blk = new MaterialPropertyBlock();
        float ageMs, diameter, dim;
        int order;

        /// <summary>The pulse: ring + monster sparks + shards. `radius` = strike radius in units, `hit` = monsters inside it (may be null).</summary>
        public static void Pulse(SkillContext ctx, float radius, Vector2 center, List<Monster> hit)
        {
            if (!BattlemageRuneWardArt.Ready || !FeelConfig.FxOn) return;
            float H = BattlemageLook.H;
            var go = new GameObject("BmRuneWardRebound");
            var r = go.AddComponent<BattlemageRuneWardRebound>();
            r.dim = ClericLightFx.DimFor(ctx.Body.Hero, ctx.Body.Hero) >= 0.6f ? 1f : 0.6f;
            r.diameter = Mathf.Max(2f * radius, 1.2f * H) * 1.05f;           // the painted ring's outer edge fills ~95 % of its box
            r.order = UltimateFx.GroundFxOrder + 6;
            r.ring = BattlemageRuneWardArt.Make(go.transform, "Ring", BattlemageRuneWardArt.Rebound);
            go.transform.position = new Vector3(center.x, center.y, 0f);
            if (hit != null)
                for (int i = 0; i < hit.Count; i++)
                {
                    Monster m = hit[i];
                    if (m == null) continue;
                    var s = BattlemageRuneWardArt.Make(go.transform, "Spark" + i, BattlemageRuneWardArt.Hit);
                    Vector2 feet = m.Feet + new Vector2(0f, 0.35f * H);
                    s.transform.position = new Vector3(feet.x, feet.y, 0f);
                    s.sortingOrder = FeelConfig.FxOrder - 10;
                    // the wave reaches a monster after the share of the radius it sits at (~45 % of the ring's travel time)
                    r.sparks.Add(new Spark { R = s, At = Mathf.Clamp01((m.Feet - center).magnitude / Mathf.Max(1f, 0.5f * r.diameter)) * GrowMs * 0.45f });
                }
            Shards(center + new Vector2(0f, BattlemageRuneWardPainted.ShellMidY), 10, BattlemageRuneWardPainted.RimR, 2.2f);   // from the old shell's rim
        }

        /// <summary>Shards (T07, three sizes) flying out from the ring of radius `rim` units round `at`; `speedH` = speed in hero-body units / s.
        /// Own short-lived ParticleSystems, world space, fed by hand like the BM01 particles.</summary>
        public static void Shards(Vector2 at, int count, float rim, float speedH)
        {
            if (!BattlemageRuneWardArt.Ready || !FeelConfig.FxOn || count <= 0) return;
            var go = new GameObject("BmRuneWardShards");
            Destroy(go, 1.6f);
            float H = BattlemageLook.H;
            var systems = new ParticleSystem[ShardArt.Length];
            for (int s = 0; s < ShardArt.Length; s++) systems[s] = MakeSystem(go.transform, ShardArt[s], count + 4);
            for (int i = 0; i < count; i++)
            {
                int s = i % 3 == 0 ? 0 : i % 3 == 1 ? 1 : 2;
                Sprite sp = BattlemageRuneWardArt.Get(ShardArt[s]);
                if (sp == null || systems[s] == null) continue;
                float ang = Random.Range(0f, Mathf.PI * 2f);
                Vector2 dir = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang));
                float h = ShardSize[s] * HeroH * H * Random.Range(0.9f, 1.15f);   // visible height of the shard; width keeps the art aspect
                Vector2 p = at + dir * rim;
                Vector3 pos = ClericLightFx.Deep ? ClericLightFx.PicturePoint(at, dir * rim) : new Vector3(p.x, p.y, 0f);
                Vector3 vel = ClericLightFx.Deep ? View25D.Tilt * new Vector3(dir.x, dir.y * ClericLightFx.PictureRise, 0f) : new Vector3(dir.x, dir.y, 0f);
                systems[s].Emit(new ParticleSystem.EmitParams
                {
                    position = pos, velocity = vel * speedH * H * Random.Range(0.7f, 1.3f) + Vector3.up * 0.2f * H,
                    startSize3D = new Vector3(h * sp.rect.width / sp.rect.height, h, 1f), startLifetime = Random.Range(0.5f, 0.85f),
                    rotation = Random.Range(0f, 360f), startColor = Color.white
                }, 1);
            }
        }

        static ParticleSystem MakeSystem(Transform parent, string art, int max)
        {
            Material m = BattlemageRuneWardArt.ParticleMat(art);
            if (m == null) return null;
            var go = new GameObject("Shard_" + art);
            go.transform.SetParent(parent, false);
            var ps = go.AddComponent<ParticleSystem>();
            ps.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var main = ps.main;
            main.playOnAwake = false; main.loop = false; main.duration = 1f; main.maxParticles = max; main.startSize3D = true;
            main.simulationSpace = ParticleSystemSimulationSpace.World;
            var em = ps.emission; em.enabled = false;
            var shape = ps.shape; shape.enabled = false;
            var drag = ps.limitVelocityOverLifetime; drag.enabled = true; drag.drag = 2.2f; drag.limit = 1e4f;
            var col = ps.colorOverLifetime; col.enabled = true;
            var g = new Gradient();
            g.SetKeys(new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
                      new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 0.55f), new GradientAlphaKey(0f, 1f) });
            col.color = new ParticleSystem.MinMaxGradient(g);
            var size = ps.sizeOverLifetime; size.enabled = true;
            size.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 1f), new Keyframe(0.6f, 0.95f), new Keyframe(1f, 0.4f)));
            var rot = ps.rotationOverLifetime; rot.enabled = true; rot.z = new ParticleSystem.MinMaxCurve(-4f, 4f);
            var r = go.GetComponent<ParticleSystemRenderer>();
            r.sharedMaterial = m; r.renderMode = ParticleSystemRenderMode.Billboard;
            r.sortingOrder = FeelConfig.FxOrder - 8;
            ps.Play();
            return ps;
        }

        void LateUpdate()
        {
            ageMs += Time.deltaTime * 1000f;
            if (ageMs > LifeMs) { Destroy(gameObject); return; }
            bool deep = ClericLightFx.Deep;
            // ring: grows 45 -> 100 % (ease-out), opaque to 150 ms, gone by 380 ms
            float u = Mathf.Clamp01(ageMs / GrowMs), e = 1f - (1f - u) * (1f - u);
            float a = (1f - Mathf.Clamp01((ageMs - 150f) / (RingMs - 150f))) * dim;
            ring.enabled = ring.sprite != null && ageMs < RingMs;
            if (ring.enabled)
            {
                float w = diameter * Mathf.Lerp(0.45f, 1f, e);
                ring.transform.localPosition = Vector3.zero;
                ring.transform.localScale = new Vector3(w, w * (deep ? 1f : ClericLightFx.Squash) / (ring.sprite.rect.height / ring.sprite.rect.width), 1f);
                ring.sortingOrder = order;
                Draw(ring, a, 0.15f * (1f - u));
            }
            // flashes on the monsters when the wave reaches them: 25 ms bright, gone by 150 ms
            for (int i = 0; i < sparks.Count; i++)
            {
                float t = ageMs - sparks[i].At;
                SpriteRenderer s = sparks[i].R;
                s.enabled = s.sprite != null && t >= 0f && t < 150f;
                if (!s.enabled) continue;
                float f = t < 25f ? 1f : 1f - (t - 25f) / 125f, w = 0.45f * BattlemageLook.H * Mathf.Lerp(0.8f, 1.1f, Mathf.Clamp01(t / 60f));
                s.transform.localScale = new Vector3(w, w, 1f);
                s.transform.rotation = deep ? View25D.Tilt : Quaternion.identity;
                Draw(s, f * dim, 0.5f * f);
            }
        }

        void Draw(SpriteRenderer r, float alpha, float glow)
        {
            r.color = new Color(1f, 1f, 1f, Mathf.Clamp01(alpha));
            r.GetPropertyBlock(blk);
            blk.SetTexture(TexId, r.sprite.texture);
            blk.SetFloat(GlowId, glow);
            r.SetPropertyBlock(blk);
        }
    }
}
