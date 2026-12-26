using UnityEngine;
using ZenoniaProto.Rpg;

namespace ZenoniaProto
{
    public partial class HeroController
    {
        internal float MineThrowUntil;
        internal int MineThrowDirection;
    }

    // Owned by the cast's SkillRun. The triangle stays fixed when the caster moves.
    sealed class TripleGearMine
    {
        internal const string ArtRoot = "Sprites/classes/mechanic/skills/triple-gear-mine/";
        readonly SkillContext ctx;
        readonly GearMineChain chain = new GearMineChain();
        readonly Vector2[] at = new Vector2[3];
        readonly MineView[] views;
        readonly float radius;
        bool armed, faded;

        internal static Vector2 Spot(Vector2 origin, Vector2 forward, int i)
        {
            Vector2 across = new Vector2(-forward.y,forward.x);
            return origin + GameConfig.TileUnits * (forward*(i==0 ? 3f : i==1 ? 4.4f : 1.6f)
                + across*(i==0 ? 1.65f : -.78f));
        }

        internal TripleGearMine(SkillContext context, Transform root)
        {
            ctx = context;
            radius = ctx.Def.Effects[0].Radius * ctx.Units;
            if (ctx.View)
            {
                views = new MineView[3];
                ctx.Body.Hero.MineThrowDirection = ctx.Body.Facing;
                ctx.Body.Hero.MineThrowUntil = Time.time + .38f;
            }
            Vector2 hand = ctx.CastFrom + Vector2.up*12 + ctx.Dir*8;
            for (int i=0;i<3;i++)
            {
                at[i] = SkillAim.ClampToWalls(ctx.CastFrom,Spot(ctx.CastFrom,ctx.Dir,i));
                if (ctx.View) views[i] = new MineView(root,hand,at[i],radius,i);
            }
        }

        internal bool Tick(int ms)
        {
            if (chain.Waiting(ms))
            {
                if (!armed && ctx.View) Sound("arm",.66f);
                armed = true;
                for (int i=0;i<3 && chain.First<0;i++)
                {
                    foreach (var mob in Monster.All)
                    {
                        if (!mob || mob.IsDying || mob.Hp<=0) continue;
                        Rect b = mob.Box;
                        if (!SkillGeometry.Hits(AreaShape.Circle,at[i].x,at[i].y,1,0,radius,0,0,0,
                            b.xMin,b.yMin,b.xMax,b.yMax)) continue;
                        chain.Trigger(ms,i);
                        break;
                    }
                }
            }
            for (int i=chain.Pop(ms); i>=0; i=chain.Pop(ms))
            {
                if (ctx.Authority)
                    SkillDamage.Area(ctx.Dmg,ctx.Def.Effects[0],at[i],ctx.Dir,1f);
                if (ctx.View)
                {
                    views[i].Hit(ms);
                    Sound("explode",.78f);
                    if (ctx.Body.IsLocal) CameraFollow.Kick(1.7f,72f);
                }
            }
            if (ctx.View)
            {
                if (!faded && ms >= chain.End + 180) { faded=true; Sound("fade",.48f); }
                foreach (var view in views) view.Draw(ms);
            }
            return ms >= chain.End + 1050;
        }

        static void Sound(string beat,float volume) => GameSfx.Play("mechanic/AK_SFX_MC06_"+beat+"_v01",volume);

        sealed class MineView
        {
            static Sprite disc, quad, blast;
            static Material dial, light, trail;
            readonly SpriteRenderer gear, field, core, impact;
            readonly LineRenderer arc;
            readonly MaterialPropertyBlock props = new MaterialPropertyBlock();
            readonly Vector2 hand, target;
            readonly float radius;
            readonly int launch, order;
            int hit = -1;
            bool thrown;

            static Sprite Art(string path,float pivot)
            {
                var t = path == null ? Texture2D.whiteTexture : Resources.Load<Texture2D>(path);
                return Sprite.Create(t,new Rect(0,0,t.width,t.height),new Vector2(.5f,pivot),t.width,0,SpriteMeshType.FullRect);
            }

            public MineView(Transform root,Vector2 from,Vector2 to,float r,int index)
            {
                if (!disc)
                {
                    disc=Art(ArtRoot+"disc",.5f);
                    quad=Art(null,.5f);
                    blast=Art("Sprites/classes/mechanic/skills/gearbreaker/impact",.325f);
                }
                if (!dial)
                {
                    dial=new Material(Resources.Load<Shader>("Shaders/TripleGearMine"));
                    light=new Material(Resources.Load<Shader>("Shaders/Gearbreaker"));
                    light.SetFloat("_ImpactArt",1);
                    trail=new Material(Shader.Find("Sprites/Default"));
                }
                hand=from; target=to; radius=r; launch=index*GearMineChain.Stagger;
                order=GameConfig.OrderBase(target.y);
                gear=ProceduralSprites.Child(root,"Gear",disc);
                gear.transform.localScale=Vector3.one*r*.88f;
                field=ProceduralSprites.Child(root,"Arming ring",quad);
                field.sharedMaterial=dial;
                field.sortingOrder=order-3;
                field.transform.position=target;
                field.transform.localScale=Vector3.one*r*3.6f;
                core=ProceduralSprites.Child(root,"Lens",quad);
                core.sharedMaterial=dial;
                core.sortingOrder=order+1;
                core.transform.position=target;
                core.transform.localScale=field.transform.localScale;
                impact=ProceduralSprites.Child(root,"Burst",blast);
                impact.sharedMaterial=light;
                impact.sortingOrder=order-2;
                impact.transform.position=target;
                arc=new GameObject("Throw arc").AddComponent<LineRenderer>();
                arc.transform.SetParent(root,false);
                arc.sharedMaterial=trail;
                arc.sortingOrder=Mathf.Max(order,GameConfig.OrderBase(from.y-12))+12;
                arc.positionCount=18;
                arc.startWidth=.09f; arc.endWidth=.7f;
                arc.startColor=new Color(1,.6f,.12f,0); arc.endColor=new Color(1,.91f,.55f,1);
                arc.enabled=gear.enabled=impact.enabled=field.enabled=core.enabled=false;
            }

            Vector2 Path(float t) => Vector2.Lerp(hand,target,t)+Vector2.up*(4*t*(1-t)*radius*1.18f);
            public void Hit(int ms) { hit=ms; }

            public void Draw(int ms)
            {
                if (ms<launch) return;
                if (!thrown) { thrown=true; Sound("throw",.48f); }
                float t=Mathf.Clamp01((ms-launch)/(float)GearMineChain.Flight);
                arc.enabled=t<1;
                if (arc.enabled)
                    for(int j=0;j<18;j++) arc.SetPosition(j,Path(t*j/17f));
                float age=(ms-(hit<0 ? GearMineChain.Lifetime : hit))*.001f;
                gear.enabled=age<0;
                gear.sortingOrder=t<1 ? arc.sortingOrder+1 : order;
                gear.transform.position=Path(t);
                gear.transform.localRotation=Quaternion.Euler(0,0,360*t);
                if(t<1) return;
                impact.enabled=hit>=0 && age<.32f;
                if(impact.enabled)
                {
                    float expand=1-Mathf.Pow(1-Mathf.Clamp01(age/.088f),3);
                    impact.transform.localScale=new Vector3(1,.81f,1)*radius*(1.3f+2.16f*expand);
                    impact.color=new Color(1,1,1,1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.105f,.32f,age)));
                }
                field.enabled=age<.96f;
                core.enabled=age<0;
                props.SetVector("_State",new Vector4((ms-launch-GearMineChain.Flight)*.001f,age,0,hit>=0 ? 1:0));
                field.SetPropertyBlock(props);
                if(core.enabled)
                {
                    props.SetVector("_State",new Vector4(ms*.001f,age,1,0));
                    core.SetPropertyBlock(props);
                }
            }
        }
    }
}
