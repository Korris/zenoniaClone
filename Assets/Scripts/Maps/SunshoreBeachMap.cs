using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Sunshore Beach / Bãi Biển Ánh Dương, split into two live maps on 13/12/2026 (user: "cảm giác như vậy sẽ thám hiểm hơn"; ChatGPT neutral verdict
    /// docs/reference/art-direction/vivid-chibi/sunshore-map/split/neutral-gate-verdict-chatgpt.txt: no gate, the standard portal light on an open map edge):
    /// <see cref="SunshoreBeach1Map"/> (Shipwreck Coast, master tiles x 0-89: west sea, start, wreck, waterfall, river, bridge, fords) exits on its right edge
    /// onto the left edge of <see cref="SunshoreBeach2Map"/> (Suncrest Ruins, 108 x 96: a 54-column west extension painted 13/12 + master x 90-143 at x - 36: temple plateau, ruins + boss, lagoon, pier).
    /// Both are cut from one 144 x 96 master painting (Vivid Chibi Fantasy, 80 px / tile, 18 x 12 tiles per 1440 x 960 chunk; the cut x 90 is a chunk
    /// border, so each half keeps its own chunks): Tools/build-sunshore-hires-ground.py (ground), Tools/build-sunshore-beach-rows.py,
    /// Tools/cut-sunshore-beach-props.py, Tools/cut-sunshore-beach-decor.py, Tools/build-sunshore-beach-occluders.py write the master
    /// (Tools/data/sunshore-beach-master/), Tools/split-sunshore-beach.py writes the two maps (rows, plants, decor, cover / scatter / occluder data).
    /// Everything keyed "Sunshore" (unit scale x1.5, beach shadows, ambience, ground cover, unit grade) asks <see cref="Is(string)"/>.
    /// R rock / cliff / painted object (solid)  w sea, river, waterfall (solid)  g sand, path, bridge, pier, plateau (walkable).
    /// </summary>
    public abstract class SunshoreBeachMap : TileMapBase
    {
        public const string Beach1Id = "sunshoreBeach1", Beach2Id = "sunshoreBeach2";
        /// <summary>The portal lane: rows 73-77 on Beach 1's right edge (x 89) and Beach 2's left edge (x 0), open sand on both sides of the cut.</summary>
        public const int PortalRow0 = 73, PortalRows = 5;

        /// <summary>True for both Sunshore Beach maps (everything the beach pass keys on the map id).</summary>
        public static bool Is(string mapId) { return mapId == Beach1Id || mapId == Beach2Id; }
        public static bool Is(IGameMap map) { return map != null && Is(map.Id); }

        /// <summary>"sunshore-beach1" / "sunshore-beach2": names the ground chunks, the occluder / cover / scatter data of the half.</summary>
        protected abstract string Key { get; }
        protected abstract int StartX { get; }
        protected abstract int StartY { get; }

        protected SunshoreBeachMap(string[] rows) : base(rows, "Rw") { }

        /// <summary>Called by the subclass constructor once its props exist (palm trunks, deck chairs, umbrella poles block a small ellipse at the foot).</summary>
        protected void BlockBeachProps() { BlockPropFootprints(Props); }

        public override string GroundTexture { get { return "Sprites/village/tiles/" + Key + "-ground"; } }
        public override int GroundChunkRows { get { return 8; } }   // 96 rows = 8 chunks of 12 rows (960 px), <= 2048 for Android
        /// <summary>The river bridge's front rail / the ruins pillars / the pier stall drawn over a hero (rule 11-12, Tools/build-sunshore-beach-occluders.py).</summary>
        public override string OccluderData { get { return "Data/maps/" + Key + "-occluders"; } }
        /// <summary>Ground cover / grass edge / sand grain / palm foot layers (SunshoreGroundCover) and the shells / starfish / pebbles (Sand Scatter V2.1).</summary>
        public string CoverData { get { return "Data/maps/" + Key + "-ground-cover"; } }
        public string ScatterData { get { return "Data/maps/" + Key + "-sand-scatter"; } }
        public override string Music { get { return "frost-hollow"; } } // TEMP: no beach track yet
        public override bool Hostile { get { return true; } }
        public override Vector2 PlayerStart { get { return FrostHollowMap.TileFeet(StartX, StartY, 2f); } }

        /// <summary>Portal tiles of one edge column leading to `target` (arrival tile tx, ty).</summary>
        protected static MapPortal[] Lane(int x, string target, int tx, int ty)
        {
            var p = new MapPortal[PortalRows];
            for (int i = 0; i < PortalRows; i++) p[i] = new MapPortal(x, PortalRow0 + i, target, tx, ty);
            return p;
        }

        protected static MapProp[] Concat(MapProp[] a, MapProp[] b) { var r = new MapProp[a.Length + b.Length]; a.CopyTo(r, 0); b.CopyTo(r, a.Length); return r; }
    }
}
