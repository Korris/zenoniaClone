using UnityEngine;
using ZenoniaProto.Rpg;
using System.Collections.Generic;

namespace ZenoniaProto
{
    // The spinning layers share a flattened parent so their ground plane never tilts.
    sealed class MagnetVortexView
    {
        static readonly Sprite[] art=new Sprite[4];
        static Material ink;
        readonly Vector2 center,hand;
        readonly Transform root,ground;
        readonly SpriteRenderer core,rim,spiral,burst,inner;
        readonly SpriteRenderer[] satellites=new SpriteRenderer[3];
        readonly LineRenderer throwTrail;
        readonly List<Stream> streams=new List<Stream>();
        readonly float radius,hit;
        readonly int order;

        static Sprite Tile(Texture2D texture,int x,int y,int size,float px,float py)
        {
            float k=texture.width/1254f;
            var rect=new Rect(x*k,texture.height-(y+size)*k,size*k,size*k);
            return Sprite.Create(texture,rect,new Vector2((px-x)/size,1-(py-y)/size),size*k,0,SpriteMeshType.FullRect);
        }

        public MagnetVortexView(Transform parent,SkillContext ctx,Vector2 at,Vector2 start)
        {
            if(!art[0])
            {
                var tex=Resources.Load<Texture2D>("Sprites/classes/mechanic/skills/magnet-vortex/atlas");
                art[0]=Tile(tex,160,155,310,315,363);
                art[1]=Tile(tex,640,4,600,940,303);
                art[2]=Tile(tex,3,624,620,312,931);
                art[3]=Tile(tex,628,625,625,940,935);
                ink=new Material(Shader.Find("Sprites/Default"));
            }
            root=parent; center=at; hand=start;
            radius=ctx.Def.Effects[0].Radius*ctx.Units;
            hit=ctx.Def.Effects[0].AtMs*.001f;
            order=GameConfig.OrderBase(at.y);
            ground=new GameObject("Magnetic plane").transform;
            ground.SetParent(root,false);
            ground.position=center;
            ground.localScale=new Vector3(1,.645f,1);
            int floor=GameConfig.OrderBase(at.y+radius+2);
            SpriteRenderer Layer(Transform holder,int index,int z)
            {
                var sr=ProceduralSprites.Child(holder,"Vortex",art[index]);
                sr.sortingOrder=z;
                sr.enabled=false;
                return sr;
            }
            core=Layer(root,0,order+4);
            spiral=Layer(ground,2,floor);
            rim=Layer(ground,1,floor+1);
            inner=Layer(ground,1,floor+2);
            burst=Layer(root,3,order+8);
            for(int i=0;i<3;i++) satellites[i]=Layer(ground,1,floor+3);
            throwTrail=Ribbon(root,order+800,1.4f,22);
        }

        static LineRenderer Ribbon(Transform parent,int z,float width,int points)
        {
            var l=new GameObject("Energy").AddComponent<LineRenderer>();
            l.transform.SetParent(parent,false);
            l.sharedMaterial=ink;
            l.positionCount=points;
            l.sortingOrder=z;
            l.startWidth=width;
            l.endWidth=.04f;
            l.enabled=false;
            return l;
        }

        static void DrawSprite(SpriteRenderer sr,float size,float angle,float opacity)
        {
            sr.enabled=opacity>.005f && size>.01f;
            if(!sr.enabled) return;
            sr.transform.localScale=Vector3.one*size;
            sr.transform.localRotation=Quaternion.Euler(0,0,angle);
            sr.color=new Color(1,1,1,Mathf.Clamp01(opacity));
        }

        static float Ease(float t) => Mathf.SmoothStep(0,1,Mathf.Clamp01(t));
        Vector2 Flight(float t) => Vector2.Lerp(hand,center,t)+Vector2.up*(70*t*(1-t));
        public void Draw(int ms)
        {
            float t=ms*.001f, f=Mathf.Clamp01(t/.45f), age=t-hit;
            float open=Ease((t-.43f)/.31f), pull=Ease((t-.88f)/.87f);
            float fade=1-Ease((age-.05f)/.54f);
            float pulse=1+.13f*Ease(age/.18f);
            float r=radius*open;
            core.sortingOrder=f<1?order+840:order+4;
            core.transform.position=Flight(f)+Vector2.up*(.45f*open*Mathf.Sin(t*12));
            DrawSprite(core,16+1.4f*pull,0,1-Ease(age/.09f));
            throwTrail.enabled=t<.56f;
            if(throwTrail.enabled)
            {
                throwTrail.startColor=new Color(1,.92f,.55f,1-Ease((t-.43f)/.13f));
                throwTrail.endColor=new Color(1,.51f,.04f,0);
                for(int j=0;j<22;j++) throwTrail.SetPosition(j,Flight(Mathf.Max(0,f-j*.038f)));
            }
            DrawSprite(rim,2.36f*r*pulse,11-32*t,fade*(.79f+.18f*pull));
            DrawSprite(inner,25+7*pull+Ease(age/.25f)*58,90*t,open*fade);
            DrawSprite(spiral,2.02f*r*(1-.25f*pull),-45-240*MagnetOrbit.Turns(Mathf.Clamp01((t*1000-MagnetOrbit.StartMs)/MagnetOrbit.DurationMs)),(.77f+.17f*pull)*open*(1-Ease(age/.21f)));
            for(int j=0;j<3;j++)
            {
                float a=j*2.0944f-t*1.87f;
                satellites[j].transform.localPosition=new Vector3(Mathf.Cos(a),Mathf.Sin(a),0)*(.68f*r);
                DrawSprite(satellites[j],10,210*t,open*(1-pull));
            }
            burst.transform.position=center;
            if(age<0)
                DrawSprite(burst,24+16*Ease((t-.45f)/.22f),0,t<.45f?0:1-Ease((t-.45f)/.24f));
            else
                DrawSprite(burst,radius*(.45f+2.17f*Ease(age/.13f)),0,1-Ease((age-.07f)/.34f));
            int used=0;
            if(t>.45f && age<0)
            {
                foreach(var mob in Monster.All)
                {
                    if(!mob || mob.IsDying) continue;
                    Vector2 delta=mob.Center-center;
                    if(delta.sqrMagnitude>radius*radius || delta.sqrMagnitude<1) continue;
                    if(used==streams.Count) streams.Add(new Stream(root));
                    streams[used++].Draw(mob,t,pull);
                    if(used==12) break;
                }
            }
            for(int i=used;i<streams.Count;i++) streams[i].Hide();
        }

        sealed class Stream
        {
            readonly LineRenderer[] ribbons=new LineRenderer[3];
            public Stream(Transform parent)
            {
                for(int i=0;i<3;i++) ribbons[i]=Ribbon(parent,0,i==0?4.6f:1.12f,16);
            }
            readonly Vector2[] path=new Vector2[24];
            readonly float[] times=new float[24];
            Monster owner;
            int samples;
            public void Hide() { samples=0; foreach(var l in ribbons) l.enabled=false; }
            public void Draw(Monster mob,float t,float pull)
            {
                if(owner!=mob) { samples=0; owner=mob; }
                samples=Mathf.Min(samples+1,path.Length);
                for(int i=samples-1;i>0;i--) { path[i]=path[i-1]; times[i]=times[i-1]; }
                path[0]=mob.Center;
                times[0]=t;
                float span=Mathf.Min(.13f,t-times[samples-1]);
                float intensity=Ease((t-.45f)*4)*(.66f+.34f*pull);
                for(int k=0;k<3;k++)
                {
                    var l=ribbons[k];
                    l.enabled=true;
                    l.sortingOrder=GameConfig.OrderBase(mob.Feet.y)-6+k;
                    l.startColor=k==0?new Color(.06f,.54f,1,.6f*intensity):new Color(.68f,1,1,intensity);
                    l.endColor=new Color(.28f,.28f,1,0);
                    int index=0;
                    for(int j=0;j<16;j++)
                    {
                        float u=j/15f, stamp=t-u*span;
                        while(index+1<samples-1 && times[index+1]>stamp) index++;
                        int next=Mathf.Min(index+1,samples-1);
                        Vector2 point=Vector2.Lerp(path[index],path[next],Mathf.InverseLerp(times[index],times[next],stamp));
                        Vector2 side=Vector2.Perpendicular(path[next]-path[index]).normalized;
                        l.SetPosition(j,point+side*(k==1?2.4f:k==2?-2.4f:0)*u);
                    }
                }
            }
        }
    }
}
