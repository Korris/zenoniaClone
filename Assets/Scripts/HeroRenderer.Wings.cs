using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Worn wings = HOVER MODE (plans/261208-1100-warrior-wings, ChatGPT design in chat "Thiết kế cánh Warrior", user approved 08/12/2026):
    /// the figure floats, the ground shadow, footprint, collision, y-sort and server position stay on the ground (only the lean is raised).
    /// Idle: painted "hover" body (when the set has it), feet 0.18 H up, bob ±0.025 H over 1.6 s. Moving: painted "fly" body, 0.24 H up, bob
    /// ±0.015 H over 0.8 s. Attacks keep the combo bodies, lifted (impact heights 0.18 / 0.18 / 0.22 / 0.10 H), no bob. Changes ease in ~130 ms.
    /// Riding (C) hides the wings and drops the hover; getting off brings both back. H = HeroLayeredSet.BodyUnits.
    /// </summary>
    public partial class HeroRenderer
    {
        const float HoverIdleH = 0.18f, HoverIdleBobH = 0.025f, HoverIdlePeriod = 1.6f;
        const float HoverFlyH = 0.24f, HoverFlyBobH = 0.015f, HoverFlyPeriod = 0.8f;
        const float HoverEaseSeconds = 0.13f;
        static readonly float[] HoverAttackH = { 0.18f, 0.18f, 0.22f, 0.10f };
        const float FlapIdleDeg = 15f, FlapFlyDeg = 30f, FlapAttackDeg = 24f, FlapAttackPeriod = 0.5f;

        string wingsKey;
        int wingsGlow;
        string wingsGlowColor;
        float hoverLift, hoverPhase;

        /// <summary>Art key of the worn wings (WingsCatalog key, "warrior-t1"), null = none. Local hero: ArmorLooks.FromWorn; others: NetAppearance.Wings.</summary>
        public void SetWings(int wingsId)
        {
            Rpg.WingsDef d = Rpg.WingsCatalog.Get(wingsId);
            wingsKey = d != null ? d.Key : null;
            wingsGlow = d != null ? d.Glow : 0;
            wingsGlowColor = d != null ? d.GlowColor : null;
        }

        public bool HasWings { get { return wingsKey != null; } }

        /// <summary>Units the figure floats this frame (added to Lift); 0 without wings or while riding.</summary>
        public float HoverLift { get { return hoverLift; } }

        /// <summary>ChatGPT in-game review 08/12: the hover shadow read too dark and wide: -12 % size, -20 % opacity at full hover (eased with the lift).
        /// The blob already widens / fades with the lean height (GroundShadowBlobs), this is on top of that.</summary>
        void HoverShadow()
        {
            float k = Mathf.Clamp01(hoverLift / (HoverIdleH * HeroLayeredSet.BodyUnits));
            float s = 12f * (1f - 0.12f * k); // HeroRenderer.Awake: 12 x 12
            shadow.transform.localScale = new Vector3(s, s, 1f);
            Color c = shadow.color; c.a *= 1f - 0.2f * k; shadow.color = c;
        }

        /// <summary>Painted anim while hovering: idle -> "hover", walk / dash -> "fly", when the set paints them.
        /// A set without "fly" (archer modern-v1 / redesign-v1, warrior trickster-baked...: bug 10/12, the user saw the archer "walking" in the air)
        /// never plays its walk while hovering: it glides on its "hover" body, else its idle body (legs still), lifted + leaned like "fly".</summary>
        string HoverAnim(string painted, string anim)
        {
            if (!Hovering) return painted;
            HeroLayeredSet set = layered.Set;
            if (painted == "idle" && anim != "death" && set.HasAnim("hover")) return "hover";
            if (anim == "walk" || anim == "dash") return set.HasAnim("fly") ? "fly" : set.HasAnim("hover") ? "hover" : set.Resolve("idle");
            return painted;
        }

        /// <summary>Moving while hovering (walk / dash on wings): no walk stand-in hop, the fly lean applies whatever body is painted.</summary>
        bool HoverMoving(string anim) { return Hovering && (anim == "walk" || anim == "dash"); }

        /// <summary>Fly lean about the feet (ChatGPT P1, assassin wings review 08/12: 5-8 deg toward the flight): screen row 2 / 6 (right / left)
        /// 6 deg, the diagonals 4 deg, straight down / up none (a lean into the screen does not read in 2D). Euler z: negative tips the head right.</summary>
        static float FlyLeanDeg(int row)
        {
            switch (row)
            {
                case 1: case 3: return -4f;
                case 2: return -6f;
                case 5: case 7: return 4f;
                case 6: return 6f;
                default: return 0f;
            }
        }

        bool Hovering { get { return wingsKey != null && !riding && !HideHeldGear; } }

        /// <summary>Per frame from ShowLayered: wings art + flap on the view, and the eased hover height.</summary>
        void TickWings(string anim)
        {
            if (layered == null) return;
            // Riding keeps the wings on, drawn as in flight (user 10/12/2026 chose "hiện cánh nguyên như lúc bay"): the art rides the seated
            // body's neck anchor, flaps at the fly beat, but the rider gets no hover lift (the mount carries the height).
            bool ridingWings = wingsKey != null && (riding || HideHeldGear) && anim != "death";
            bool on = (Hovering && anim != "death") || ridingWings;
            layered.SetWings(on ? wingsKey : null, on ? wingsGlow : 0, wingsGlowColor);
            float t = Time.time + breathPhase;
            float want = 0f, flap = 0f;
            bool flying = false;
            if (ridingWings)
            {
                flap = FlapFlyDeg * Mathf.Sin(t * 2f * Mathf.PI / HoverFlyPeriod);
                flying = true;
            }
            else if (on)
            {
                if (anim == "idle" || anim == "hurt")
                {
                    want = (HoverIdleH + HoverIdleBobH * Mathf.Sin(t * 2f * Mathf.PI / HoverIdlePeriod)) * HeroLayeredSet.BodyUnits;
                    flap = FlapIdleDeg * Mathf.Sin(t * 2f * Mathf.PI / HoverIdlePeriod);
                }
                else if (anim == "walk" || anim == "dash")
                {
                    want = (HoverFlyH + HoverFlyBobH * Mathf.Sin(t * 2f * Mathf.PI / HoverFlyPeriod)) * HeroLayeredSet.BodyUnits;
                    flap = FlapFlyDeg * Mathf.Sin(t * 2f * Mathf.PI / HoverFlyPeriod);
                    flying = true;
                }
                else
                {
                    int step = cls.ComboAnims != null ? System.Array.IndexOf(cls.ComboAnims, anim) : -1;
                    want = (step >= 0 ? HoverAttackH[Mathf.Min(step, 3)] : HoverIdleH) * HeroLayeredSet.BodyUnits;
                    flap = FlapAttackDeg * Mathf.Sin(t * 2f * Mathf.PI / FlapAttackPeriod);
                }
            }
            // Mechanic wings are rigid machinery (user 08/12: "không nên vỗ ra vỗ vô"; a 7 Hz tremor "rung rung nhìn kì" too): held still
            if (on && wingsKey != null && wingsKey.StartsWith("mechanic", System.StringComparison.Ordinal)) flap = 0f;
            // Archer "Forest Guardian" wings are big layered feathers (ChatGPT review 09/12, user OK): softer beat, ~±12 deg hovering, ~±20 deg flying
            else if (on && wingsKey != null && wingsKey.StartsWith("archer", System.StringComparison.Ordinal)) flap *= flying ? 0.67f : 0.8f;
            // Battlemage "Comet" wings are short padded / enamel shapes, not feathers (09/12): a light bob, ~±9 deg hovering, ~±18 deg flying
            else if (on && wingsKey != null && wingsKey.StartsWith("wizard", System.StringComparison.Ordinal)) flap *= 0.6f;
            float k = 1f - Mathf.Exp(-Time.deltaTime / HoverEaseSeconds);
            hoverLift += (want - hoverLift) * k;
            layered.WingsFlapDeg = flap;
            layered.WingsFlying = flying; // jet wings (WingsJetFx): stronger thrust while moving
        }
    }
}
