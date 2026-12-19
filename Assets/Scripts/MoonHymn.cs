using UnityEngine;

namespace ZenoniaProto
{
    internal sealed class SanctuaryBatch
    {
        public readonly Mesh mesh;
        readonly Vector3[] points;
        readonly Color32[] colors;
        readonly Vector3[] uv;
        public SanctuaryBatch(Transform parent, Material mat, int count, int order)
        {
            var go=new GameObject("Sanctuary layer",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=mat;
            renderer.sortingOrder=order;
            mesh=new Mesh {name="Sanctuary quads"};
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

    public sealed class MoonHymn : MonoBehaviour
    {
        ClericLightFx clock;
        Material mat;
        SanctuaryBatch floor, wings, sky;
        const int Plumes=24;
        float radius, duration, interval;
        int stars;

        public static void Attach(ClericLightFx fx,float radius,float durationMs,float intervalMs)
        {
            var shader=Resources.Load<Shader>("Shaders/MoonHymn");
            if(!shader || !shader.isSupported)
            {
                ButtercupBloom.Attach(fx,radius,durationMs,intervalMs);
                return;
            }
            var hymn=fx.gameObject.AddComponent<MoonHymn>();
            hymn.clock=fx;
            hymn.radius=radius;
            hymn.duration=durationMs*.001f;
            hymn.interval=Mathf.Max(.1f,intervalMs*.001f);
            hymn.mat=new Material(shader);
            hymn.Build();
        }

        void Build()
        {
            stars=clock.Own?64:24;
            floor=new SanctuaryBatch(transform,mat,1,UltimateFx.GroundFxOrder+2);
            floor.Tile(0,0);
            floor.Seal();
            wings=new SanctuaryBatch(transform,mat,Plumes*2+1,GameConfig.OrderBase(clock.Anchor.y)-2);
            wings.Tile(0,1);
            for(int i=1;i<=Plumes*2;i++) wings.Tile(i,2);
            wings.Seal();
            sky=new SanctuaryBatch(transform,mat,stars+1,FeelConfig.FxOrder-25);
            sky.Tile(0,4);
            for(int i=1;i<=stars;i++) sky.Tile(i,i%6==0?2:3);
            sky.Seal();
        }

        static float Ease(float t) => Mathf.SmoothStep(0,1,t);

        void LateUpdate()
        {
            float t=clock.AgeMs*.001f;
            float tail=t-duration;
            float phase=Mathf.Repeat(t,interval)/interval;
            float beat=Mathf.Exp(-phase*5);
            float open=Ease((t-.14f)/.86f);
            float burst=Mathf.Exp(-Mathf.Pow((t-interval)/.18f,2));
            float lift=Ease((t-.62f)/.56f);
            float quiet=Ease((t-1.59f)/1.15f);
            float fade=clock.Dim*Ease(t/.18f);
            float r=radius;
            Vector2 center=clock.Anchor;
            mat.SetVector("_Hymn",new Vector4(t,phase,burst,tail));
            float diameter=r*(1.62f+.68f*open+.14f*burst);
            floor.Draw(0,center,diameter,diameter*ClericLightFx.Squash,0,fade*(1-Ease((tail+.27f)/.69f)));
            floor.Upload();

            // Each tier fans from the same shoulder, short coverts above long quills.
            float span=(.36f+.64f*open)*(1-.44f*quiet+.055f*beat);
            Vector2 heart=center+Vector2.up*r*(.38f+.07f*lift);
            float wingAlpha=fade*(1-.48f*quiet)*(1-Ease((tail+.42f)/.78f));
            float crown=r*(.55f+.18f*open+.04f*beat);
            wings.Draw(0,center+Vector2.up*r*(.89f+.25f*open+.036f*Mathf.Sin(t*3)),crown,crown,0,wingAlpha);
            for(int j=0;j<Plumes;j++)
            {
                int tier=j/8;
                float u=(j%8)/7f;
                float angle=1.42f-open*(.68f+1.05f*u)+.09f*Mathf.Sin(3*t+u*2)+.17f*tier;
                float length=r*span*(1.85f-.71f*u-.42f*tier);
                float width=r*span*(.31f-.046f*tier+.04f*u);
                for(int side=0;side<2;side++)
                {
                    float sign=side==0?-1:1;
                    var dir=new Vector2(sign*Mathf.Cos(angle),Mathf.Sin(angle));
                    var root=heart+new Vector2(sign*.11f,.11f*tier-.14f*u)*r*span;
                    wings.Draw(1+j*2+side,root+dir*length*.5f,length,width*sign,
                        Mathf.Atan2(dir.y,dir.x),wingAlpha);
                }
            }
            wings.Upload();

            sky.Draw(0,heart,3.9f*r,3.1f*r,0,fade*burst);
            for(int i=1;i<=stars;i++)
            {
                float seed=Mathf.Repeat(i*.618034f,1);
                float a=i*2.399963f+t*.41f;
                float loop=Mathf.Repeat(t*(.42f+.14f*seed)+seed,1);
                float fly=Ease((t-.86f-.2f*seed)/.92f);
                float end=Ease((tail+.46f-.28f*seed)/1.56f);
                float dist=Mathf.Lerp(1.2f,.12f,open)+fly*(.68f+.66f*seed);
                float h=.54f*Mathf.Sin(fly*Mathf.PI)+.36f;
                dist=Mathf.Lerp(dist,.46f+.61f*seed,quiet);
                h=Mathf.Lerp(h,loop*.82f,quiet);
                Vector2 pos=center+r*new Vector2(Mathf.Cos(a)*(dist+end*.42f),
                    Mathf.Sin(a)*dist*.64f+h+end*.97f);
                bool feather=i%6==0;
                float size=r*(feather?.24f:.055f+.12f*seed)*(1+.38f*burst);
                float brightness=Mathf.Lerp(.94f,.72f*Mathf.Sin(loop*Mathf.PI),quiet);
                sky.Draw(i,pos,size,feather?size*.35f:size,feather?a+t:.18f*Mathf.Sin(i+t),
                    fade*brightness*(1-end)*(feather?lift:1));
            }
            sky.Upload();
        }

        void OnDestroy()
        {
            if(floor!=null) Destroy(floor.mesh);
            if(wings!=null) Destroy(wings.mesh);
            if(sky!=null) Destroy(sky.mesh);
            if(mat) Destroy(mat);
        }
    }
}
