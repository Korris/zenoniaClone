using UnityEngine;
using static ZenoniaProto.ClockworkView;

namespace ZenoniaProto
{
    sealed class AstralPressView
    {
        static Material material;
        static readonly MaterialPropertyBlock props=new MaterialPropertyBlock();
        readonly SkillContext ctx;
        readonly Vector2 center;
        readonly float radius;
        readonly int hit,order;
        readonly SpriteRenderer floor,hand,piston,orbit,shafts,shock,bloom,embers;
        readonly SpriteRenderer[] gears=new SpriteRenderer[6], rocks=new SpriteRenderer[22];
        int stage;

        public AstralPressView(Transform root,SkillContext ctx,Vector2 center,SpriteRenderer floor,SpriteRenderer hand)
        {
            this.ctx=ctx;
            this.center=center;
            this.floor=floor;
            this.hand=hand;
            var fx=ctx.Def.Effects[0];
            hit=fx.AtMs;
            radius=fx.Radius*ctx.Units;
            order=GameConfig.OrderBase(center.y);
            if(!material) material=new Material(Resources.Load<Shader>("Shaders/AstralPress"));
            SpriteRenderer Layer(int z)
            {
                var sr=Plane(root,z);
                sr.sharedMaterial=material;
                return sr;
            }
            int ground=GameConfig.OrderBase(center.y+radius+2);
            floor.sharedMaterial=material;
            floor.sortingOrder=ground;
            hand.sharedMaterial=material;
            piston=ProceduralSprites.Child(root,"Astral piston",Art("astral-gear-press/press",110,.20f));
            piston.sharedMaterial=material;
            piston.sortingOrder=order+3;
            piston.enabled=false;
            orbit=Layer(order+5);
            shafts=Layer(order+1);
            shock=Layer(ground+1);
            bloom=Layer(order+6);
            embers=Layer(order+7);
            for(int i=0;i<gears.Length;i++) gears[i]=Layer(order+4);
            for(int i=0;i<rocks.Length;i++) rocks[i]=Layer(order+8);
        }

        static float Ease(float p)=>Mathf.SmoothStep(0,1,p);
        static void Paint(SpriteRenderer sr,int mode,Vector2 pos,float width,float height,float t,float alpha,float phase=0)
        {
            sr.enabled=alpha>.002f;
            if(!sr.enabled) return;
            sr.transform.position=pos;
            sr.transform.localScale=new Vector3(width,height,1);
            props.SetVector("_Press",new Vector4(mode,t,Mathf.Clamp01(alpha),phase));
            sr.SetPropertyBlock(props);
        }

        public void Draw(int ms)
        {
            float t=ms*.001f, age=(ms-hit)*.001f;
            if(stage==0 && ms>=510) { stage++; Sound("8_assemble"); }
            if(stage==1 && age>=.33f) { stage++; Sound("8_aftermath"); }
            var hero=ctx.Body.Hero;
            hero.AimClockHammer(ms,340);
            Paint(hand,1,hero.ClockLens,28,25,t,Ease(t*9)*(1-Ease((t-.43f)*4)),1);
            float up=Ease((t-.16f)*3.4f), fade=1-Ease((age-.45f)*1.57f);
            float size=radius*2.36f*(.32f+.68f*up);
            Paint(floor,0,center,size,size*.52f,t,up*fade,age);
            float build=Ease((t-.47f)*3.25f), release=Ease((age-.21f)*3.2f);
            float drop=Mathf.Pow(Mathf.Clamp01(1+age/.31f),3);
            // Keep the assembled press seated through the fade after contact.
            float altitude=(1-drop)*(51+9*Ease((age+.57f)*4));
            var basePos=center+Vector2.up*altitude;
            float lockIn=Ease((t-.67f)*3.45f);
            Paint(piston,7,basePos,1,1,t,build*(1-release),1-lockIn);
            Paint(shafts,3,center+Vector2.up*40,136,113,t,build*(1-Ease(age*2.4f)),age);
            Paint(orbit,1,center+Vector2.up*(altitude+17),128,65,t,build*(1-drop));
            Paint(embers,6,center+Vector2.up*(25+39*release),129,109,t,build*fade,age);
            float pulse=age<0?0:1-Ease((age-.075f)*2.2f);
            float wave=radius*(.52f+1.97f*Ease(age*3.8f));
            Paint(shock,0,center,wave,wave*.55f,t,pulse,age);
            Paint(bloom,5,center+Vector2.up*24,167,106,t,pulse,age);
            for(int i=0;i<gears.Length;i++)
            {
                float a=i*2.39996f+t*3.7f;
                float spread=60-8*lockIn+release*5;
                float depth=Mathf.Sin(a);
                var pos=basePos+new Vector2(Mathf.Cos(a)*spread,14+depth*11+i*4);
                float w=(i%3==0?27:17)*(.94f+.12f*depth);
                gears[i].sortingOrder=order+(depth<0?2:6);
                Paint(gears[i],2,pos,w,w*.79f,t,build*(1-drop+release)*fade,i);
                gears[i].transform.localRotation=Quaternion.Euler(0,0,18*Mathf.Sin(i*7+t*3));
            }
            for(int i=0;i<rocks.Length;i++)
            {
                float u=Mathf.Clamp01(age/(.47f+.05f*(i%7)));
                float a=i*2.39996f;
                float dist=20+(31+i%5*5)*u;
                var pos=center+new Vector2(Mathf.Cos(a)*dist,Mathf.Sin(a)*dist*.42f+u*(1-u)*(48+i%6*24));
                float w=5+i%5*1.75f;
                rocks[i].sortingOrder=order+(Mathf.Sin(a)>0?2:9);
                Paint(rocks[i],4,pos,w,w*1.3f,t,age<0?0:1-Ease((u-.66f)*3),i);
                rocks[i].transform.localRotation=Quaternion.Euler(0,0,93*i+u*325);
            }
        }
    }
}
