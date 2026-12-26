using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    sealed class ClockworkView
    {
        const string Path="Sprites/classes/mechanic/skills/";
        static readonly Dictionary<string,Sprite> cache=new Dictionary<string,Sprite>();
        static Material magic;
        static Sprite plane;
        readonly Transform root;
        readonly SkillContext c;
        readonly Vector2 at;
        readonly int order,kind;
        readonly SpriteRenderer field, prop, accent;
        readonly AstralPressView press;
        readonly List<Pulse> pulses=new List<Pulse>();
        readonly ArcCoilView arc;
        readonly MagnetVortexView vortex;
        int stage;
        Vector2 hand;
        float time;
        struct Pulse { public SpriteRenderer sprite; public int start,mode; public float radius; public Vector2 pos; }

        internal static Sprite Art(string name,float height,float pivot=.5f)
        {
            if(cache.TryGetValue(name,out var spr) && spr) return spr;
            var tex=Resources.Load<Texture2D>(Path+name);
            spr=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,pivot),tex.height/height,0,SpriteMeshType.FullRect);
            return cache[name]=spr;
        }

        internal static SpriteRenderer Plane(Transform parent,int layer)
        {
            if(!magic)
            {
                magic=new Material(Resources.Load<Shader>("Shaders/Clockwork"));
                var white=Texture2D.whiteTexture;
                plane=Sprite.Create(white,new Rect(0,0,white.width,white.height),Vector2.one*.5f,white.width);
            }
            var sr=ProceduralSprites.Child(parent,"Clockwork",plane);
            sr.sharedMaterial=magic;
            sr.sortingOrder=layer;
            sr.enabled=false;
            return sr;
        }

        static readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        internal static void Dial(SpriteRenderer sr,Vector2 pos,float radius,float mode,float t,float strength,float aspect=1)
        {
            sr.enabled=strength>.005f;
            if(!sr.enabled) return;
            sr.transform.position=pos;
            sr.transform.localScale=new Vector3(1,aspect,1)*(radius*2.6f);
            props.SetVector("_Clock",new Vector4(mode,t,strength,mode));
            sr.SetPropertyBlock(props);
        }

        SpriteRenderer Item(string path,float h,float pivot=.5f)
        {
            var obj=ProceduralSprites.Child(root,path,Art(path,h,pivot));
            obj.sortingOrder=order+4;
            obj.enabled=false;
            return obj;
        }
        internal static void Sound(string cue,float volume=.72f) => GameSfx.Play("mechanic/AK_SFX_MC0"+cue+"_v01",volume,.015f);
        static float Ease(float x) => Mathf.SmoothStep(0,1,Mathf.Clamp01(x));
        void Pose(string path,float h,float duration)
        {
            var hero=c.Body.Hero;
            hero.ArcDrive=0;
            hero.ClockLens=hand;
            hero.ClockPose=Art(path,h,.035f);
            hero.ClockPoseUntil=Time.time+duration;
            hero.ClockFacing=c.Dir.x<0 ? 2 : 3;
        }
        public ClockworkView(SkillContext context,Transform parent,Vector2 center)
        {
            root=parent; c=context; at=center; kind=c.Def.Index;
            order=GameConfig.OrderBase(at.y);
            field=Plane(root,order-12);
            accent=Plane(root,order+2);
            hand=c.CastFrom+Vector2.up*12+c.Dir*10;
            switch(kind)
            {
                case 1:
                    Sound("2_charge"); Pose("astral-gear-press/lift",1,.79f);
                    arc=new ArcCoilView(root,c,field,accent);
                    break;
                case 2:
                    Sound("7_summon"); Pose("astral-gear-press/lift",1,.48f);
                    prop=Item("repair-field/drone",15);
                    accent.sortingOrder=order-8;
                    break;
                case 3:
                    Sound("4_place");
                    c.Body.Hero.MineThrowDirection=c.Body.Facing;
                    c.Body.Hero.MineThrowUntil=Time.time+.4f;
                    vortex=new MagnetVortexView(root,c,at,hand);
                    break;
                case 7:
                    Sound("8_overload"); Pose("astral-gear-press/lift",1,.79f);
                    press=new AstralPressView(root,c,at,field,accent);
                    break;
            }
        }
        public void Draw(int ms)
        {
            time=ms*.001f;
            float t=time;
            switch(kind)
            {
                case 1:
                    arc.Draw(ms);
                    break;
                case 2:
                    float open=Ease(t/.58f), close=Ease((t-4.55f)/.46f);
                    if(stage==0 && ms>=450){stage++;Sound("7_project");}
                    if(stage==1 && ms>=600){stage++;Sound("7_heal_loop",.36f);}
                    if(stage==2 && ms>=2600){stage++;Sound("7_heal_loop",.36f);}
                    if(stage==3 && ms>=4550){stage++;Sound("7_close");}
                    float height=52+1.6f*Mathf.Sin(t*5);
                    prop.enabled=true;
                    prop.transform.position=Vector2.Lerp(hand,at+Vector2.up*height,open)+Vector2.up*close*15;
                    prop.transform.localScale=Vector3.one*(.25f+.75f*open)*(1-close);
                    Dial(field,at,48*open,7,t,1-close);
                    Dial(accent,at+Vector2.up*height*.5f,45,9,t,open*(1-close),height/117);
                    break;
                case 3:
                    if(stage==0 && ms>=450){stage++;Sound("4_activate");Sound("4_pull",.52f);}
                    vortex.Draw(ms);
                    break;
                case 7:
                    press.Draw(ms);
                    break;
            }
            foreach(var pulse in pulses)
            {
                float age=(ms-pulse.start)*.001f;
                float alpha=1-Ease((age-.19f)*2.5f);
                if(pulse.mode>=13) alpha=1-Ease(age*2.5f);
                Vector2 pos=pulse.pos;
                if(pulse.mode==10) pos.y+=age*28;
                Dial(pulse.sprite,pos,pulse.radius*(.5f+.5f*Ease(age*9)),pulse.mode,age,alpha);
            }
        }
        void Flash(Vector2 pos,int ms,int mode,float radius)
        {
            pulses.Add(new Pulse {sprite=Plane(root,GameConfig.OrderBase(pos.y)+6),pos=pos,start=ms,mode=mode,radius=radius});
        }
        public void Heal(Vector2 pos,int ms)
        {
            Flash(pos,ms,7,10);
            Flash(pos+Vector2.up*20,ms,10,4);
        }
        public void Burst()
        {
            Sound(kind==3?"4_pulse":"8_crush",.86f);
            if(kind==3 && c.Body.IsLocal) CameraFollow.Kick(1.6f,80f);
        }
        public void Zap(Vector2 from,Monster target,int index) => arc.Hit(from,target,index);
    }
}
