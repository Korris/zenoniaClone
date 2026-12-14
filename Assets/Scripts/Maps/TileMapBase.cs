using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Shared collision of the tile maps (36x24 by default; a map's size is its rows) (web tilemap.js): a solid-tile grid built from the row strings (top-down like
    /// the web, row 0 = top) for the terrain (cliffs, water, walls) and villagers, plus sub-tile prop shapes (MapCollisionShapes: an ellipse on the trunk / base of
    /// round props, a box for walls and buildings; 30/11/2026, before that every prop blocked whole tiles). RectBlocked tests both; Move (TileMapBase.Move.cs) is the
    /// 1-unit swept move and slides round prop shapes and the rounded convex corners of the terrain (TileMapBase.RoundedCorners.cs, 01/12/2026). IsSolidTile is the NAVIGATION grid (TileNav BFS, flood fills, spawn / portal checks): a tile is solid when
    /// its terrain is, or when the hero's feet box (10 x 8) centred on the tile would touch a prop shape. Derived maps only supply data.
    /// The zone server runs this same code on the same data, so client prediction and the server agree.
    /// </summary>
    public abstract partial class TileMapBase : IGameMap
    {
        public const float Tile = 16f;
        const float NavBoxW = 10f, NavBoxH = 8f; // the hero feet box (HeroController BoxW / BoxH)
        static readonly MapProp[] NoProps = new MapProp[0];
        static readonly MapNpc[] NoNpcs = new MapNpc[0];

        readonly string[] rows;
        readonly string solidChars;
        readonly bool[] solid;   // terrain + villagers
        bool[] nav;              // solid, or blocked for the hero by a prop shape; built on first IsSolidTile after the shapes are in
        readonly int w, h;
        readonly MapCollisionShapes shapes;

        protected TileMapBase(string[] rows, string solidChars)
        {
            this.rows = rows;
            this.solidChars = solidChars;
            h = rows.Length;
            w = rows[0].Length;
            for (int ty = 0; ty < h; ty++)
                if (rows[ty].Length != w) Debug.LogError("[ZenoniaProto] map row " + ty + " is " + rows[ty].Length + " wide, expected " + w);
            solid = new bool[w * h];
            for (int ty = 0; ty < h; ty++)
                for (int tx = 0; tx < w && tx < rows[ty].Length; tx++) solid[ty * w + tx] = solidChars.IndexOf(rows[ty][tx]) >= 0;
            shapes = new MapCollisionShapes(w, h, Tile);
        }

        /// <summary>Map size in tiles (taken from the row strings).</summary>
        public int Width { get { return w; } }
        public int Height { get { return h; } }
        /// <summary>The backdrop is cols x rows images named GroundTexture-r{row}c{col} (row 0 = top); 1x1 = a single GroundTexture image.</summary>
        public virtual int GroundChunkCols { get { return 1; } }
        public virtual int GroundChunkRows { get { return 1; } }
        /// <summary>Painted one-picture maps: Resources path (no extension) of the occluder list cut by Tools/painted_map_occluders.py (the height of
        /// lamps / trees / buildings drawn again over the hero, y-sorted at their base; PaintedMapOccluders). Null = none. Render only.</summary>
        public virtual string OccluderData { get { return null; } }
        /// <summary>Resources path of a JSON list of higher-resolution ground repaints laid over the chunks (GroundPatches.cs); null = none.</summary>
        public virtual string GroundPatchData { get { return null; } }

        public abstract string Id { get; }
        public abstract string Name { get; }
        public abstract string GroundTexture { get; }
        public abstract string Music { get; }
        public abstract bool Hostile { get; }
        public abstract Vector2 PlayerStart { get; }
        public abstract MapPortal[] Portals { get; }
        public virtual MapPortal[] PortalsFor(bool gateOpen) { return Portals; }
        public virtual MapProp[] Props { get { return NoProps; } }
        public virtual MapNpc[] Npcs { get { return NoNpcs; } }

        /// <summary>The prop collision shapes (debug overlay, tests).</summary>
        public MapCollisionShapes Shapes { get { return shapes; } }

        /// <summary>Tile char at (tx, ty); anything outside the map reads as 'C' (solid cliff).</summary>
        public char CharAt(int tx, int ty)
        {
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return 'C';
            return rows[ty][tx];
        }

        /// <summary>Blocks a w x h tile rectangle (top-left tile tx, ty) for NPCs (and anything else that must block whole tiles), clipped to the map.</summary>
        protected void BlockTiles(int tx, int ty, int bw, int bh)
        {
            for (int y = ty; y < ty + bh; y++)
                for (int x = tx; x < tx + bw; x++)
                    if (x >= 0 && y >= 0 && x < w && y < h) solid[y * w + x] = true;
            nav = null; cornerCuts = null;
        }

        /// <summary>
        /// Adds the collision shape of every prop (PropShapeDef: ellipse / box inside its PropDef footprint, anchored on the footprint's bottom-left tile);
        /// walk-through props (FootH 0) block nothing. An unknown prop type is an error.
        /// </summary>
        protected void BlockPropFootprints(MapProp[] props)
        {
            foreach (MapProp p in props)
            {
                PropDef d;
                if (VillagePropDefs.TryGet(p.Type, out d)) AddPropShape(p, d);
                else Debug.LogError("[ZenoniaProto] unknown village prop " + p.Type);
            }
        }

        /// <summary>Adds one prop's shape in world units: anchor = centre of its footprint, bottom of its footprint row (where MapScenery stands its sprite).</summary>
        protected void AddPropShape(MapProp p, PropDef d)
        {
            PropShapeDef s;
            if (!PropShapeDef.TryGet(p.Type, d, out s)) return;
            float ax = (p.Tx + d.FootW * 0.5f) * Tile, ay = (h - 1 - p.Ty) * Tile;
            shapes.Add(new MapShape { IsEllipse = s.IsEllipse, Cx = ax + s.Cx * Tile, Cy = ay + s.Cy * Tile, Rx = s.Rx * Tile, Ry = s.Ry * Tile, Type = p.Type });
            nav = null;
        }

        void BuildNav()
        {
            EnsureCollisionEdits(); // hand edits (TileMapBase.CollisionEdits.cs) go in on the first query, after the constructor's post-processing
            var n = new bool[w * h];
            for (int ty = 0; ty < h; ty++)
                for (int tx = 0; tx < w; tx++)
                {
                    if (solid[ty * w + tx]) { n[ty * w + tx] = true; continue; }
                    float cx = (tx + 0.5f) * Tile, cy = (h - 1 - ty + 0.5f) * Tile;
                    n[ty * w + tx] = shapes.RectHits(cx - NavBoxW * 0.5f, cy - NavBoxH * 0.5f, NavBoxW, NavBoxH);
                }
            nav = n;
        }

        /// <summary>Navigation tile: terrain, a villager, or a prop shape the hero's feet box centred on the tile would touch. Outside the map = solid.</summary>
        public bool IsSolidTile(int tx, int ty)
        {
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return true;
            if (nav == null) BuildNav();
            return nav[ty * w + tx];
        }

        /// <summary>The tile is solid in the row strings (before RoundIsolatedSolids / villagers): tests compare old and new collision with it.</summary>
        public bool IsRowSolid(int tx, int ty) { return solidChars.IndexOf(CharAt(tx, ty)) >= 0; }

        /// <summary>Terrain / villager tile only (rows + BlockTiles), without the prop shapes.</summary>
        public bool IsTerrainSolid(int tx, int ty)
        {
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return true;
            EnsureCollisionEdits();
            return solid[ty * w + tx];
        }

        /// <summary>True when a y-up rect (bottom-left x,y; size w,h) touches a solid terrain tile, a prop shape, or leaves the map.</summary>
        public bool RectBlocked(float x, float y, float rw, float rh)
        {
            return TerrainBlocked(x, y, rw, rh) || shapes.RectHits(x, y, rw, rh);
        }
    }
}
