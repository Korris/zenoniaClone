using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>
    /// Engine-free rules of the two Cleric support effects (19/12/2026): EffectKind.Revive (Divine Ascension) and EffectKind.Cleanse (Purification),
    /// plus the death rule they hang on. The hero (HeroController.Death.cs) and the skill effects (SkillReviveCleanse) apply them; the unit tests pin them.
    /// </summary>
    public static class ReviveCleanseRules
    {
        /// <summary>An ally revive stands the hero up at this share of max HP / MP (no EXP penalty, unlike the return to town).</summary>
        public const float ReviveHpFraction = 0.5f, ReviveMpFraction = 0.5f;
        /// <summary>I-frames after an ally revive (the town respawn keeps its own 1500 ms).</summary>
        public const float ReviveInvulnMs = 1500f;
        /// <summary>How long Purification keeps new debuffs off its targets.</summary>
        public const float CleanseImmunityMs = 3000f;
        /// <summary>A dead player hero may ask to return to town after this long on the ground (the death animation has played); the client shows its button a little later.</summary>
        public const float ReturnMinDeadMs = 800f, ReturnPromptMs = 1000f;

        /// <summary>Ally revive: HP and MP to half of the maxima, the EXP untouched (at least 1 HP).</summary>
        public static void ApplyAllyRevive(PlayerState p)
        {
            p.Hp = Math.Max(1f, (float)Math.Round(p.MaxHp * ReviveHpFraction));
            p.Mp = (float)Math.Round(p.MaxMp * ReviveMpFraction);
        }

        /// <summary>Does a dead hero count as a revive target? Dead, allied with the caster and inside the circle (squared distance compared, the caster itself is alive so never one).</summary>
        public static bool InReviveRange(bool targetDead, bool allied, float distSq, float radius) { return targetDead && allied && distSq <= radius * radius; }
    }

    /// <summary>
    /// The debuff immunity Purification grants: while it runs every new status (slow, poison, freeze, knockback ...) is ignored. Timer only; the hero ticks it.
    /// </summary>
    public sealed class DebuffImmunity
    {
        float leftMs;

        public bool Active { get { return leftMs > 0f; } }
        public float LeftMs { get { return leftMs; } }

        /// <summary>Starts (or lengthens, never shortens) the immunity.</summary>
        public void Grant(float ms) { if (ms > leftMs) leftMs = ms; }

        public void Tick(float dtMs) { if (leftMs > 0f) leftMs = Math.Max(0f, leftMs - dtMs); }

        public void Clear() { leftMs = 0f; }

        /// <summary>True when a new debuff must be ignored right now.</summary>
        public bool Blocks { get { return leftMs > 0f; } }
    }
}
