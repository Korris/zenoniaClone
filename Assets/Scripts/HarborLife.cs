using UnityEngine;

namespace ZenoniaProto
{
    // Author positions in the 1536 x 1024 background's pixel coordinates, feet anchored.
    public sealed partial class HarborLife : MonoBehaviour
    {
        const float Unit = 3f/8f;
        static readonly Sprite[] town = new Sprite[9], animals = new Sprite[16];
        static readonly Sprite[] locals = new Sprite[16];
        readonly SpriteRenderer[] residents = new SpriteRenderer[4], feet = new SpriteRenderer[4];
        // Destinations are pauses. Intermediate turns keep the walks away from shopkeepers and the rink.
        bool wide, square;
        Vector2[][] paths = {
            new[]{ At(350,384),At(390,444),At(609,465),At(658,366),At(746,374) },
            new[]{ At(302,778),At(343,680),At(313,580),At(303,462),At(237,395) },
            new[]{ At(909,368),At(1010,419),At(1170,464),At(1100,532),At(992,551) },
            new[]{ At(619,667),At(693,618),At(847,650),At(1010,630),At(1134,568) }
        };
        readonly int[] stop = {0,0,0,0}, direction = {1,1,1,1};
        readonly float[] pause = {.5f,1.3f,2.1f,.2f}, stride = new float[4];
        readonly SpriteRenderer[] actors = new SpriteRenderer[10], shadows = new SpriteRenderer[10];
        readonly SpriteRenderer[] glints = new SpriteRenderer[105], snow = new SpriteRenderer[90];
        readonly SpriteRenderer[] trails = new SpriteRenderer[90], steam = new SpriteRenderer[12];
        readonly Vector2[] last = new Vector2[4];
        int trail;
        readonly SpriteRenderer[] prints=new SpriteRenderer[144];
        readonly Vector2[] previous=new Vector2[5];
        readonly bool[] leftFoot=new bool[5];
        int cursor;
        static Sprite boot;

        static Sprite BootPrint()
        {
            if (boot) return boot;
            var tex=new Texture2D(24,36,TextureFormat.RGBA32,false);
            tex.wrapMode=TextureWrapMode.Clamp;
            for(int y=0;y<36;y++)
            for(int x=0;x<24;x++)
            {
                // The painted trail has a soft periwinkle hollow and a bright lip of snow.
                float dx=(x-11.5f)/(9.4f+.06f*y);
                float dy=(y-17.5f)/16f;
                float rim=dx*dx+dy*dy;
                Color c=Color.Lerp(new Color32(112,129,232,255),new Color32(182,186,252,255),
                    Mathf.Clamp01(.45f+dy*.55f+rim*.2f));
                c=Color.Lerp(c,Color.white,Mathf.SmoothStep(0,1,(-dy-.48f)*3f));
                c.a=Mathf.Clamp01((1-rim)*3);
                tex.SetPixel(x,y,c);
            }
            tex.Apply(false,true);
            boot=Sprite.Create(tex,new Rect(0,0,24,36),Vector2.one*.5f,24,0,SpriteMeshType.FullRect);
            return boot;
        }

        void Step(int walker, Vector2 pos)
        {
            Vector2 delta=pos-previous[walker];
            float distance=delta.magnitude;
            if(distance>24 || previous[walker]==Vector2.zero) { previous[walker]=pos; return; }
            const float spacing=6.8f;
            if(distance<spacing) return;
            Vector2 dir=delta/distance;
            while(distance>=spacing)
            {
                Vector2 sole=previous[walker]+Vector2.Perpendicular(dir)*(leftFoot[walker]?1.45f:-1.45f);
                previous[walker]+=dir*spacing;
                distance-=spacing;
                leftFoot[walker]=!leftFoot[walker];
                if(!(square ? ChristmasHarbor3Map.OnSnow(sole.x,sole.y) : wide ? ChristmasHarbor2Map.OnSnow(sole.x,sole.y) : ChristmasHarborMap.OnSnow(sole.x,sole.y))) continue;
                var r=prints[cursor];
                cursor=(cursor+1)%prints.Length;
                float size=walker==0?3.1f:2.6f;
                r.transform.localScale=new Vector3(size,size,1);
                r.transform.position=sole;
                r.transform.up=dir;
                r.color=new Color(1,1,1,walker==0?.86f:.58f);
            }
        }
        static Vector2 At(float x,float y) => new Vector2(x*Unit,(1024-y)*Unit);
        Vector2 Local(float x,float y) => square ? ChristmasHarbor3Map.Point(x,y) : wide ? ChristmasHarbor2Map.Point(x,y) : At(x,y);
        static Sprite Cut(Texture2D tex,int x,int y,int w,int h,float pivot=.5f)
        {
            return Sprite.Create(tex,new Rect(x,tex.height-y-h,w,h),new Vector2(pivot,0),h,0,SpriteMeshType.FullRect);
        }

        static void Load()
        {
            if (town[0] && animals[0] && locals[0]) return;
            var sheet=Resources.Load<Texture2D>("Sprites/harbor-residents");
            int[] baseline={307,622,936,1250};
            for(int j=0;j<16;j++)
                locals[j]=Cut(sheet,314*(j%4)+10,baseline[j/4]-307,288,307);
            var a=Resources.Load<Texture2D>("Sprites/harbor-town");
            town[0]=Cut(a,25,8,391,407);
            town[1]=Cut(a,437,10,385,405);
            town[2]=Cut(a,849,48,375,355);
            town[3]=Cut(a,43,449,340,350);
            town[4]=Cut(a,456,449,326,350);
            town[5]=Cut(a,844,422,395,376);
            town[6]=Cut(a,25,855,375,347);
            town[7]=Cut(a,445,853,354,335,.33f);
            town[8]=Cut(a,887,850,315,336,.44f);
            var b=Resources.Load<Texture2D>("Sprites/harbor-life");
            int[] top={12,358,691,939}, height={290,248,198,309};
            int[] left={26,336,623,960, 15,329,636,965, 18,330,646,960, 16,331,648,947};
            int[] width={253,254,285,270, 286,280,274,282, 277,270,267,275, 290,289,290,300};
            for(int i=0;i<16;i++)
                animals[i]=Cut(b,left[i],top[i/4],width[i],height[i/4]);
        }

        SpriteRenderer Make(string label,Sprite image,float w,float h)
        {
            var r=ProceduralSprites.Child(transform,label,image);
            r.transform.localScale=new Vector3(w,h,1);
            r.sortingOrder=GameConfig.GroundOrder+10;
            return r;
        }

        SpriteRenderer Shadow(float width)
        {
            var r=Make("Contact",ProceduralSprites.Shadow(),width,width*.48f);
            r.color=new Color(.19f,.16f,.44f,.23f);
            return r;
        }

        void Prop(int index,float x,float y,float height)
        {
            var p=Local(x,y);
            var r=Make("Harbor prop "+index,town[index],height*Unit,height*Unit);
            r.transform.position=p;
            r.sortingOrder=GameConfig.OrderBase(p.y);
            Shadow(r.bounds.size.x*.94f).transform.position=p+Vector2.up*height*.026f;
        }

        Material water;
        void OnDestroy() { if (water) Destroy(water); if (hearth) Destroy(hearth); }

        System.Collections.IEnumerator CheckIce()
        {
            while (GameSession.Hero == null) yield return null;
            yield return new WaitForSeconds(1);
            var hero = GameSession.Hero;
            var saved = hero.AiHeld;
            foreach (float y in new[]{188f,272f})
            {
                hero.Teleport(square ? Local(y==188?1000:1350,y==188?554:205) : wide ? ChristmasHarbor2Map.Point(y==188?990:1326,y==188?410:388) : new Vector2(395,y),3);
                hero.AiHeld = k => k == GameKey.Right;
                yield return new WaitForSeconds(.4f);
                hero.AiHeld = k => false;
                float x = hero.Position.x;
                yield return new WaitForSeconds(1);
                Debug.Log("[Harbor] release y="+y+" x="+x+" coast="+(hero.Position.x-x));
            }
            hero.AiHeld = saved;
        }

        void Start()
        {
            Load();
            wide=MapRegistry.Current is ChristmasHarbor2Map;
            square=MapRegistry.Current is ChristmasHarbor3Map;
            if(square) BuildSquare();

            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--check-harbor-walk") >= 0 && NetMode.IsOffline)
                StartCoroutine(CheckWalk());
            for(int i=0;i<prints.Length;i++)
            {
                prints[i]=Make("Snow footprint",BootPrint(),1,1);
                prints[i].color=Color.clear;
                prints[i].sortingOrder=GameConfig.GroundOrder+7;
            }
            for(int i=0;i<trails.Length;i++)
            {
                trails[i]=Make("Blade track",ProceduralSprites.White(false),1,1);
                trails[i].color=Color.clear;
            }
            if(wide) BuildWide();
            string[] roles={"Letter carrier","Parcel porter","Rink visitor","Harbor elder"};
            float[] sizes={57,63,52,56};
            for (int i=0;i<paths.Length;i++)
            {
                float h=sizes[i]*Unit;
                residents[i]=Make(roles[i],locals[i*4],h,h);
                feet[i]=Shadow(h*.63f);
                feet[i].transform.position=paths[i][0];
            }
            var ground = transform.Find("Ground");
            var shader = Resources.Load<Shader>(square ? "HarborSquare" : "HarborWater");
            if (ground && shader && shader.isSupported)
            {
                water = new Material(shader);
                if(square)
                {
                    water.SetTexture("_Forest",Resources.Load<Texture2D>("Sprites/harbor3-forest"));
                    ground.localPosition=new Vector3(-768,-432,0);
                    ground.localScale*=3;
                }
                ground.GetComponent<SpriteRenderer>().sharedMaterial = water;
            }
            if (System.Array.IndexOf(System.Environment.GetCommandLineArgs(),"--check-harbor-ice") >= 0 && NetMode.IsOffline)
                StartCoroutine(CheckIce());
            if(!wide && !square)
            {
            Prop(0,308,352,340);
            Prop(1,688,301,255);
            Prop(2,1358,167,163);
            Prop(3,469,391,112);
            Prop(4,810,343,104);
            Prop(6,1200,159,74);
            }
            Sprite[] art={town[5],town[7],town[8],animals[0],animals[4],animals[4],animals[4],animals[12],animals[12],animals[12]};
            float[] heights={198,69,65,111,45,39,36,48,41,38};
            if(wide) WideActors(art,heights);
            for(int i=0;i<actors.Length;i++)
            {
                float h=heights[i]*Unit;
                actors[i]=Make("Harbor actor "+i,art[i],h,h);
                shadows[i]=Shadow(h*.65f);
                shadows[i].enabled=i<7;
            }
            for(int i=0;i<glints.Length;i++) glints[i]=Make("Ripple",ProceduralSprites.White(false),1,1);
            for(int i=0;i<snow.Length;i++) snow[i]=Make("Snow",ProceduralSprites.White(false),1,1);
            for(int i=0;i<steam.Length;i++) steam[i]=Make("Steam",ProceduralSprites.White(false),1,1);

        }

        void Place(int i,float x,float y,bool flip=false)
        {
            var p=Local(x,y);
            var a=actors[i];
            a.transform.position=p;
            a.flipX=flip;
            a.sortingOrder=i>=7 ? 500 : GameConfig.OrderBase(p.y);
            shadows[i].transform.position=p;
        }

        System.Collections.IEnumerator CheckWalk()
        {
            while (GameSession.Hero == null) yield return null;
            var hero=GameSession.Hero;
            var saved=hero.AiHeld;
            try
            {
                while (true)
                {
                    bool right = hero.Position.x<270;
                    hero.AiHeld = k => k == (right ? GameKey.Right : GameKey.Left);
                    yield return new WaitForSeconds(1.75f);
                }
            }
            finally { if(hero!=null) hero.AiHeld=saved; }
        }

        void Trace(int which,Vector2 p)
        {
            Vector2 delta=p-last[which];
            float d=delta.magnitude;
            if(d<1.6f) return;
            if(d<10 && (square ? ChristmasHarbor3Map.OnIce(p.x,p.y) : wide ? ChristmasHarbor2Map.OnIce(p.x,p.y) : ChristmasHarborMap.OnIce(p.x,p.y)))
            {
                var line=trails[trail++%trails.Length];
                line.transform.position=p-delta*.5f;
                line.transform.right=delta;
                line.transform.localScale=new Vector3(d+.25f,.52f,1);
                line.color=new Color(.91f,1,1,.75f);
            }
            last[which]=p;
        }

        void WalkResidents(float t)
        {
            for (int i=0;i<paths.Length;i++)
            {
                var person=residents[i];
                Vector2 p=feet[i].transform.position;
                int frame=0;
                if (pause[i]>0)
                {
                    pause[i]-=Time.deltaTime;
                    if (Mathf.Repeat(t+i*.83f,2.1f)<.16f) frame=2;
                }
                else
                {
                    int next=stop[i]+direction[i];
                    Vector2 goal=paths[i][next];
                    person.flipX=goal.x>p.x;
                    float speed=wide && i<2 ? (i==0?38f:31f) : i==3?11f:i==2?23f:17f;
                    Vector2 q=Vector2.MoveTowards(p,goal,speed*Time.deltaTime);
                    stride[i]+=Vector2.Distance(p,q);
                    p=q;
                    feet[i].transform.position=p;
                    int phase=(int)(stride[i]/2.6f)%4;
                    frame=phase%2==0 ? 0 : phase;
                    if(p==goal)
                    {
                        stop[i]=next;
                        if(next==0 || next==paths[i].Length-1)
                        {
                            direction[i]*=-1;
                            pause[i]=2.4f+.5f*i;
                        }
                        else if (i==2 && next==2) pause[i]=2;
                    }
                }
                person.sprite=locals[4*i+frame];
                Step(i+1,p);
                person.transform.position=p+Vector2.up*(frame%2==1?.52f:.12f*Mathf.Sin(3*t+i));
                person.sortingOrder=GameConfig.OrderBase(p.y)+1;
            }
        }

        void LateUpdate()
        {
            float t=Time.time;
            WalkResidents(t);
            if(wide) AnimateWide(t);
            else
            {
                if(square) AnimateSquare(t);
                else Place(0,134+3*Mathf.Sin(t),982+4*Mathf.Sin(1.8f*t));
                actors[0].transform.localRotation=Quaternion.Euler(0,0,1.6f*Mathf.Sin(1.2f*t));
                for(int i=1;i<=2;i++)
                {
                    float phase=t*.62f+(i-1)*Mathf.PI;
                    if(square) Place(i,1400+111*Mathf.Cos(phase),210+50*Mathf.Sin(phase),Mathf.Sin(phase)<0);
                    else Place(i,1215+192*Mathf.Cos(phase),301+(wide?46:65)*Mathf.Sin(phase),Mathf.Sin(phase)<0);
                    Trace(i,actors[i].transform.position);
                }
            }
            var hero=GameSession.Hero;
            if(hero!=null) Trace(0,hero.Position);
            if(hero!=null && !hero.IsDead && hero.Riding==null) Step(0,hero.Position);
            else previous[0]=Vector2.zero;
            foreach(var print in prints)
            {
                var c=print.color;
                if(c.a<=0) continue;
                c.a=Mathf.Max(0,c.a-Time.deltaTime*.16f);
                print.color=c;
            }
            foreach(var line in trails)
            {
                Color c=line.color;
                if(c.a<=0) continue;
                c.a=Mathf.Max(0,c.a-Time.deltaTime*.86f);
                line.color=c;
            }
            if(!wide)
            {
                float u=Mathf.Repeat(t,6);
                actors[3].sprite=animals[u<2 ? 0 : u<2.16f ? 1 : u<3.8f ? 2 : u<4 ? 1 : u<5 ? 3 : 0];
                if(square) Place(3,245,218);
                else Place(3,1097,166);
            }
            for(int i=4;i<=6;i++)
            {
                float a=t*.73f+i*5;
                float walk=Mathf.Clamp(Mathf.Sin(a)*1.5f,-1,1);
                float hop=Mathf.Abs(walk)<1 ? Mathf.Abs(Mathf.Sin(t*9))*3 : 0;
                actors[i].sprite=animals[4+((int)(t*4+i*3)%11<4 ? (int)(t*4+i*3)%4 : 0)];
                if(square) Place(i,1460+(i-4)*54+walk*18,867-(i-4)*18-hop,Mathf.Cos(a)>0);
                else if(wide) Place(i,(i==4?602:i==5?927:1195)+walk*29,(i==4?674:i==5?678:489)-hop,Mathf.Cos(a)>0);
                else Place(i,(i==4?400:i==5?532:1140)+walk*29,(i==4?708:i==5?736:628)-hop,Mathf.Cos(a)>0);
            }
            for(int i=7;i<10;i++)
            {
                float a=t+i;
                int flap=(int)(a*8)%6;
                actors[i].sprite=animals[12+(flap>3?6-flap:flap)];
                if(square) Place(i,820+763*Mathf.Cos(.21f*t+i*2),819+65*Mathf.Sin(a*.68f)+7*Mathf.Sin(8*a),Mathf.Sin(.21f*t+i*2)<0);
                else Place(i,1610-Mathf.Repeat(t*95+437*i,1720),(wide?706:840)+104*Mathf.Sin(a*.52f)+7*Mathf.Sin(8*a));
            }
            Atmosphere(t);
        }

        void Atmosphere(float t)
        {
            for(int i=0;i<glints.Length;i++)
            {
                float x=(i*467)%1536;
                float edge=x<450?983:x<940?862:x<1150?772:715;
                if(wide) edge=x<465 || x>1060 ? 916 : x<670 ? 762 : 844;
                float y=edge+(1024-edge)*Mathf.Repeat(i*.618f,1);
                if(square)
                {
                    x=430+(i*467)%925;
                    y=(x<790?833:900)+Mathf.Repeat(i*.618f,1)*(x<790?103:36);
                }
                float pulse=Mathf.Pow(Mathf.Max(0,Mathf.Sin(t*2.4f+i*23)),4);
                var r=glints[i];
                r.transform.position=Local(x+7*Mathf.Sin(i+t),y+4*Mathf.Cos(i+t));
                r.transform.localScale=new Vector3(1+5*pulse,.54f,1);
                r.color=new Color(.8f,1,1,pulse*.8f);
            }
            for(int i=0;i<snow.Length;i++)
            {
                var r=snow[i];
                r.sortingOrder=600;
                r.transform.position=Local(Mathf.Repeat(i*137+t*7+9*Mathf.Sin(i+t),square?1671:1536),Mathf.Repeat(i*397+t*(14+i%19),square?941:1024));
                r.color=new Color(1,1,1,.55f+.3f*Mathf.Sin(i+t));
            }
            for(int i=0;i<steam.Length;i++)
            {
                var r=steam[i];
                float f=Mathf.Repeat(i/6f+t*.46f,1);
                r.transform.position=square ? Local((i<6?1155:300)+f*f*20,(i<6?121:267)-f*52) : wide ? Local((i<6?337:947)+f*f*25,(i<6?66:757)-f*54)
                    : At((i<6?718:166)+f*f*25,(i<6?68:870)-f*54);
                r.sortingOrder=501;
                r.transform.localScale=Vector3.one*(1+f*3);
                r.transform.localRotation=Quaternion.Euler(0,0,f*120);
                r.color=new Color(1,1,1,.4f*(1-f));
            }
        }
    }
}
