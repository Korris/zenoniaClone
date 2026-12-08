using UnityEngine;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Hand collision edits (CollisionEdits, 07/12/2026): a per-map diff applied AFTER the constructor's post-processing (RoundIsolatedSolids), so a hand-painted tile is
/// never rounded; edits outside the map are ignored; a map without edits is unchanged; live edits re-apply; the line format merges (later wins) and regenerates deterministically.
/// Each test uses its own map id, so the shared static table never touches the real maps.
/// </summary>
public class CollisionEditsTests
{
    sealed class TestMap : TileMapBase
    {
        static readonly string[] Rows =
        {
            "TTTTTTT",
            "TpppppT",
            "TpTpppT", // (2,2): a lone painted object, RoundIsolatedSolids turns it into an ellipse + walkable tile
            "TpppppT",
            "TTTTTTT",
        };
        static readonly string[] OpenRows = { "TTTTTTTT", "TppppppT", "TppppppT", "TppppppT", "TppppppT", "TTTTTTTT" };
        readonly string id;
        public TestMap(string id) : base(Rows, "T") { this.id = id; RoundIsolatedSolids("T", 3, 3); }
        /// <summary>8 x 6, a 6 x 4 open floor, no post-processing (half-tile tests).</summary>
        public TestMap(string id, bool open) : base(OpenRows, "T") { this.id = id; }
        public override string Id { get { return id; } }
        public override string Name { get { return id; } }
        public override string GroundTexture { get { return ""; } }
        public override string Music { get { return ""; } }
        public override bool Hostile { get { return false; } }
        public override Vector2 PlayerStart { get { return new Vector2(24f, 24f); } }
        public override MapPortal[] Portals { get { return new MapPortal[0]; } }
    }

    [Fact]
    public void MapWithoutEditsIsUnchanged()
    {
        var m = new TestMap("ceNoEdits");
        Assert.False(m.IsTerrainSolid(2, 2)); // rounded by the constructor
        Assert.True(m.IsTerrainSolid(0, 0));
        Assert.False(m.IsTerrainSolid(3, 1));
        Assert.Equal(0, CollisionEdits.Count("ceNoEdits"));
    }

    [Fact]
    public void EditsApplyAfterPostProcessingAndIgnoreOutOfBounds()
    {
        CollisionEdits.ParseLine("ceApplied 2 2+ 4+ 50+");
        CollisionEdits.ParseLine("ceApplied 0 0-");
        CollisionEdits.ParseLine("ceApplied 70 1+");
        var m = new TestMap("ceApplied");
        Assert.True(m.IsTerrainSolid(2, 2));             // hand edit wins over RoundIsolatedSolids
        Assert.False(m.IsTerrainSolidBeforeEdits(2, 2)); // the constructor's own result is kept
        Assert.True(m.IsTerrainSolid(4, 2));
        Assert.True(m.IsSolidTile(4, 2));                // navigation follows
        Assert.False(m.IsTerrainSolid(0, 0));
        Assert.False(m.IsTerrainSolid(3, 1));            // untouched tile
        Assert.True(m.IsTerrainSolid(50, 2));            // outside the map stays solid, the edit is ignored
    }

    [Fact]
    public void LiveEditsReapplyAndUndo()
    {
        var m = new TestMap("ceLive");
        Assert.False(m.IsSolidTile(3, 1));
        CollisionEdits.Set("ceLive", 3, 1, true);
        m.ReapplyCollisionEdits();
        Assert.True(m.IsSolidTile(3, 1));
        Assert.False(m.RectBlocked(4f * 16f + 2f, 3f * 16f + 2f, 8f, 8f)); // open tile (4,1) still free
        Assert.True(m.RectBlocked(3f * 16f + 4f, 3f * 16f + 4f, 8f, 8f));  // inside the edited tile (row 1 = y-up row 3)
        CollisionEdits.Set("ceLive", 3, 1, null);
        m.ReapplyCollisionEdits();
        Assert.False(m.IsSolidTile(3, 1));
    }

    [Fact]
    public void LinesMergeLaterWinsAndRegenerateDeterministically()
    {
        CollisionEdits.ParseLine("ceMerge 3 5+ 1- 9+");
        CollisionEdits.ParseLine("ceMerge 3 5- bad 2+");
        CollisionEdits.ParseLine("ceMerge 1 4+");
        Assert.Equal(false, CollisionEdits.Get("ceMerge", 5, 3));
        Assert.Equal(new[] { "ceMerge 1 4+", "ceMerge 3 1- 2+ 5- 9+" }, CollisionEdits.Lines("ceMerge").ToArray());
        string src = CollisionEdits.GenerateBakedSource();
        Assert.Contains("            \"ceMerge 3 1- 2+ 5- 9+\",\n", src);
        Assert.Equal(src, CollisionEdits.GenerateBakedSource());
    }

    // Half tiles (TileMapBase.HalfTiles.cs). Open map: tile (3,2) spans x 48..64, y (6 - 1 - 2) * 16 = 48..64 (y up); its HalfSW triangle is u + v < 1.

    [Fact]
    public void HalfTileBlocksOnlyItsTriangleAndStaysWalkableForNavigation()
    {
        CollisionEdits.SetState("ceHalfBlock", 3, 2, CollisionEdits.HalfSW);
        var m = new TestMap("ceHalfBlock", true);
        Assert.Equal(CollisionEdits.HalfSW, m.HalfTileAt(3, 2));
        Assert.False(m.IsTerrainSolid(3, 2));
        Assert.False(m.IsSolidTile(3, 2));                    // navigation: walkable (the move keeps out of the triangle)
        Assert.True(m.RectBlocked(48f + 2f, 48f + 2f, 3f, 3f)); // inside the solid SW half
        Assert.False(m.RectBlocked(48f + 10f, 48f + 10f, 3f, 3f)); // the open NE half
        Assert.True(m.TerrainPointSolid(50f, 50f));
        Assert.False(m.TerrainPointSolid(62f, 62f));
        CollisionEdits.SetState("ceHalfBlock", 3, 2, CollisionEdits.HalfNE);
        m.ReapplyCollisionEdits();
        Assert.False(m.RectBlocked(48f + 2f, 48f + 2f, 3f, 3f));
        Assert.True(m.RectBlocked(48f + 10f, 48f + 10f, 3f, 3f));
    }

    [Fact]
    public void BoxSlidesAlongTheDiagonalInsteadOfSnagging()
    {
        CollisionEdits.SetState("ceHalfSlide", 3, 2, CollisionEdits.HalfSW);
        var m = new TestMap("ceHalfSlide", true);
        // a 4 x 4 box on the open side, walking west into the diagonal: it must slide north-west along it
        var feet = new Vector2(62f, 52f);
        bool bx, by;
        Vector2 end = m.Move(feet, -8f, 0f, 4f, 4f, out bx, out by);
        Assert.True(end.x < 58f, "moved west: " + end.x);
        Assert.True(end.y > 52.5f, "slid north along the diagonal: " + end.y);
        Assert.False(m.RectBlocked(end.x - 2f, end.y, 4f, 4f));
        // a run of two half tiles along one diagonal: the slide carries on across the tile seam without catching
        CollisionEdits.SetState("ceHalfSlide", 4, 3, CollisionEdits.HalfSW);
        m.ReapplyCollisionEdits();
        Vector2 run = m.Move(new Vector2(77f, 42f), -24f, 0f, 4f, 4f, out bx, out by);
        Assert.True(run.x < 62f && run.y > 54f, "slid across both tiles: " + run);
        Assert.False(m.RectBlocked(run.x - 2f, run.y, 4f, 4f));
        // into the straight west edge of the triangle from outside the tile: a wall, no slide
        Vector2 west = m.Move(new Vector2(44f, 49f), 8f, 0f, 4f, 4f, out bx, out by);
        Assert.True(bx);
        Assert.Equal(49f, west.y, 3);
    }

    [Fact]
    public void HalfTileNeverLetsANeighbourRoundTowardIt()
    {
        CollisionEdits.SetState("ceHalfCorner", 2, 2, CollisionEdits.Solid);  // a lone solid tile: every corner rounded...
        CollisionEdits.SetState("ceHalfCorner", 3, 2, CollisionEdits.HalfSW); // ...except the two toward the half tile on its east
        var m = new TestMap("ceHalfCorner", true);
        int cuts = m.CornerCuts(2, 2);
        Assert.Equal(0, cuts & 0b1010); // east corners (dx = 1: bits 1 and 3) stay square
        Assert.Equal(0b0101, cuts & 0b0101); // west corners still rounded
        Assert.Equal(0, m.CornerCuts(3, 2));
    }

    [Fact]
    public void HalfTilesPersistInTheLineFormat()
    {
        CollisionEdits.ParseLine("ceHalfLines 2 3sw 4ne 5+ 6xx 7se");
        CollisionEdits.ParseLine("ceHalfLines 2 7nw 8-");
        Assert.Equal(CollisionEdits.HalfSW, CollisionEdits.GetState("ceHalfLines", 3, 2));
        Assert.Null(CollisionEdits.Get("ceHalfLines", 3, 2));
        Assert.Equal(CollisionEdits.None, CollisionEdits.GetState("ceHalfLines", 6, 2));
        Assert.Equal(new[] { "ceHalfLines 2 3sw 4ne 5+ 7nw 8-" }, CollisionEdits.Lines("ceHalfLines").ToArray());
    }
}
