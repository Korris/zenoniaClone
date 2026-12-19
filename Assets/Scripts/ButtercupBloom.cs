using UnityEngine;

namespace ZenoniaProto
{
    // Two batched meshes share the Sanctuary clock and die with the skill.
    public sealed class ButtercupBloom : MonoBehaviour
    {
        ClericLightFx clock;
        Material mat;
        SanctuaryBatch field, air;
        float radius, duration, interval;
        int flowers, wings;

        public static void Attach(ClericLightFx fx,float r,float durationMs,float intervalMs)
        {
            var shader=Resources.Load<Shader>("Shaders/ButtercupBloom");
            var art=Resources.Load<Texture2D>("Sprites/cleric-buttercup");
            if(!shader || !shader.isSupported || !art) return;
            var bloom=fx.gameObject.AddComponent<ButtercupBloom>();
            bloom.clock=fx;
            bloom.mat=new Material(shader){mainTexture=art};
            bloom.radius=r;
            bloom.duration=durationMs*.001f;
            bloom.interval=Mathf.Max(.1f,intervalMs*.001f);
            bloom.Build();
        }

        void Build()
        {
            flowers=clock.Own?60:28;
            wings=clock.Own?156:60;
            field=new SanctuaryBatch(transform,mat,flowers+1,UltimateFx.GroundFxOrder+2);
            air=new SanctuaryBatch(transform,mat,wings+1,FeelConfig.FxOrder-25);
            mist=new SanctuaryBatch(transform,mat,flowers,UltimateFx.GroundFxOrder+1);
            for(int i=0;i<flowers;i++) mist.Tile(i,4);
            mist.Seal();
            field.Tile(0,1);
            air.Tile(0,2);
            flare=new SanctuaryBatch(transform,mat,1,FeelConfig.FxOrder-26);
            flare.Tile(0,5);
            flare.Seal();
            for(int i=1;i<=flowers;i++)
            {
                float x=i%2*.5f;
                field.Tile(i,0,x+.035f,.522f,x+.45f,.955f);
            }
            for(int i=1;i<=wings;i++)
            {
                air.Tile(i,3+.1f*(i%3));
            }
            field.Seal();
            air.Seal();
        }

        SanctuaryBatch mist, flare;
        // Four irregular flower beds with open paths between them.
        Vector2 Bed(int i)
        {
            float a=(i%4+.5f)*Mathf.PI*.5f;
            float b=(i/4)*2.399963f+i%4;
            float d=Mathf.Sqrt((i/4+.5f)/(flowers/4));
            return new Vector2(Mathf.Cos(a)+.58f*d*Mathf.Cos(b),
                (Mathf.Sin(a)+.51f*d*Mathf.Sin(b))*ClericLightFx.Squash)*radius;
        }

        void LateUpdate()
        {
            float t=clock.AgeMs*.001f;
            float ending=t-duration;
            float opacity=clock.Dim*Mathf.SmoothStep(0,1,t/.19f)*Mathf.SmoothStep(0,1,-ending/.6f);
            float beat=Mathf.Exp(-Mathf.Repeat(t,interval)*6);
            float burst=Mathf.Exp(-Mathf.Pow((t-2*interval)/.28f,2));
            mat.SetVector("_BloomTime",new Vector4(t,beat,burst,ending));
            Vector2 center=clock.Anchor;
            float release=t-2*interval;
            float seal=2*radius*(1+.52f*Mathf.SmoothStep(0,1,t/.46f)*(1-Mathf.SmoothStep(0,1,(release+.24f)/.42f)));
            field.Draw(0,center,seal,seal*ClericLightFx.Squash,0,opacity);
            // A single expanding wave on top of the beds but beneath the swarm.
            float charge=Mathf.SmoothStep(0,1,(release+1.55f)/1.5f);
            float strike=Mathf.SmoothStep(0,1,(release+.15f)/.15f);
            float light=(.44f*charge+strike)*(1-Mathf.SmoothStep(0,1,(release-.07f)/.59f));
            flare.Draw(0,center+Vector2.up*radius*.24f,4.6f*radius,3.45f*radius,0,opacity*light);
            flare.Upload();
            mat.SetFloat("_ReleaseTime",release);
            for(int i=0;i<flowers;i++)
            {
                Vector2 offset=Bed(i);
                float dist=new Vector2(offset.x,offset.y/ClericLightFx.Squash).magnitude/radius;
                float grow=Mathf.SmoothStep(0,1,(t-.44f-dist*.92f)/.34f);
                offset*=.56f+.44f*Mathf.SmoothStep(0,1,(release+.75f)/1.06f);
                float wave=ending+1.33f-dist*.94f+.06f*Mathf.Sin(i*7);
                float fade=1-Mathf.SmoothStep(0,1,wave/.49f);
                float h=radius*(.345f+.083f*Mathf.Sin(i*12.1f))*(1+.045f*beat);
                var foot=center+offset-Vector2.up*radius*.09f;
                field.Draw(i+1,foot+Vector2.up*(h*grow*.4f),h*1.18f,h*grow,.098f*Mathf.Sin(t*2+i),clock.Dim*grow*fade);
                float drift=Mathf.Clamp01(wave+.18f);
                float width=radius*(.65f+.46f*drift);
                mist.Draw(i,foot+offset*.16f*drift+Vector2.up*radius*.14f*drift,width,width*.76f,0,
                    clock.Dim*grow*(.55f+.17f*drift)*(1-Mathf.SmoothStep(0,1,(wave-.18f)/.72f)));
            }
            mist.Upload();
            float column=radius*3.4f;
            air.Draw(0,center+Vector2.up*(column*.42f),radius*(.58f+1.26f*burst),column,0,
                opacity*(burst+.12f*beat+.47f*charge*(1-strike)));
            for(int i=1;i<=wings;i++)
            {
                bool resident=i<=wings/4;
                Vector2 bed=Bed((i-1)%flowers);
                float phase=i*2.399963f;
                float age=t-2*interval-.013f*i;
                float spread=1-Mathf.Exp(-Mathf.Max(0,age)*2.55f);
                float a=phase+age*(.34f+.29f*Mathf.Sin(i));
                float lift=.19f+.63f*Mathf.Sin(spread*Mathf.PI);
                Vector2 local=resident ? radius*spread*new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.65f+lift) : bed;
                float leave=ending+1.21f-bed.magnitude/radius-.15f*Mathf.Cos(phase);
                float u=Mathf.Clamp01(leave/(1.32f+.21f*Mathf.Sin(i)));
                Vector2 fly=local.normalized+new Vector2(.57f*Mathf.Cos(phase),.46f+.42f*Mathf.Sin(phase));
                Vector2 pos=center+local+radius*(u*fly+new Vector2(.12f*Mathf.Sin(t*4+phase),.13f*Mathf.Cos(t*3+i)));
                float alpha=clock.Dim*(resident?Mathf.SmoothStep(0,1,age/.14f):Mathf.SmoothStep(0,1,leave/.23f))
                    *(1-Mathf.SmoothStep(0,1,(u-.51f)/.49f));
                float size=radius*(.088f+.019f*Mathf.Cos(i*5))*(1+.68f*Mathf.Exp(-Mathf.Abs(age-.49f)*2));
                // Hold a dense knot at the peak, then accelerate out before drifting.
                float launch=release-.001f*(i%83);
                float show=Mathf.SmoothStep(0,1,(launch+.105f)/.12f);
                float settle=Mathf.SmoothStep(0,1,(launch-.84f)/.98f);
                if(settle<1)
                {
                    float flight=1-Mathf.Exp(-3.5f*Mathf.Max(0,launch-.04f));
                    float arc=flight*(1.16f+.59f*Mathf.Sin(i*13.4f))+.16f;
                    float theta=phase+launch*(.42f+.31f*Mathf.Cos(i));
                    var plume=new Vector2(arc*Mathf.Cos(theta),arc*.77f*Mathf.Sin(theta)
                        +.29f+.37f*Mathf.Sin(flight*Mathf.PI)+.12f*Mathf.Sin(i+launch*6));
                    pos=Vector2.Lerp(center+radius*plume,pos,settle);
                    alpha=Mathf.Lerp(clock.Dim*show,alpha,settle);
                    size=Mathf.Lerp(radius*(.112f+.032f*Mathf.Sin(i*4)),size,settle);
                }
                float flutter=.23f+.77f*Mathf.Abs(Mathf.Sin(i+t*(10+i%5)));
                air.Draw(i,pos,size*flutter,size*.86f,.57f*Mathf.Cos(t*2+i),alpha);
            }
            field.Upload();
            air.Upload();
        }

        void OnDestroy()
        {
            if(field!=null) Destroy(field.mesh);
            if(air!=null) Destroy(air.mesh);
            if(mist!=null) Destroy(mist.mesh);
            if(flare!=null) Destroy(flare.mesh);
            if(mat) Destroy(mat);
        }
    }
}
