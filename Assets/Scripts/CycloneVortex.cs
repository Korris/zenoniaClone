using UnityEngine;

namespace ZenoniaProto
{
    // Sample the actual paper doll after both the normal and Astral renderers have posed.
    [DefaultExecutionOrder(900)]
    public sealed class CycloneVortex : MonoBehaviour
    {
        ClericLightFx clock;
        HeroController hero;
        Material mat;
        SanctuaryBatch ground, air;
        SpriteRenderer sword, hidden;
        bool previousHidden;
        Vector2 launchOffset;
        float launchAngle, launchLength, radius, spin, peak, finish;
        const int Sparks = 24;

        static SpriteRenderer Held(HeroController owner)
        {
            if (owner == null || owner.View == null) return null;
            return AstralKinDemo.DrawsAnimal(owner) ? AstralKinDemo.HeldSword(owner) : owner.View.MainHand;
        }

        public static bool Attach(ClericLightFx fx, HeroController hero, float range, float startMs, float peakMs, float endMs)
        {
            var hand = Held(hero);
            if (!hand || !hand.sprite) return false;
            var shader = Resources.Load<Shader>("Shaders/CycloneVortex");
            if (!shader || !shader.isSupported) return false;
            var v = fx.gameObject.AddComponent<CycloneVortex>();
            v.hero = hero;
            v.clock = fx;
            v.radius = range;
            v.spin = startMs*.001f;
            v.peak = peakMs*.001f;
            v.finish = endMs*.001f;
            v.mat = new Material(shader);
            v.Build(hand);
            return true;
        }

        void Build(SpriteRenderer hand)
        {
            sword = ProceduralSprites.Child(transform, "Flying main hand", hand.sprite);
            if (hand.sharedMaterial && hand.sharedMaterial.shader.name == "ZenoniaProto/LionGreatsword")
                sword.sharedMaterial = hand.sharedMaterial;
            sword.enabled = false;
            sword.sortingOrder = FeelConfig.FxOrder-21;
            var tr = hand.transform;
            launchOffset = (Vector2)transform.InverseTransformPoint(tr.position)-clock.Anchor;
            launchAngle = tr.eulerAngles.z;
            launchLength = hand.sprite.bounds.size.y*Mathf.Abs(tr.lossyScale.y/transform.lossyScale.y);
            ground = new SanctuaryBatch(transform, mat, 2, UltimateFx.GroundFxOrder+7);
            ground.Tile(0,0);
            ground.Tile(1,1,0,.5f,1,1);
            ground.Seal();
            air = new SanctuaryBatch(transform, mat, Sparks+3, FeelConfig.FxOrder-22);
            air.Tile(0,1,0,0,1,.5f);
            air.Tile(1,2);
            air.Tile(2,3);
            for (int i=0;i<Sparks;i++) air.Tile(i+3,4);
            air.Seal();
        }

        void HideOnly(SpriteRenderer current)
        {
            if (hidden == current) return;
            if (hidden) hidden.forceRenderingOff = previousHidden;
            hidden = current;
            if (!hidden) return;
            previousHidden = hidden.forceRenderingOff;
            hidden.forceRenderingOff = true;
        }

        static float Ease(float u) => Mathf.SmoothStep(0,1,u);

        void LateUpdate()
        {
            if (!hero || hero.IsDead || !sword.sprite)
            {
                gameObject.SetActive(false);
                Destroy(gameObject);
                return;
            }
            float t=clock.AgeMs*.001f, end=t-finish;
            const float releaseAt=.23f;
            float send=Ease((t-releaseAt)/(spin-releaseAt)), recall=Ease((end-.085f)/.34f);
            float gather=Ease((end+.45f)/.29f), drop=Ease((end+.15f)/.15f);
            float accel=Mathf.Max(t-peak,0);
            float angle=3.65f-6.7f*t-3.7f*accel*accel;
            float alpha=clock.Dim;
            var origin=clock.Anchor;
            var hand=Held(hero);
            // Follow the moving fist through the wind-up, then detach at full extension.
            if (t < releaseAt && hand && hand.sprite)
            {
                launchOffset=(Vector2)transform.InverseTransformPoint(hand.transform.position)-origin;
                launchAngle=hand.transform.eulerAngles.z;
            }
            bool flying=t>=releaseAt && recall<1;
            HideOnly(flying ? hand : null);
            sword.enabled=flying;
            var center=origin+Vector2.up*10;
            float orbit=send*(1-gather);
            float size=Mathf.Lerp(launchLength,radius*.85f,send);
            var tip=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle)*ClericLightFx.Squash);
            var grip=new Vector2(Mathf.Cos(angle+.94f),Mathf.Sin(angle+.94f)*ClericLightFx.Squash)*.38f;
            var axis=tip-grip;
            var pos=Vector2.Lerp(origin+launchOffset,center+grip*radius,send);
            float rotation=Mathf.LerpAngle(launchAngle,Mathf.Atan2(axis.y,axis.x)*Mathf.Rad2Deg-90,send);
            // Lift the same sword clear of the crowd, then drive its tip into the impact point.
            float tipFraction=1-sword.sprite.pivot.y/sword.sprite.rect.height;
            float plungeLength=radius*1.21f;
            size=Mathf.Lerp(size,plungeLength,gather);
            pos=Vector2.Lerp(pos,origin+Vector2.up*(plungeLength*tipFraction+32*(1-drop)),gather);
            rotation=Mathf.LerpAngle(rotation,180,gather);
            if (recall>0)
            {
                var target=hand && hand.sprite ? hand.transform : null;
                pos=Vector2.Lerp(pos,target ? (Vector2)transform.InverseTransformPoint(target.position) : origin+launchOffset,recall);
                rotation=Mathf.LerpAngle(rotation,target ? target.eulerAngles.z : launchAngle,recall);
                size=Mathf.Lerp(size,launchLength,recall);
            }
            sword.transform.localPosition=pos;
            sword.transform.localRotation=Quaternion.Euler(0,0,rotation);
            sword.transform.localScale=Vector3.one*(size/sword.sprite.bounds.size.y);
            sword.color=new Color(1,1,1,alpha);
            float release=Ease(end/.38f);
            mat.SetVector("_Flight",new Vector4(angle,release,t,Mathf.Clamp01(accel*2)));
            float w=radius*2.42f, h=w*ClericLightFx.Squash;
            ground.Draw(0,origin,w,h,0,alpha*send*(1-release));
            ground.Draw(1,center+Vector2.up*h*.25f,w,h*.5f,0,alpha*orbit);
            air.Draw(0,center-Vector2.up*h*.25f,w,h*.5f,0,alpha*orbit);
            air.Draw(1,pos+Vector2.up*6,28,109,0,alpha*gather*(1-Ease(end/.17f)));
            float impact=end<0 ? 0 : 1-release;
            air.Draw(2,origin,106,51,0,alpha*impact);
            for(int i=0;i<Sparks;i++)
            {
                float u=Mathf.Repeat(t*2+i*.618f,1);
                float a=angle+u*2;
                float distance=radius*(.9f+.26f*u);
                if(end>=0)
                {
                    a=i*2.4f;
                    u=release;
                    distance=radius*u*(.68f+.46f*(i%5)/4);
                }
                var p=origin+new Vector2(Mathf.Cos(a)*distance,Mathf.Sin(a)*distance*.7f+10+u*11);
                air.Draw(i+3,p,6+u*9,2+i%3,a+(end<0?1.57f:0),alpha*(orbit+impact)*Mathf.Sin(u*Mathf.PI));
            }
            ground.Upload();
            air.Upload();
            if(end>.49f) enabled=false;
        }

        void OnDisable()
        {
            HideOnly(null);
            if (sword) sword.enabled=false;
        }

        void OnDestroy()
        {
            if (ground!=null) Destroy(ground.mesh);
            if (air!=null) Destroy(air.mesh);
            if (mat) Destroy(mat);
        }
    }
}
