using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// EffectKind.Revive (Divine Ascension) and EffectKind.Cleanse (Purification), 19/12/2026. The authority changes the heroes; a client replaying the cast
    /// changes nothing here: it sees the revive through the HeroRespawned event (NetEventPlayer, which calls ClericReviveFx) and the cleanse through the
    /// snapshots / HeroStatus events. Allies = PartyAllies, the same rule as Heal / Buff.
    /// </summary>
    public static class SkillReviveCleanse
    {
        static readonly List<HeroController> Targets = new List<HeroController>(8);

        /// <summary>Dead allies inside the circle, each at its own spot. A dead caster never gets here (SkillRun ends with the caster).</summary>
        public static void Revive(SkillContext ctx, SkillEffect e)
        {
            if (!ctx.Authority) return; // clients: HeroRespawned event
            HeroController caster = ctx.Body.Hero;
            Vector2 c = SkillAim.PlacedCentre(ctx, e, ctx.Feet);
            float r = e.Radius * ctx.Units;
            Targets.Clear();
            foreach (HeroController h in SkillAim.Heroes(ctx.Body))
                if (h != null && ReviveCleanseRules.InReviveRange(h.IsDead, PartyAllies.Are(caster, h), (h.Position - c).sqrMagnitude, r)) Targets.Add(h);
            for (int i = 0; i < Targets.Count; i++)
            {
                HeroController h = Targets[i];
                if (!h.ReviveByAlly(caster)) continue;
                if (ctx.View) ClericReviveFx.Play(h, caster); // offline / host: no event comes back to this process, so the hook is called here, at the cast step
            }
            if (ctx.View && Targets.Count > 0) SkillSfx.Play(ctx, SkillSfx.Impact, 0.8f);
        }

        /// <summary>The caster and the allies inside the circle lose every debuff and shrug off new ones for CleanseImmunityMs.</summary>
        public static void Cleanse(SkillContext ctx, SkillEffect e)
        {
            if (!ctx.Authority) return; // clients: snapshots (frozen flag, HP) + HeroStatus events (poison icon, immunity)
            List<HeroController> to = SkillSupport.Collect(ctx, e); // living allies in the circle, the caster included
            for (int i = 0; i < to.Count; i++) to[i].Cleanse(ReviveCleanseRules.CleanseImmunityMs);
        }
    }
}
