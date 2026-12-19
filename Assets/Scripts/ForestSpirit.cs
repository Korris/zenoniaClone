using UnityEngine;

namespace ZenoniaProto
{
    public sealed class ForestSpirit : MonoBehaviour
    {
        ClericLightFx clock;
        Material mat;
        SanctuaryBatch grove, stag, lights, farewell;
        Mesh rig;
        MeshRenderer deer;
        float radius, duration, interval;
        int plants, innerPlants, flies;
        const float Spread=1.45f;

        public static void Attach(ClericLightFx fx,float r,float durationMs,float intervalMs)
        {
            var shader=Resources.Load<Shader>("Shaders/ForestSpirit");
            var art=Resources.Load<Texture2D>("Sprites/forest-spirit");
            if(!shader || !shader.isSupported || !art)
            {
                ButtercupBloom.Attach(fx,r,durationMs,intervalMs);
                return;
            }
            var spirit=fx.gameObject.AddComponent<ForestSpirit>();
            spirit.clock=fx;
            spirit.mat=new Material(shader){mainTexture=art};
            spirit.radius=r;
            spirit.duration=durationMs*.001f;
            spirit.interval=Mathf.Max(.1f,intervalMs*.001f);
            spirit.Build();
        }

        void Build()
        {
            innerPlants=clock.Own?32:18;
            plants=clock.Own?60:32;
            flies=clock.Own?216:84;
            grove=new SanctuaryBatch(transform,mat,plants+1,UltimateFx.GroundFxOrder+2);
            grove.Tile(0,0);
            for(int j=1;j<=plants;j++)
                if(j%3==0) grove.Tile(j,1,.51f,.045f,.983f,.31f);
                else grove.Tile(j,1,.018f,.049f,.49f,.283f);
            grove.Seal();
            int behind=GameConfig.OrderBase(clock.Anchor.y)-2;
            stag=new SanctuaryBatch(transform,mat,1,behind-1);
            stag.Tile(0,2);
            stag.Seal();
            BuildDeer(behind);
            lights=new SanctuaryBatch(transform,mat,flies+1,FeelConfig.FxOrder-25);
            lights.Tile(0,5);
            for(int i=1;i<=flies;i++) lights.Tile(i,i%3==0?6+i%5*.1f:i%4==0?4:3);
            lights.Seal();
            farewell=new SanctuaryBatch(transform,mat,flies,behind+1);
            for(int i=0;i<flies;i++) farewell.Tile(i,i%7==0?4:3);
            farewell.Seal();
        }

        // A single continuous skin. Joint positions are in the upright painting's pixel space.
        void BuildDeer(int order)
        {
            var go=new GameObject("Stag skeleton",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(transform,false);
            deer=go.GetComponent<MeshRenderer>();
            deer.sharedMaterial=mat;
            deer.sortingOrder=order;
            const int cols=52, rows=56, stride=cols+1;
            var points=new Vector3[stride*(rows+1)];
            var uv=new Vector3[points.Length];
            var indices=new int[6*cols*rows];
            for(int y=0;y<=rows;y++)
            for(int x=0;x<=cols;x++)
            {
                int v=y*stride+x;
                float px=573f*x/cols, py=613f*y/rows;
                points[v]=new Vector3(px,py,0);
                uv[v]=new Vector3(px/1254f,1-py/1254f,1);
                if(x==cols || y==rows) continue;
                int n=6*(y*cols+x);
                indices[n]=v; indices[n+1]=v+1; indices[n+2]=v+stride;
                indices[n+3]=v+stride; indices[n+4]=v+1; indices[n+5]=v+stride+1;
            }
            rig=new Mesh { name="Forest stag",vertices=points,triangles=indices };
            rig.SetUVs(0,uv);
            rig.bounds=new Bounds(new Vector3(280,300,0),new Vector3(1300,1300,50));
            go.GetComponent<MeshFilter>().sharedMesh=rig;
            go.transform.localScale=new Vector3(1,-1,1)*(radius*1.64f/613f);
        }

        static float Ease(float x) => Mathf.SmoothStep(0,1,x);
        void LateUpdate()
        {
            float t=clock.AgeMs*.001f, end=t-duration, hit=t-interval;
            float phase=Mathf.Repeat(t,interval)/interval;
            float flash=Mathf.Exp(-hit*hit*32);
            float alpha=clock.Dim*Ease(t/.19f);
            float r=radius;
            float reach=r*Spread;
            mat.SetFloat("_Spread",Spread);
            float squash=ClericLightFx.Squash;
            Vector2 center=clock.Anchor;
            mat.SetVector("_Grove",new Vector4(t,phase,hit,end));
            grove.Draw(0,center,reach*2.65f,reach*2.65f*squash,0,alpha*(1-Ease((end+.33f)/.72f)));
            for(int j=1;j<=plants;j++)
            {
                float a=j*2.399963f;
                float d=.69f+.29f*Mathf.Sin(j*7.27f)+.09f*Mathf.Sin(a*3);
                if(j>innerPlants) d=1.19f+.16f*Mathf.Sin(j*7.27f)+.09f*Mathf.Sin(a*3);
                float grow=Ease((hit+.14f-d*.47f)/.35f);
                float fade=Ease((end+.79f-d*.84f)/.58f);
                float w=r*(.48f+.15f*Mathf.Cos(j*17));
                float h=w*.52f*grow*(1-.55f*fade);
                Vector2 pos=center+r*d*new Vector2(Mathf.Cos(a),squash*Mathf.Sin(a));
                grove.Draw(j,pos+Vector2.up*h*.39f,w,h,.075f*Mathf.Sin(t*2+j),alpha*grow*(1-fade));
            }
            grove.Upload();

            // The shoulder shifts first, then the neck and poll. Release from the lowest pose.
            float resting=Ease((hit-.64f)/.91f);
            float depart=Ease((end+1.08f)/1.08f);
            float presence=alpha*Ease(t/.31f)*(1-.39f*resting)*(1-Ease((end+.16f)/.16f));
            Vector2 feet=center+r*new Vector2(-.82f,.17f+.04f*Ease(t/.25f)+.11f*depart);
            Vector2 body=feet+Vector2.up*(r*.82f);
            stag.Draw(0,body,r*2.65f,r*2.5f,0,presence*(.74f-.49f*resting+.23f*depart));
            stag.Upload();
            deer.enabled=presence>.001f;
            deer.transform.localPosition=feet+r*new Vector2(-.7665f,1.64f);
            float weight=Ease((hit+.78f)/.69f)-Ease((hit-.23f)/1.08f);
            float neck=Ease((hit+.62f)/.62f)-Ease((hit-.24f)/.94f);
            float nod=Ease((hit+.43f)/.43f)-Ease((hit-.36f)/1.04f);
            mat.SetVector("_Pose",new Vector4(weight,neck,nod,presence));
            if(end> -1.25f) ReleaseSparks(feet,end,alpha);

            float charge=Ease((hit+.71f)/.7f);
            float release=Ease((hit+.095f)/.095f);
            float light=(.29f*charge+release)*(1-Ease((hit-.08f)/.66f));
            lights.Draw(0,center+Vector2.up*r*.53f,reach*4.8f,reach*3.94f,0,alpha*light);
            for(int i=1;i<=flies;i++)
            {
                float seed=Mathf.Repeat(i*.41421356f,1);
                float a=i*2.39996f+t*.34f+.34f*Mathf.Sin(i*7.19f+hit*2);
                float cycle=Mathf.Repeat(t*(.37f+.32f*seed)+seed,1);
                float age=hit-.08f*seed;
                float fly=1-Mathf.Exp(-Mathf.Max(0,age)*(3.9f+1.41f*Mathf.Sin(i*4.63f)));
                float drift=Ease((hit-1.02f)/1.15f);
                float leave=Ease((end+.6f-.46f*seed)/1.59f);
                var ray=new Vector2(Mathf.Cos(a),Mathf.Sin(a)*squash);
                var source=body+r*(ray*(.27f+.72f*seed)+Vector2.up*.42f);
                var origin=Vector2.Lerp(source,center+r*(Vector2.up*.54f+ray*.14f),charge);
                var outward=center+r*(ray*Spread*(.66f+1.18f*seed)+Vector2.up*(.22f+.52f*Mathf.Sin(fly*Mathf.PI)));
                var orbit=center+r*(ray*Spread*(.34f+.74f*seed+.42f*leave)+Vector2.up*(.73f*cycle+leave*1.2f));
                var pos=Vector2.Lerp(Vector2.Lerp(origin,outward,fly),orbit,drift);
                pos+=Vector2.up*r*4*fly*(1-fly)*(.16f+.58f*seed);
                float shimmer=.55f+.45f*Mathf.Sin(i+t*(3+seed*4));
                float visibility=Mathf.Lerp(.16f+.84f*Ease((hit+.08f)/.18f),Mathf.Sin(cycle*Mathf.PI)*shimmer,drift);
                float size=r*(.081f+.106f*seed)*(1+.48f*flash);
                if(i%3==0)
                {
                    float flutter=.26f+.74f*Mathf.Abs(Mathf.Cos(8*t+i));
                    lights.Draw(i,pos,size*1.32f,size*.97f*flutter,a+3*t+1.6f*Mathf.Sin(i*7+t*4),
                        alpha*visibility*Ease((age+.045f)/.1f)*(1-drift));
                }
                else lights.Draw(i,pos,size,size,i+t,alpha*visibility*(1-leave));
            }
            lights.Upload();
        }

        // Follow the dissolving edge from the hooves up to the antlers.
        void ReleaseSparks(Vector2 feet,float end,float alpha)
        {
            for(int i=0;i<flies;i++)
            {
                float y=Mathf.Repeat(.618034f*i,1);
                float seed=Mathf.Repeat(.414214f*i,1);
                float age=end+1.09f-.95f*y+.12f*Mathf.Sin(i*8.3f);
                float u=Mathf.Clamp01(age/(.92f+.56f*seed));
                float x=y<.3f ? (i%2==0?.29f:-.31f)+.17f*(seed-.5f)
                    : y<.57f ? seed*1.15f-.59f : .21f+(seed-.5f)*(.44f+.73f*Ease((y-.68f)/.22f));
                x+=u*(.39f*Mathf.Sin(4*u+i)+.42f*(seed-.5f));
                var pos=feet+radius*new Vector2(x,1.64f*y+u*(.63f+.59f*seed));
                float size=radius*(.045f+.075f*seed);
                farewell.Draw(i,pos,size,size,i+u,alpha*Ease(u/.09f)*(1-Ease((u-.21f)/.79f)));
            }
            farewell.Upload();
        }

        void OnDestroy()
        {
            if(grove!=null) Destroy(grove.mesh);
            if(stag!=null) Destroy(stag.mesh);
            if(lights!=null) Destroy(lights.mesh);
            if(farewell!=null) Destroy(farewell.mesh);
            if(rig!=null) Destroy(rig);
            if(mat) Destroy(mat);
        }
    }
}
