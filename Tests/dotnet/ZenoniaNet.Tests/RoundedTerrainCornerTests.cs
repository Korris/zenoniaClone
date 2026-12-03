using System;
using System.Collections.Generic;
using UnityEngine;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Rounded terrain corners (01/12/2026): the convex outer corners of solid terrain are quarter circles (radius half a tile), so the hero slides round the
/// corner of a cliff instead of snagging on a square tile corner. Only area is removed: straight edges, shared edges and diagonal touching points stay solid,
/// the navigation grid does not change, and two map instances (client prediction / zone server) land on the same bits.
/// </summary>
[Collection("MapRegistry")]
public class RoundedTerrainCornerTests
{
    const float BoxW = 10f, BoxH = 8f; // hero feet box (HeroController)

    sealed class RowsMap : TileMapBase
    {
        public RowsMap(params string[] rows) : base(rows, "C") { }
        public override string Id { get { return "testRows"; } }
        public override string Name { get { return "Test"; } }
        public override string GroundTexture { get { return ""; } }
        public override string Music { get { return ""; } }
        public override bool Hostile { get { return false; } }
        public override Vector2 PlayerStart { get { return new Vector2(24f, 24f); } }
        public override MapPortal[] Portals { get { return new MapPortal[0]; } }
    }

    // 12 x 10, border cliff, a 3 x 3 rock at tiles x 5..7, rows 4..6 (y-up: rows 4..6 of a 10-row map span y 48..96, x 80..128)
    static RowsMap Block()
    {
        return new RowsMap(
            "CCCCCCCCCCCC",
            "CssssssssssC",
            "CssssssssssC",
            "CssssssssssC",
            "CssssCCCsssC",
            "CssssCCCsssC",
            "CssssCCCsssC",
            "CssssssssssC",
            "CssssssssssC",
            "CCCCCCCCCCCC");
    }

    [Fact]
    public void OnlyTheConvexCornersAreRounded()
    {
        RowsMap m = Block();
        Assert.Equal(1 << 2, m.CornerCuts(5, 4));                 // north-west tile of the rock: its north-west corner (dy 1, dx 0)
        Assert.Equal(1 << 3, m.CornerCuts(7, 4));                 // north-east
        Assert.Equal(1 << 0, m.CornerCuts(5, 6));                 // south-west
        Assert.Equal(1 << 1, m.CornerCuts(7, 6));                 // south-east
        Assert.Equal(0, m.CornerCuts(6, 4));                      // middle of an edge: straight
        Assert.Equal(0, m.CornerCuts(6, 5));                      // inside
        Assert.Equal(0, m.CornerCuts(0, 0));                      // the map border faces outside (solid): never rounded
        Assert.Equal(0, m.CornerCuts(2, 2));                      // open tile
    }

    [Fact]
    public void TheCornerOfTheTileIsFreeButTheRockStillBlocks()
    {
        RowsMap m = Block();
        // north-west corner of the rock is the point (80, 96); a box just inside it used to touch the square tile
        Assert.False(m.RectBlocked(80f - BoxW + 2f, 96f - 2f, BoxW, BoxH), "box poking 2 units into the rounded corner");
        Assert.True(m.RectBlocked(80f - BoxW + 2f, 96f - 6f, BoxW, BoxH), "box 6 units down the west face touches the straight part");
        Assert.True(m.RectBlocked(100f, 70f, BoxW, BoxH), "rock centre");
        Assert.True(m.TerrainPointSolid(88f, 88f), "tile centre of the corner tile");
        Assert.False(m.TerrainPointSolid(81f, 95f), "the very corner");
        Assert.True(m.TerrainPointSolid(96f, 95.5f), "the north edge of the straight middle tile");
    }

    [Fact]
    public void WalkingNorthPastACornerSlidesRoundIt()
    {
        RowsMap m = Block();
        // feet 3 units east of the rock's east face would hit its south-east corner: box x 125..135 overlaps the rock (x < 128) by 3
        var p = new Vector2(130f, 30f);
        for (int f = 0; f < 120 && p.y < 110f; f++)
        {
            bool bx, by;
            p = m.Move(p, 0f, 1.5f, BoxW, BoxH, out bx, out by);
            Assert.False(m.RectBlocked(p.x - BoxW / 2f, p.y, BoxW, BoxH), "never ends a step inside the rock");
        }
        Assert.True(p.y > 100f, "rounded the corner and walked on (y " + p.y + ", x " + p.x + ")");
        Assert.True(p.x >= 128f + BoxW / 2f - 0.01f, "pushed off the corner, beside the east face");
    }

    [Fact]
    public void WalkingEastPastACornerSlidesRoundIt()
    {
        RowsMap m = Block();
        // feet 2 units below the rock's top (y 96): the box top at 102 clips the north-west corner
        var p = new Vector2(60f, 94f);
        for (int f = 0; f < 120 && p.x < 140f; f++) { bool bx, by; p = m.Move(p, 1.5f, 0f, BoxW, BoxH, out bx, out by); }
        Assert.True(p.x > 135f, "slid over the rounded corner (x " + p.x + ", y " + p.y + ")");
    }

    [Fact]
    public void PushingIntoAStraightFaceStopsWithoutDrift()
    {
        RowsMap m = Block();
        var p = new Vector2(104f, 30f); // under the middle of the rock's south face (y 48)
        bool bx, by = false;
        for (int f = 0; f < 40; f++) p = m.Move(p, 0f, 1.5f, BoxW, BoxH, out bx, out by);
        Assert.True(by, "stopped by the face");
        Assert.Equal(104f, p.x);
        Assert.True(p.y <= 48f - BoxH + 0.01f);
    }

    [Fact]
    public void DiagonalTouchingTilesAndSharedEdgesStayClosed()
    {
        // two rocks touching only at a corner point, and a 1-tile gap the hero box (10) fits through is not touched
        var m = new RowsMap(
            "CCCCCCCCCC",
            "CssssssssC",
            "CsssCssssC",
            "CssssCsssC",
            "CssssssssC",
            "CCCCCCCCCC");
        // (4,2) and (5,3) touch at the point x 80, y-up 48 (row 2 spans y 48..64 in a 6-row map)
        Assert.Equal(0, m.CornerCuts(4, 2) & (1 << 1)); // south-east corner of (4,2): its diagonal neighbour is solid -> straight
        Assert.Equal(0, m.CornerCuts(5, 3) & (1 << 2)); // north-west corner of (5,3)
        Assert.True(m.RectBlocked(80f - BoxW / 2f, 48f - BoxH / 2f, BoxW, BoxH), "a box over the touching point still overlaps both rocks");
        // a wall line: the shared edge stays solid
        var line = new RowsMap(
            "CCCCCCCC",
            "CssssssC",
            "CsCCCCsC",
            "CssssssC",
            "CCCCCCCC");
        Assert.Equal(0, line.CornerCuts(3, 2));
        Assert.Equal((1 << 0) | (1 << 2), line.CornerCuts(2, 2)); // the west end is a round cap
        Assert.True(line.TerrainPointSolid(47.5f, 40f), "the joint between (2,2) and (3,2)");
    }

    [Fact]
    public void NoMapGetsANewGapOrANewBlockedTile()
    {
        foreach (IGameMap g in MapRegistry.All)
        {
            var m = g as TileMapBase;
            if (m == null) continue;
            for (int ty = 0; ty < m.Height; ty++)
                for (int tx = 0; tx < m.Width; tx++)
                {
                    int cuts = m.CornerCuts(tx, ty);
                    if (cuts == 0) continue;
                    Assert.True(m.IsTerrainSolid(tx, ty), m.Id + ": open tile " + tx + "," + ty + " has corner cuts");
                    for (int q = 0; q < 4; q++)
                    {
                        if ((cuts & (1 << q)) == 0) continue;
                        int sx = (q & 1) == 1 ? 1 : -1, sy = (q >> 1) == 1 ? -1 : 1;
                        Assert.False(m.IsTerrainSolid(tx + sx, ty) || m.IsTerrainSolid(tx, ty + sy) || m.IsTerrainSolid(tx + sx, ty + sy),
                            m.Id + ": corner " + q + " of " + tx + "," + ty + " is rounded but not convex (would open a gap)");
                    }
                    // the tile centre always stays solid (a lone tile is a disc, not removed)
                    Assert.True(m.TerrainPointSolid((tx + 0.5f) * TileMapBase.Tile, (m.Height - 1 - ty + 0.5f) * TileMapBase.Tile), m.Id + " " + tx + "," + ty);
                }
            // open tiles are open wherever the hero box can stand in them, exactly like before: a box centred on any open terrain tile is never blocked by terrain
            for (int ty = 0; ty < m.Height; ty++)
                for (int tx = 0; tx < m.Width; tx++)
                    if (!m.IsTerrainSolid(tx, ty))
                    {
                        float cx = (tx + 0.5f) * TileMapBase.Tile, cy = (m.Height - 1 - ty + 0.5f) * TileMapBase.Tile;
                        Assert.False(m.TerrainBlocked(cx - BoxW / 2f, cy - BoxH / 2f, BoxW, BoxH), m.Id + ": open tile " + tx + "," + ty);
                    }
        }
    }

    [Fact]
    public void ClientAndServerInstancesLandOnTheSameBits()
    {
        var input = new List<Vector2>();
        var rnd = new Random(11);
        for (int i = 0; i < 800; i++) input.Add(new Vector2((float)(rnd.NextDouble() * 4 - 2), (float)(rnd.NextDouble() * 4 - 2)));
        Vector2 a = Run(Block(), input), b = Run(Block(), input);
        Assert.Equal(BitConverter.SingleToInt32Bits(a.x), BitConverter.SingleToInt32Bits(b.x));
        Assert.Equal(BitConverter.SingleToInt32Bits(a.y), BitConverter.SingleToInt32Bits(b.y));
    }

    static Vector2 Run(TileMapBase m, List<Vector2> input)
    {
        var p = new Vector2(40f, 40f);
        foreach (Vector2 d in input)
        {
            bool bx, by;
            p = m.Move(p, d.x, d.y, BoxW, BoxH, out bx, out by);
            Assert.False(m.RectBlocked(p.x - BoxW / 2f, p.y, BoxW, BoxH), "random walk ended inside terrain at " + p);
        }
        return p;
    }
}
