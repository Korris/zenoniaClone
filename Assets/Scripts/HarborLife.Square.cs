using UnityEngine;

namespace ZenoniaProto
{
    public sealed partial class HarborLife
    {
        static readonly Sprite[] gestures=new Sprite[16];
        static Sprite pine, frost, blaze, ball;
        readonly SpriteRenderer[] guests=new SpriteRenderer[7], rods=new SpriteRenderer[2],
            lines=new SpriteRenderer[2], floats=new SpriteRenderer[2];
        SpriteRenderer flame, rolling, glow, star;
        Material hearth;
        readonly SpriteRenderer[] embers=new SpriteRenderer[8];
        static void LoadSquare()
        {
            if(pine && gestures[0]) return;
            var a=Resources.Load<Texture2D>("Sprites/harbor3-props");
            pine=Cut(a,42,0,580,706);
            frost=Cut(a,661,42,490,620);
            blaze=Cut(a,100,723,490,440);
            ball=Cut(a,675,760,454,405);
            var b=Resources.Load<Texture2D>("Sprites/harbor3-people");
            int[] top={0,314,625,938}, height={310,307,309,316};
            for(int i=0;i<16;i++) gestures[i]=Cut(b,i%4*313,top[i/4],313,height[i/4]);
        }

        SpriteRenderer Figure(Sprite s,int x,int y,float h,string label)
        {
            var p=Local(x,y);
            var r=Make(label,s,h,h);
            r.transform.position=p;
            r.sortingOrder=GameConfig.OrderBase(p.y);
            Shadow(h*.69f).transform.position=p+Vector2.up*(s==pine?12f:1f);
            return r;
        }
        void BuildSquare()
        {
            LoadSquare();
            transform.Find("Ground").localScale=new Vector3(1,432f*1671/(768*941),1);
            paths=new[]{
                new[]{Local(552,381),Local(630,424),Local(645,565),Local(846,615),Local(1040,588)},
                new[]{Local(904,815),Local(947,795),Local(1040,771),Local(1141,674),Local(1172,583)},
                new[]{Local(1060,510),Local(1170,437),Local(1337,404),Local(1420,366)},
                new[]{Local(332,577),Local(350,618),Local(515,648),Local(676,604)}
            };
            Figure(pine,835,551,148,"Square tree");
            star=Make("Starlight",LootSprites.Glow(),28,28);
            star.transform.position=Local(835,256);
            star.sortingOrder=GameConfig.OrderBase(Local(835,551).y)+1;
            Figure(frost,484,593,49,"Snowman");
            rolling=Figure(ball,421,607,15,"Snowball");
            glow=Make("Hearth light",LootSprites.Glow(),132,86);
            glow.transform.position=Local(1300,512);
            flame=Figure(blaze,1300,529,31,"Campfire");
            var shader=Resources.Load<Shader>("HarborHearth");
            if(shader && shader.isSupported) flame.sharedMaterial=hearth=new Material(shader);
            for(int j=0;j<embers.Length;j++)
            {
                embers[j]=Make("Ember",LootSprites.Glow(),3,4);
                embers[j].sortingOrder=flame.sortingOrder+1;
            }
            int[] x={592,752,1225,1359,1321,1376,382};
            int[] y={801,818,534,554,497,482,610};
            int[] row={0,0,1,0,2,1,3};
            for(int i=0;i<guests.Length;i++)
            {
                guests[i]=Figure(gestures[4*row[i]],x[i],y[i],i<2?28:26,"Winter guest");
                guests[i].flipX=i==2 || i==6;
                if(i==1) guests[i].color=new Color(.96f,.91f,1f);
                if(i>=2) continue;
                BuildFishingGear(i);
            }
        }

        static void Segment(SpriteRenderer r,Vector2 a,Vector2 b,float width)
        {
            var d=b-a;
            r.transform.position=(a+b)*.5f;
            r.transform.localScale=new Vector3(d.magnitude,width,1);
            r.transform.localRotation=Quaternion.Euler(0,0,Mathf.Atan2(d.y,d.x)*Mathf.Rad2Deg);
        }

        void AnimateSquare(float t)
        {
            Place(0,1217+3*Mathf.Sin(t),883+4*Mathf.Sin(1.8f*t));
            star.color=new Color(1,.86f,.32f,.43f+.27f*Mathf.Sin(t*2.7f));
            float pulse=Mathf.Sin(t*14)*.06f+Mathf.Sin(t*8)*.09f;
            for(int j=0;j<embers.Length;j++)
            {
                float age=Mathf.Repeat(t*(.63f+.074f*j)+j*.38197f,1);
                float drift=5*Mathf.Sin(j*7.4f)+age*(4+3*Mathf.Sin(t*5+j));
                embers[j].transform.position=flame.transform.position+new Vector3(drift,15+age*(21+j),0);
                embers[j].color=new Color(1,.63f-.35f*age,.09f,1-age*age);
            }
            glow.color=new Color(1,.51f,.12f,.76f+pulse);
            rolling.transform.position=Local(421+4*Mathf.Sin(t*3),607);
            AnimateGuests(t,guests.Length);
        }

        void BuildFishingGear(int i)
        {
            rods[i]=Make("Fishing rod",ProceduralSprites.White(false),1,1);
            lines[i]=Make("Line",ProceduralSprites.White(false),1,1);
            floats[i]=Make("Float",ProceduralSprites.White(false),2,3);
            rods[i].color=new Color(.39f,.2f,.11f);
            lines[i].color=new Color(1,1,1,.8f);
            floats[i].color=Color.red;
            rods[i].sortingOrder=lines[i].sortingOrder=floats[i].sortingOrder=guests[i].sortingOrder+1;
        }

        void AnimateGuests(float t,int count)
        {
            for(int i=0;i<count;i++)
            {
                int frame=(int)Mathf.Repeat(t*(i<2?1.5f:2.1f)+i*1.57f,7);
                frame=frame>3?0:frame;
                int row=i<2||i==3?0:i==6?3:i==2||i==5?1:2;
                guests[i].sprite=gestures[4*row+frame];
                if(i>=2) continue;
                Vector2 p=(Vector2)guests[i].transform.position+new Vector2(-5,10+(frame==1||frame==2?4:0));
                Vector2 end=p+new Vector2(-25,9+(frame==2?6:frame==1?3:0));
                float ripple=3*Mathf.Sin(t*3+i);
                Vector2 bob=wide ? Local(i==0?479:574,756+i*13+ripple)
                                 : Local(i==0?498:664,865+i*20+ripple);
                Segment(rods[i],p,end,.85f);
                Segment(lines[i],end,bob,.4f);
                floats[i].transform.position=bob;
            }
        }
    }
}
