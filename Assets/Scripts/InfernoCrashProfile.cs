using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Timeline and size constants of the Warrior's INFERNO CRASH V2 picture (ChatGPT spec 19/12/2026 "Infernal Forge Crash",
    /// docs/reference/inferno-crash-v2/inferno-crash-v2-spec-chatgpt.txt). Every gameplay time is READ from the skill data (SkillTable.Warrior: leap
    /// 400, 13 small hits every 35 ms from 450, blast 940, finisher 1100) so the picture cannot drift from the damage; the spec's numbers are only the
    /// fallback when the data cannot be read. Sizes are in tiles (GameConfig.TileUnits = 16 units) like the spec.
    /// </summary>
    internal sealed class InfernoCrashProfile
    {
        public float LandMs = 400f, EruptionMs = 940f, FinaleMs = 1100f;
        public float[] Small = { 450f, 485f, 520f, 555f, 590f, 625f, 660f, 695f, 730f, 765f, 800f, 835f, 870f };
        public float RadiusUnits = 3f * GameConfig.TileUnits;
        public float EndMs { get { return FinaleMs + 1350f; } }  // visual tail: the flames stay ~0.8 s then die cluster by cluster (user 19/12: world transformation, 1-2 s; spec said 550)

        public const float Tile = GameConfig.TileUnits;
        public static readonly Color Core = Hex(0xFFF0C7), Hot = Hex(0xF8BD69), Orange = Hex(0xEE803E), Main = Hex(0xD85832), Rim = Hex(0xA83A32), Ash = Hex(0x75534E);

        /// <summary>Fire palette of the ribbons / light pieces made from the toolkit: #FFF0C7 core, #F8BD69 hot, #D85832 main, #A83A32 rim.</summary>
        public static readonly ClericLightLook.Pal Fire = new ClericLightLook.Pal("InfernoForge", 0xD85832, 0xF8BD69, 0xFFF0C7, 0xA83A32, new Color(0.34f, 0.12f, 0.04f));

        public static Color Hex(int rgb) { return new Color(((rgb >> 16) & 255) / 255f, ((rgb >> 8) & 255) / 255f, (rgb & 255) / 255f, 1f); }

        public static InfernoCrashProfile From(SkillDef def, float units)
        {
            var p = new InfernoCrashProfile();
            if (def == null) return p;
            foreach (SkillEffect e in def.Effects)
            {
                if (e.Kind == EffectKind.Motion) p.LandMs = e.DurationMs;
                else if (e.Kind == EffectKind.Strike && e.Radius > 0f) { p.RadiusUnits = e.Radius * units; break; }
            }
            List<float> t = WarriorLightSkills.StrikeTimes(def);
            if (t.Count >= 3)
            {
                p.FinaleMs = t[t.Count - 1];
                p.EruptionMs = t[t.Count - 2];
                p.Small = t.GetRange(0, t.Count - 2).ToArray();
            }
            return p;
        }
    }
}
