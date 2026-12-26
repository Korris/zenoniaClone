using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// BM02 Astral Lance pierce picture (Hybrid VFX): the painted 8-ray star (T05, violet / white rays, cream centre) at every pierced monster,
    /// spawned by BattlemageAstralLanceFx.OnPierce (= SkillBolt's per-monster Hit, the projectile keeps flying). Plan timeline (ms of its own life):
    ///   0..25    flash: pops 0.6 -> 1.05 x with the cream centre brightened (_Flash 0.9);
    ///   25..160  hold the finished star so it can be read (shrinks 1.05 -> 1.0, slow turn);
    ///   160..280 fade: dissolve + alpha out while it swells to 1.12 x.
    /// Own clock (GameClock.Dt), destroys itself; parented to the flight host so a map change clears it.
    /// </summary>
    public sealed class BattlemageAstralLanceImpact : MonoBehaviour
    {
        const float FlashMs = 25f, HoldTo = 160f, FadeMs = 120f, Size = 2.0f * BattlemageLook.H;

        SpriteRenderer sr;
        MaterialPropertyBlock block;
        float t, spin0, spinRate, size;

        /// <summary>Star at `at` (picture height) under `host`; `dim` &lt; 1 for another player's lance.</summary>
        public static void Spawn(ClericLightFx host, Vector2 at, float dim)
        {
            if (host == null || !BattlemageAstralLanceArt.Ready) return;
            var go = new GameObject("BmAstralLanceImpact");
            go.transform.SetParent(host.transform, false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            var i = go.AddComponent<BattlemageAstralLanceImpact>();
            i.block = new MaterialPropertyBlock();
            i.sr = BattlemageAstralLanceArt.Renderer(go.transform, "Star", BattlemageAstralLanceArt.Impact, 2);
            i.size = Size * Mathf.Lerp(0.8f, 1f, dim) * Random.Range(0.92f, 1.08f);
            i.spin0 = Random.Range(-14f, 14f);
            i.spinRate = Random.Range(18f, 30f) * (Random.value < 0.5f ? -1f : 1f);
            i.Apply();
        }

        void LateUpdate()
        {
            t += GameClock.Dt * 1000f;
            if (t > HoldTo + FadeMs) { Destroy(gameObject); return; }
            Apply();
        }

        void Apply()
        {
            sr.enabled = FeelConfig.FxOn;
            float pop = BattlemageAstralLanceArt.Smooth(t / FlashMs);
            float fade = BattlemageAstralLanceArt.Smooth((t - HoldTo) / FadeMs);
            float scale = t < FlashMs ? Mathf.Lerp(0.6f, 1.05f, pop) : t < HoldTo ? Mathf.Lerp(1.05f, 1f, (t - FlashMs) / (HoldTo - FlashMs)) : Mathf.Lerp(1f, 1.12f, fade);
            float flash = t < FlashMs ? 0.9f : 0f;
            Transform tr = sr.transform;
            tr.localRotation = Quaternion.Euler(0f, 0f, spin0 + spinRate * t * 0.001f);
            float w = size * scale;
            tr.localScale = new Vector3(w, w * BattlemageAstralLanceArt.Impact.rect.height / BattlemageAstralLanceArt.Impact.rect.width, 1f);
            BattlemageAstralLanceArt.Apply(sr, block, 1f, 1f, fade * 0.6f, flash, 0f, 0f, 1f - fade);
        }
    }
}
