using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>The held-item renderers of the layered hero, for the enhance effect (HeroRenderer.LayeredEnhance.cs). PlaceWeapon puts a part's
    /// art on its back OR front renderer each frame (the other one gets no sprite); the owner draws the effect on whichever has a sprite.</summary>
    public sealed partial class HeroLayeredView
    {
        /// <summary>part 0 = weapon, 1 = offhand; behind = the renderer under the body.</summary>
        public SpriteRenderer HeldRenderer(int part, bool behind)
        {
            if (part == 0) return behind ? weaponBack : weaponFront;
            return behind ? offBack : offFront;
        }

        /// <summary>Order just above the head layers: the enhance gems / tip blade float over the whole figure, like the paper doll's orderBase + 6.</summary>
        public const int EnhanceTopOrder = Ord.OffhandOverHead + 1;
    }
}
