using UnityEngine;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal RocketDashView RocketPose;
    }

    // Body rendering supplies the boot sockets after the sprite pivot, mirror and world scale are applied.
    sealed class RocketDashView
    {
        static readonly Sprite[] poses=new Sprite[3];
        static Material material;
        readonly SkillContext ctx;
        readonly HeroController hero;
        readonly SpriteRenderer dial, near, far, wake, skid;
        readonly SpriteRenderer[] clouds=new SpriteRenderer[4];
        readonly Vector2[] footprints=new Vector2[4];
        int emitted;
        readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        readonly int sign;
        int stage;
        float time;
        Vector2 stop,brakeToe;
        public Sprite Pose { get; private set; }
        public float Lift { get; private set; }
        public int Facing => sign<0?2:3;

        public RocketDashView(SkillContext c,Transform root)
        {
            ctx=c; hero=c.Body.Hero;
            sign=c.Dir.x<0?-1:1;
            if(!poses[0])
            {
                var sheet=Resources.Load<Texture2D>("Sprites/classes/mechanic/skills/rocket-dash/poses");
                float w=sheet.width/3f;
                for(int i=0;i<3;i++)
                {
                    var pivot=new Vector2(i==0?.46f:i==1?.51f:.49f,(724-(i==0?663:i==1?598:659))/724f);
                    poses[i]=Sprite.Create(sheet,new Rect(i*w,0,w,sheet.height),pivot,sheet.height/1.055f,0,SpriteMeshType.FullRect);
                }
                material=new Material(Resources.Load<Shader>("Shaders/RocketDash"));
            }
            int order=GameConfig.OrderBase(c.CastFrom.y);
            SpriteRenderer Layer(int z)
            {
                var sr=ClockworkView.Plane(root,z);
                sr.sharedMaterial=material;
                return sr;
            }
            dial=Layer(order-10); near=Layer(order-3); far=Layer(order-4);
            wake=Layer(order-8); skid=Layer(order-5);
            for(int j=0;j<clouds.Length;j++) clouds[j]=Layer(order-11);
            hero.RocketPose=this;
            Pose=poses[0];
            ClockworkView.Sound("5_ready");
            Draw(0);
        }

        static float Ease(float v) => Mathf.SmoothStep(0,1,v);
        void Show(SpriteRenderer sr,Vector2 pos,float w,float h,int mode,float opacity,float angle=0)
        {
            sr.enabled=opacity>.002f;
            if(!sr.enabled) return;
            sr.transform.position=pos;
            sr.transform.localScale=new Vector3(w,h,1);
            sr.transform.rotation=Quaternion.Euler(0,0,angle);
            props.SetVector("_State",new Vector4(mode,time,opacity,sign));
            sr.SetPropertyBlock(props);
        }

        public void Draw(int ms)
        {
            time=ms*.001f;
            if(stage==0 && ms>=160){ stage++; ClockworkView.Sound("5_dash"); }
            if(stage==1 && ms>=420)
            {
                stage++;
                stop=ctx.Feet;
                brakeToe=stop-new Vector2(sign*11,0);
                ClockworkView.Sound("5_brake",.86f);
            }
            if(stage==2 && ms>=650){stage++; ClockworkView.Sound("5_recover",.48f);}
            Pose=ms<160?poses[0]:ms<420?poses[1]:ms<635?poses[2]:null;
            Lift=ms<160?-.7f*Ease(time/.16f):ms<420?1.7f+1.35f*Mathf.Sin(Mathf.PI*(time-.16f)/.26f):0;
            int order=GameConfig.OrderBase(ctx.Feet.y);
            wake.sortingOrder=order-9;
            near.sortingOrder=order-3;
            far.sortingOrder=order-4;
            if(ms<420) Show(dial,ctx.CastFrom,46,26,0,1-Ease((time-.16f)/.19f));
            else
            {
                dial.sortingOrder=GameConfig.OrderBase(stop.y)-10;
                Show(dial,stop,50,26,4,Ease((time-.42f)/.17f)*(1-Ease((time-.65f)/.43f)));
            }
            // Smoke expands where the boots passed instead of sliding with the character.
            for(int j=0;j<clouds.Length;j++)
            {
                float age=(time-.166f-j*.044f)/.31f;
                if(age<0) break;
                if(j==emitted)
                {
                    footprints[j]=ctx.Feet-ctx.Dir*13f;
                    clouds[j].sortingOrder=GameConfig.OrderBase(footprints[j].y)-11;
                    emitted++;
                }
                float size=(j==1?.68f:j==2?1.07f:1.15f-.16f*j)*(.42f+.58f*Ease(age*2.2f));
                var pos=footprints[j]-ctx.Dir*(age*9)+Vector2.up*(2+age*(j%2==0?12:4));
                Show(clouds[j],pos,30*size,17*size,7,Ease(age*6)*(1-Ease((age-.25f)/.75f)),j%2==0?0:12*sign);
            }
            if(ms>=420) wake.enabled=false;
            if(ms<635) Boots(ctx.Feet+Vector2.up*Lift-new Vector2(sign*10,0),ctx.Feet+Vector2.up*Lift+new Vector2(sign*4,0));
            else {near.enabled=far.enabled=false;}
            if(ms>=420)
            {
                skid.sortingOrder=GameConfig.OrderBase(stop.y)-2;
                DrawSkid();
            }
        }

        public void Attach(Transform body,Sprite art)
        {
            Vector2 Socket(float x,float y)
            {
                var p=Vector2.Scale(art.rect.size,new Vector2(x/724f,1-y/724f));
                return body.TransformPoint((p-art.pivot)/art.pixelsPerUnit);
            }
            if(art==poses[0]) Boots(Socket(175,657),Socket(463,650));
            else if(art==poses[1]) Boots(Socket(91,575),Socket(323,564));
            else if(art==poses[2])
            {
                brakeToe=Socket(76,649);
                DrawSkid();
            }
        }
        void DrawSkid()
        {
            Show(skid,brakeToe+new Vector2(-sign*16,10),66,43,3,1-Ease((time-.47f)/.28f));
        }
        void Boots(Vector2 a,Vector2 b)
        {
            if(time<.16f)
            {
                Show(near,a,13,8,5,1); Show(far,b,13,8,5,1);
                return;
            }
            float angle=Mathf.Atan2(ctx.Dir.y,ctx.Dir.x)*Mathf.Rad2Deg;
            float power=Ease((time-.15f)*23)*(1-Ease((time-.36f)/.06f));
            float length=power*(.94f+.06f*Mathf.Sin(time*92));
            Show(near,a-ctx.Dir*(15*length),34*length,16,1,power,angle);
            Show(far,b-ctx.Dir*(8*length),19*length,10,6,power,angle);
            Vector2 up=Mathf.Abs(ctx.Dir.x)>.5f ? Vector2.up : Vector2.right;
            Show(wake,a-ctx.Dir*12+up*9,63,36,2,power,angle);
        }
        public void Release()
        {
            if(hero && hero.RocketPose==this) hero.RocketPose=null;
        }
    }
}
