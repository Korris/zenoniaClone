using UnityEngine;

namespace ZenoniaProto
{
    // Two batched meshes share the Sanctuary clock and die with the skill.
    public sealed class StarTide : MonoBehaviour
    {
        sealed class Batch
        {
            public readonly Mesh mesh;
            readonly Vector3[] points;
            readonly Color32[] colors;
            readonly Vector3[] uv;
            public Batch(Transform parent, Material mat, int count, int order)
            {
                var go=new GameObject("Tide layer",typeof(MeshFilter),typeof(MeshRenderer));
                go.transform.SetParent(parent,false);
                var renderer=go.GetComponent<MeshRenderer>();
                renderer.sharedMaterial=mat;
                renderer.sortingOrder=order;
                mesh=new Mesh {name="Star Tide"};
                mesh.MarkDynamic();
                go.GetComponent<MeshFilter>().sharedMesh=mesh;
                points=new Vector3[count*4];
                colors=new Color32[count*4];
                uv=new Vector3[count*4];
                int[] indices=new int[count*6];
                for(int i=0;i<count;i++)
                {
                    int n=i*6,v=i*4;
                    indices[n]=v; indices[n+1]=v+2; indices[n+2]=v+1;
                    indices[n+3]=v; indices[n+4]=v+3; indices[n+5]=v+2;
                }
                mesh.vertices=points;
                mesh.triangles=indices;
            }
            public void Tile(int i,float kind,float left=0,float bottom=0,float right=1,float top=1)
            {
                int n=i*4;
                uv[n]=new Vector3(left,bottom,kind);
                uv[n+1]=new Vector3(right,bottom,kind);
                uv[n+2]=new Vector3(right,top,kind);
                uv[n+3]=new Vector3(left,top,kind);
            }
            public void Seal() => mesh.SetUVs(0,uv);
            public void Draw(int i,Vector2 p,float w,float h,float angle,float opacity)
            {
                var axis=new Vector2(Mathf.Cos(angle),Mathf.Sin(angle));
                var dx=axis*(w*.5f);
                var dy=new Vector2(-axis.y,axis.x)*(h*.5f);
                int n=i*4;
                points[n]=p-dx-dy; points[n+1]=p+dx-dy;
                points[n+2]=p+dx+dy; points[n+3]=p-dx+dy;
                colors[n]=colors[n+1]=colors[n+2]=colors[n+3]=new Color(1,1,1,Mathf.Clamp01(opacity));
            }
            public void Upload()
            {
                mesh.vertices=points;
                mesh.colors32=colors;
                mesh.RecalculateBounds();
            }
        }

        ClericLightFx clock;
        Material mat;
        Batch field, air;
        float radius, duration, interval;

        const int Arms=5, Trail=12;
        int drops;

        public static void Attach(ClericLightFx fx,float r,float durationMs,float intervalMs)
        {
            var shader=Resources.Load<Shader>("Shaders/StarTide");
            if(!shader || !shader.isSupported) return;
            var tide=fx.gameObject.AddComponent<StarTide>();
            tide.clock=fx;
            tide.mat=new Material(shader);
            tide.radius=r;
            tide.duration=durationMs*.001f;
            tide.interval=Mathf.Max(.1f,intervalMs*.001f);
            tide.Build();
        }

        void Build()
        {
            drops=clock.Own?66:24;
            field=new Batch(transform,mat,1+Arms*(Trail+1),UltimateFx.GroundFxOrder+2);
            field.Tile(0,0);
            for(int k=0;k<Arms;k++)
            {
                field.Tile(1+k,1);
                for(int j=0;j<Trail;j++) field.Tile(1+Arms+k*Trail+j,2);
            }
            field.Seal();
            air=new Batch(transform,mat,drops+1,FeelConfig.FxOrder-25);
            air.Tile(0,4);
            for(int j=1;j<=drops;j++) air.Tile(j,j%3==0?3:2);
            air.Seal();
        }

        static Vector2 Sea(float a,float d) =>
            new Vector2(Mathf.Cos(a),ClericLightFx.Squash*Mathf.Sin(a))*d;

        void LateUpdate()
        {
            float t=clock.AgeMs*.001f;
            float release=t-interval;
            float ebb=Mathf.SmoothStep(0,1,(t-duration+.28f)/.95f);
            float fade=clock.Dim*Mathf.SmoothStep(0,1,t/.15f)*(1-ebb);
            float phase=Mathf.Repeat(t,interval)/interval;
            float beat=Mathf.Exp(-phase*5);
            float flash=Mathf.Exp(-Mathf.Pow(release/.16f,2));
            float surge=Mathf.SmoothStep(0,1,release/.46f);
            float turn=.32f*t+.52f*ebb;
            float r=radius*(1-.83f*ebb);
            Vector2 center=clock.Anchor;
            mat.SetVector("_Tide",new Vector4(t,phase,release,ebb));
            field.Draw(0,center,r*2.48f,r*2.48f*ClericLightFx.Squash,0,fade);
            // Five pearls sink into the pool and re-emerge as starfish on the crest.
            for(int k=0;k<Arms;k++)
            {
                float a=turn+k*Mathf.PI*2/Arms+Mathf.PI*.5f;
                float size=r*(.29f+.065f*beat)*surge;
                field.Draw(k+1,center+Sea(a,r*(.86f+.04f*beat)*surge),size,size*.94f,a-1.57f,fade);
                for(int j=0;j<Trail;j++)
                {
                    float u=t-j*.024f;
                    float drawIn=Mathf.SmoothStep(0,1,u/interval);
                    float outflow=Mathf.SmoothStep(0,1,(u-interval)/.46f);
                    float d=1.04f-.98f*drawIn+.87f*outflow;
                    float angle=a-3.6f*(1-drawIn)-.033f*j+.59f*outflow;
                    float pearl=r*(1-j/(float)Trail)*Mathf.Lerp(.20f,.084f,outflow);
                    field.Draw(1+Arms+k*Trail+j,center+Sea(angle,r*d),pearl,pearl,0,fade*(1-j*.065f));
                }
            }
            air.Draw(0,center+Vector2.up*r*.22f,3.5f*r,2.8f*r,turn,fade*flash);
            for(int j=1;j<=drops;j++)
            {
                float seed=Mathf.Repeat(j*.618034f,1);
                float a=j*2.399963f+turn;
                float age=release-.19f*seed;
                float arc=Mathf.Clamp01(age/(.65f+.57f*seed));
                float loop=Mathf.Repeat(t*.83f+seed,1);
                float spray=1-Mathf.SmoothStep(0,1,(age-1.23f)/.25f);
                float height=Mathf.Lerp(.63f*loop,4*arc*(1-arc)*(.55f+seed),spray);
                float distance=Mathf.Lerp(.64f+.32f*seed,arc*(.76f+.58f*seed),spray);
                float alpha=Mathf.Lerp(Mathf.Sin(Mathf.PI*loop)*.69f,Mathf.Sin(Mathf.PI*arc),spray);
                float size=radius*(.046f+.08f*seed)*(1+.36f*spray);
                var pos=center+Sea(a,r*distance)+Vector2.up*radius*(height+ebb*.93f);
                air.Draw(j,pos,size,size*(1+.43f*spray),.3f*Mathf.Cos(a),fade*alpha);
            }
            field.Upload();
            air.Upload();
        }

        void OnDestroy()
        {
            if(field!=null) Destroy(field.mesh);
            if(air!=null) Destroy(air.mesh);
            if(mat) Destroy(mat);
        }
    }
}
