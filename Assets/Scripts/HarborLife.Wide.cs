using UnityEngine;

namespace ZenoniaProto
{
    public sealed partial class HarborLife
    {
        static readonly Sprite[] landmarks=new Sprite[6], skaters=new Sprite[3];
        static Sprite streetLamp, letterHouse, giftHouse;

        internal static Texture2D Chart() =>
            Resources.Load<Texture2D>("Sprites/harbor2-coast");

        static void LoadWide()
        {
            if(streetLamp && landmarks[0] && letterHouse && giftHouse) return;
            var depots=Resources.Load<Texture2D>("Sprites/harbor2-depots");
            letterHouse=Cut(depots,48,0,990,713);
            giftHouse=Cut(depots,32,726,1018,722);
            var a=Resources.Load<Texture2D>("Sprites/harbor2-landmarks");
            var shops=Resources.Load<Texture2D>("Sprites/harbor2-shops");
            var post=Resources.Load<Texture2D>("Sprites/harbor2-post");
            landmarks[0]=Cut(shops,33,0,1035,727);
            landmarks[1]=Cut(post,0,68,1536,865);
            landmarks[2]=Cut(shops,25,729,1040,719);
            landmarks[3]=Cut(a,33,637,354,580);
            landmarks[4]=Cut(a,421,646,411,562);
            landmarks[5]=Cut(a,840,777,410,320);
            var b=Resources.Load<Texture2D>("Sprites/harbor2-skating");
            skaters[0]=Cut(b,140,100,385,410);
            skaters[1]=Cut(b,723,145,390,365);
            skaters[2]=Cut(b,147,730,370,430);
            streetLamp=Cut(b,844,665,184,550);
        }

        void WideProp(string label,Sprite sprite,int x,int y,float height,float width=0)
        {
            var p=Local(x,y);
            float scaleX=width>0 ? width/sprite.bounds.size.x : height;
            var r=Make(label,sprite,scaleX*.5f,height*.5f);
            r.transform.position=p;
            r.sortingOrder=GameConfig.OrderBase(p.y);
            float slope=sprite==letterHouse || sprite==landmarks[0] ? 1f :
                        sprite==giftHouse || sprite==landmarks[2] ? -1f : 0f;
            var shadow=Shadow(r.bounds.size.x*.91f);
            shadow.transform.position=p+Vector2.up*height*(slope==0 ? .04f : .087f);
            shadow.transform.localRotation=Quaternion.Euler(0,0,10f*slope);
        }

        void BuildWide()
        {
            LoadWide();
            LoadSquare();
            for(int i=0;i<2;i++)
            {
                guests[i]=Figure(gestures[0],i==0?548:666,691,26,"Pier fisherman");
                if(i==1) guests[i].color=new Color(.86f,.92f,1f);
                BuildFishingGear(i);
            }
            WideProp("Letter depot",letterHouse,195,745,218,304);
            WideProp("Gift warehouse",giftHouse,1341,745,218,304);
            foreach(var x in new[]{400,1136})
                WideProp("Shore lantern",streetLamp,x,672,70);
            foreach(var x in new[]{125,1411})
                WideProp("Courtyard lantern",streetLamp,x,772,68);
            WideProp("Snowman",frost,348,383,70);
            WideProp("Snowman",frost,1082,315,64);
            WideProp("Snowman",frost,631,544,66);
            WideProp("Guild",landmarks[0],392,285,231,330);
            WideProp("Santa Post Office",landmarks[1],768,270,230,395);
            WideProp("Potion shop",landmarks[2],1142,267,228,330);
            WideProp("Lighthouse",landmarks[3],212,407,304);
            WideProp("Christmas tree",landmarks[4],772,505,247);
            foreach(var x in new[]{550,993})
            {
                WideProp("Plaza lantern",streetLamp,x,362,78);
                WideProp("Plaza lantern",streetLamp,x==550?550:901,503,72);
            }
            foreach(var x in new[]{692,838}) WideProp("Pier lantern",streetLamp,x,595,68);
            WideProp("Rink lantern",streetLamp,1135,329,67);
            WideProp("Rink lantern",streetLamp,1115,464,67);
            paths=new[]{
                new[]{Local(293,740),Local(362,754),Local(362,658),Local(341,609),Local(393,545),
                      Local(451,525),Local(542,525),Local(599,477),Local(622,352),Local(728,308),Local(768,295)},
                new[]{Local(1240,740),Local(1174,754),Local(1174,658),Local(1195,609),Local(1143,545),
                      Local(1085,525),Local(1000,525),Local(916,517),Local(821,517)},
                new[]{Local(945,427),Local(1024,398),Local(1090,386),Local(1153,391)},
                new[]{Local(339,442),Local(395,465),Local(496,475),Local(584,485)}
            };
        }

        static void WideActors(Sprite[] art,float[] heights)
        {
            art[0]=landmarks[5];
            heights[0]=96/Unit;
            for(int i=1;i<=3;i++)
            {
                art[i]=skaters[i-1];
                heights[i]=18/Unit;
            }
        }

        void AnimateWide(float t)
        {
            AnimateGuests(t,2);
            Place(0,941+3*Mathf.Sin(t),941+4*Mathf.Sin(1.8f*t));
            actors[0].transform.localRotation=Quaternion.Euler(0,0,1.4f*Mathf.Sin(t));
            for(int i=1;i<=3;i++)
            {
                float a=t*(.49f+i*.06f)+i*2.094f;
                Place(i,1324+(73+i*17)*Mathf.Cos(a),395+(44+i*14)*Mathf.Sin(a),Mathf.Sin(a)>0);
                Trace(i,actors[i].transform.position);
            }
        }
    }
}
