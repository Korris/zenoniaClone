using UnityEngine;
using ZenoniaProto.Rpg;
using Art = ZenoniaProto.BattlemageCelestialBarrageArt;

namespace ZenoniaProto
{
    /// <summary>
    /// BM07 Celestial Barrage hybrid: the magic circle painted on the ground for the whole duration of the damage zone (23/12/2026, user: "tạo 1 vòng ma pháp
    /// ở nền đất, cứ ở trong đó là dính dam"). The painted seal T04 (painted squashed) is restored 1:1 round at the zone diameter (SkillTable.BmBarrageZoneTiles),
    /// squashed again as a ground circle on the flat view (ClericLightFx.Squash), real circle on the 2.5D maps. Driven by the cast timeline clock:
    ///   0..300 ms        appears (alpha + 85 -> 100 % size), then turns slowly the whole time
    ///   each tick (ImpactMs(i)) throbs +6 % size and brightens for ~150 ms = the moment every monster inside takes the hit
    ///   last tick + 250  holds, then dissolves over 350 ms and dies with the host timeline
    /// </summary>
    public sealed class BattlemageCelestialBarrageZoneFx : MonoBehaviour
    {
        const float AppearMs = 300f, ThrobMs = 150f, HoldAfterMs = 250f, FadeMs = 350f;

        BattlemageFxTimeline t;
        Vector2 centre;
        float diameter, k, lastTick;
        Transform ground;
        SpriteRenderer seal, outer, inner;   // outer / inner = V2 (Art.UseV2): M07 ring + M08 constellation turning against each other
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();

        /// <summary>Zone circle at `centre`, `diameter` world units across (the painted rim = the real damage edge), `k` = crowd dim alpha factor.</summary>
        public static void Spawn(BattlemageFxTimeline t, Vector2 centre, float diameter, float k)
        {
            var go = new GameObject("BmBarrageZone");
            go.transform.SetParent(t.transform, false);
            var z = go.AddComponent<BattlemageCelestialBarrageZoneFx>();
            z.t = t; z.centre = centre; z.diameter = diameter; z.k = k;
            z.lastTick = BattlemageCelestialBarrageFx.ImpactMs(SkillTable.BmBarrageStars - 1);
            z.ground = new GameObject("Ground").transform;
            z.ground.SetParent(go.transform, false);
            z.seal = Art.Renderer(z.ground, "ZoneSeal", Art.Seal, -23);
            // a ground decal: sorted on the ground row of its centre like the Eclipse seal (on FxOrder it was drawn over the hero / monsters,
            // user 23/12/2026: "vòng triệu hồi đang đè lên nhân vật")
            z.seal.sortingOrder = GameConfig.OrderBase(centre.y) - 3;
            if (Art.UseV2)
            {
                z.inner = Art.Renderer(z.ground, "ZoneInner", Art.MSealInner, 0); z.inner.sortingOrder = GameConfig.OrderBase(centre.y) - 3;
                z.outer = Art.Renderer(z.ground, "ZoneOuter", Art.MSealOuter, 0); z.outer.sortingOrder = GameConfig.OrderBase(centre.y) - 3;
            }
        }

        void LateUpdate()
        {
            if (t == null) { Destroy(gameObject); return; }
            float age = t.AgeMs, end = lastTick + HoldAfterMs + FadeMs;
            if (age > end + 40f) { Destroy(gameObject); return; }
            bool on = FeelConfig.FxOn && age >= 0f;
            seal.enabled = on;
            if (!on) return;
            ground.position = new Vector3(centre.x, centre.y, 0f);
            ground.rotation = Quaternion.identity;
            ground.localScale = new Vector3(1f, ClericLightFx.Deep ? 1f : ClericLightFx.Squash, 1f);

            if (outer != null) { LayV2(age); return; }
            float appear = Art.Smooth(age / AppearMs);
            float gone = Art.Smooth((age - (lastTick + HoldAfterMs)) / FadeMs);
            float throb = 0f;
            for (int i = 0; i < SkillTable.BmBarrageStars; i++)
            {
                float d = age - BattlemageCelestialBarrageFx.ImpactMs(i);
                if (d >= 0f && d < ThrobMs) throb = Mathf.Max(throb, 1f - d / ThrobMs);
            }
            float size = diameter * (0.85f + 0.15f * appear) * (1f + 0.06f * throb);
            Art.SetRound(seal.transform, Art.SealAspect, size);
            seal.transform.localRotation = Quaternion.Euler(0f, 0f, 8f * age * 0.001f);
            Art.Apply(seal, block, gone, 1f, 0.12f * throb, 0f, 0f, appear * (0.8f + 0.2f * throb) * (1f - 0.4f * gone) * k);
        }

        /// <summary>V2 seal (ChatGPT pham tan bm07-barrage-fix): opens from the centre in 180 ms to the real 3.5-tile edge and never throbs (the damage
        /// edge stays still); the M07 ring turns 18 deg / s, the M08 constellation -30 deg / s, the old galaxy T04 only a faint 18 % floor; every
        /// damage tick lights the ring for ~100 ms (flash on its bright parts); dims from the inside out 100 ms after the last tick, gone 250 ms later.</summary>
        void LayV2(float age)
        {
            inner.enabled = outer.enabled = true;
            float open = 1f - Mathf.Pow(1f - Mathf.Clamp01(age / 180f), 3f), size = diameter * Mathf.Lerp(0.3f, 1f, open);
            float pulse = 0f;
            for (int i = 0; i < SkillTable.BmBarrageStars; i++)
            {
                float d = age - BattlemageCelestialBarrageFx.ImpactMs(i);
                if (d >= 0f && d < 100f) pulse = Mathf.Max(pulse, 1f - d / 100f);
            }
            float innerGone = Art.Smooth((age - (lastTick + 100f)) / 150f), outerGone = Art.Smooth((age - (lastTick + 180f)) / 170f);
            Art.SetRound(seal.transform, Art.SealAspect, size);
            seal.transform.localRotation = Quaternion.Euler(0f, 0f, 8f * age * 0.001f);
            Art.Apply(seal, block, innerGone, 1f, 0f, 0f, 0f, 0.18f * open * k);
            Art.SetRound(inner.transform, Art.MSealInnerAspect, size * 0.82f);
            inner.transform.localRotation = Quaternion.Euler(0f, 0f, -30f * age * 0.001f);
            Art.Apply(inner, block, innerGone, 0f, 0.35f * pulse, 0f, 0f, Art.Smooth((age - 120f) / 260f) * 0.8f * k);   // constellation lights after the ring
            Art.SetRound(outer.transform, Art.MSealOuterAspect, size);
            outer.transform.localRotation = Quaternion.Euler(0f, 0f, 18f * age * 0.001f);
            Art.Apply(outer, block, outerGone, 1f, 0.6f * pulse, 0f, 0f, open * 0.95f * k);
        }
    }
}
