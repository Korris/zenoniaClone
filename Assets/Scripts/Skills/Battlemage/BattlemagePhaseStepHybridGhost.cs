using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>One drawn sprite of the caster's figure (snapshot).</summary>
    internal struct PhaseStepGhostPart { public Sprite Sprite; public bool FlipX; public Vector3 Pos, Scale; public Quaternion Rot; public int Order; }

    /// <summary>
    /// BM05 Phase Step hybrid: keeps a snapshot of the caster's drawn figure (every sprite renderer under the HeroRenderer except shadows).
    /// The blink moves the hero before the view redraws, so the afterimage cannot be read at the blink: LateUpdate (after the figure is drawn)
    /// refreshes `Parts` each frame until `Stop()`; the last snapshot is the pose seen at the start point one frame earlier.
    /// </summary>
    internal sealed class BattlemagePhaseStepGhostRecorder : MonoBehaviour
    {
        public readonly List<PhaseStepGhostPart> Parts = new List<PhaseStepGhostPart>(8);
        readonly List<SpriteRenderer> found = new List<SpriteRenderer>(16);
        HeroController hero;
        bool stopped;

        public void Init(HeroController h) { hero = h; }
        public void Stop() { stopped = true; }

        void LateUpdate()
        {
            if (stopped || hero == null || hero.View == null) return;
            hero.View.GetComponentsInChildren<SpriteRenderer>(false, found);
            Parts.Clear();
            for (int i = 0; i < found.Count && Parts.Count < 12; i++)
            {
                SpriteRenderer sr = found[i];
                if (!sr.enabled || sr.sprite == null || sr.color.a < 0.05f || IsShadow(sr.transform, hero.View.transform)) continue;
                Transform t = sr.transform;
                Parts.Add(new PhaseStepGhostPart { Sprite = sr.sprite, FlipX = sr.flipX, Pos = t.position, Rot = t.rotation, Scale = t.lossyScale, Order = sr.sortingOrder });
            }
        }

        static bool IsShadow(Transform t, Transform stop)
        {
            for (; t != null && t != stop; t = t.parent) if (t.name.Contains("Shadow")) return true;
            return false;
        }
    }

    /// <summary>
    /// BM05 Phase Step hybrid afterimage: a violet copy of the caster's REAL sprites (the anime cat: body + head / tail / gear renderers, not a
    /// painted ghost) left at the start point that dissolves in ~95 ms (Shaders/PhaseStepSprite: tint 0.85 + world noise dissolve).
    /// </summary>
    internal sealed class BattlemagePhaseStepHybridGhost
    {
        readonly List<SpriteRenderer> copies = new List<SpriteRenderer>(8);
        readonly Material mat;
        readonly Transform root;
        readonly Vector3 basePos;
        static readonly int AlphaId = Shader.PropertyToID("_Alpha"), DissolveId = Shader.PropertyToID("_Dissolve"), TintAmtId = Shader.PropertyToID("_TintAmt");

        /// <summary>Builds the copies from `parts` (null / empty = nothing).</summary>
        public BattlemagePhaseStepHybridGhost(Transform parent, List<PhaseStepGhostPart> parts)
        {
            if (parts == null || parts.Count == 0) return;
            root = new GameObject("BmPhaseGhost").transform;
            root.SetParent(parent, false);
            basePos = root.position;
            mat = BattlemagePhaseStepHybridArt.NewMaterial(null);
            mat.SetFloat(TintAmtId, 0.85f);
            for (int i = 0; i < parts.Count; i++)
            {
                var sr = new GameObject("Ghost").AddComponent<SpriteRenderer>();
                sr.transform.SetParent(root, false);
                sr.sprite = parts[i].Sprite; sr.flipX = parts[i].FlipX;
                sr.sharedMaterial = mat;
                sr.sortingOrder = parts[i].Order;
                sr.transform.SetPositionAndRotation(parts[i].Pos, parts[i].Rot);
                sr.transform.localScale = parts[i].Scale;
                copies.Add(sr);
            }
        }

        /// <summary>`ms` since the blink: alpha 0.7, dissolves over 15 -> 95 ms (noise), drifts up 4 units. Returns false when finished.</summary>
        public bool Tick(float ms)
        {
            if (copies.Count == 0) return false;
            float d = Mathf.Clamp01((ms - 15f) / 80f);
            mat.SetFloat(AlphaId, 0.7f * (1f - 0.35f * d));
            mat.SetFloat(DissolveId, d);
            root.position = basePos + new Vector3(0f, 4f * d, 0f);
            if (d >= 1f) { foreach (SpriteRenderer s in copies) s.enabled = false; return false; }
            return true;
        }
    }
}
