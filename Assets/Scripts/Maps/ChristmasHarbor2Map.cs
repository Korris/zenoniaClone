using UnityEngine;

namespace ZenoniaProto
{
    // Coordinates use the 1536-wide painting, measured from its upper left.
    public sealed class ChristmasHarbor2Map : TileMapBase
    {
        public const string MapId = "christmasHarbor2";
        public const int Columns=48, Rows=32, Bottom=Rows*16;
        public static Vector2 Point(float x,float y) => new Vector2(x*.5f,Bottom-y*.5f);
        public static float OverviewHalf(float aspect)
        {
            return System.Math.Min(Rows*8f, Columns*8f/System.Math.Max(.1f,aspect));
        }
        public static bool OnIce(float x,float y)
        {
            float u=(2*x-1324)/163f, v=(2*(Bottom-y)-395)/137f;
            return u*u+v*v < 1;
        }
        public static bool OnSnow(float x,float y)
        {
            float py=2*(Bottom-y);
            return (py<638 || x<220 || x>506) && !OnIce(x,y);
        }
        static readonly MapPortal[] exits={
            new MapPortal(9,12,FrostHollowLayout.ChristmasId,4,21)
        };
        static readonly MapNpc[] shops={
            new MapNpc("harborNoelle",20,9), new MapNpc("harborFinn",31,9)
        };

        // Inclusive tile spans, measured at the feet. Keep the central stair
        // and both approaches to the rink connected to the main plaza.
        static string[] Coast()
        {
            int[] left ={48,48,48,48,48,48,41,38,15,15,12,12,9,9,7,10,14,17,23,23,17,16,23,22,48,48,48,48,48,48,48,48};
            int[] right={-1,-1,-1,-1,-1,-1,43,41,39,38,37,37,37,37,37,37,34,30,24,24,30,30,24,26,-1,-1,-1,-1,-1,-1,-1,-1};
            // Separate shore lots on either side of the water, above and beside the dock.
            int[] westStart={10,10,9,5,3,2,2,3,5};
            int[] westEnd  ={14,12,11,11,12,12,12,11,10};
            var grid=new string[Rows];
            for(int row=0;row<Rows;row++)
            {
                var cells=new char[Columns];
                for(int col=0;col<Columns;col++)
                {
                    bool open=col>=left[row] && col<=right[row];
                    if(row>=16 && row<=24)
                    {
                        int i=row-16;
                        int shore=System.Math.Min(col,Columns-1-col);
                        open |= shore>=westStart[i] && shore<=westEnd[i];
                    }
                    if(row==8 && col>=30 && col<=37) open=false;
                    cells[col]=open || OnIce(col*16+8,Bottom-row*16-8)?'.':'#';
                }
                grid[row]=new string(cells);
            }
            return grid;
        }
        public ChristmasHarbor2Map() : base(Coast(),"#")
        {
            BlockTiles(21,14,6,2); // tree base and presents
            BlockTiles(15,8,2,1); // guild steps
            BlockTiles(18,8,12,1);  // post office steps
            BlockTiles(2,20,9,3); // letter depot
            BlockTiles(37,20,9,3); // gift warehouse
            BlockTiles(34,10,2,1); // short fences either side of the ice path
            BlockTiles(34,14,2,1);
            BlockTiles(19,16,1,1);
            BlockTiles(33,9,1,1);
            foreach(var n in shops) BlockTiles(n.Tx,n.Ty,1,1);
        }
        public override string Id => MapId;
        public override string Name => "Christmas Harbor II";
        public override string GroundTexture => "Sprites/harbor2-coast";
        public override string Music => "oakhaven-village";
        public override bool Hostile => false;
        public override Vector2 PlayerStart => FrostHollowMap.TileFeet(19,12,2);
        public override MapPortal[] Portals => exits;
        public override MapNpc[] Npcs => shops;
    }
}
