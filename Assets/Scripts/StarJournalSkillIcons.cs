using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill icons inside the Star Journal only: the square, colour-coded Warrior set ChatGPT painted for the book (Sheet 11,
    /// star-journal/skill-warrior-0..7, review R1 S01) where it exists; every other class / missing piece falls back to the game's own
    /// SkillIcons. The HUD hotbar keeps the game icons (user's call, 14/12/2026).
    /// </summary>
    public static class StarJournalSkillIcons
    {
        public static Sprite Get(SkillDef d)
        {
            if (d == null) return null;
            Sprite s = d.Class == "warrior" ? StarJournalArt.TryGet("skill-warrior-" + d.Index) : null;
            return s != null ? s : SkillIcons.Get(d);
        }
    }
}
