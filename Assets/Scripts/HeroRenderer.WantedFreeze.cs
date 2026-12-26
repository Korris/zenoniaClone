using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Wanted boss freeze / poison tints of the hero figure (HeroController.WantedFreezeFx / WantedPoisonFx), after Show each frame.</summary>
    public partial class HeroRenderer
    {
        static readonly Color FreezeTint = new Color(0.68f, 0.86f, 1f);
        static readonly Color PoisonTint = new Color(0.55f, 0.85f, 0.25f); // olive, blended in by `amount` (HeroController.WantedPoisonFx.cs)

        public void SetWantedFreezeTint(bool on) { if (on) MultiplyFigure(FreezeTint); }

        public void SetWantedPoisonTint(float amount)
        {
            if (amount > 0f) MultiplyFigure(Color.Lerp(Color.white, PoisonTint, Mathf.Clamp01(amount)));
        }

        void MultiplyFigure(Color m)
        {
            if (body == null || body.sprite == null) return;
            Color c = body.color;
            body.color = new Color(c.r * m.r, c.g * m.g, c.b * m.b, c.a);
        }
    }
}
