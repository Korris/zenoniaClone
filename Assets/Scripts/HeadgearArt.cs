using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Icons of the cosmetic hat items (HeadgearCatalog): Resources/Sprites/icons/headgear-&lt;key&gt;.png, else the shared helmet icon.
    /// Hats are no longer drawn on a hero (the human head layer was removed 22/12/2026); the items stay (bag, shop, quests, loot).
    /// </summary>
    public static class HeadgearArt
    {
        const float IconWorldUnits = 12f; // as a 96 px item icon at LootSprites.IconPpu
        static readonly Dictionary<int, Sprite> Icons = new Dictionary<int, Sprite>();
        static Sprite fallback;

        public static void ResetState() { Icons.Clear(); fallback = null; }

        /// <summary>Bag / shop / quest / ground icon of a hat item (never null while the helmet icon exists).</summary>
        public static Sprite Icon(Item item) { return Icon(HeadgearCatalog.IdOf(item)); }

        public static Sprite Icon(int id)
        {
            Sprite s;
            if (Icons.TryGetValue(id, out s) && s != null) return s;
            HeadgearDef d = HeadgearCatalog.Get(id);
            Texture2D icon = d != null ? Resources.Load<Texture2D>("Sprites/icons/headgear-" + d.Key) : null;
            s = icon != null ? Sprite.Create(icon, new Rect(0, 0, icon.width, icon.height), new Vector2(0.5f, 0.1f), icon.width / IconWorldUnits, 0, SpriteMeshType.FullRect) : Fallback();
            Icons[id] = s;
            return s;
        }

        static Sprite Fallback()
        {
            if (fallback != null) return fallback;
            Texture2D t = Resources.Load<Texture2D>("Sprites/icons/helmet-0");
            if (t != null) fallback = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0.1f), t.width / IconWorldUnits);
            return fallback;
        }
    }
}
