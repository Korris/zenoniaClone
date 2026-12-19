using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    // Hand light and party streams. Each wearer plays the arrival on their own aura.
    public static class ClericAegisLightFx
    {
        public static void Cast(HeroController caster, List<HeroController> targets, float buffMs)
        {
            if (caster == null || !ClericBuffStatusLook.Ready) return;
            ClericLightLook.Pal p = ClericLightLook.Guard;
            const float raise = ClericBlessingLightFx.RaiseMs, hand = ClericBlessingLightFx.HandLift;
            var fx = ClericLightFx.Create("Aegis", caster.Position, caster, ClericBlessingLightFx.CastMs, ClericLightFx.DimFor(caster, null))
                .Upright(ClericLightLook.M(ClericLightLook.Core, p, ClericLightLook.Role.Flash), ClericLightFx.Band.Over, false, raise, 430f, 4f, 8f, 4f, 8f, 0.6f, new Vector2(0f, hand));
            ClericBlessingLightFx.LaunchAll(fx, caster, targets, false);
        }
    }
}
