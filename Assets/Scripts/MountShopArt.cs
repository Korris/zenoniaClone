using System.Collections.Generic;
using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    /// <summary>
    /// Art + words of the Mount Shop (MountShopWindow, ChatGPT design docs/reference/mounts/shop-ui/mount-shop-mockup-chatgpt-2.png):
    /// the painted portrait of each mount (Sprites/mounts/&lt;folder&gt;/portrait, Tools/build-mount-portraits.py), its element badge
    /// (ro-soft mount-el-*) and the element / aura lines of the detail panel. UI-only text: rules stay in MountRules / PlayerState.Mounts.
    /// </summary>
    public static class MountShopArt
    {
        public sealed class Info
        {
            public string Element, Badge, Aura, AuraLine;
            public Color Tint; // element accent (aura line, badge fallback)
        }

        static readonly Dictionary<string, Info> Infos = new Dictionary<string, Info>
        {
            { "leon", new Info { Element = "Solar Fire", Badge = "mount-el-fire", Aura = "Sharp Flame Embers", AuraLine = "Blazing embers fly from its paws as it runs.", Tint = RoSoftTheme.Hex("#E2702A") } },
            { "frostfang", new Info { Element = "Frost", Badge = "mount-el-ice", Aura = "Ice Shards", AuraLine = "Glittering ice shards swirl around its stride.", Tint = RoSoftTheme.Hex("#3F86D6") } },
            { "drake", new Info { Element = "Storm", Badge = "mount-el-storm", Aura = "Jagged Lightning", AuraLine = "Lightning crackles along its legs and spine.", Tint = RoSoftTheme.Hex("#2F7EC4") } },
            { "kirin", new Info { Element = "Void", Badge = "mount-el-void", Aura = "Void Swirl Trails", AuraLine = "Violet void trails spiral behind every step.", Tint = RoSoftTheme.Hex("#8A58C4") } },
            { "aurora", new Info { Element = "Aurora", Badge = null, Aura = "No aura", AuraLine = "A shared star unicorn: every class can ride it. Nods off now and then.", Tint = RoSoftTheme.Hex("#9B7BD8") } },
            { "boar", new Info { Element = "Nature", Badge = null, Aura = "No aura", AuraLine = "A sturdy forest boar. Free, always yours.", Tint = RoSoftTheme.Hex("#648D56") } },
            { "galebeak", new Info { Element = "Wind", Badge = null, Aura = "No aura", AuraLine = "A swift highland runner. Bought once with gold, shared by your account.", Tint = RoSoftTheme.Hex("#2E9E8F") } },
            { "stag", new Info { Element = "Moonblossom", Badge = null, Aura = "No aura", AuraLine = "A gentle shrine stag. Bought once with gold, shared by your account.", Tint = RoSoftTheme.Hex("#B07FB8") } },
        };

        static readonly Info Unknown = new Info { Element = "", Badge = null, Aura = "", AuraLine = "", Tint = Color.white };
        static readonly Dictionary<string, Sprite> Portraits = new Dictionary<string, Sprite>();

        public static Info Of(MountDef m) { Info i; return m != null && Infos.TryGetValue(m.Id, out i) ? i : Unknown; }

        /// <summary>The mount's painted portrait (3/4, facing right, no rider), loaded once; null when the art is missing.</summary>
        public static Sprite Portrait(MountDef m)
        {
            if (m == null) return null;
            Sprite s;
            if (Portraits.TryGetValue(m.Folder, out s)) return s;
            Texture2D t = Resources.Load<Texture2D>("Sprites/mounts/" + m.Folder + "/portrait");
            if (t != null)
            {
                t.wrapMode = TextureWrapMode.Clamp;
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), new Vector2(0.5f, 0f), 200f, 0, SpriteMeshType.FullRect);
            }
            else Debug.LogWarning("[ZenoniaProto] Mount Shop: no portrait at Sprites/mounts/" + m.Folder + "/portrait");
            Portraits[m.Folder] = s;
            return s;
        }

        /// <summary>The Star Gem icon (the one master design, StarGemUi.Icon; ChatGPT sheet star-gem-a, phase 03).</summary>
        public const string GemIcon = StarGemUi.Icon;

        /// <summary>"50,000 G".</summary>
        public static string Gold(int g) { return g.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) + " G"; }

        /// <summary>The price label of a card / button: "50,000 G" or "990" (Star Gem; the gem icon sits beside it).</summary>
        public static string Price(MountDef m) { return m.Currency == MountCurrency.StarGem ? m.Price.ToString("N0", System.Globalization.CultureInfo.InvariantCulture) : Gold(m.Price); }

        /// <summary>"+30%" / "+40%".</summary>
        public static string Speed(MountDef m) { return "+" + Mathf.RoundToInt((float)m.SpeedBonus * 100f) + "%"; }
    }
}
