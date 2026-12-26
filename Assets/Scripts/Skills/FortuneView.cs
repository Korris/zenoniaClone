using UnityEngine;
using ZenoniaProto.Rpg;
using static ZenoniaProto.ClockworkView;

namespace ZenoniaProto
{
    public partial class HeroController { internal float FortuneJump; }

    sealed class FortuneView
    {
        static readonly Sprite[] art=new Sprite[15];
        static Material trail,ink;
        const float MachineScale=1.23f;
        const string Path="Sprites/classes/mechanic/skills/fortune-machine/";
        static readonly MaterialPropertyBlock props=new MaterialPropertyBlock();

        // Three independent transparent sheets. Pivots are in original top-left pixels.
        static Sprite Frame(int id,int x,int y,int w,int h,float pivotX=0,float pivotY=0)
        {
            if(art[id]) return art[id];
            bool jump=id>=12, parts=id>=1 && id<=5;
            var sheet=Resources.Load<Texture2D>(Path+(jump?"jump":parts?"machine":"reels"));
            float k=sheet.width/(jump?1983f:parts?1536f:1774f);
            var rect=new Rect(x*k,sheet.height-(y+h)*k,w*k,h*k);
            var pivot=pivotX==0 ? Vector2.one*.5f : new Vector2((pivotX-x)/w,1-(pivotY-y)/h);
            var sprite=Sprite.Create(sheet,rect,pivot,(jump?750:h)*k,0,SpriteMeshType.FullRect);
            if(id==1)
            {
                // The lever projects farther right than the feet. Exclude the loose ear below it.
                sprite.OverrideGeometry(new[]{
                    new Vector2(0,0),new Vector2(783,0)*k,new Vector2(783,411)*k,
                    new Vector2(w,411)*k,new Vector2(w,h)*k,new Vector2(0,h)*k
                },new ushort[]{0,5,2,0,2,1,5,4,2,4,3,2});
            }
            return art[id]=sprite;
        }

        public static Sprite Icon()=>Frame(0,1200,362,542,521);
        readonly SpriteRenderer banner,machine,box,barrel,halo,shadow,shot,flare;
        readonly SpriteRenderer[] ears=new SpriteRenderer[2], reels=new SpriteRenderer[3];
        readonly Sprite[] marks;
        readonly SkillContext ctx;
        readonly Vector2 at,origin,start;
        readonly int result,order;
        readonly float sign;
        int stage;
        bool Lucky=>result==4;
        static float Ease(float p)=>Mathf.SmoothStep(0,1,p);

        public FortuneView(Transform root,SkillContext context,Vector2 center,int outcome)
        {
            ctx=context; at=center; result=outcome;
            origin=Origin(ctx.CastFrom,at,out sign);
            start=ctx.CastFrom+new Vector2(9*sign,17);
            order=GameConfig.OrderBase(origin.y)+9;
            if(!trail) trail=new Material(Resources.Load<Shader>("Shaders/Fortune"));
            if(!ink) ink=new Material(Resources.Load<Shader>("Shaders/FortuneInk"));
            SpriteRenderer Part(string label,Sprite s,int z)
            {
                var sr=ProceduralSprites.Child(root,label,s);
                sr.sharedMaterial=ink;
                sr.sortingOrder=order+z; sr.enabled=false;
                return sr;
            }
            SpriteRenderer Layer(int z)
            {
                var sr=Plane(root,z); sr.sharedMaterial=trail; return sr;
            }
            machine=Part("Reel chassis",Frame(1,42,164,835,780,430,552),2);
            box=Part("Pocket machine",Frame(2,964,8,508,508),5);
            var ear=Frame(3,835,553,214,388,893,900);
            for(int j=0;j<2;j++) ears[j]=Part("Brass ear",ear,0);
            barrel=Part("Prism",Frame(5,1049,613,474,289,1092,765),6);
            marks=new[]{Frame(6,34,16,328,342),Frame(7,377,13,348,340),
                Frame(8,729,39,365,304),Frame(9,1099,6,340,342),Frame(10,1442,25,323,324)};
            banner=Part("Jackpot",Frame(11,5,461,1180,328),10);
            for(int j=0;j<3;j++) reels[j]=Part("Reel",marks[j],4);
            halo=Layer(order-2); shot=Layer(order+8); flare=Layer(order+9);
            shadow=Layer(order-3);
            ctx.Body.Hero.MineThrowDirection=ctx.Body.Facing;
            ctx.Body.Hero.MineThrowUntil=Time.time+.30f;
            Cue("deploy");
        }

        /// <summary>Where the machine stands for a cast from `castFrom` aimed at `at`; sign = +1 fires right, -1 left.
        /// On short or vertical casts it deploys across the target and fires back into the circle.</summary>
        static Vector2 Origin(Vector2 castFrom,Vector2 at,out float sign)
        {
            float dx=at.x-castFrom.x;
            sign=(dx<0?-1:1)*(Mathf.Abs(dx)<102?-1:1);
            return at-new Vector2(sign*(Mathf.Abs(dx)<102?86:Mathf.Abs(dx)-42),18.6f*MachineScale-8.6f);
        }

        /// <summary>The beam's muzzle once the prism is out (same numbers as Draw at rest), for the damage line (ClockworkCast).</summary>
        public static Vector2 Muzzle(Vector2 castFrom,Vector2 at,out float sign)
        {
            Vector2 o=Origin(castFrom,at,out sign);
            return o+new Vector2(sign*(14+22)*MachineScale,18.6f*MachineScale);
        }

        /// <summary>How far the beam runs past the aim point (world units): to the far edge of the 3.5-tile target circle.</summary>
        const float BeamTail=3.5f*16f;
        /// <summary>The beam runs this many times muzzle-to-far-circle-edge (user 22/12/2026: "dài gấp 3").</summary>
        const float BeamStretch=3f;

        /// <summary>Beam length from the muzzle (world units), the same for the picture and the damage line.</summary>
        public static float BeamReach(Vector2 castFrom,Vector2 at)
        {
            return (Mathf.Abs(at.x-Muzzle(castFrom,at,out _).x)+BeamTail)*BeamStretch;
        }

        static void Cue(string name)=>GameSfx.Play("mechanic/fortune-"+name,.78f,0);
        static void Place(SpriteRenderer sr,Vector2 pos,float h,float alpha,float angle=0,float flip=1)
        {
            sr.enabled=alpha>.005f && h>.005f;
            if(!sr.enabled) return;
            sr.transform.position=pos;
            sr.transform.localScale=new Vector3(h*flip,h,1);
            sr.transform.localRotation=Quaternion.Euler(0,0,angle);
            sr.color=new Color(1,1,1,alpha);
        }
        void Fx(SpriteRenderer sr,int mode,Vector2 pos,float w,float h,float time,float alpha,float angle=0)
        {
            Place(sr,pos,h,alpha,angle);
            if(!sr.enabled) return;
            sr.transform.localScale=new Vector3(w,h,1);
            props.SetVector("_Fortune",new Vector4(mode,time,result,alpha)); sr.SetPropertyBlock(props);
        }

        public void Draw(int ms)
        {
            float t=ms*FortuneMachine.SecondsPerMs, age=(ms-FortuneMachine.ImpactMs)*FortuneMachine.SecondsPerMs;
            if(stage==0 && ms>=FortuneMachine.SpinMs){stage++;Cue("spin");}
            if(stage==1 && ms>=FortuneMachine.StopMs){stage++;Cue(Lucky?"jackpot":"stop");}
            if(stage==2 && ms>=FortuneMachine.FireMs)
            {
                stage++; Cue("fire");
                if(ctx.Body.IsLocal) CameraFollow.Kick(Lucky?8.5f:7f,145);
            }
            if(stage==3 && age>=0)
            {
                stage++; Cue("impact");
                if(ctx.Body.IsLocal) CameraFollow.Kick(Lucky?6.4f:5.2f,155);
            }
            if(stage==4 && ms>=FortuneMachine.FireMs+250)
            {
                stage++;
                if(ctx.Body.IsLocal) CameraFollow.Kick(Lucky?4.2f:3.5f,165);
            }
            float toss=Mathf.Clamp01(t/.3f);
            Place(box,Vector2.Lerp(start,origin+Vector2.up*9,toss)+Vector2.up*(78*toss*(1-toss)),21,1-Ease((t-.28f)*15),-sign*360*toss);
            float open=Ease((t-.26f)*7), show=1-Ease((t-2.18f)*2.5f);
            float win=Ease((t-.97f)*10), extend=Ease((t-1.14f)*4.6f);
            float fire=t-1.4f;
            float kick=Ease(fire/.0336f)*(1-Ease((fire-.062f)/.29f));
            float s=open*MachineScale;
            var mid=origin+new Vector2(-sign*kick*8.5f,18.6f*s);
            Place(machine,mid,38*s,show,0,sign);
            for(int j=0;j<2;j++)
            {
                float side=j*2-1, angle=side*((Lucky?53*win:0)-41+5*Mathf.Sin(t*24)*(1-win));
                Place(ears[j],mid+new Vector2(side*7,11)*s,19*s,show,angle,side);
            }
            for(int j=0;j<3;j++)
            {
                float spin=t*16+j*.37f;
                bool rolling=t<.84f+j*.08f;
                reels[j].sprite=marks[rolling?(int)spin%5:result];
                float f=rolling?Mathf.Repeat(spin,1)-.5f:0;
                Place(reels[j],mid+new Vector2((j-1)*7.1f,.45f-f*4)*s,(Lucky?6.55f:6.25f)*s*(1-1.1f*Mathf.Abs(f)),show);
            }
            float jump=Mathf.Clamp01((t-1)/.48f);
            if(Lucky && ctx.Body.Hero)
            {
                var hero=ctx.Body.Hero;
                hero.FortuneJump=15*4*jump*(1-jump);
                Place(banner,mid+new Vector2(3*sign,(36+win*6)*MachineScale),14*win,1-Ease((t-1.5f)*4));
                if(t>=.90f && t<1.62f && !hero.IsCasting)
                {
                    hero.ClockPose=t<1 ? Frame(12,110,50,470,733,344,760) :
                        t<1.48f ? Frame(13,703,0,522,694,952,671) :
                        Frame(14,1345,156,530,630,1605,760);
                    hero.ClockPoseUntil=Time.time+.034f;
                    hero.ClockFacing=sign<0?2:3;
                    hero.ArcDrive=0;
                }
            }
            Fx(shadow,6,new Vector2(mid.x,origin.y),49*s,12*s,t,show);
            Fx(halo,1,mid,112,112,t,open*show*(Lucky?.18f+.38f*win:.18f));
            Vector2 along=Vector2.right*sign;
            Vector2 socket=mid+along*(11+3*extend-6*kick)*MachineScale;
            Place(barrel,socket,17*extend*MachineScale,show,0,sign);
            Vector2 muzzle=socket+along*22*MachineScale;
            // The beam stops just past the target circle (user 22/12/2026: across the whole map was too much); the damage line is as long (BeamReach).
            float reach=(Mathf.Abs(at.x-muzzle.x)+BeamTail)*BeamStretch;
            float beamLength=reach*Mathf.Clamp01(fire/.105f);
            float fade=Ease((fire-.38f)/.42f);
            float intensity=Ease(fire*50)*(1-fade);
            float width=(Lucky?118:97)*(1-.32f*fade)*(1+.19f*kick+.04f*Mathf.Sin(t*81));
            Fx(shot,2,muzzle+along*(beamLength*.5f),beamLength,width,t,intensity,sign>0?0:180);
            Fx(flare,5,muzzle,54,76,t,Mathf.Max(.78f*intensity,Ease((t-1.19f)*5)*(1-Ease(fire*6))));
        }
        public void Release(){ if(Lucky && ctx.Body.Hero) ctx.Body.Hero.FortuneJump=0; }
    }
}
