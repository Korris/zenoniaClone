using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Which rule a dynamic ground blob follows (FakeSun.Blob).</summary>
    public enum ShadowKind { Hero, Pet, Monster, Boss, Loot, Npc, Turret }

    /// <summary>Shape of one dynamic blob kind: width multiplier over the entity's old shadow width, peak alpha, sun offset as a share of the width.</summary>
    public struct BlobRule
    {
        public float WidthMul, Alpha, OffsetShare;
        public BlobRule(float widthMul, float alpha, float offsetShare) { WidthMul = widthMul; Alpha = alpha; OffsetShare = offsetShare; }
    }

    /// <summary>
    /// The one fake sun of every outdoor map (user + ChatGPT 21/11/2026, docs/reference/cleric-buff-status-concept/midgard-fx-map-rings-shadows-chatgpt.md "Phần bóng đổ"):
    /// single source of truth for the shadow direction, length, colour per map, alpha cap and the on/off switch. Every shadow reads it:
    /// dynamic blobs (GroundShadowBlobs: hero, pet, monster, boss, loot, NPC, turret) every frame, static prop shadows (StaticPropShadows: trees, houses,
    /// rocks) when a map is built; changing a value here and bumping <see cref="Version"/> moves / recolours them all. Soft, short, cool, never black;
    /// overlaps take the max opacity (GroundShadowRenderer mask), capped at <see cref="AlphaCap"/>.
    /// `--shadows off` brings back the old small black ellipse under units and no prop shadows (comparison). On 2.5D maps too; off only on the --view25d Hydra prototype (own drop shadows).
    /// </summary>
    public static class FakeSun
    {
        /// <summary>Shadow direction on screen: from the upper-left sun toward the lower right, (0.75, 0.66) down = ~41 degrees under the horizontal. World y is up.</summary>
        public static Vector2 Direction
        {
            get
            {
                MapEnvironmentProfile p = Profile;
                if (p != null) return new Vector2(p.DirX, p.DirY).normalized;
                return Sunshore ? SunshoreDirection : direction2D;
            }
        }

        /// <summary>World Integration V1.1 (16/12/2026, rules 1a / 4): the MapEnvironmentProfile of the 2D map on screen (shadow colour, sun, unit
        /// contact + cast), null on maps without one (they keep their old look), on RO3 2.5D maps and with `--env-profile off` (A/B).</summary>
        public static MapEnvironmentProfile Profile
        {
            get
            {
                Parse();
                if (profileOff || Ro3) return null;
                string id = MapRegistry.Current != null ? MapRegistry.Current.Id : null;
                if (id != profileMap) { profileMap = id; profile = MapEnvironmentProfile.For(id); }
                return profile;
            }
        }
        static string profileMap;
        static MapEnvironmentProfile profile;
        static readonly Vector2 direction2D = new Vector2(0.75f, -0.66f).normalized;
        /// <summary>Sunshore (ChatGPT in-game reviews 13/12, V2.1): shadows go screen-right and 8 deg UP (round 1 said 15 deg; round 2 moved it to
        /// match the shadows painted into the 80 px/tile repaint, which run right, close to horizontal; +-12 deg tolerated).</summary>
        static readonly Vector2 SunshoreDirection = new Vector2(0.990f, 0.139f).normalized;
        /// <summary>Cast length of a standing object as a share of its drawn height on 2D maps (spec 0.25-0.45; sun elevation ~55-60 degrees).</summary>
        public static float LengthFactor2D = 0.3f;
        /// <summary>Darkest a pixel may get from any number of overlapping shadows on 2D maps (max-opacity mask, never stacked).</summary>
        public static float AlphaCap2D = 0.40f;

        /// <summary>The map on screen is a 2.5D map with the RO3 lighting pass (View25DProfile): sun at its elevation, silhouette cast shadows,
        /// RO3 alphas (contact 25-30 %, cast 20-32 %) and the profile's shade colour. 2D maps keep the values of 21/11 07:55.</summary>
        public static bool Ro3 { get { return View25D.Ro3Look; } }

        /// <summary>Cast length / drawn height. RO3 map: shortening / tan(sun elevation) (45 deg, 0.6: a 5 m tree throws 3 m).</summary>
        public static float LengthFactor
        {
            get
            {
                if (!Ro3) return Clover ? CloverLengthFactor : Sunshore ? SunshoreLengthFactor : LengthFactor2D;
                View25DProfile p = View25D.Profile;
                return p.CastShorten / Mathf.Tan(Mathf.Clamp(p.SunElevationDeg, 15f, 85f) * Mathf.Deg2Rad);
            }
        }

        public static float AlphaCap { get { MapEnvironmentProfile p = Profile; if (p != null) return p.AlphaCap; return Ro3 ? 0.36f : Sunshore ? (SoftCelDemo.Active ? 0.47f : 0.60f) : AlphaCap2D; } }   // `--soft-cel` demo: Shadow & Grounding V3.1 cap 0.47 (ChatGPT in-game R1)   // Sunshore V2.0: max-combined, capped ~0.60 on sand

        /// <summary>Clover Meadows V3.4 "Layered Meadow" (27/11/2026, ChatGPT review of the in-game shots): the only map with its own 2D shadow
        /// look so far: olive shade #344B32, tree crowns 0.27 (2D default 0.18), casts 0.42 x the drawn height (2D default 0.3). Every other map
        /// keeps the shared values.</summary>
        static bool Clover { get { return !Ro3 && MapRegistry.Current != null && MapRegistry.Current.Id == TauCloverMeadowsMap.MapId; } }
        public static readonly Color CloverTint = Hex(0x34, 0x4B, 0x32);
        const float CloverLengthFactor = 0.42f, CloverCrownAlpha = 0.27f;

        /// <summary>Sunshore Beach integration pass (12/12/2026, ChatGPT verdict "heroes / monsters look like stickers",
        /// docs/reference/art-direction/beach-tone/sunshore-beach/sunshore-sticker-verdict-chatgpt.txt section 5 P1): warm sand shade #947454, firm narrow
        /// contact ellipse under units (alpha 0.32, depth 0.26 x width, 1-2 px rim) plus a directional cast toward the painted sun (down-right like the
        /// rocks in the picture, 0.42 H long, alpha 0.21) for heroes, monsters, palms and props alike. `--beach-harmony off` = the shared 2D values (A/B).</summary>
        public static bool Sunshore { get { Parse(); return !Ro3 && !beachOff && (SunshoreBeachMap.Is(MapRegistry.Current) || SweetCitadelMaps.Is(MapRegistry.Current)); } }   // + Sweet Citadel map 1 (14/12/2026, living world plan 4: "bóng đổ dùng hệ thống Beach 1"; its own rows in SunshoreShadowProfile.TryGetSweet)
        public static Color SunshoreTint { get { return SoftCelDemo.Active ? SoftCelTint : SunshoreTintV2; } }   // `--soft-cel` demo: V3.0 cast #795361
        static readonly Color SunshoreTintV2 = Hex(0x68, 0x4B, 0x58), SoftCelTint = Hex(0x79, 0x53, 0x61);   // V2.0 (13/12): purple-brown multiply like tong-mau; #947454 at 0.28 darkened sand only 12-19 %
        // casts at the top of the verdict's range (0.50 H, alpha 0.24): at 0.42 / 0.21 the unit cast hid under the sprite (debug shots 12/12, `--shadow-debug 2`)
        // 13/12 depth pass (ChatGPT depth verdict P1: contact 0.30-0.40, silhouette cast 0.25-0.35): props now cast their own sprite silhouette on this map
        // (PropShadowSilhouettes, like RO3). ChatGPT preview review (13/12): contact 0.35 everywhere (palm / rock / chair feet and under the small plants,
        // 0.18 before), silhouette cast 0.28 for units, props and ground plants alike, soft rim 1-2 px at 720p (SunshoreFeather, SunshoreBlur).
        const float SunshoreLengthFactor = 0.42f, SunshoreCastAlpha = 0.28f, SunshoreContactAlpha = 0.35f, SunshoreDecorContactAlpha = 0.35f;
        public const float SunshoreDecorCastAlpha = 0.28f;
        /// <summary>Sunshore prop shadows: ellipse rim share (shared 2D: Feather 0.32) and silhouette blur step in texels (RO3: 1.5) for a 1-2 px rim at 720p.</summary>
        public static float SunshoreFeather { get { return SoftCelDemo.Active ? 0.30f : 0.16f; } }   // `--soft-cel` demo (V3.0): softer rims, palms 8-12 px at 80 px / tile
        public static float SunshoreBlur { get { return SoftCelDemo.Active ? 1.6f : 0.5f; } }
        /// <summary>Props cast their sprite silhouette (PropShadowSilhouettes) instead of soft ellipses: RO3 2.5D maps and Sunshore Beach (13/12).</summary>
        public static bool SilhouetteCasts { get { return Ro3 || Sunshore; } }
        /// <summary>The beach pass is not switched off on the command line (SunshoreHarmony reads it for the sprite grade too).</summary>
        public static bool BeachHarmonyAllowed { get { Parse(); return !beachOff; } }

        /// <summary>Unit blob shape: Sunshore = narrow firm contact (verdict: height 0.22-0.30 x width, soft rim 1-2 px at 720p), else the shared values.</summary>
        public static float UnitBlobDepth { get { return Sunshore ? 0.26f : BlobDepth; } }
        public static float UnitFeather { get { return Sunshore ? (SoftCelDemo.Active ? 0.26f : 0.16f) : Feather; } }
        /// <summary>Directional cast of a standing unit (alpha 0 = none, the shared 2D look): length as a share of the unit's height.</summary>
        public static float UnitCastAlpha { get { return Sunshore ? (SoftCelDemo.Active ? 0.28f : 0.39f) : 0f; } }   // V2.1: hero / monster cast 0.39
        public static float UnitCastLength { get { return Sunshore ? (SoftCelDemo.Active ? 0.40f : 0.55f) : 0.50f; } }   // V3 final (ChatGPT 13/12): standing hero / monster L/H 0.55 (0.42 hid behind the sprite); airborne units shorten it (LiftFade)
        /// <summary>Soft rim of every blob as a share of its radius (spec 25-35 %).</summary>
        public static float Feather = 0.32f;
        /// <summary>Ground ellipse depth / width of a unit blob (spec 0.35-0.50).</summary>
        public static float BlobDepth = 0.42f;

        // Colours (spec 2.2): default cool grey-green, dirt / sand brown-grey, snow blue-grey. Never #000.
        public static readonly Color DefaultTint = Hex(0x53, 0x6B, 0x69), GrassTint = Hex(0x5D, 0x62, 0x50), ForestTint = Hex(0x30, 0x4C, 0x3B), DirtTint = Hex(0x76, 0x6B, 0x69), SnowTint = Hex(0x66, 0x7B, 0x8E);

        static int version = 1;
        /// <summary>Bumped by <see cref="Changed"/>; the renderer rebakes the static prop shadows when it moves.</summary>
        public static int Version { get { return version; } }
        /// <summary>Call after editing Direction / LengthFactor / tint rules at runtime: static prop shadows are rebuilt from the same rules.</summary>
        public static void Changed() { version++; }

        static bool parsed, off, beachOff, profileOff;
        static void Parse()
        {
            if (parsed) return;
            parsed = true;
            string[] a = Environment.GetCommandLineArgs();
            int i = Array.IndexOf(a, "--shadows");
            off = i >= 0 && i + 1 < a.Length && a[i + 1] == "off";
            int b = Array.IndexOf(a, "--beach-harmony");
            beachOff = b >= 0 && b + 1 < a.Length && a[b + 1] == "off";
            int e = Array.IndexOf(a, "--env-profile");
            profileOff = e >= 0 && e + 1 < a.Length && a[e + 1] == "off";
        }

        /// <summary>Not switched off by `--shadows off`, and this window draws.</summary>
        public static bool Allowed { get { Parse(); return !off && NetMode.RendersFx; } }

        /// <summary>The new shadow system draws (else the old per-unit black ellipse sprites do). Views only. 2.5D maps use it too (ground shadows
        /// under standing billboards); only the --view25d Hydra prototype keeps its own silhouette shadows.</summary>
        public static bool Enabled { get { return Allowed && (!View25D.Active || View25D.UsesFakeSun); } }

        /// <summary>Shadow colour of the map on screen: snow maps blue-grey, desert maps brown-grey, the rest the default cool grey-green
        /// (one colour per map; grass-only GrassTint kept for later per-surface tuning).</summary>
        public static Color Tint
        {
            get
            {
                if (Ro3) return View25D.Profile.ShadeColor; // RO3 2.5D map: one cool shade #596F61 for ground, canopy and units
                MapEnvironmentProfile p = Profile;
                if (p != null) return new Color(p.ContactR, p.ContactG, p.ContactB, 1f);
                string id = MapRegistry.Current != null ? MapRegistry.Current.Id : "";
                if (id == FrostHollowLayout.MapId || id == FrostHollowLayout.ChristmasId || id == FrostfangDenMap.MapId) return SnowTint;
                if (id == AmberDunesMap.MapId || id == SunspireOasisMap.MapId || id == ScorpionGorgeMap.MapId) return DirtTint;
                if (id == WillowbrookMeadowsMap.MapId) return ForestTint; // 2.5D forest: cool dark olive (ChatGPT forest spec, 21/11/2026)
                if (id == TauCloverMeadowsMap.MapId) return CloverTint;   // V3.4 Layered Meadow (ChatGPT shadow spec #344B32)
                if (Sunshore) return SunshoreTint;                         // beach sand shade (integration pass 12/12)
                return DefaultTint;
            }
        }

        /// <summary>Colour of directional casts (mask green): the profile's cast colour, else the same as <see cref="Tint"/> (old single-colour look).</summary>
        public static Color CastTint
        {
            get
            {
                MapEnvironmentProfile p = Profile;
                return p != null ? new Color(p.CastR, p.CastG, p.CastB, 1f) : Tint;
            }
        }

        /// <summary>Dynamic blob rules (spec 2.3 / 2.4 / 8): hero 0.28, pet 0.22, monster 0.28, boss 0.35 (+ contact), loot 0.24.</summary>
        public static BlobRule Blob(ShadowKind k)
        {
            switch (k)
            {
                case ShadowKind.Hero: return Sunshore ? new BlobRule(1.1f, SoftCelDemo.Active ? 0.34f : 0.46f, 0.03f) : new BlobRule(1.0f, 0.28f, 0.10f);    // old width 12 units = ~0.85 of the body
                case ShadowKind.Pet: return new BlobRule(1.0f, 0.22f, 0.10f);
                case ShadowKind.Monster: return Sunshore ? new BlobRule(1.1f, SoftCelDemo.Active ? 0.33f : 0.45f, 0.03f) : new BlobRule(1.0f, 0.28f, 0.10f); // old width HitW + 2 = ~0.95 of the body
                case ShadowKind.Boss: return new BlobRule(1.0f, 0.35f, 0.08f);    // width from the foot core (Monster.ShadowWidth)
                case ShadowKind.Loot: return new BlobRule(1.0f, 0.24f, 0.08f);
                case ShadowKind.Npc: return new BlobRule(0.9f, 0.28f, 0.10f);
                default: return new BlobRule(1.0f, 0.28f, 0.10f);
            }
        }

        /// <summary>Boss contact patch under the belly: share of the blob width and its alpha (reaches the cap in the middle).</summary>
        public const float BossContactShare = 0.45f, BossContactAlpha = 0.40f;
        /// <summary>A unit off the ground (jump, launch, hovering pet): at LiftFull units up the blob is 35 % wider and 60 % lighter.</summary>
        public const float LiftFull = 30f, LiftGrow = 0.35f, LiftFade = 0.6f;

        // Static prop rules (spec 3): alphas; sizes live with the shapes in StaticPropShadows. RO3 map: firmer contact (25-30 %) and the silhouette
        // cast alphas (20-32 %, PropShadowSilhouettes) replace the soft crown / cast ellipses.
        public static float TreeRootAlpha { get { return Ro3 ? 0.30f : Sunshore ? SunshoreContactAlpha : 0.34f; } }
        public static float TreeCrownAlpha { get { return Ro3 ? 0.32f : Clover ? CloverCrownAlpha : Sunshore ? SunshoreCastAlpha : 0.18f; } }
        public static float HouseFootAlpha { get { return 0.32f; } }
        public static float HouseCastAlpha { get { return Ro3 ? 0.26f : Sunshore ? SunshoreCastAlpha : 0.18f; } }
        public static float RockContactAlpha { get { return Ro3 ? 0.28f : Sunshore ? SunshoreContactAlpha : 0.26f; } }
        public static float RockCastAlpha { get { return Ro3 ? 0.24f : Sunshore ? SunshoreCastAlpha : 0.17f; } }
        public static float DecorContactAlpha { get { return Sunshore ? SunshoreDecorContactAlpha : 0.18f; } }
        public const float FenceAlpha = 0.16f;

        /// <summary>World offset of a shadow `distance` units along the sun.</summary>
        public static Vector2 Along(float distance) { return Direction * distance; }

        static Color Hex(int r, int g, int b) { return new Color(r / 255f, g / 255f, b / 255f, 1f); }
    }
}
