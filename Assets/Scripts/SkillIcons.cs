using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Skill icon lookup: Resources/Sprites/classes/&lt;class&gt;/skills/&lt;slug&gt;/icon.png (slug = skill id without the class prefix; built by
    /// Tools/build-skill-tree-icons.py), falling back to the old per-class Sprites/skill-icons/&lt;class&gt;-N art, then null.
    /// </summary>
    public static class SkillIcons
    {
        static readonly Dictionary<string, Sprite> Cache = new Dictionary<string, Sprite>();
        // Battlemage (09/12/2026) has no icons of its own yet (ChatGPT must paint them): it shows the old Wizard skill icon of the same slot.
        static readonly string[] OldWizardSlugs = { "arcane-bolt", "fireball", "ice-storm", "arcane-lance", "mana-shield", "frost-nova", "elemental-burst", "astral-cataclysm" };

        /// <summary>Resources path of an Astral Kin Battlemage icon tier (1-5) by slug ("arcane-cleave").</summary>
        public static string AstralKinIconPath(string slug, int tier = 1)
        {
            return "Sprites/classes/wizard/skills/astral-kin/" + slug + "/icon" + (tier > 1 ? "-l" + tier : "");
        }

        public static Sprite Get(SkillDef d)
        {
            if (d == null) return null;
            Sprite s;
            if (Cache.TryGetValue(d.Id, out s) && s != null) return s;
            if(d.Id==FortuneMachine.Id) return Cache[d.Id]=FortuneView.Icon();
            string slug = d.Id.Substring(d.Id.IndexOf('.') + 1);
            // Astral Kin Battlemage (22/12/2026): own folder, since "frost-nova" etc. are also old Wizard icon slugs (kept for the old set).
            // icon.png = tier L.1 of the board; icon-l2..icon-l5 = the higher tiers (not shown yet: the game has one icon per skill).
            Texture2D tex = (BattlemageSkills.Handles(d.Id) ? Resources.Load<Texture2D>(AstralKinIconPath(slug)) : null)
                ?? Resources.Load<Texture2D>("Sprites/classes/" + d.Class + "/skills/" + slug + "/icon")
                ?? (d.Class == "wizard" && d.Index >= 0 && d.Index < OldWizardSlugs.Length ? Resources.Load<Texture2D>("Sprites/classes/wizard/skills/" + OldWizardSlugs[d.Index] + "/icon") : null)
                ?? Resources.Load<Texture2D>("Sprites/classes/" + d.Class + "/skill-icons/" + d.Index);
            if (tex == null) return null;
            s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), 100f);
            Cache[d.Id] = s;
            return s;
        }
    }
}
