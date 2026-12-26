using System;

namespace ZenoniaProto
{
    /// <summary>
    /// The ONE alias table of the HUD: every piece the HUD uses, by its role, mapped to a kit piece id. Layout code never spells a raw id:
    /// change a look by changing the id here. Sizes and 9-slice corners live with the layout, not here.
    /// Two kits (23/12/2026):
    /// - Explorer's Chronicle (default when installed): leather / cream paper / brass / teal, the Select Character notebook look, ids "eNN-KK"
    ///   (docs/reference/ui/hud-redesign-261223/explorer-chronicle/_index-eNN.jpg). The player found the navy kit off-tone ("màu có vẻ đang lệch tông",
    ///   "ko thích màu navy"), ChatGPT moved the whole UI to the Select Character materials.
    /// - Astral Compass navy / gold (`--hud-kit compass`), ids "sNN-KK" (docs/reference/ui/hud-redesign-261223/sheets/_index-sNN.jpg).
    /// </summary>
    public static class AstralHudArt
    {
        /// <summary>The Explorer's Chronicle kit is used (installed and not `--hud-kit compass`).</summary>
        public static readonly bool Explorer = PickExplorer();

        static bool PickExplorer()
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--hud-kit");
            if (i >= 0 && i + 1 < a.Length && a[i + 1].ToLowerInvariant() == "compass") return false;
            return AstralCompassArt.ExplorerReady;
        }

        /// <summary>
        /// Flat PC kit (e09, ChatGPT "HUD PC R3", docs/reference/ui/hud-redesign-261223/hud-mech/hud-flat-pc-r3-chatgpt.png): the default PC look
        /// while e09-00 is installed; `--hud-kit explorer` / `--hud-kit compass` give the older looks. It only adds the Flat* roles below (used by
        /// the PC flat layout alone, AstralHudFlat.On), so the mobile HUD keeps the roles above untouched.
        /// </summary>
        public static readonly bool Flat = PickFlat();

        static bool PickFlat()
        {
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--hud-kit");
            if (i >= 0 && i + 1 < a.Length)
            {
                string k = a[i + 1].ToLowerInvariant();
                if (k == "explorer" || k == "compass") return false;
            }
            return AstralCompassArt.FlatReady;
        }

        static string K(string explorer, string compass) { return Explorer ? explorer : compass; }

        // ---- flat PC kit (e09-NN), the one place that spells these ids ----
        public const string FlatStatusPlate = "e09-00";     // 452x145, brass gears stick out of both ends (9-slice, frac 0.37)
        public const string FlatPortraitRing = "e09-01";    // 160x164 hollow ring, one gear bottom-right
        public const string FlatLevelPill = "e09-02";       // capsule "Lv. N"
        public const string FlatBarTrack = "e09-03";        // empty bar capsule (385x47)
        public const string FlatBarHp = "e09-04", FlatBarMp = "e09-05", FlatBarExp = "e09-06";
        public const string FlatChatPanel = "e09-07";       // 410x145, ornament corners (9-slice)
        public const string FlatChatTabOn = "e09-08";       // light blue, rounded top
        public const string FlatChatTabOff = "e09-09";      // cream
        public const string FlatChatInput = "e09-10";       // rounded field (9-slice)
        public const string FlatChatSend = "e09-11";        // 203x81 olive, plane in its right end (drawn whole, not stretched)
        public const string FlatRoundButton = "e09-12";     // cream rounded square: base of the "..." button
        public const string FlatSkillSlot = "e09-13";       // dark brown square, cream rim (126x122)
        public const string FlatSkillTray = "e09-14";       // 683x118 plain long panel (9-slice)
        public const string FlatKeyCap = "e09-15";          // 96x63 small cap
        public const string FlatPotionSlot = "e09-16";      // cream square 130x128
        public const string FlatAutoOff = "e09-17", FlatAutoOn = "e09-18"; // 188x92
        public const string FlatJournalPlate = "e09-19";    // 505x118, diamond ends, teal bookmark under the middle (drawn whole)
        public const string FlatMinimapFrame = "e09-20";    // 317x139 hollow rectangle (9-slice)
        public const string FlatMapPlaque = "e09-21";       // 384x70 diamond ends (drawn whole)
        public const string FlatSquareButton = "e09-22";    // 82x80: base of + / - / M
        public const string FlatCurrencyPlate = "e09-23";   // 450x73, coin painted at the left, star gem in the middle (drawn whole)
        public const string FlatOfflinePill = "e09-24";     // 190x57 dark pill, grey dot painted at its left
        public const string FlatWantedBar = "e09-25";       // 387x75, "^" painted at its left

        // ---- status (top-left) ----
        public static readonly string PortraitRing = K("e02-00", "s04-00");  // ring with laurel wings + teal gems (hole = portrait)
        public static readonly string PortraitDisc = "s06-01";               // plain disc: only its SHAPE is used (mask / tinted backs)
        public static readonly string StatusPlate = K("e02-02", "s01-00");   // HP / MP / EXP plate (9-slice)
        public static readonly string LevelPill = K("e02-01", "s02-01");     // "Lv. N" pill
        public static readonly string BarTrack = K("e02-03", "s04-03");      // empty bar track (9-slice, round ends)
        public static readonly string BarHp = K("e02-04", "s04-04");
        public static readonly string BarMp = K("e02-05", "s04-05");
        public static readonly string BarExp = K("e02-06", "s04-08");        // compass kit: honey-gold (its green s04-06 was keyed away)

        // ---- currency (top-right) ----
        public static readonly string CurrencyPlate = K("e02-09", "s05-02"); // capsule with gem ends (9-slice)
        public static readonly string Coin = K("e01-28", "s05-00");
        public static readonly string StarGem = K("e01-29", "s05-01");
        public static readonly string Plus = K("e01-30", "s05-03");
        public static readonly string Minus = K("e01-31", "s05-04");
        public static readonly string DotRed = K("e02-12", "s05-10");        // journal red dot, connection lost
        public static readonly string DotGreen = K("e02-13", "s05-11");      // connected
        public static readonly string DotGrey = K("e02-14", "s05-12");       // offline
        public static readonly string ArrowRight = K("e01-18", "s05-06");    // folds the Wanted card

        // ---- compass minimap (right column) ----
        public static readonly string MapRing = K("e02-08", "s06-00");       // compass ring, hollow
        public static readonly string MapPlaque = K("e02-09", "s06-04");     // region name plaque
        public static readonly string MapWorldIcon = K("e02-10", "s06-05");  // world-map button (explorer: a whole button, map on teal)
        public static readonly string MapHeroArrow = K("e02-11", "s06-03");  // the hero on the minimap (points up)
        public static readonly string MapIconWarp = "s06-06";
        public static readonly string MapIconShop = "s06-10";
        public static readonly string MapIconQuest = "s06-09";

        // ---- skills, attack, round buttons ----
        public static readonly string SlotRing = K("e03-19", "s07-04");      // FILLED round base: attack / dash / world-map button base
        public static readonly string SkillRing = K("e02-15", "s07-00");     // HOLLOW ring drawn OVER the skill icon
        public static readonly string SkillBack = K("e03-20", "s06-01");     // round back under the skill icon (explorer: stitched leather disc)
        public static readonly string CooldownDisc = "s07-09";
        public static readonly string SwordsIcon = "s07-05";
        public static readonly string SkillPlate = K("e01-05", "s07-08");    // plate behind the PC 2x4 skill block (explorer: paper card, 9-slice)
        public static readonly string AutoBase = K("e03-19", "s08-06");      // AUTO button base (explorer: cream round button, teal tint when ON)
        public static readonly string AutoOn = K("e02-24", "s08-06");        // explorer: whole teal button with swords = AUTO ON
        public static readonly string AutoOff = K("e02-25", "s08-06");       // explorer: whole grey-brown button with swords = AUTO OFF
        public static readonly string AutoIcon = "s08-12";                   // compass kit only: swords in green arrows
        public static readonly string AttackButton = K("e03-06", "s07-04");  // mobile attack (explorer: teal with swords, pressed = e03-07)
        public static readonly string AttackPressed = K("e03-07", "s07-04");
        public static readonly string DashButton = K("e03-08", "s07-04");    // mobile dash (explorer: whole button with the dash arrow)
        public static readonly string DashIcon = K("", "s05-06");            // compass kit: arrow drawn on the slot ring; explorer: in the button art
        public static readonly string FlaskHp = K("e02-20", "s08-07");
        public static readonly string FlaskMp = K("e02-21", "s08-08");
        public static readonly string JoyBase = K("e03-13", "s08-00");
        public static readonly string JoyKnob = K("e03-14", "s08-01");
        public static readonly string JoyUp = K("e03-16", "s08-03"), JoyLeft = K("e03-15", "s08-02"), JoyRight = K("e03-18", "s08-05"), JoyDown = K("e03-17", "s08-04");
        public static readonly string KeyCap = K("e01-25", "s04-10");        // cream rounded square: key cap (Q / E / V / B / M)

        // ---- Star Journal launcher + chat ----
        public static readonly string JournalBook = K("e02-22", "s09-00");   // closed book icon
        public static readonly string JournalPlate = K("e02-09", "s07-08");  // the launcher's label plate (9-slice)
        public static readonly string PotionSlot = K("e02-19", "s09-01");
        public static readonly string ChatBubble = K("e03-02", "s09-03");
        public static readonly string ChatBar = K("e03-00", "s09-06");       // input bar (9-slice)
        public static readonly string ChatSend = K("e03-03", "s09-07");
        public static readonly string ChatPanel = K("e03-01", "s01-01");     // chat history panel (9-slice)
        public static readonly string TabOn = K("e01-14", "s02-00");         // the open chat tab (explorer: teal pill)
        public static readonly string TabOff = K("e01-12", "s02-06");        // the other chat tabs (cream pill)
        public static readonly string CloseX = K("e01-08", "s02-11");

        // ---- Wanted card ----
        public static readonly string WantedCard = K("e03-04", "s20-00");    // explorer: empty poster with a red ribbon (the boss portrait goes in code)
        public static readonly string WantedTab = K("e03-05", "s20-02");     // folded form
        public static readonly string WantedTag = K("e01-21", "s02-10");     // red pill
        public static readonly string RespawnPill = K("e01-12", "s02-06");   // cream pill under the card
        public static readonly string BossRing = K("e03-09", "s04-00");      // explorer: crowned hollow ring for the boss portrait
    }
}
