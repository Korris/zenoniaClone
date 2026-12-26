using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// BM08 Eclipse Cataclysm "Hybrid VFX" picture (23/12/2026, plan pham tan bm-hybrid-plan-pham-tan.txt "BM08", visual weight 100 %): the painted
    /// pieces (RGB untouched, Shaders/EclipseCataclysmSprite) moved by values / transforms, timed from H = the real hit (OnStrike -> Strike(age);
    /// before that the nominal SkillTable.BmEclipseHitMs). Early phases are compressed by s = min(1, H / 700) when H is short (gameplay never waits).
    ///   H-700s..H-450s  Khai ấn   T03 seal revealed from the centre out (ease-out), turning 14 deg / s, alpha in 150s ms.
    ///   H-450s..H-200s  Nhật thực T01 eclipse 4.6 H above the spot, scale 40 -> 105 -> 100 %, alpha in 120s ms; T02 orbit circles it (70 deg / s).
    ///   H-200s..H       Giữ       eclipse held and breathing +-1.5 %, corona glow 0 -> 0.25 (energy gathers: converge motes are in the Fx file).
    ///   H+0..38         flash     glow 1 on beam / 0.5 burst (ultimate 35-40 ms), then fades over 90 ms; T04 beam reveals top-down in 45 ms.
    ///   H+40..250       hold      T04 beam + T05 ground burst clearly held (burst pops 55 -> 110 -> 100 %); T06 shockwave 20 -> 105 % of the circle (420 ms).
    ///   (23/12 extra ticks: 4 more damage ticks every 120 ms from H, so the hold below lasts Ext = 480 ms longer; each tick pulses beam + burst, rings a smaller shockwave and flashes at half strength)
    ///   H+250..500      beam narrows to 45 % and fades; burst fades by H+570; eclipse shrinks to 35 % and fades (H+250..H+700).
    ///   H+400..750      seal dissolves by angle (+4 % swell). T07 shards / T08 stars fly from H (BattlemageEclipseCataclysmDebris). All gone by H+800.
    /// Ground pieces (seal, shockwave) are 1:1 round under a parent squashed by ClericLightFx.Squash on the flat view (real circle on deep maps);
    /// standing pieces are camera-facing billboards (PicturePoint). Everything lives under the cast host, so it dies with it.
    /// </summary>
    public sealed class BattlemageEclipseCataclysmHybrid : MonoBehaviour
    {
        const float OrbHeightH = 4.6f;
        // extra damage ticks (SkillTable BmEclipseExtraTicks every BmEclipseTickGapMs after the hit): the held beam / burst phase is stretched by TickGap * ExtraTicks
        // and each tick pulses the beam + burst, rings a smaller shockwave and flashes (the first tick = the big slam, the rest lighter)
        const float TickGap = SkillTable.BmEclipseTickGapMs, Ext = SkillTable.BmEclipseExtraTicks * SkillTable.BmEclipseTickGapMs, GoneMs = 820f + Ext;
        ClericLightFx host;
        Vector2 centre;
        float R, nominalHit, hitAge;
        Transform groundRoot;
        SpriteRenderer seal, shock, shock2, burst, beam, core, orbit;
        BattlemageEclipseCataclysmDebris debris;
        BattlemageEclipseCataclysmBeam beamV2;   // null = the one-sprite T04 beam + T05 burst (`--eclipse-beam-old`)
        readonly MaterialPropertyBlock blk = new MaterialPropertyBlock();

        /// <summary>Builds the picture on `host` (centre = the chosen ground spot, R = circle radius in units, nominalHit = SkillTable.BmEclipseHitMs).</summary>
        public static BattlemageEclipseCataclysmHybrid Spawn(ClericLightFx host, Vector2 centre, float R, float nominalHit)
        {
            if (host == null || !BattlemageEclipseCataclysmArt.Ready) return null;
            var go = new GameObject("BmEclipseHybrid");
            go.transform.SetParent(host.transform, false);
            var h = go.AddComponent<BattlemageEclipseCataclysmHybrid>();
            h.host = host; h.centre = centre; h.R = Mathf.Max(8f, R); h.nominalHit = nominalHit; h.hitAge = nominalHit;
            h.groundRoot = new GameObject("Ground").transform;
            h.groundRoot.SetParent(go.transform, false);
            h.seal = BattlemageEclipseCataclysmArt.Make(h.groundRoot, "Seal", BattlemageEclipseCataclysmArt.Seal);
            h.shock = BattlemageEclipseCataclysmArt.Make(h.groundRoot, "Shock", BattlemageEclipseCataclysmArt.Shock);
            h.shock2 = BattlemageEclipseCataclysmArt.Make(h.groundRoot, "TickShock", BattlemageEclipseCataclysmArt.Shock);
            h.burst = BattlemageEclipseCataclysmArt.Make(go.transform, "Burst", BattlemageEclipseCataclysmArt.Burst);
            h.beam = BattlemageEclipseCataclysmArt.Make(go.transform, "Beam", BattlemageEclipseCataclysmArt.Beam);
            h.core = BattlemageEclipseCataclysmArt.Make(go.transform, "Core", BattlemageEclipseCataclysmArt.Core);
            h.orbit = BattlemageEclipseCataclysmArt.Make(go.transform, "Orbit", BattlemageEclipseCataclysmArt.Orbit);
            h.debris = new BattlemageEclipseCataclysmDebris(go.transform);
            if (BattlemageEclipseCataclysmArt.BeamV2Ready) h.beamV2 = new BattlemageEclipseCataclysmBeam(go.transform);
            return h;
        }

        /// <summary>The real hit happened at host age `age`: the post-hit phases follow it.</summary>
        public void Strike(float age) { hitAge = age; }

        void LateUpdate()
        {
            if (host == null) { Destroy(gameObject); return; }
            float age = host.AgeMs, u = age - hitAge;
            if (u > GoneMs) { Destroy(gameObject); return; }
            bool deep = ClericLightFx.Deep, fxOn = FeelConfig.FxOn;
            float k = host.Lod == FxTier.Far ? 0.6f : 1f, s = Mathf.Min(1f, nominalHit / 700f);
            float flash = Flash(u), pulse = Pulse(u);                                     // 35-40 ms ultimate flash + 90 ms tail; lighter ones on each extra tick
            int back = GameConfig.OrderBase(centre.y) - 3, front = FeelConfig.FxOrder;
            LayGround(age, u, s, flash, deep, fxOn, k, back);
            LayStanding(age, u, s, flash, pulse, deep, fxOn, k, front);
            if (fxOn && u >= 0f) debris.Fire(age, R);
            debris.Lay(centre, age, fxOn, k);
        }

        /// <summary>Flash 0..1: the slam (u 0) holds 38 ms and fades over 90 ms; each extra tick flashes at half strength (25 ms hold, 60 ms tail).</summary>
        static float Flash(float u)
        {
            float f = 0f;
            for (int i = 0; i <= SkillTable.BmEclipseExtraTicks; i++)
            {
                float d = u - i * TickGap, hold = i == 0 ? 38f : 25f, tail = i == 0 ? 90f : 60f, amp = i == 0 ? 1f : 0.5f;
                if (d >= 0f) f = Mathf.Max(f, amp * (d < hold ? 1f : 1f - Mathf.Clamp01((d - hold) / tail)));
            }
            return f;
        }

        /// <summary>Beam / burst throb 0..1 right after each extra tick (130 ms ease-out).</summary>
        static float Pulse(float u)
        {
            float p = 0f;
            for (int i = 1; i <= SkillTable.BmEclipseExtraTicks; i++)
            {
                float d = u - i * TickGap;
                if (d >= 0f && d < 130f) p = Mathf.Max(p, 1f - d / 130f);
            }
            return p;
        }

        /// <summary>Seal (reveal / turn / angular dissolve) and shockwave on the ground plane.</summary>
        void LayGround(float age, float u, float s, float flash, bool deep, bool fxOn, float k, int back)
        {
            groundRoot.position = new Vector3(centre.x, centre.y, 0f);
            groundRoot.localScale = new Vector3(1f, deep ? 1f : ClericLightFx.Squash, 1f);
            float d = 2f * R * 1.08f;                                         // the painted gold rim = the real 4.5 m edge
            float a0 = hitAge - 700f * s, a1 = hitAge - 450f * s;
            bool sealOn = fxOn && age >= a0 && u < 780f + Ext;
            seal.enabled = sealOn;
            if (sealOn)
            {
                float x = Mathf.Clamp01((age - a0) / (a1 - a0)), dis = BattlemageEclipseCataclysmArt.Smooth((u - 400f - Ext) / 350f);
                float dd = d * (1f + 0.04f * dis);
                seal.transform.localPosition = Vector3.zero;
                seal.transform.localRotation = Quaternion.Euler(0f, 0f, (age - a0) * 0.014f);
                seal.transform.localScale = new Vector3(dd, dd / BattlemageEclipseCataclysmArt.Aspect(BattlemageEclipseCataclysmArt.Seal), 1f); // 1:1 round
                seal.sortingOrder = back;
                // beam V2 also thins the seal's dark galaxy fill to 45 % (ChatGPT: "như tấm thảm tím trải trên cát"), gold lines stay
                BattlemageEclipseCataclysmArt.Set(seal, blk, Mathf.Clamp01((age - a0) / (150f * s)) * k, 1f - (1f - x) * (1f - x), 0f, dis, 0f, 0.3f * flash, beamV2 != null ? 0.45f : 1f);
            }
            bool shockOn = fxOn && u >= 0f && u < 460f;
            shock.enabled = shockOn;
            if (shockOn)
            {
                float x = Mathf.Clamp01(u / 420f), m = 1f - (1f - x) * (1f - x), sd = 2f * R * 1.1f * Mathf.Lerp(0.2f, 1.05f, m);
                shock.transform.localPosition = Vector3.zero;
                shock.transform.localRotation = Quaternion.identity;
                shock.transform.localScale = new Vector3(sd, sd / BattlemageEclipseCataclysmArt.Aspect(BattlemageEclipseCataclysmArt.Shock), 1f); // 1:1 round
                shock.sortingOrder = back + 1;
                BattlemageEclipseCataclysmArt.Set(shock, blk, (1f - x * x) * 0.95f * k, 1f, 0f, 0f, 0f, 0.2f * flash);
            }
            // every extra tick rings a smaller, quicker shockwave from the centre
            int n = Mathf.Clamp(Mathf.FloorToInt(u / TickGap), 0, SkillTable.BmEclipseExtraTicks);
            float su = u - n * TickGap;
            bool tickOn = fxOn && n >= 1 && su < 300f;
            shock2.enabled = tickOn;
            if (tickOn)
            {
                float x = su / 300f, m = 1f - (1f - x) * (1f - x), sd = 2f * R * Mathf.Lerp(0.25f, 0.85f, m);
                shock2.transform.localPosition = Vector3.zero;
                shock2.transform.localRotation = Quaternion.identity;
                shock2.transform.localScale = new Vector3(sd, sd / BattlemageEclipseCataclysmArt.Aspect(BattlemageEclipseCataclysmArt.Shock), 1f); // 1:1 round
                shock2.sortingOrder = back + 2;
                BattlemageEclipseCataclysmArt.Set(shock2, blk, (1f - x * x) * 0.6f * k, 1f, 0f, 0f, 0f, 0.15f * flash);
            }
        }

        /// <summary>Eclipse + orbit above the spot, the beam striking onto the seal centre and the ground burst.</summary>
        void LayStanding(float age, float u, float s, float flash, float pulse, bool deep, bool fxOn, float k, int front)
        {
            Quaternion tilt = deep ? View25D.Tilt : Quaternion.identity;
            float H = BattlemageLook.H, rise = deep ? ClericLightFx.PictureRise : 1f, oh = OrbHeightH * H;
            float e0 = hitAge - 450f * s, e1 = hitAge - 200f * s;

            // eclipse: 40 -> 105 -> 100 %, held and breathing, then shrinks and fades after the beam
            bool coreOn = fxOn && age >= e0 && u < 720f + Ext;
            core.enabled = orbit.enabled = coreOn;
            if (coreOn)
            {
                float x = Mathf.Clamp01((age - e0) / (e1 - e0));
                float sc = age >= e1 ? 1f + 0.015f * Mathf.Sin(age * 0.006f) : x < 0.7f ? Mathf.Lerp(0.4f, 1.05f, BattlemageEclipseCataclysmArt.Smooth(x / 0.7f)) : Mathf.Lerp(1.05f, 1f, BattlemageEclipseCataclysmArt.Smooth((x - 0.7f) / 0.3f));
                sc *= Mathf.Lerp(1f, 0.35f, BattlemageEclipseCataclysmArt.Smooth((u - 250f - Ext) / 450f));
                float alpha = Mathf.Clamp01((age - e0) / (120f * s)) * (1f - BattlemageEclipseCataclysmArt.Smooth((u - 300f - Ext) / 400f)) * k;
                float glow = 0.25f * BattlemageEclipseCataclysmArt.Smooth((age - e1) / (200f * s)) + 0.45f * flash + 0.15f * pulse;
                float cw = 4.2f * H * sc;
                Vector3 at = Stand(new Vector2(0f, oh), deep);
                Place(core, at, tilt, cw, Nat(core, cw, rise), front + 3);
                BattlemageEclipseCataclysmArt.Set(core, blk, alpha, 1f, 0f, 0f, 0f, glow);
                Place(orbit, at, tilt * Quaternion.Euler(0f, 0f, (age - e0) * 0.07f), cw * 1.2f, Nat(orbit, cw * 1.2f, rise), front + 4);
                BattlemageEclipseCataclysmArt.Set(orbit, blk, alpha * 0.95f);
            }

            // beam V2 (default): 8 living layers instead of the T04 beam + T05 burst (BattlemageEclipseCataclysmBeam)
            if (beamV2 != null)
            {
                beam.enabled = burst.enabled = false;
                beamV2.Lay(centre, u, oh, R, flash, fxOn, k);
                return;
            }

            // beam (`--eclipse-beam-old`): reveals top-down in 45 ms from the eclipse onto the seal centre, held to H+250, narrows to 45 % and fades by H+520
            bool beamOn = fxOn && u >= 0f && u < 540f + Ext;
            beam.enabled = beamOn;
            if (beamOn)
            {
                float bw = 3.4f * H * (1f + 0.1f * pulse) * (u < 250f + Ext ? 1f + 0.03f * Mathf.Sin(u * 0.05f) : Mathf.Lerp(1f, 0.45f, BattlemageEclipseCataclysmArt.Smooth((u - 250f - Ext) / 250f)));
                float bh = (oh + 0.3f * H) / (1f - BattlemageEclipseCataclysmArt.PivotV(BattlemageEclipseCataclysmArt.Beam)); // top reaches into the eclipse
                Place(beam, Stand(Vector2.zero, deep), tilt, bw, bh * rise, front + 2);
                float a = (u < 250f + Ext ? 1f : 1f - BattlemageEclipseCataclysmArt.Smooth((u - 250f - Ext) / 270f)) * k;
                BattlemageEclipseCataclysmArt.Set(beam, blk, a, BattlemageEclipseCataclysmArt.Smooth(u / 45f), 1f, 0f, 0.14f, 0.9f * flash + 0.25f * pulse);
            }

            // ground burst at the beam foot: pops 55 -> 110 -> 100 %, held to H+250, fades by H+570
            bool burstOn = fxOn && u >= 0f && u < 570f + Ext;
            burst.enabled = burstOn;
            if (burstOn)
            {
                float pop = u < 80f ? Mathf.Lerp(0.55f, 1.1f, BattlemageEclipseCataclysmArt.Smooth(u / 80f)) : Mathf.Lerp(1.1f, 1f, BattlemageEclipseCataclysmArt.Smooth((u - 80f) / 120f));
                float gw = Mathf.Max(0.6f * 2f * R, 2.6f * H) * pop * (1f + 0.08f * pulse);
                Place(burst, Stand(Vector2.zero, deep), tilt, gw, Nat(burst, gw, rise), front + 1);
                BattlemageEclipseCataclysmArt.Set(burst, blk, (u < 250f + Ext ? 1f : 1f - BattlemageEclipseCataclysmArt.Smooth((u - 250f - Ext) / 320f)) * k, 1f, 0f, 0f, 0f, 0.5f * flash + 0.2f * pulse);
            }
        }

        /// <summary>Height keeping the art's own aspect for width w (deep maps: x rise).</summary>
        static float Nat(SpriteRenderer r, float w, float rise) { return w * r.sprite.rect.height / r.sprite.rect.width * rise; }

        /// <summary>World point of a standing picture offset from the ground centre.</summary>
        Vector3 Stand(Vector2 off, bool deep) { return deep ? ClericLightFx.PicturePoint(centre, off) : new Vector3(centre.x + off.x, centre.y + off.y, 0f); }

        /// <summary>Billboard placement: width w, height h in units (the sprite is 1 wide, `aspect` tall at scale 1, so scale.y = h / aspect).</summary>
        static void Place(SpriteRenderer r, Vector3 pos, Quaternion rot, float w, float h, int order)
        {
            r.transform.position = pos;
            r.transform.rotation = rot;
            float ar = r.sprite.rect.height / r.sprite.rect.width;
            r.transform.localScale = new Vector3(w, h / ar, 1f);
            r.sortingOrder = order;
        }
    }
}
