using UnityEngine;

namespace ZenoniaProto
{
    public sealed class ChristmasHarbor3Map : TileMapBase
    {
        public const string MapId = "christmasHarbor3";
        public const int Columns=48, Rows=27;
        // Author landmarks in the full plate's pixel coordinates, origin at top left.
        public static Vector2 Point(float x,float y) => new Vector2(x*768/1671,432-y*432/941);
        public static float OverviewHalf(float aspect) => System.Math.Max(216f,384f/System.Math.Max(.1f,aspect));
        public static bool OnIce(float x,float y)
        {
            var c=Point(1408,200);
            float u=(x-c.x)/90, v=(y-c.y)/48;
            return u*u+v*v<1;
        }
        public static bool OnSnow(float x,float y) => y>Point(0,665).y && !OnIce(x,y);
        static readonly MapPortal[] exits={
            new MapPortal(0,11,FrostHollowLayout.ChristmasId,4,21)
        };
        static readonly MapNpc[] shops={new MapNpc("harborNoelle",14,13),new MapNpc("harborFinn",31,11)};
        // One row per north-to-south strip. Two entrances connect the pier loop.
        static readonly string[] street={
            "################################################",
            "################################################",
            "################################################",
            "#######################....#####################",
            "######################.....##########....#######",
            "######...#############....##########.....#######",
            "######.###############....###########.........##",
            "####...##############.....###########........###",
            "##...#################.....###########....######",
            "#..###############.........###########...#######",
            "...############..............########......#####",
            "....##########..............................####",
            "#..###########..............................####",
            "#..###########.......######........#####........",
            "##....#####..........######........#####........",
            "###..###....####.....######........#####......##",
            "####..##....####............................####",
            "#####...................................########",
            "##########....................#.....############",
            "##############...##############...##############",
            "##############...#############...###############",
            "##############..................################",
            "#####################.........##################",
            "#########################....###################",
            "################################################",
            "################################################",
            "################################################",
        };
        public ChristmasHarbor3Map() : base(street,"#")
        {
            foreach(var n in shops) BlockTiles(n.Tx,n.Ty,1,1);
        }
        public override string Id => MapId;
        public override string Name => "Christmas Harbor III";
        public override string GroundTexture => "Sprites/harbor3-clean";
        public override string Music => "oakhaven-village";
        public override bool Hostile => false;
        public override Vector2 PlayerStart => FrostHollowMap.TileFeet(23,17,2);
        public override MapPortal[] Portals => exits;
        public override MapNpc[] Npcs => shops;
    }
}
