using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>Why the local player's skill press did nothing: a short toast (throttled), so a dead key never feels broken. Silent for everyone else.</summary>
    public static class SkillCastFeedback
    {
        public enum Reason { NotLearned, NoMp, NoTarget, InUse }

        static float lastAt = -10f;

        public static void Refused(HeroController hero, SkillDef def, Reason why)
        {
            if (hero != LocalPlayer.Hero || !NetMode.RendersFx || Time.unscaledTime - lastAt < 0.6f) return;
            lastAt = Time.unscaledTime;
            string text;
            switch (why)
            {
                case Reason.NotLearned: text = def.Name + ": learn it first [T]"; break;
                case Reason.NoMp: text = "Not enough MP"; break;
                case Reason.InUse: text = def.Name + " is in use"; break; // after-cast delay: `def` = the skill still running (user 19/12/2026)
                default: text = def.Name + ": no target in range"; break;
            }
            RpgHud.Toast(text, new Color(1f, 0.82f, 0.55f));
        }
    }
}
