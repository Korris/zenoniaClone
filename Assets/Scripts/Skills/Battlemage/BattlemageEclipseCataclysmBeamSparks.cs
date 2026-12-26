using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 beam V2 moving bits (see BattlemageEclipseCataclysmBeam): 8 painted B03 energy streaks racing from the eclipse down to the ground
    /// (100-180 ms each, out of phase, while the beam is fed: u 0 .. last tick + 110) and a pool of painted B08 shards thrown out of the foot on
    /// every damage tick (4 per tick, 10 on the last; 180-320 ms, 300-500 on the last), spinning and falling. Pooled SpriteRenderers, hand-simulated.
    /// </summary>
    sealed class BattlemageEclipseCataclysmBeamSparks
    {
        struct Shard { public SpriteRenderer R; public Vector2 P, V; public float Born, Life, Size, Spin, Rot; public bool Live; }

        const int Streaks = 8, Pool = 26;
        const float Gap = SkillTable.BmEclipseTickGapMs, Last = SkillTable.BmEclipseExtraTicks * SkillTable.BmEclipseTickGapMs;
        readonly SpriteRenderer[] streaks = new SpriteRenderer[Streaks];
        readonly Shard[] shards = new Shard[Pool];
        readonly MaterialPropertyBlock blk = new MaterialPropertyBlock();
        int firedTicks;

        public BattlemageEclipseCataclysmBeamSparks(Transform parent)
        {
            for (int i = 0; i < Streaks; i++) streaks[i] = BattlemageEclipseCataclysmArt.Make(parent, "BeamStreak" + i, BattlemageEclipseCataclysmArt.BStreak);
            for (int i = 0; i < Pool; i++) shards[i].R = BattlemageEclipseCataclysmArt.Make(parent, "BeamShard" + i, BattlemageEclipseCataclysmArt.BShard);
        }

        static float Hash(float n) { float s = Mathf.Sin(n * 12.9898f) * 43758.5453f; return s - Mathf.Floor(s); }

        /// <summary>u = ms after the first tick, bh = beam height (units), width = the beam's current width factor, o = the ground-row sort base.</summary>
        public void Lay(Vector2 centre, float u, float bh, float width, bool active, float k, int o)
        {
            bool deep = ClericLightFx.Deep;
            Quaternion tilt = deep ? View25D.Tilt : Quaternion.identity;
            float H = BattlemageLook.H, rise = deep ? ClericLightFx.PictureRise : 1f;
            bool fed = active && u < Last + 110f;
            for (int i = 0; i < Streaks; i++)
            {
                float dur = 100f + 80f * Hash(i + 1f), cycle = dur + 20f + 50f * Hash(i + 8f);
                float local = Mathf.Repeat(u + Hash(i + 12f) * cycle, cycle);
                SpriteRenderer r = streaks[i];
                r.enabled = fed && local < dur;
                if (!r.enabled) continue;
                float x = local / dur, len = 1.8f * H, cy = Mathf.Lerp(bh - 0.5f * len, 0.5f * len, x);
                r.transform.position = BattlemageEclipseCataclysmBeam.Stand(centre, new Vector2((Hash(i + 3f) - 0.5f) * 1.6f * H * width, cy), deep);
                r.transform.rotation = tilt;
                // sprite = 1 unit wide, `ar` tall: scale.y = wanted height / ar
                float w = 0.32f * H * width, ar = r.sprite.rect.height / r.sprite.rect.width;
                r.transform.localScale = new Vector3(w, len * rise / ar, 1f);
                r.sortingOrder = o + 9;
                BattlemageEclipseCataclysmArt.Set(r, blk, Mathf.Sin(x * Mathf.PI) * 0.85f * k, 1f, 0f, 0f, 0f, 0.25f);
            }

            // fire the shards of every tick that has passed (once each)
            if (active)
                while (firedTicks <= SkillTable.BmEclipseExtraTicks && u >= firedTicks * Gap)
                {
                    Fire(firedTicks == SkillTable.BmEclipseExtraTicks, firedTicks * Gap, H);
                    firedTicks++;
                }
            for (int i = 0; i < Pool; i++)
            {
                Shard s = shards[i];
                float t = u - s.Born;
                bool on = active && s.Live && t >= 0f && t < s.Life;
                s.R.enabled = on;
                if (!on) continue;
                float sec = t * 0.001f, life = t / s.Life;
                Vector2 off = s.P + s.V * sec + new Vector2(0f, -0.5f * 8f * H * sec * sec);
                s.R.transform.position = BattlemageEclipseCataclysmBeam.Stand(centre, off, deep);
                s.R.transform.rotation = tilt * Quaternion.Euler(0f, 0f, s.Rot + s.Spin * sec);
                float sz = s.Size * Mathf.Lerp(1f, 0.55f, life);
                s.R.transform.localScale = new Vector3(sz, sz * rise, 1f);
                s.R.sortingOrder = o + 14;
                BattlemageEclipseCataclysmArt.Set(s.R, blk, (life < 0.6f ? 1f : 1f - BattlemageEclipseCataclysmArt.Smooth((life - 0.6f) / 0.4f)) * k, 1f, 0f, 0f, 0f, 0.15f);
            }
        }

        /// <summary>Throws 4 shards (10 on the last tick) out of the beam foot, born at u = `at`.</summary>
        void Fire(bool last, float at, float H)
        {
            int n = last ? 10 : 4;
            for (int i = 0; i < Pool && n > 0; i++)
            {
                if (shards[i].Live && at - shards[i].Born < shards[i].Life) continue;
                float ang = Random.Range(20f, 160f) * Mathf.Deg2Rad, sp = (last ? Random.Range(5f, 9f) : Random.Range(3f, 6f)) * H;
                shards[i].Live = true;
                shards[i].Born = at;
                shards[i].P = new Vector2(Random.Range(-0.3f, 0.3f) * H, 0.15f * H);
                shards[i].V = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * sp;
                shards[i].Life = last ? Random.Range(300f, 500f) : Random.Range(180f, 320f);
                shards[i].Size = Random.Range(0.3f, 0.5f) * H * 0.55f;          // sprite is 1 unit wide; B08 is ~1.85x taller than wide
                shards[i].Rot = ang * Mathf.Rad2Deg - 90f;                      // the long axis points along the throw
                shards[i].Spin = Random.Range(-360f, 360f);
                n--;
            }
        }
    }
}
