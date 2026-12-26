using UnityEngine;
using static ZenoniaProto.ClockworkView;

namespace ZenoniaProto
{
    public partial class Monster
    {
        internal bool ArcStunned => !IsDying && status.Has(Rpg.StatusKind.Stun);
        internal Vector2 ArcHalo => Feet+Vector2.up*(def.BodyHeightUnits*DrawScale+3+AirLift());
    }

    sealed class ArcCoilView
    {
        readonly SkillContext ctx;
        readonly Transform root;
        readonly SpriteRenderer floor,lens;
        readonly Contact[] contacts=new Contact[3];
        readonly int fire;
        int now,stage;
        Vector2 tip;
        sealed class Contact
        {
            public Monster mob;
            public Vector2 point;
            public int start;
            public SpriteRenderer beam,ring,sparks,halo;
        }

        public ArcCoilView(Transform root,SkillContext ctx,SpriteRenderer floor,SpriteRenderer lens)
        {
            this.ctx=ctx;
            this.root=root;
            this.floor=floor;
            this.lens=lens;
            fire=ctx.Def.Effects[0].AtMs;
        }

        static float Ease(float x)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(x));
        public void Draw(int ms)
        {
            now=ms;
            float t=ms*.001f;
            var hero=ctx.Body.Hero;
            hero.AimClockHammer(ms,fire);
            if(ms<735) tip=hero.ClockLens;
            if(stage==0 && ms>=fire) { stage++; Sound("2_fire"); }
            if(stage==1 && ms>=780) { stage++; Sound("2_fade",.48f); }
            Dial(floor,ctx.Feet,18*Ease(t*6),15,t,1-Ease((t-.28f)*4),.39f);
            Dial(lens,tip,13-6*Ease((t-.24f)*8),16,t,Ease(t*12)*(1-Ease((t-.52f)*5)),1);
            for(int i=0;i<3;i++) if(contacts[i]!=null) Render(i);
        }

        public void Hit(Vector2 from,Monster mob,int index)
        {
            Sound("2_chain_hit",.54f);
            if(index!=0) contacts[0].point=from;
            int layer=GameConfig.OrderBase(mob.Feet.y);
            contacts[index]=new Contact { mob=mob,point=mob.Center,start=now,
                beam=Plane(root,layer+4),ring=Plane(root,layer-3),
                sparks=Plane(root,layer+6),halo=Plane(root,layer+7) };
            Render(index);
        }

        void Render(int index)
        {
            var h=contacts[index];
            float age=(now-h.start)*.001f;
            bool live=h.mob && !h.mob.IsDying;
            if(live) h.point=h.mob.Center;
            Vector2 source=index==0 ? tip : contacts[0].point;
            Vector2 path=h.point-source;
            float length=path.magnitude;
            float strength=1-Ease((now-624-index*36)/109f);
            Dial(h.beam,(source+h.point)*.5f,1,17,age+index*.13f,strength);
            if(h.beam.enabled)
            {
                h.beam.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(path.y,path.x)*Mathf.Rad2Deg);
                h.beam.transform.localScale=new Vector3(length,23,1);
            }
            float impact=1-Ease((age-.16f)*3.7f);
            Dial(h.ring,h.point-Vector2.up*5,10+2*Ease(age*10),15,age,impact,.38f);
            Dial(h.sparks,h.point,13+4*Ease(age*9),18,age,impact);
            if(live && h.mob.ArcStunned)
                Dial(h.halo,h.mob.ArcHalo,7,19,age,Ease((age-.08f)*6),.32f);
            else h.halo.enabled=false;
        }
    }
}
