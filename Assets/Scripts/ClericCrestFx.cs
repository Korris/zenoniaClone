using UnityEngine;

namespace ZenoniaProto
{
    // One performance per caster. The attack pulse is shared by the party.
    public sealed class ClericCrestFx : MonoBehaviour
    {
        ClericLightFx clock;
        Material material;
        SanctuaryBatch floor, rear, light;
        const int Sparks = 42;
        const int PerHero = 16;
        HeroController[] receivers;
        const float FirstClash = .52f, SecondClash = .96f;

        public static bool Attach(ClericLightFx fx, bool attack, System.Collections.Generic.List<HeroController> targets)
        {
            var shader = Resources.Load<Shader>("Shaders/ClericCrest");
            var art = Resources.Load<Texture2D>(attack ? "Sprites/cleric-starlight" : "Sprites/cleric-rites");
            var motif = Resources.Load<Texture2D>(attack ? "Sprites/cleric-blade" : "Sprites/cleric-prism");
            if (!shader || !shader.isSupported || !art || !motif) return false;
            var rite = fx.gameObject.AddComponent<ClericCrestFx>();
            rite.clock = fx;
            rite.material = new Material(shader) { mainTexture = art };
            rite.material.SetTexture("_Motif", motif);
            if (attack) rite.BuildStars(targets);
            else rite.BuildGlass();
            return true;
        }

        void BuildGlass()
        {
            for (int p = 0; p < 3; p++) // the panes break one by one, not fade
            {
                int pane = p;
                clock.At(ClericAegisGlassShatter.BreakSec[pane] * 1000f, f => ClericAegisGlassShatter.Play(f.Anchor, f.Dim, pane));
            }
            floor = new SanctuaryBatch(transform, material, 1, UltimateFx.GroundFxOrder + 4);
            rear = new SanctuaryBatch(transform, material, 6, UltimateFx.GroundFxOrder + 5);
            light = new SanctuaryBatch(transform, material, Sparks + 7, UltimateFx.GroundFxOrder + 6);
            for (int i = 0; i < 3; i++)
            {
                rear.Tile(i, 6);
                rear.Tile(i + 3, i == 1 ? 2 : 3);

            }
            floor.Tile(0, 4);
            for (int i = 0; i < 7; i++) light.Tile(i, 8);
            for (int i = 0; i < Sparks; i++) light.Tile(i + 7, i%3 == 0 ? 9 : 10 + i%2);
            floor.Seal();
            rear.Seal();
            light.Seal();
        }

        void BuildStars(System.Collections.Generic.List<HeroController> targets)
        {
            receivers = targets.ToArray();
            clock.At(FirstClash * 1000f, f => GameSfx.Play("cleric/strike-a", .68f * f.Dim, 0f));
            clock.At(SecondClash * 1000f, f => GameSfx.Play("cleric/strike-b", .83f * f.Dim, 0f));
            floor = new SanctuaryBatch(transform, material, 2, UltimateFx.GroundFxOrder + 4);
            floor.Tile(0,12);
            floor.Tile(1,17);
            floor.Seal();
            rear = new SanctuaryBatch(transform,material,2+receivers.Length,UltimateFx.GroundFxOrder + 6);
            rear.Tile(0,13);
            rear.Tile(1,13);
            for(int i=0;i<receivers.Length;i++) rear.Tile(i+2,16);
            rear.Seal();
            light = new SanctuaryBatch(transform, material, Sparks + receivers.Length*PerHero, FeelConfig.FxOrder - 24);
            for(int j=0;j<Sparks;j++) light.Tile(j,j==0 ? 6 : j<3 ? 9 : 7);
            for(int i=0;i<receivers.Length;i++)
            {
                int block=Sparks+i*PerHero;

                for(int j=0;j<14;j++) light.Tile(block+j,j==0 ? 6 : j==2 ? 7 : j%4==0 ? 11 : 9);
                light.Tile(block+14,14);
                light.Tile(block+15,15);
            }
            light.Seal();
        }

        static float Ease(float t) => Mathf.SmoothStep(0, 1, t);
        void LateUpdate()
        {
            float t = clock.AgeMs * .001f;
            material.SetFloat("_Age", t);
            if (receivers != null)
                Stars(clock.Anchor, t, clock.Dim);
            else
            {

                Glass(clock.Anchor, t, clock.Dim*(1-Ease((t-2.04f)/.78f)));

            }
            rear.Upload();
            floor.Upload();
            light.Upload();
            if (t > 2.83f) enabled = false;
        }

        void Stars(Vector2 origin,float t,float alpha)
        {
            float opening=Ease(t/.43f);
            float reveal=Ease(t/.29f);
            float fade=1-Ease((t-1.29f)/.51f);
            float beat=t<SecondClash ? t-FirstClash : t-SecondClash;
            bool final=t>=SecondClash;
            float strike=beat<0 ? 0 : (final ? 1 : .73f)*(1-Ease(beat/.18f));
            // The first blow springs fully apart. The second settles into a crossed pose.
            float swing=Ease((t-.28f)/.27f)*(1-Ease((t-.56f)/.18f))
                       +Ease((t-.74f)/.25f)-.28f*Ease((t-1f)/.11f)+.28f*Ease((t-1.11f)/.21f);
            float angle=Mathf.Lerp(1.32f,.62f,swing);
            float reach=Mathf.Lerp(40,10,swing);
            float length=Mathf.Lerp(68,99,swing)*(.72f+.28f*reveal);
            var center=origin+Vector2.up*(40+14*reveal+3*Mathf.Sin(t*5));
            for(int blade=0;blade<2;blade++)
            {
                float dir=blade==0 ? 1 : -1;
                rear.Draw(blade,center-Vector2.right*(dir*reach),dir*length,length/3,dir*angle,alpha*reveal*fade);
            }
            var source=origin+Vector2.up*(final ? 65 : 68);
            floor.Draw(0,origin,88*opening,42*opening,0,alpha*(1-Ease((t-1.04f)/.9f)));
            float wave=Mathf.Clamp01((t-SecondClash)/.72f);
            float span=206*(1-(1-wave)*(1-wave));
            floor.Draw(1,origin,span,span*.51f,0,alpha*Ease(wave*8)*(1-Ease((wave-.54f)/.46f)));

            light.Draw(0,source,82,77,0,alpha*strike*.8f);
            light.Draw(1,source,139,17,.025f,alpha*strike);
            light.Draw(2,source,41,65,t*.4f,alpha*strike);
            for(int i=3;i<Sparks;i++)
            {
                float u=Mathf.Clamp01(beat/((final ? .31f : .18f)+.004f*i));
                float a=i*2.4f+(final ? 0 : .68f);
                var p=source+new Vector2(Mathf.Cos(a),Mathf.Sin(a)*.62f)*Mathf.Sqrt(u)*(28+i);
                light.Draw(i,p,16*(1-u),2.4f,a,alpha*Mathf.Sin(u*Mathf.PI));
            }
            for(int i=0;i<receivers.Length;i++)
            {
                int n=Sparks+i*PerHero;
                var hero=receivers[i];
                float opacity=hero && !hero.IsDead ? alpha : 0;
                Vector2 dest=hero ? hero.Position+Vector2.up*10 : origin;
                float side=dest.x<origin.x ? -1 : 1;
                float hit=t-1.22f;
                float impact=hit>=0 ? 1-Ease(hit/.4f) : 0;
                light.Draw(n,dest,48,37,0,opacity*impact*.63f);
                light.Draw(n+1,dest,24,21,0,opacity*impact);
                float aura=opacity*Ease(hit/.19f)*(1-Ease((hit-.82f)/.71f));
                var waist=dest+Vector2.up*(2+2*Mathf.Sin(hit*6));
                float tilt=.095f*Mathf.Sin(hit*5);
                rear.Draw(i+2,waist,43,30,tilt,aura);
                light.Draw(n+15,waist,43,30,tilt,aura);
                light.Draw(n+14,dest+Vector2.up*(35+3*Ease(hit/.36f)),31,31,0,aura);
                float rise=Ease(hit/.51f);
                light.Draw(n+2,dest+new Vector2(side*7,32*rise-7),28,6,-side*1.29f,
                    opacity*Mathf.Sin(rise*Mathf.PI));
                for(int j=3;j<14;j++)
                {
                    float u=Mathf.Clamp01(hit/(.95f+.043f*j));
                    float a=j*2.4f+u*1.4f;
                    var offset=new Vector2(Mathf.Cos(a)*24,Mathf.Sin(a)*17+19)*Mathf.Sqrt(u);
                    light.Draw(n+j,dest+offset,3+j%6,8+j%5,a-u,opacity*Mathf.Sin(u*Mathf.PI));
                }
            }
        }
        void Glass(Vector2 origin, float t, float alpha)
        {
            for (int i = 0; i < 3; i++)
            {
                float pane = 1f - Mathf.Clamp01((t - ClericAegisGlassShatter.BreakSec[i]) / .08f); // shattered: gone in 80 ms, the shards take over
                bool main = i == 1;
                float rise = Ease((t-(main?0:.22f))/.85f);
                float w = main ? 60 : 37, h = main ? 80 : 65;
                var foot = origin + new Vector2((i-1)*(55-6*rise), 9 + 7*rise);
                var center = foot + Vector2.up*(h*.5f);
                rear.Draw(i, center, w*2, h*1.6f, 0, alpha*pane*rise*.69f);
                rear.Draw(i+3, center, w, h, 0, alpha*pane*rise*.94f);

            }
            float sun=Ease((t-.53f)/.68f);
            floor.Draw(0,origin+Vector2.up*2,213,75,0,alpha*sun);
            for (int i = 0; i < 7; i++)
            {
                float lane=(i-3)/3f;
                var p = origin + new Vector2(lane*65, 34);
                light.Draw(i,p,i%2==0?36:17,120,-lane*.52f,alpha*sun*.88f);
            }
            for (int i = 0; i < Sparks; i++)
            {
                float u = Ease((t-.013f*i)/.76f);
                float x = 61*Mathf.Sin(i*7.7f);
                float y = 19 + 52*Mathf.Abs(Mathf.Cos(i*4.1f));
                float drift = Ease((t-1.72f)/1.14f);
                var p = origin + new Vector2(x*(1.6f-.6f*u+.35f*drift), y*u-23*drift);
                float s = (4+i%6)*(1-.55f*u+.48f*drift);
                light.Draw(7+i,p,s,s*1.6f,i+t*2,alpha*Ease(t*4)*(.62f+.38f*Mathf.Sin(i+7*t)));
            }
        }

        void OnDestroy()
        {
            if (floor != null) Destroy(floor.mesh);
            if (rear != null) Destroy(rear.mesh);
            if (light != null) Destroy(light.mesh);
            if (material) Destroy(material);
        }
    }
}
