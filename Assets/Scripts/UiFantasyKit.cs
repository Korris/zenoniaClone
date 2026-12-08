using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Art lookup for the two character-creation screens (HeroSelectScreen, CharacterCustomizeScreen) after the switch to RO Soft Fantasy (06/12/2026,
    /// docs/reference/ui/hero-select-fantasy/, docs/reference/ui/character-create-fantasy/). A piece is taken from the Fantasy kit when ChatGPT painted one
    /// (Sprites/ui/hero-select-fantasy, Sprites/ui/char-create-fantasy), else from the old RO Soft Adventure kit it reuses (class banners, portraits, icons...).
    /// The Adventure kits stay untouched as the backup of the old look. The choice is cached per name (one Resources lookup per piece).
    /// </summary>
    internal static class UiFantasyKit
    {
        public const string HeroSelect = "hero-select-fantasy/", HeroSelectOld = "hero-select-ro/";
        public const string CharCreate = "char-create-fantasy/", CharCreateOld = "char-create/";

        static readonly Dictionary<string, bool> Painted = new Dictionary<string, bool>();

        /// <summary>True when the Fantasy folder has its own art for this piece.</summary>
        public static bool Has(string folder, string name)
        {
            string key = folder + name;
            bool has;
            if (!Painted.TryGetValue(key, out has)) Painted[key] = has = Resources.Load<Texture2D>("Sprites/ui/" + key) != null;
            return has;
        }

        /// <summary>The Fantasy piece (with its border) or else the old kit's piece (with the old border).</summary>
        public static Sprite Get(string fantasy, string old, string name, Vector4 fantasyBorder, Vector4 oldBorder)
        {
            return Has(fantasy, name) ? UiArt.Get(fantasy + name, fantasyBorder) : UiArt.Get(old + name, oldBorder);
        }
    }
}
