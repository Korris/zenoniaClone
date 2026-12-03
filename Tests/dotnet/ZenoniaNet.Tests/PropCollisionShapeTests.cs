using System;
using System.Collections.Generic;
using UnityEngine;
using Xunit;
using ZenoniaProto;

/// <summary>
/// Sub-tile prop collision (30/11/2026): ellipse / box shapes instead of whole blocked tiles, the slide round them in TileMapBase.Move, the navigation grid,
/// and that every map still blocks no more than its old tile footprints did (roads, stairs, bridges stay free). Client prediction and the zone server run this
/// same code, so a fixed input sequence must land on the same bits on two separate map instances.
/// </summary>
[Collection("MapRegistry")]
public class PropCollisionShapeTests
{
    const float BoxW = 10f, BoxH = 8f; // hero feet box (HeroController)

    /// <summary>An open 12 x 10 snow field with the given props (rows: top-down, row 0 = top).</summary>
    sealed class FieldMap : TileMapBase
    {
        readonly MapProp[] props;
        public FieldMap(params MapProp[] props) : base(Field(), "C") { this.props = props; BlockPropFootprints(props); }
        static string[] Field()
        {
            var r = new string[10];
            for (int i = 0; i < 10; i++) r[i] = i == 0 || i == 9 ? "CCCCCCCCCCCC" : "CssssssssssC";
            return r;
        }
        public override string Id { get { return "testField"; } }
        public override string Name { get { return "Test"; } }
        public override string GroundTexture { get { return ""; } }
        public override string Music { get { return ""; } }
        public override bool Hostile { get { return false; } }
        public override Vector2 PlayerStart { get { return new Vector2(24f, 24f); } }
        public override MapPortal[] Portals { get { return new MapPortal[0]; } }
        public override MapProp[] Props { get { return props; } }
    }

    // barrel at tile (5, 5): footprint x 80..96, y-up rows: map height 10 -> row 5 spans y 64..80
    static FieldMap Barrel() { return new FieldMap(new MapProp("barrel", 5, 5)); }

    [Fact]
    public void EllipseOverlapIgnoresTheSquareCorners()
    {
        var e = new MapShape { IsEllipse = true, Cx = 0f, Cy = 0f, Rx = 8f, Ry = 4f };
        Assert.True(MapCollisionShapes.Overlaps(e, -1f, -1f, 2f, 2f), "centre");
        Assert.True(MapCollisionShapes.Overlaps(e, 7f, -1f, 2f, 2f), "east tip");
        Assert.False(MapCollisionShapes.Overlaps(e, 6f, 3f, 2f, 2f), "north-east corner of the bounding box is outside the ellipse");
        Assert.False(MapCollisionShapes.Overlaps(e, 8f, -1f, 2f, 2f), "touching the tip does not count");
        var b = new MapShape { IsEllipse = false, Cx = 0f, Cy = 0f, Rx = 8f, Ry = 4f };
        Assert.True(MapCollisionShapes.Overlaps(b, 6f, 3f, 2f, 2f), "a box keeps its corners");
    }

    [Fact]
    public void TheHeroStandsInsideTheOldBarrelTileNextToItsCurve()
    {
        FieldMap m = Barrel();
        // the old collision blocked the whole tile 80..96 x 64..80; the barrel is round, so the tile's top corners are free
        Assert.True(m.RectBlocked(88f - BoxW / 2f, 66f, BoxW, BoxH), "standing on the barrel");
        Assert.False(m.RectBlocked(78f - BoxW / 2f + 2f, 76f, BoxW, BoxH), "north-west corner of the old tile, behind the barrel's curve");
        Assert.False(m.IsTerrainSolid(5, 5), "props no longer block whole terrain tiles");
        Assert.True(m.IsSolidTile(5, 5), "but the barrel tile still blocks navigation (the hero box at its centre touches it)");
    }

    [Fact]
    public void WalkingIntoARoundPropSlidesAroundIt()
    {
        FieldMap m = Barrel();
        // walk east toward the barrel, feet a little above its centre line: the hero should round its north side and get past it
        var p = new Vector2(60f, 70f);
        for (int f = 0; f < 120 && p.x < 110f; f++)
        {
            bool bx, by;
            p = m.Move(p, 1.5f, 0f, BoxW, BoxH, out bx, out by);
            Assert.False(m.RectBlocked(p.x - BoxW / 2f, p.y, BoxW, BoxH), "never ends a step inside the barrel");
        }
        Assert.True(p.x > 100f, "rounded the barrel instead of sticking on it (x " + p.x + ")");
    }

    [Fact]
    public void SlidesEvenWhenThePropCentreIsWithinTheFeetBoxHeight()
    {
        // the in-game case (rune stone, 30/11): feet 1.5 units below the prop's centre line, so the box's flat side meets the round side almost head-on
        FieldMap m = Barrel();
        MapShape s = m.Shapes[0];
        var p = new Vector2(60f, s.Cy - BoxH / 2f - 1.5f);
        for (int f = 0; f < 160 && p.x < 110f; f++) { bool bx, by; p = m.Move(p, 1.5f, 0f, BoxW, BoxH, out bx, out by); }
        Assert.True(p.x > 100f, "slid off the barrel's south side (x " + p.x + ", y " + p.y + ")");
    }

    [Fact]
    public void PushingStraightIntoTheCentreStops()
    {
        var m = new FieldMap(new MapProp("barrel", 5, 5));
        MapShape s = m.Shapes[0];
        var p = new Vector2(60f, s.Cy - BoxH / 2f); // box centred on the barrel's centre line
        bool bx = false, by;
        for (int f = 0; f < 60; f++) p = m.Move(p, 1.5f, 0f, BoxW, BoxH, out bx, out by);
        Assert.True(bx, "head-on push is blocked");
        Assert.True(Math.Abs(p.y - (s.Cy - BoxH / 2f)) < 0.01f, "no sideways drift when pushing dead centre");
    }

    [Fact]
    public void BoxCornersSlideToo()
    {
        var m = new FieldMap(new MapProp("crate", 5, 5)); // crate: box shape
        var p = new Vector2(60f, 78f);                    // feet near the top edge of the crate box: clips its north-west corner
        for (int f = 0; f < 80 && p.x < 110f; f++) { bool bx, by; p = m.Move(p, 1.5f, 0f, BoxW, BoxH, out bx, out by); }
        Assert.True(p.x > 100f, "slid over the crate's corner (x " + p.x + ")");
    }

    [Fact]
    public void ClientAndServerInstancesLandOnTheSameBits()
    {
        var input = new List<Vector2>();
        var rnd = new Random(7);
        for (int i = 0; i < 600; i++) input.Add(new Vector2((float)(rnd.NextDouble() * 4 - 2), (float)(rnd.NextDouble() * 4 - 2)));
        Vector2 a = Run(new FieldMap(new MapProp("barrel", 5, 5), new MapProp("well", 3, 3), new MapProp("crate", 8, 6)), input);
        Vector2 b = Run(new FieldMap(new MapProp("barrel", 5, 5), new MapProp("well", 3, 3), new MapProp("crate", 8, 6)), input);
        Assert.Equal(BitConverter.SingleToInt32Bits(a.x), BitConverter.SingleToInt32Bits(b.x));
        Assert.Equal(BitConverter.SingleToInt32Bits(a.y), BitConverter.SingleToInt32Bits(b.y));
    }

    static Vector2 Run(TileMapBase m, List<Vector2> input)
    {
        var p = new Vector2(30f, 30f);
        foreach (Vector2 d in input) { bool bx, by; p = m.Move(p, d.x, d.y, BoxW, BoxH, out bx, out by); }
        return p;
    }

    [Fact]
    public void EveryShapeLiesInsideItsOldFootprint()
    {
        foreach (var kv in PropCollisionShapesGenerated.Defs) InsideFootprint(kv.Key, kv.Value);
        foreach (var kv in PropCollisionShapeOverrides.Defs) InsideFootprint(kv.Key, kv.Value);
    }

    static void InsideFootprint(string type, PropShapeDef s)
    {
        PropDef d;
        Assert.True(VillagePropDefs.TryGet(type, out d), "shape for an unknown prop " + type);
        const float e = 1e-3f;
        Assert.True(s.Rx > 0f && s.Ry > 0f, type + " has an empty shape");
        Assert.True(s.Cx - s.Rx >= -d.FootW * 0.5f - e && s.Cx + s.Rx <= d.FootW * 0.5f + e, type + " pokes out of its footprint sideways");
        Assert.True(s.Cy - s.Ry >= -e && s.Cy + s.Ry <= d.FootH + e, type + " pokes out of its footprint rows");
    }

    [Fact]
    public void NoMapBlocksMoreThanItsOldTileFootprints()
    {
        foreach (IGameMap g in MapRegistry.All)
        {
            var m = g as TileMapBase;
            if (m == null) continue;
            var old = new bool[m.Width * m.Height];
            foreach (MapProp p in m.Props)
            {
                PropDef d;
                if (!VillagePropDefs.TryGet(p.Type, out d)) continue;
                for (int y = p.Ty - d.FootH + 1; y <= p.Ty; y++)
                    for (int x = p.Tx; x < p.Tx + d.FootW; x++)
                        if (x >= 0 && y >= 0 && x < m.Width && y < m.Height) old[y * m.Width + x] = true;
            }
            int freed = 0;
            for (int y = 0; y < m.Height; y++)
                for (int x = 0; x < m.Width; x++)
                {
                    bool wasSolid = m.IsTerrainSolid(x, y) || m.IsRowSolid(x, y) || old[y * m.Width + x];
                    if (m.IsSolidTile(x, y)) Assert.True(wasSolid, m.Id + ": tile " + x + "," + y + " is newly blocked by a prop shape");
                    else if (wasSolid) freed++;
                }
        }
    }
}
