using UnityEngine;

namespace ZenoniaProto
{
    public sealed class ChristmasHarborMap : TileMapBase
    {
        public const string MapId = "christmasHarbor";
        static readonly MapPortal[] Gates = {
            new MapPortal(0,12,FrostHollowLayout.ChristmasId,4,21)
        };
        static readonly MapNpc[] People = {
            new MapNpc("harborNoelle",12,9), new MapNpc("harborFinn",19,8)
        };
        // Inclusive dry spans from north to south, including the two timber walks.
        static string[] Shore()
        {
            int[] west = {26,25,24,24,22,4,3,2,3,4,6,5,0,0,5,6,7,7,6,5,36,36,36,36};
            int[] east = {26,26,27,28,31,33,34,34,33,31,33,35,33,30,29,26,22,13,9,6,-1,-1,-1,-1};
            var rows = new string[24];
            for (int y=0;y<24;y++)
            {
                var row = new string('#',36).ToCharArray();
                for (int x=west[y];x<=east[y];x++) row[x]='.';
                rows[y]=new string(row);
            }
            return rows;
        }
        public ChristmasHarborMap() : base(Shore(),"#")
        {
            BlockTiles(4,6,7,2);
            BlockTiles(14,5,5,2);
            BlockTiles(10,8,2,1);
            BlockTiles(18,7,2,1);
            BlockTiles(20,6,2,1);
            foreach (var n in People) BlockTiles(n.Tx,n.Ty,1,1);
        }
        public static bool OnIce(float x,float y)
        {
            float u = (x-457f)/106f, v = (y-272f)/40f;
            return u*u+v*v < 1f;
        }
        public static bool OnSnow(float x,float y)
        {
            if (OnIce(x,y)) return false;
            // Project onto the ground plate. Exclude the jetty, shoreline planks and the curved east walk.
            float px=x*8f/3f, py=1024f-y*8f/3f;
            if (py>=725 && px<450 || py>=715 && px>700) return false;
            if (px>925 && py>680-(px-925)*.25f) return false;
            if (px>1120 && py>510-(px-1260)*.48f) return false;
            return true;
        }
        public override string Id => MapId;
        public override string Name => "Christmas Harbor";
        public override string GroundTexture => "Sprites/harbor-ground";
        public override string Music => "oakhaven-village";
        public override bool Hostile => false;
        public override Vector2 PlayerStart => FrostHollowMap.TileFeet(17,12,2);
        public override MapPortal[] Portals => Gates;
        public override MapNpc[] Npcs => People;
    }
}
