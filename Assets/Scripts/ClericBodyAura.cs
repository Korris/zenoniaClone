using UnityEngine;

namespace ZenoniaProto
{
    // Shared geometry and material. Each wearer supplies its own time, fades and hit response.
    internal sealed class ClericBodyAura
    {
        static Material material;
        static Mesh frontMesh, rearMesh;
        static readonly int State=Shader.PropertyToID("_Aura");
        readonly MaterialPropertyBlock properties=new MaterialPropertyBlock();
        readonly MeshRenderer front, rear;

        public static ClericBodyAura Create(Transform parent)
        {
            if(!material)
            {
                var shader=Resources.Load<Shader>("Shaders/ClericBodyAura");
                if(!shader || !shader.isSupported) return null;
                material=new Material(shader);
            }
            if(!frontMesh) frontMesh=MakeMesh(false);
            if(!rearMesh) rearMesh=MakeMesh(true);
            return new ClericBodyAura(parent);
        }

        ClericBodyAura(Transform parent)
        {
            front=Layer(parent,frontMesh);
            rear=Layer(parent,rearMesh);
        }

        // Split each curved surface at the silhouette so the actor occludes its far side.
        static Mesh MakeMesh(bool rear)
        {
            // The ward needs intermediate latitudes for its curved profile.
            const int segments=48, rows=12, stride=segments+1;
            var pos=new Vector3[stride*(rows+3)];
            var uv=new Vector3[pos.Length];
            var indices=new int[6*segments*(rows+1)];
            int n=0;
            for(int layer=0;layer<2;layer++)
            {
                int bands=layer==0?1:rows;
                for(int row=0;row<=bands;row++)
                for(int k=0;k<=segments;k++)
                {
                    int v=(row+2*layer)*stride+k;
                    float angle=(rear?0:Mathf.PI)+Mathf.PI*k/segments;
                    pos[v]=new Vector3(Mathf.Cos(angle),Mathf.Sin(angle),0);
                    uv[v]=new Vector3(angle,2f*row/bands-1,layer);
                    if(k==segments || row==bands) continue;
                    indices[n++]=v; indices[n++]=v+1; indices[n++]=v+stride;
                    indices[n++]=v+stride; indices[n++]=v+1; indices[n++]=v+stride+1;
                }
            }
            var mesh=new Mesh{name="Cleric aura",vertices=pos,triangles=indices};
            mesh.SetUVs(0,uv);
            mesh.bounds=new Bounds(Vector3.up*14,new Vector3(50,42,2));
            return mesh;
        }

        static MeshRenderer Layer(Transform parent,Mesh mesh)
        {
            var go=new GameObject("Body aura",typeof(MeshFilter),typeof(MeshRenderer));
            go.transform.SetParent(parent,false);
            go.GetComponent<MeshFilter>().sharedMesh=mesh;
            var renderer=go.GetComponent<MeshRenderer>();
            renderer.sharedMaterial=material;
            renderer.enabled=false;
            return renderer;
        }

        static readonly int Arrival=Shader.PropertyToID("_Arrival");
        float goldAt=-10f, blueAt=-10f;

        public void Arrive(float time,bool attack)
        {
            if(attack) goldAt=time;
            else blueAt=time;
        }

        public void Lay(Vector2 feet,int order,float time,float attack,float defense,float hit)
        {
            front.enabled=rear.enabled=FeelConfig.FxOn && (attack>.001f || defense>.001f);
            if(!front.enabled) return;
            rear.transform.position=front.transform.position=feet;
            rear.sortingOrder=order-3;
            front.sortingOrder=order+8;
            properties.SetVector(Arrival,new Vector4(time-goldAt,time-blueAt,0,0));
            properties.SetVector(State,new Vector4(time,attack,defense,hit));
            front.SetPropertyBlock(properties);
            rear.SetPropertyBlock(properties);
        }
    }
}
