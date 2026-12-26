using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 Eclipse Cataclysm hybrid: the burst's flying pieces, pooled and simulated by hand (picture space: x right, y up, units from the ground
    /// centre): 9 painted crystal shards (T07, big, thrown up, spinning, falling) and 8 painted stars (T08, 5-8 % - 14 % of the hero height, drift
    /// up and twinkle). Fired once at the hit (H); all gone by H + 760 ms (the whole picture is gone by H + 800).
    /// </summary>
    sealed class BattlemageEclipseCataclysmDebris
    {
        struct Piece { public SpriteRenderer R; public Vector2 P, V; public float Rot, Spin, Size, Life, Delay, Gravity; public bool Star; }

        const int Shards = 9, Stars = 8;
        readonly Piece[] pieces = new Piece[Shards + Stars];
        readonly MaterialPropertyBlock blk = new MaterialPropertyBlock();
        float firedAt = -1f;

        public BattlemageEclipseCataclysmDebris(Transform parent)
        {
            for (int i = 0; i < pieces.Length; i++)
                pieces[i].R = BattlemageEclipseCataclysmArt.Make(parent, i < Shards ? "EclipseShard" + i : "EclipseStar" + i, i < Shards ? BattlemageEclipseCataclysmArt.Debris : BattlemageEclipseCataclysmArt.Star);
        }

        /// <summary>Throws everything out of the burst at host age `age` (ms); `R` = the circle radius (units).</summary>
        public void Fire(float age, float R)
        {
            if (firedAt >= 0f) return;
            firedAt = age;
            float H = BattlemageLook.H;
            for (int i = 0; i < pieces.Length; i++)
            {
                bool star = i >= Shards;
                float a = Random.value * Mathf.PI * 2f, d = Random.Range(0.05f, star ? 0.45f : 0.22f) * R;
                pieces[i].Star = star;
                pieces[i].P = new Vector2(Mathf.Cos(a) * d, Mathf.Sin(a) * d * 0.5f + 0.1f * H);
                pieces[i].V = star ? new Vector2(Random.Range(-1.2f, 1.2f), Random.Range(0.8f, 2.4f)) * H : new Vector2(Random.Range(-2.2f, 2.2f), Random.Range(3f, 5.2f)) * H;
                pieces[i].Gravity = star ? 0.4f * H : 9.5f * H;
                pieces[i].Size = star ? Random.Range(0.14f, 0.26f) * H : Random.Range(0.24f, 0.4f) * H;
                pieces[i].Rot = Random.Range(0f, 360f);
                pieces[i].Spin = star ? Random.Range(-40f, 40f) : Random.Range(-420f, 420f);
                pieces[i].Delay = star ? Random.Range(0f, 160f) : Random.Range(0f, 50f);
                pieces[i].Life = star ? Random.Range(520f, 740f) : Random.Range(520f, 700f);
            }
        }

        /// <summary>Moves / draws the pieces at host age `age`; `centre` = the ground centre; `k` = crowd LOD alpha scale.</summary>
        public void Lay(Vector2 centre, float age, bool fxOn, float k)
        {
            bool deep = ClericLightFx.Deep;
            Quaternion tilt = deep ? View25D.Tilt : Quaternion.identity;
            float rise = deep ? ClericLightFx.PictureRise : 1f;
            int order = FeelConfig.FxOrder + 8;
            for (int i = 0; i < pieces.Length; i++)
            {
                Piece p = pieces[i];
                float t = firedAt < 0f ? -1f : age - firedAt - p.Delay;
                bool on = fxOn && t >= 0f && t < p.Life;
                p.R.enabled = on;
                if (!on) continue;
                float s = t * 0.001f, u = t / p.Life;
                Vector2 off = p.P + p.V * s + new Vector2(0f, -0.5f * p.Gravity * s * s);
                p.R.transform.position = deep ? ClericLightFx.PicturePoint(centre, off) : new Vector3(centre.x + off.x, centre.y + off.y, 0f);
                p.R.transform.rotation = tilt * Quaternion.Euler(0f, 0f, p.Rot + p.Spin * s);
                float tw = p.Star ? 1f + 0.25f * Mathf.Sin(t * 0.03f + i) : 1f;            // stars twinkle
                float size = p.Size * tw * (p.Star ? Mathf.Lerp(0.5f, 1f, BattlemageEclipseCataclysmArt.Smooth(t / 90f)) : 1f);
                p.R.transform.localScale = new Vector3(size, size * rise, 1f); // natural aspect kept; deep maps shorten heights like every standing picture
                p.R.sortingOrder = order + (p.Star ? 1 : 0);
                BattlemageEclipseCataclysmArt.Set(p.R, blk, (u < 0.65f ? 1f : 1f - BattlemageEclipseCataclysmArt.Smooth((u - 0.65f) / 0.35f)) * 0.95f * k, 1f, 0f, 0f, 0f, p.Star ? 0.25f : 0f);
            }
        }
    }
}
