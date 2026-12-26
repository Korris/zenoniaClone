using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM02 Astral Lance flight picture (Hybrid VFX): the painted crystal spear (T01, colours untouched) rides the REAL projectile head (SkillBolt
    /// Tick -> `Tick(at, dir)`), the painted energy tail (T02) is glued behind it and stretched by speed (1.4 -> 3.4 H over the first 90 ms),
    /// painted stars (T06) / crystal shards (T07) shed behind it as real ParticleSystems. Both sprites use Shaders/AstralLanceSprite.
    ///   0..60 ms   spear emerges from the tail forward (reveal), 25 ms flash; the tail grows from the head backwards;
    ///   flight     full spear shown the whole way, lilac energy flow scrolling 3 UV/s;
    ///   End        spear held 60 ms at the end of the 6 tiles, then dissolves tail first over 160 ms; the tail stretches along the flown path
    ///              (120 ms) and dissolves from its far end over 300 ms while stars and shards rise off the line.
    /// Gameplay (damage, speed, range, pierce) is untouched: this only draws at the positions SkillBolt reports.
    /// </summary>
    public sealed class BattlemageAstralLanceFlight : MonoBehaviour
    {
        const float Hh = BattlemageLook.H;
        // 23/12 user: "như sợi chỉ, bé tí". Old sizes were multiples of BattlemageLook.H (20.5 = body only) -> spear 35 x 11 units, under one hero.
        // Now in hero heights (38 units incl. ears): spear 2.75 hero = 104 units long, 32 wide (PNG aspect 934:289 kept, never squashed);
        // tail 0.8 hero wide, 1.6 -> 4 hero long. The spear is rotated in the picture plane only (scale stays (len, len / aspect)).
        const float HeroH = BattlemageAstralLanceArt.HeroH;
        const float SpearLen = 2.75f * HeroH, TailH = 0.8f * HeroH, TailMin = 1.6f * HeroH, TailMax = 4f * HeroH;

        ClericLightFx host;
        SpriteRenderer spear, tail;
        MaterialPropertyBlock block;
        ParticleSystem stars, shards;
        Vector2 at, dir = Vector2.right, startAt, tailPivot;
        float t, endT, flow, nextShed, tailLenAtEnd, tailLenFinal;
        bool ended;

        public static BattlemageAstralLanceFlight Spawn(ClericLightFx host, Vector2 start, Vector2 dir)
        {
            var go = new GameObject("BmAstralLanceFlight");
            go.transform.SetParent(host.transform, false);
            var f = go.AddComponent<BattlemageAstralLanceFlight>();
            f.host = host; f.at = f.startAt = start; f.dir = dir.sqrMagnitude > 1e-4f ? dir.normalized : Vector2.right;
            f.block = new MaterialPropertyBlock();
            f.tail = BattlemageAstralLanceArt.Renderer(go.transform, "Tail", BattlemageAstralLanceArt.Trail, -14);
            f.spear = BattlemageAstralLanceArt.Renderer(go.transform, "Spear", BattlemageAstralLanceArt.Spear, -10);
            bool far = host.Lod == FxTier.Far;
            f.stars = BattlemageAstralLanceArt.Particles(go.transform, "Stars", BattlemageAstralLanceArt.StarMat, far ? 24 : 80, -9);
            f.shards = BattlemageAstralLanceArt.Particles(go.transform, "Shards", BattlemageAstralLanceArt.ShardMat, far ? 16 : 48, -9);
            f.Place();
            return f;
        }

        /// <summary>Every frame of the flight: `at` = projectile head (picture height), `dir` = flight direction.</summary>
        public void Tick(Vector2 at, Vector2 dir)
        {
            if (ended) return;
            this.at = at;
            if (dir.sqrMagnitude > 1e-4f) this.dir = dir.normalized;
            if (host != null && FeelConfig.FxOn && host.AgeMs >= nextShed) Shed();
        }

        /// <summary>Flight over at `at`: the spear holds, then dissolves; the tail stretches along the flown path; stars + shards rise off the line.</summary>
        public void End(Vector2 at)
        {
            if (ended) return;
            Tick(at, dir);
            ended = true; endT = t;
            tailLenAtEnd = TailLen(t);
            tailLenFinal = Mathf.Clamp(Vector2.Distance(startAt, at) + SpearLen, tailLenAtEnd, 7f * HeroH);
            if (!FeelConfig.FxOn) return;
            int n = host.Count(14);
            for (int i = 0; i < n; i++)
            {
                Vector2 p = Vector2.Lerp(startAt, at, (i + Random.value) / n);
                Vector2 up = new Vector2(Random.Range(-4f, 4f), Random.Range(8f, 20f));
                if (i % 3 == 2) BattlemageAstralLanceArt.Emit(shards, p, up * 1.3f, Random.Range(2.2f, 3.2f), Random.Range(0.3f, 0.45f), 0.95f, Random.Range(0f, 360f));
                else BattlemageAstralLanceArt.Emit(stars, p, up, i % 4 == 0 ? Random.Range(3.4f, 4.6f) : Random.Range(1.8f, 2.8f), Random.Range(0.35f, 0.5f), 1f, Random.Range(0f, 360f));
            }
        }

        /// <summary>A monster was pierced at `at`: a burst of stars and shards thrown out of the impact (the star picture itself is BattlemageAstralLanceImpact).</summary>
        public void Pierce(Vector2 at)
        {
            if (!FeelConfig.FxOn) return;
            int ns = host.Count(4), nd = host.Count(5);
            for (int i = 0; i < ns; i++)
            {
                float a = Random.Range(0f, 360f) * Mathf.Deg2Rad;
                // big star 10-14 % of the hero (38 units), small 5-8 %
                BattlemageAstralLanceArt.Emit(stars, at, new Vector2(Mathf.Cos(a), Mathf.Sin(a)) * Random.Range(14f, 30f), i == 0 ? Random.Range(4.2f, 5.2f) : Random.Range(2.0f, 3.0f), Random.Range(0.28f, 0.4f), 1f, Random.Range(0f, 360f));
            }
            for (int i = 0; i < nd; i++)
            {
                float a = Random.Range(0f, 360f);
                Vector2 v = new Vector2(Mathf.Cos(a * Mathf.Deg2Rad), Mathf.Sin(a * Mathf.Deg2Rad)) * Random.Range(24f, 46f);
                BattlemageAstralLanceArt.Emit(shards, at, v, Random.Range(2.4f, 3.6f), Random.Range(0.25f, 0.38f), 1f, a - 45f); // shard texture points up-right
            }
        }

        // stars (and every other time a shard) shed behind the head while it flies
        void Shed()
        {
            bool own = host.Own;
            nextShed = host.AgeMs + (own ? 36f : 90f);
            Vector2 side = new Vector2(-dir.y, dir.x) * Random.Range(-1f, 1f);
            Vector2 p = at - dir * Random.Range(8f, 22f) + side * 5f;
            if (Random.value < 0.4f) BattlemageAstralLanceArt.Emit(shards, p, -dir * 14f + side * 12f, Random.Range(1.8f, 2.6f), Random.Range(0.25f, 0.35f), 0.95f, Random.Range(0f, 360f));
            else BattlemageAstralLanceArt.Emit(stars, p, side * 10f + new Vector2(0f, 6f), Random.Range(1.5f, 2.6f), Random.Range(0.28f, 0.4f), 1f, Random.Range(0f, 360f));
        }

        // energy tail length at flight time `ms`: stretched by speed, 1.4 H -> 3.4 H in 90 ms
        static float TailLen(float ms) { return Mathf.Lerp(TailMin, TailMax, BattlemageAstralLanceArt.Smooth(ms / 90f)); }

        void Place() { LateUpdate(); }

        void LateUpdate()
        {
            if (host == null) { Destroy(gameObject); return; }
            t += GameClock.Dt * 1000f;
            bool on = FeelConfig.FxOn;
            float far = host.Lod == FxTier.Far ? 0.7f : 1f;
            float ang = Mathf.Atan2(dir.y, dir.x) * Mathf.Rad2Deg;
            Quaternion rot = Quaternion.Euler(0f, 0f, ang);
            float dt = GameClock.Dt;

            if (!ended)
            {
                flow -= 3f * dt;
                float emerge = BattlemageAstralLanceArt.Smooth(t / 60f), flash = t < 25f ? 0.6f : 0f;
                Vector2 tip = at + dir * 0.15f * Hh;
                float s = Mathf.Lerp(0.75f, 1f, emerge);
                SetSpear(tip, rot, s, emerge, 0f, flash, flow, 1f);
                tailPivot = tip - dir * 0.5f * SpearLen;
                SetTail(tailPivot, rot, TailLen(t), 0f, flow * 0.8f, 0.9f * far, BattlemageAstralLanceArt.Smooth((t + 30f) / 70f));
                spear.enabled = tail.enabled = on;
            }
            else
            {
                float te = t - endT;
                float dS = BattlemageAstralLanceArt.Smooth((te - 60f) / 160f);
                Vector2 tip = at + dir * 0.15f * Hh;
                spear.enabled = on && te < 240f;
                if (spear.enabled) SetSpear(tip, rot, 1f + 0.06f * dS, 1f, dS, 0f, flow, 1f);
                float len = Mathf.Lerp(tailLenAtEnd, tailLenFinal, BattlemageAstralLanceArt.Smooth(te / 120f));
                float dT = BattlemageAstralLanceArt.Smooth((te - 50f) / 300f);
                tail.enabled = on && te < 380f;
                if (tail.enabled) SetTail(tailPivot, rot, len, dT, flow * 0.8f, 0.9f * far, 1f);
                if (te > 900f) Destroy(gameObject);
            }
        }

        void SetSpear(Vector2 tip, Quaternion rot, float scale, float reveal, float dissolve, float flash, float flow, float alpha)
        {
            Transform tr = spear.transform;
            tr.position = new Vector3(tip.x, tip.y, 0f); tr.rotation = rot;
            tr.localScale = new Vector3(SpearLen * scale, SpearLen / BattlemageAstralLanceArt.SpearAspect * scale, 1f);
            BattlemageAstralLanceArt.Apply(spear, block, reveal, 1f, dissolve, flash, 0.3f, flow, alpha);
        }

        void SetTail(Vector2 pivot, Quaternion rot, float len, float dissolve, float flow, float alpha, float reveal)
        {
            Transform tr = tail.transform;
            tr.position = new Vector3(pivot.x, pivot.y, 0f); tr.rotation = rot;
            tr.localScale = new Vector3(len, TailH, 1f);
            BattlemageAstralLanceArt.Apply(tail, block, reveal, -1f, dissolve, 0f, 0.25f, flow, alpha);
        }
    }
}
