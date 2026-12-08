namespace ZenoniaProto
{
    public abstract partial class TileMapBase
    {
        // Hand collision edits (CollisionEdits): applied lazily on the first collision query, i.e. after the derived constructor has finished its post-processing
        // (RoundIsolatedSolids, villager BlockTiles), so a hand-painted tile is never rounded into an ellipse. The terrain as the constructor left it is kept,
        // so live edits / undo (in-game CollisionEditor) can re-apply the whole diff from it.

        bool[] beforeEdits; // terrain after the constructor, before hand edits; null until the first query

        void EnsureCollisionEdits()
        {
            if (beforeEdits != null) return;
            beforeEdits = (bool[])solid.Clone();
            ApplyCollisionEdits();
        }

        void ApplyCollisionEdits()
        {
            halves = null;
            foreach (System.Collections.Generic.KeyValuePair<int, int> e in CollisionEdits.For(Id))
            {
                int ty = e.Key / 65536, tx = e.Key % 65536;
                if (tx >= w || ty >= h) continue; // an edit outside the map (rows changed size) is ignored
                solid[ty * w + tx] = e.Value == CollisionEdits.Solid; // a half tile is open terrain plus its triangle (TileMapBase.HalfTiles.cs)
                if (!CollisionEdits.IsHalf(e.Value)) continue;
                if (halves == null) halves = new byte[w * h];
                halves[ty * w + tx] = (byte)e.Value;
            }
            nav = null; cornerCuts = null;
        }

        /// <summary>Re-applies this map's CollisionEdits on top of the constructor's terrain (after the editor changed them): navigation and rounded corners rebuild.</summary>
        public void ReapplyCollisionEdits()
        {
            EnsureCollisionEdits();
            System.Array.Copy(beforeEdits, solid, solid.Length);
            ApplyCollisionEdits();
        }

        /// <summary>Terrain tile as the map's own data makes it (rows + post-processing + villagers), ignoring hand edits. Outside the map = solid.</summary>
        public bool IsTerrainSolidBeforeEdits(int tx, int ty)
        {
            if (tx < 0 || ty < 0 || tx >= w || ty >= h) return true;
            EnsureCollisionEdits();
            return beforeEdits[ty * w + tx];
        }
    }
}
