using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Star Journal art switch (23/12/2026): the ONE place that names kit pieces for the book. Every id is a piece of a shared kit
    /// (AstralCompassArt: "sNN-KK" = Astral Compass navy book, "eNN-KK" = Explorer's Chronicle notebook, see docs/reference/ui/hud-redesign-261223/).
    /// The pages still ask StarJournalArt for their old names ("btn-primary", "chip", "slot-item"...); while a kit style is on StarJournalArt asks
    /// Resolve() first, so a page is restyled by one line in the table of the style. A name without a line keeps its old painted piece.
    /// Flag `--journal-style explorer|compass|old` (default explorer when its kit is installed, else compass, else old):
    ///   explorer = top-bound clipboard notebook (one sheet, tabs along the top, flip-up), compass = navy two-page book, old = Asteria art.
    /// </summary>
    public static class AstralJournalArt
    {
        public enum JournalStyle { Old, Compass, Explorer, MusicBox }

        static bool decided;
        static JournalStyle style;

        /// <summary>Which book look is on (flag + installed kits).</summary>
        public static JournalStyle Style
        {
            get
            {
                if (decided) return style;
                decided = true;
                string[] a = Environment.GetCommandLineArgs();
                int i = Array.IndexOf(a, "--journal-style");
                string want = i >= 0 && i + 1 < a.Length ? a[i + 1].ToLowerInvariant() : "";
                if (want == "old") style = JournalStyle.Old;
                else if (want == "compass") style = AstralCompassArt.Ready ? JournalStyle.Compass : JournalStyle.Old;
                else if (want == "explorer" && AstralCompassArt.ExplorerReady) style = JournalStyle.Explorer; // the portrait notebook, only on request
                else if (AstralCompassArt.MusicBoxReady) style = JournalStyle.MusicBox; // default: Celestial Music Box V2
                else if (AstralCompassArt.ExplorerReady) style = JournalStyle.Explorer;
                else style = AstralCompassArt.Ready ? JournalStyle.Compass : JournalStyle.Old;
                return style;
            }
        }

        /// <summary>A kit book look is on (explorer or compass), not the old Asteria art.</summary>
        public static bool Active { get { return Style != JournalStyle.Old; } }
        /// <summary>The Explorer's Flipbook (top-bound notebook).</summary>
        public static bool Explorer { get { return Style == JournalStyle.Explorer; } }
        /// <summary>The Celestial Music Box (two trays side by side inside a music box, seven keys = chapters; StarJournal.MusicBox.cs).</summary>
        public static bool MusicBox { get { return Style == JournalStyle.MusicBox; } }
        /// <summary>The cream / brown e01 page pieces and ink are used (explorer notebook and music box).</summary>
        public static bool UsesE { get { return Style == JournalStyle.Explorer || Style == JournalStyle.MusicBox; } }

        // ---- navy Astral Compass book shell (s10 covers / compass / bookmark, s11 pages): only the compass style builds these ----
        public const string CoverLeft = "s10-00";    // navy cover, gold corners, clasps on the right (spine) edge
        public const string CoverRight = "s10-02";   // mirror: clasps on the left edge
        public const string Compass = "s10-01";      // gold four-point compass medallion over the spine, top
        public const string SpineRing = "s10-04";    // navy barrel with gold bands + star: binding ring on the spine
        public const string Bookmark = "s10-05";     // purple ribbon with a gold star, hangs from the bottom of the spine

        // ---- pieces both styles use, picked by style ----
        public static string Paper { get { return UsesE ? "e01-01" : "s11-01"; } }           // cream page / sheet
        public static string CloseButton { get { return UsesE ? "e01-08" : "s02-11"; } }     // round red X
        public static string HeadingRibbon { get { return UsesE ? "e01-04" : "s01-03"; } }   // chapter title: wooden plaque with leaves / navy ribbon
        public static string ToggleOn { get { return UsesE ? "e01-23" : "s03-00"; } }
        public static string ToggleOff { get { return UsesE ? "e01-24" : "s03-01"; } }

        // ---- compass chapter tabs: plate + chapter icon (s12 arch badges) ----
        public const string TabOff = "s01-06";
        public const string TabOn = "s01-04";
        /// <summary>Profile, Bag, Skills, Pets, Mounts, Quests, Settings (JournalTab order). Skills has no icon of its own: crossed swords (s12-05).</summary>
        public static readonly string[] TabIcons = { "s12-03", "s12-04", "s12-05", "s12-06", "s12-07", "s12-08", "s12-09" };

        // ---- explorer chapter tabs: icon baked into the piece, cream = normal, teal = open chapter ----
        public static string TabNormal(int i) { return "e01-4" + i; }
        public static string TabSelected(int i) { return "e01-5" + i; }

        /// <summary>Alias: old page piece -> (kit id, 9-slice border as a fraction of the short side, 0 = plain sprite).</summary>
        static readonly Dictionary<string, KeyValuePair<string, float>> compassTable = new Dictionary<string, KeyValuePair<string, float>>
        {
            { "paper-left", P("s11-01") }, { "paper-right", P("s11-01") },
            { "btn-primary", S("s02-00", 0.45f) },          // blue pill, gold rim + star tips: the primary action
            { "btn-primary-disabled", S("s02-02", 0.45f) }, // grey-blue pill: cannot be pressed / switched off
            { "btn-danger", S("s02-10", 0.45f) },           // red pill: discard, respec armed
            { "btn-sort", S("s02-06", 0.45f) },             // cream pill: sort button
            { "chip", S("s02-06", 0.45f) },                 // cream pill: filter chip / list row
            { "chip-selected", S("s02-00", 0.45f) },        // blue pill: the chosen chip / row (cream label)
            { "pill-count", S("s01-05", 0.45f) },           // cream plate: capacity / page counter / toast
            { "pill-currency", S("s01-05", 0.45f) },        // cream plate: gold / gem amount, respec (the navy s05-02 hid the dark ink numbers)
            { "card-compare", S("s01-01", 0.25f) },         // cream ornate frame: compare card, map frame
            { "card-stats", S("s01-01", 0.25f) },           // same frame: skill stat table
            { "card-dropdown", S("s03-07", 0.3f) },         // cream plate: sort dropdown
            { "slot-item", P("s13-00") },                   // empty item slot
            { "slot-equip", P("s13-00") },                  // empty equipment slot
            { "arrow-left", P("s05-05") },                  // pager arrows
            { "arrow-right", P("s05-06") },
            { "star-gem", P("s05-01") },                    // Star Gem icon
            { "heading-star", P("s03-02") },                // small gold star with a blue gem
            { "heading-underline", P("s01-07") },           // gold rule with a star
        };

        /// <summary>Explorer's Chronicle kit (e01): cream paper, teal = interactive accent, brass rims, dark-brown ink.</summary>
        static readonly Dictionary<string, KeyValuePair<string, float>> explorerTable = new Dictionary<string, KeyValuePair<string, float>>
        {
            { "paper-left", S("e01-01", 0.2f) }, { "paper-right", S("e01-01", 0.2f) },
            { "btn-primary", S("e01-19", 0.45f) },          // teal pill with brass star tips: the primary action
            { "btn-primary-disabled", S("e01-22", 0.45f) }, // grey pill
            { "btn-danger", S("e01-21", 0.45f) },           // red pill
            { "btn-sort", S("e01-19", 0.45f) },             // teal (mockup: Sort is a primary button)
            { "chip", S("e01-12", 0.45f) },                 // cream pill: filter chip / list row
            { "chip-selected", S("e01-14", 0.45f) },        // teal pill: the chosen chip / row (cream label)
            { "pill-count", S("e01-17", 0.45f) },           // small cream pill: capacity / page counter
            { "pill-rank", S("e01-17", 0.45f) },
            { "pill-currency", S("e01-17", 0.45f) },        // cream pill: gold / gem amount
            { "card-compare", S("e01-05", 0.25f) },         // small paper card with corner flourishes: detail card
            { "card-stats", S("e01-05", 0.25f) },
            { "card-dropdown", S("e01-20", 0.45f) },        // cream secondary button
            { "slot-item", P("e01-25") },                   // empty item slot
            { "slot-equip", P("e01-26") },                  // empty equipment slot (corner marks)
            { "arrow-left", P("e01-16") },
            { "arrow-right", P("e01-18") },
            { "star-gem", P("e01-29") },
            { "heading-star", P("e01-29") },
            { "heading-underline", P("s01-07") },           // no explorer rule yet: the gold one of the compass kit (null when that kit is absent)
        };

        /// <summary>Celestial Music Box only: states of slots / the hotbar that the explorer table leaves to the old painted art (so the trays do not mix two kits).</summary>
        static readonly Dictionary<string, KeyValuePair<string, float>> musicBoxTable = new Dictionary<string, KeyValuePair<string, float>>
        {
            // e06 (Cozy Stationery V4.2, ChatGPT sheet musicbox/sheet-07-cozy-details-chatgpt.png): caramel-brown filled / equipment slots as in the mockup
            { "slot-item-selected", P(C6("e06-04", "e01-27")) }, { "slot-equip-selected", P(C6("e06-04", "e01-27")) },
            { "slot-item", P(C6("e06-01", "e01-25")) }, { "slot-equip", P(C6("e06-03", "e01-26")) },
            { "slot-item-empty", P(C6("e06-02", "e01-25")) }, { "slot-equip-empty", P(C6("e06-03", "e01-26")) },
            { "hotbar-slot", P(C6("e06-01", "e01-25")) }, { "hotbar-empty", P(C6("e06-02", "e01-25")) }, { "hotbar-target", P(C6("e06-04", "e01-27")) },
            // Cozy Stationery (e05): the primary action is a flat rectangle (e01-21's slot), not the cut paper label that e01-19 became (titles)
            { "btn-primary", S("e01-21", 0.45f) }, { "btn-sort", S("e01-21", 0.45f) },
        };

        /// <summary>Cozy Stationery inner kit (23/12/2026, ChatGPT sheet musicbox/sheet-04-stationery-chatgpt.png): piece KK of e05 redraws the e01/e02/e03 piece at
        /// index KK here. Music box only (the explorer book and the HUD keep e01-e03); missing e05 = the old piece.</summary>
        static readonly string[] stationeryOf = { "e01-04", "e01-05", "e01-09", "e01-12", "e01-14", "e01-15", "e01-17", "e01-19", "e01-20", "e01-21",
            "e01-25", "e01-26", "e01-27", "e01-28", "e01-29", "e01-30", "e02-03", "e02-06", "e02-15", "e03-19", "e03-20" };
        static readonly bool Stationery = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--journal-kit-old") < 0
            && Resources.Load<Texture2D>("Sprites/ui/explorer-chronicle/e05-00") != null;

        /// <summary>e06 details sheet installed (and not --journal-kit-old): title label with leaves, caramel slots, white corner flowers, paper tray matching the frame.</summary>
        /// (A lazy property, not a field: the tables above read it during static init, before later fields are set.)
        public static bool Cozy6
        {
            get
            {
                if (cozy6 == 0) cozy6 = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--journal-kit-old") < 0
                    && Resources.Load<Texture2D>("Sprites/ui/explorer-chronicle/e06-00") != null ? 1 : 2;
                return cozy6 == 1;
            }
        }
        static int cozy6; // 0 = not read yet (no initialiser on purpose), 1 = installed, 2 = not

        /// <summary>Profile V4.3 pieces (e07, ChatGPT sheet musicbox/sheet-08-profile-a-chatgpt.png) installed: the Profile chapter uses the V4.3 layout
        /// (mockup musicbox/page-01-profile-v43-mockup-chatgpt.png). Icons e08 are drawn only when that sheet is installed too.</summary>
        public static bool ProfileV43 => Cozy6 && Resources.Load<Texture2D>("Sprites/ui/explorer-chronicle/e07-00") != null;
        public static bool ProfileIcons => ProfileV43 && Resources.Load<Texture2D>("Sprites/ui/explorer-chronicle/e08-00") != null;
        static string C6(string cozy, string old) { return Cozy6 ? cozy : old; }

        /// <summary>The id the music box draws for kit piece `id` (its Cozy Stationery redraw when installed).</summary>
        public static string Box(string id)
        {
            if (!MusicBox || !Stationery || id == null) return id;
            if (Cozy6 && id == "e01-19") return "e06-00"; // title label (Equipment / Bag) with leaf tips
            if (Cozy6 && id == "e01-01") return "e06-07"; // paper tray in the frame's own cream
            int i = System.Array.IndexOf(stationeryOf, id);
            return i < 0 ? id : "e05-" + i.ToString("00");
        }

        static KeyValuePair<string, float> P(string id) { return new KeyValuePair<string, float>(id, 0f); }
        static KeyValuePair<string, float> S(string id, float frac) { return new KeyValuePair<string, float>(id, frac); }

        /// <summary>The kit sprite that replaces old piece `piece`, null = no alias (keep the old art).</summary>
        public static Sprite Resolve(string piece)
        {
            KeyValuePair<string, float> e;
            if (MusicBox && musicBoxTable.TryGetValue(piece, out e)) return e.Value > 0f ? AstralCompassArt.Sliced(Box(e.Key), e.Value) : AstralCompassArt.Get(Box(e.Key));
            if (!(UsesE ? explorerTable : compassTable).TryGetValue(piece, out e)) return null;
            return e.Value > 0f ? AstralCompassArt.Sliced(Box(e.Key), e.Value) : AstralCompassArt.Get(Box(e.Key));
        }

        /// <summary>"s10-01" / "e01-19" style: a kit piece id (StarJournalArt takes these as they are while a kit is on).</summary>
        public static bool IsKitId(string piece) { return piece != null && piece.Length == 6 && (piece[0] == 's' || piece[0] == 'e') && piece[3] == '-'; }

        /// <summary>Kit sprite of a settings switch.</summary>
        public static Sprite Toggle(bool on) { return AstralCompassArt.Get(on ? ToggleOn : ToggleOff); }
    }
}
