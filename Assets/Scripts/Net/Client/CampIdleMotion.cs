using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Smooth "alive" motion on top of a camp hero's activity loop (Create Character camp): the cells alone step at 3-4 fps and looked choppy
    /// (user 21/12/2026), so this breathes the hero (scale from the ground pivot), sways it a little around the feet and gives a squash-and-stretch
    /// pop when the hero is picked. Runs every frame on unscaled time, so it is as smooth as the display. (Holding one still cell instead was
    /// rejected by the user: the heroes must keep doing their activity.)
    /// </summary>
    public sealed class CampIdleMotion : MonoBehaviour
    {
        const float PopSeconds = 0.5f, PopStretch = 0.07f;

        float period, breath, sway, phase;
        float pop = 1f; // 0 -> 1 progress of the pick pop (1 = idle)
        RectTransform rt;

        /// <summary>period = seconds per breath; breath = extra height at full inhale (0.014 = 1.4 %); sway = degrees each side; phase 0..1 de-syncs heroes.</summary>
        public static CampIdleMotion On(RectTransform rt, float period, float breath, float sway, float phase)
        {
            CampIdleMotion m = rt.gameObject.AddComponent<CampIdleMotion>();
            m.rt = rt; m.period = Mathf.Max(0.5f, period); m.breath = breath; m.sway = sway; m.phase = phase;
            return m;
        }

        /// <summary>The hero was picked: a quick stretch up that settles back (damped).</summary>
        public void Pop() { pop = 0f; }

        void Update()
        {
            if (rt == null) return;
            float t = (Time.unscaledTime / period + phase) * Mathf.PI * 2f;
            float inhale = (1f - Mathf.Cos(t)) * 0.5f * breath;          // eased 0..breath, no corners at the turn
            float stretch = 0f;
            if (pop < 1f)
            {
                pop = Mathf.Min(1f, pop + Time.unscaledDeltaTime / PopSeconds);
                float decay = (1f - pop) * (1f - pop);
                stretch = PopStretch * Mathf.Sin(pop * Mathf.PI * 2.5f) * decay;
            }
            rt.localScale = new Vector3(1f - inhale * 0.4f - stretch * 0.5f, 1f + inhale + stretch, 1f);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Sin(t * 0.5f + 1.3f) * sway);
        }
    }
}
