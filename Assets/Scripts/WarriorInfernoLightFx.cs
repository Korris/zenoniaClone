using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Picture of the Warrior's INFERNO CRASH V2 (ChatGPT "Infernal Forge Crash", 19/12/2026; replaces the thin honey-gold light FX of 21/11): a
    /// forge-red fire hammer blow, not Wizard magic. Palette #FFF0C7 / #F8BD69 / #EE803E / #D85832 / #A83A32 (InfernoCrashProfile). Two pieces:
    ///  - the leap (here): a curved flame slash (painted trail pieces ghosting along the hero's arc, InfernoCrashRite.LeapTrail; the straight ribbon read as a red bar);
    ///  - everything on the ground and after (InfernoCrashRite): telegraph, take-off flame, landing shock + cracks, 13 slashes, 940 eruption, the
    ///    1100 flame crown, decay; times read from the skill data (InfernoCrashProfile).
    /// InfernoCrashUltimate keeps the pose, the lift and the screen effects (local caster only).
    /// </summary>
    public static class WarriorInfernoLightFx
    {
        const float H = WarriorLightLook.H;

        /// <summary>Builds both hosts at the cast. Returns the profile (landing / finale times) for the caller.</summary>
        internal static InfernoCrashProfile Build(HeroController hero, SkillDef def, Vector2 takeOff, Vector2 landing, float liftUnits)
        {
            InfernoCrashProfile pr = InfernoCrashProfile.From(def, GameConfig.TileUnits);
            if (hero == null || !NetMode.RendersFx) return pr;
            float dim = ClericLightFx.DimFor(hero, null);
            ClericLightLook.Pal fire = InfernoCrashProfile.Fire;

            // The ground / crater picture: a host on the landing spot lives to the end of the visual tail
            var sw = System.Diagnostics.Stopwatch.StartNew();
            var crater = ClericLightFx.Create("InfernoCrash", landing, null, pr.EndMs, dim);
            double tCreate = sw.Elapsed.TotalMilliseconds;
            bool rite = InfernoCrashRite.Attach(crater, pr, hero, takeOff, liftUnits);
            double tAttach = sw.Elapsed.TotalMilliseconds;
            if (!rite) Debug.LogWarning("[ZenoniaProto] Inferno Crash: shader or atlas missing, no ground picture");

            if (!WarriorLightLook.Ready) return pr; // SplitPulses needs the light toolkit

            // The finisher's extra damage numbers (SkillHitSplit): a small spark pulse on each, on the finale's beat
            var fin = new List<bool>();
            List<float> strikes = WarriorLightSkills.StrikeTimes(def, fin);
            if (strikes.Count > 0) WarriorLightSkills.SplitPulses(crater, def.Id, strikes[strikes.Count - 1], fin[fin.Count - 1], new Vector2(0f, 8f), fire, 16f);
            Debug.Log("[InfernoPerf] Build: host " + tCreate.ToString("F1") + " ms, rite " + (tAttach - tCreate).ToString("F1") + " ms, pulses " + (sw.Elapsed.TotalMilliseconds - tAttach).ToString("F1") + " ms");
            return pr;
        }
    }
}
