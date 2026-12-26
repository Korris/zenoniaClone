using System;

namespace ZenoniaProto.Rpg
{
    /// <summary>Cooldown timers of the 8 skills of one hero (engine-free). Capture / Restore let a predicting client rewind and replay them.</summary>
    public sealed class SkillCooldowns
    {
        public const int Slots = SkillDef.PerClass;
        readonly float[] left = new float[Slots+1];

        /// <summary>Casts start no cooldown, test builds only (DevStartConfig.noCooldowns). Always false on a server and in a shipped build.</summary>
        public static bool DevNone;
        /// <summary>Casts cost no MP, test builds only (DevStartConfig.noMpCost). Always false on a server and in a shipped build.</summary>
        public static bool DevFreeMp;
        /// <summary>Sparring (--bot *-duel, 26/12/2026 user: "skill cũng phải có cooldown"): casts start the DESIGNED cooldown (BaseCooldownMs) even
        /// though the game-wide SkillTable.CooldownScale is 0 (grind spam). Client test mode only.</summary>
        public static bool DesignedCooldowns;

        /// <summary>Cooldown a cast of `def` starts (ms).</summary>
        public static float CooldownOf(SkillDef def) { return DevNone ? 0f : DesignedCooldowns ? def.BaseCooldownMs : def.CooldownMs; }

        public bool Ready(int index) { return index >= 0 && index < left.Length && left[index] <= 0f; }
        public float LeftMs(int index) { return index >= 0 && index < left.Length ? left[index] : 0f; }

        public void Start(int index, float ms) { if (index >= 0 && index < left.Length) left[index] = Math.Max(0f, ms); }

        public void Tick(float dtMs) { for (int i = 0; i < left.Length; i++) if (left[i] > 0f) left[i] = Math.Max(0f, left[i] - dtMs); }

        public void Reset() { Array.Clear(left, 0, left.Length); }

        public void Capture(float[] into) { Array.Copy(left, into, Slots); }
        public void Restore(float[] from) { Array.Copy(from, left, Slots); }
    }
}
