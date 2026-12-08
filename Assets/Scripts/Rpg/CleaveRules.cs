using System.Collections.Generic;

namespace ZenoniaProto.Rpg
{
    /// <summary>A monster's melee body for the cleave pick (axis-aligned box, world units) and whether it can still be hit.</summary>
    public struct CleaveBody
    {
        public float XMin, YMin, XMax, YMax;
        public bool Alive;
        public CleaveBody(float xMin, float yMin, float xMax, float yMax, bool alive) { XMin = xMin; YMin = yMin; XMax = xMax; YMax = yMax; Alive = alive; }
    }

    /// <summary>
    /// Warrior 4-hit cleaving combo (2026-12-07, ChatGPT design docs/reference/combat/basic-combo-design-chatgpt.txt, user approved Warrior first).
    /// Engine-free so the zone server, the offline sim and the tests share it. Every hit is a fan centred on the hero's chest pointing at the locked
    /// monster (LockTargetRules picks that one); the locked monster takes 100 %, other live monsters inside the fan take CleaveDef.SideMult, at most
    /// CleaveDef.MaxTargets in all (nearest first). No knockback. The arcs / radii / timings are in ComboConfigs.WarriorHits.
    /// </summary>
    public static class CleaveRules
    {
        /// <summary>Chain kept this long after a hit ends; a longer pause restarts at hit 1 (design 900 ms).</summary>
        public const float WarriorChainWindowMs = 900f;
        /// <summary>A press during a swing is buffered only within this many ms of its end (design 150-200 ms).</summary>
        public const float WarriorInputBufferMs = 180f;
        /// <summary>After hit 4 lands on a monster, the next skill within this window deals +FinisherSkillBonus damage, once.</summary>
        public const float FinisherBonusWindowMs = 2000f;
        public const float FinisherSkillBonus = 0.10f;

        /// <summary>
        /// Indices of the monsters one cleave hits, the primary (locked) one first, then the nearest others inside the fan. `primary` &lt; 0 = no
        /// locked monster: nothing is hit (no swinging at air builds damage). aimDeg = fan direction (0 right, 90 up); a body counts when its
        /// nearest point is within `radius` of (fx, fy) and within half the arc of aimDeg (a body the chest stands inside always counts).
        /// </summary>
        public static void Select(float fx, float fy, float aimDeg, float arcDeg, float radius, IReadOnlyList<CleaveBody> bodies, int primary, int maxTargets, List<int> result)
        {
            result.Clear();
            if (primary < 0 || primary >= bodies.Count || !bodies[primary].Alive || maxTargets <= 0) return;
            result.Add(primary);
            float r2 = radius * radius, half = arcDeg * 0.5f;
            var cand = new List<KeyValuePair<float, int>>();
            for (int i = 0; i < bodies.Count; i++)
            {
                if (i == primary || !bodies[i].Alive) continue;
                CleaveBody b = bodies[i];
                float d2 = LockTargetRules.BoxDistSq(fx, fy, b.XMin, b.YMin, b.XMax, b.YMax);
                if (d2 > r2) continue;
                if (d2 > 0.25f)
                {
                    float px = fx < b.XMin ? b.XMin : fx > b.XMax ? b.XMax : fx;
                    float py = fy < b.YMin ? b.YMin : fy > b.YMax ? b.YMax : fy;
                    if (AngleDiff(Atan2Deg(py - fy, px - fx), aimDeg) > half) continue;
                }
                cand.Add(new KeyValuePair<float, int>(d2, i));
            }
            cand.Sort((a, b) => a.Key != b.Key ? a.Key.CompareTo(b.Key) : a.Value.CompareTo(b.Value)); // ties: lower index first, so server and client agree
            for (int i = 0; i < cand.Count && result.Count < maxTargets; i++) result.Add(cand[i].Value);
        }

        /// <summary>Damage share of a cleave target: 1 for the locked monster, sideMult for the others.</summary>
        public static float Share(bool primary, float sideMult) { return primary ? 1f : sideMult; }

        /// <summary>Absolute difference of two angles in degrees, 0..180.</summary>
        public static float AngleDiff(float a, float b)
        {
            float d = (a - b) % 360f;
            if (d < 0f) d += 360f;
            return d > 180f ? 360f - d : d;
        }

        static float Atan2Deg(float y, float x) { return (float)(System.Math.Atan2(y, x) * 180.0 / System.Math.PI); }
    }

    /// <summary>
    /// Damage dedupe of the server: one (attack id, hit index, target id) pays out once, whatever replays or duplicate events arrive. Remembers
    /// only the current attack id (a new attack id clears it), so it stays tiny.
    /// </summary>
    public sealed class CleaveHitLedger
    {
        int attackId = int.MinValue;
        readonly HashSet<long> paid = new HashSet<long>();

        /// <summary>True the first time this (attack, hit, target) is seen; false for a repeat.</summary>
        public bool TryClaim(int attack, int hit, int target)
        {
            if (attack != attackId) { attackId = attack; paid.Clear(); }
            return paid.Add(((long)(hit & 0xFF) << 32) | (uint)target);
        }
    }

    /// <summary>
    /// The finisher's skill bonus: hit 4 landing on a valid monster arms it for FinisherBonusWindowMs; the next skill cast inside the window takes it
    /// (once, no stacking) and keeps it for that cast's damage window.
    /// </summary>
    public struct FinisherSkillBonusState
    {
        public bool Armed, Active;
        public float ArmedUntilMs, ActiveUntilMs;

        /// <summary>Hit 4 landed at `now`.</summary>
        public void Arm(float nowMs) { Armed = true; ArmedUntilMs = nowMs + CleaveRules.FinisherBonusWindowMs; }

        /// <summary>A skill is cast at `now` whose damage lasts `castWindowMs`: takes the armed bonus, if any. Returns true when it did.</summary>
        public bool OnSkillCast(float nowMs, float castWindowMs)
        {
            bool take = Armed && nowMs <= ArmedUntilMs;
            Armed = false;
            Active = take;
            if (take) ActiveUntilMs = nowMs + castWindowMs;
            return take;
        }

        /// <summary>Skill damage multiplier at `now` (1 + bonus while the taken bonus lasts).</summary>
        public float SkillMul(float nowMs) { return Active && nowMs <= ActiveUntilMs ? 1f + CleaveRules.FinisherSkillBonus : 1f; }
    }
}
