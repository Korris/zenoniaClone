using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    internal sealed partial class SunshoreSoftLife
    {
        sealed class Animal
        {
            public Vector2 Home, Pos;
            public SpriteRenderer Body, Shadow, Wings;
            public float Phase, Flight, Cooldown;
        }

        const string BeachArt = "SoftCel/Sprites/props/beach-a/";
        readonly List<Animal> crabs = new List<Animal>(), gulls = new List<Animal>(), butterflies = new List<Animal>();
        readonly List<Animal> schools = new List<Animal>();
        readonly Sprite[] fish = new Sprite[3], wings = new Sprite[3];
        Sprite perch, glide;
        bool reportFlight, reportEscape;
        TileMapBase beach;

        Animal Place(Sprite s, Vector2 home, float size, float phase)
        {
            var a = new Animal { Home=home, Pos=home, Phase=phase };
            a.Body = Add("Coast wildlife",s,GameConfig.OrderBase(home.y)+1);
            a.Body.transform.localScale = Vector3.one * (size / s.bounds.size.x);
            a.Shadow = Add("Wildlife shade",ProceduralSprites.Shadow(), GameConfig.GroundOrder+4);
            a.Shadow.transform.localScale = new Vector3(size*.84f,size*.48f,1);
            a.Shadow.color = new Color(.34f,.19f,.16f,.28f);
            return a;
        }

        static bool Apart(List<Animal> list, Vector2 p, float gap)
        {
            foreach (var a in list) if ((p-a.Home).sqrMagnitude < gap*gap) return false;
            return true;
        }

        bool Sand(Vector2 p) => Surface(p)==1 && beach != null &&
            beach.CharAt(Mathf.FloorToInt(p.x/T),Mathf.FloorToInt((GameConfig.MapH-p.y)/T))=='g';

        void BuildWildlife()
        {
            beach = MapRegistry.Current as TileMapBase;
            BuildBoulders();
            reportFlight = reportEscape = logSand;
            var red = Art(BeachArt+"crabRed");
            var blue = Art(BeachArt+"crabBlue");
            var gold = Art(BeachArt+"butterflyYellow");
            var sky = Art(BeachArt+"butterflyBlue");
            perch = Art(BeachArt+"seagullStand");
            glide = Art(BeachArt+"seagullSit");
            if (!red || !blue || !gold || !sky || !perch || !glide || !stones[4]) return;
            var rock = stones[4];
            for (int i=0; i<3; i++)
            {
                float flap = i-1;
                fish[i] = Silhouette(64,32,(x,y) => {
                    float tail = Mathf.Clamp01((-x-.34f)*1.65f);
                    y -= flap * tail*tail*.28f;
                    return Oval(x-.14f,y,.68f,.50f) + (x < -.36f && x > -.95f && Mathf.Abs(y)<tail*.59f ? 1:0)
                        + Oval(x+.06f,y-.6f*x,.24f,.68f);
                });
                wings[i] = Silhouette(80,48,(x,y) => {
                    float u = Mathf.Abs(x);
                    float ridge = flap * u*.78f + .22f*Mathf.Sin(Mathf.PI*u);
                    return Mathf.Clamp01(20*(.22f*(1-u*u)-Mathf.Abs(y-ridge)));
                });
            }
            // Anchor to the same world locations regardless of where the camera starts.
            var rng = new System.Random(735);
            int cols = GameConfig.TilesW, rows = GameConfig.TilesH;
            for (int y=3; y<rows-3; y+=3)
            for (int x=2; x<cols-2; x++)
            {
                var p = new Vector2((x+.5f)*T,GameConfig.MapH-(y+.5f)*T);
                if (!Sand(p) || SeaLight(p) <= 0) continue;
                float phase = (float)rng.NextDouble()*6.28f;
                if ((y%9==6 || y==51) && Apart(gulls,p,190) && Apart(crabs,p,45) && Sand(p+Vector2.right*9) && Sand(p-Vector2.right*9))
                {
                    if (reportFlight) Debug.Log($"[Sunshore] Gull perch {x},{y}");
                    var stone = Add("Gull perch",rock,GameConfig.OrderBase(p.y));
                    stone.transform.position = p;
                    stone.transform.localScale = Vector3.one*(18/rock.bounds.size.x);
                    var bird = Place(perch,p,10.5f,phase);
                    bird.Wings = Add("Gull wings",wings[0],FeelConfig.FxOrder-106);
                    bird.Wings.transform.localScale = Vector3.one*.25f;
                    bird.Wings.color = new Color(.93f,.89f,.84f,1);
                    gulls.Add(bird);
                }
                else if (Apart(crabs,p,123) && Apart(gulls,p,64))
                    crabs.Add(Place(crabs.Count%3==2 ? blue:red,p,9,phase));
            }
            foreach (var p in SunshoreGroundCover.DetailAnchors())
            {
                if (!p.Type.StartsWith("sscWildflower",System.StringComparison.Ordinal)) continue;
                Vector2 f = new Vector2(p.X*T,GameConfig.MapH-p.Y*T);
                if (!Apart(butterflies,f,105)) continue;
                butterflies.Add(Place(butterflies.Count%2==0 ? gold:sky,f,6.2f,(float)rng.NextDouble()*6.28f));
            }
            // One small school per broad stretch of coastal water, clear of rocks.
            for (int y=5; y<rows-2; y+=4)
            for (int x=3; x<cols-2; x+=2)
            {
                Vector2 p = new Vector2((x+.5f)*T,GameConfig.MapH-(y+.5f)*T);
                if (Surface(p)!=2 || !Apart(schools,p,185)) continue;
                bool deep=true, coast=false;
                foreach (var d in ShoreDirections)
                {
                    if (Surface(p+d*38)!=2) deep=false;
                    if (Surface(p+d*80)==1) coast=true;
                }
                if (!deep || !coast) continue;
                float phase = (float)rng.NextDouble()*6.28f;
                for (int k=0; k<5; k++)
                {
                    var a = new Animal { Home=p, Phase=phase };
                    a.Body = Add("Reef fish",fish[1],GameConfig.GroundOrder+1);
                    a.Body.transform.localScale=Vector3.one*((8.5f-k*.52f)/64);
                    schools.Add(a);
                }
            }
            Debug.Log($"[Sunshore] wildlife: {crabs.Count} crabs, {gulls.Count} gulls, {butterflies.Count} butterflies, {schools.Count/5} schools");
        }

        static bool Visible(Animal a, Vector2 center, Vector2 range)
        {
            Vector2 d = a.Home-center;
            bool near = Mathf.Abs(d.x)<range.x && Mathf.Abs(d.y)<range.y;
            if (!near)
            {
                if (a.Body.enabled) a.Body.enabled=false;
                if (a.Shadow && a.Shadow.enabled) a.Shadow.enabled=false;
                if (a.Wings && a.Wings.enabled) a.Wings.enabled=false;
                return false;
            }
            a.Body.enabled=true;
            if (a.Shadow) a.Shadow.enabled=true;
            return true;
        }

        void Scuttle(Animal a, Vector2 hero, float t, float dt)
        {
            Vector2 away = a.Pos-hero;
            bool flee = away.sqrMagnitude<38*38;
            Vector2 dest = flee ? a.Pos + away.normalized * 18 :
                a.Home + new Vector2(10*Mathf.Sin(t*.7f),4*Mathf.Sin(t*1.7f));
            float speed = flee ? 34 : Mathf.Sin(t*2)>-.25f ? 6:0;
            Vector2 next=Vector2.MoveTowards(a.Pos,dest,dt*speed);
            if (!Sand(next) || (next-a.Home).sqrMagnitude>50*50)
                next=Vector2.MoveTowards(a.Pos,a.Home,dt*5);
            bool moving = (next-a.Pos).sqrMagnitude>.00001f && Sand(next);
            if (moving)
            {
                if (flee && reportEscape) { Debug.Log("[Sunshore] crab fleeing"); reportEscape=false; }
                a.Body.flipX=next.x<a.Pos.x;
                a.Pos=next;
            }
            a.Body.transform.position=a.Pos+Vector2.up*(3.3f+(moving ? .46f*Mathf.Abs(Mathf.Sin(t*19)) : 0));
            a.Body.transform.localRotation=Quaternion.Euler(0,0,moving?4*Mathf.Sin(t*19):0);
            a.Body.sortingOrder=GameConfig.OrderBase(a.Pos.y)+1;
            a.Shadow.transform.position=a.Pos;
        }

        void Fly(Animal a, Vector2 hero, float t, float dt)
        {
            float distance=(hero-a.Home).magnitude;
            if (a.Flight==0 && distance<44 && Time.time>=a.Cooldown)
            {
                a.Flight=.001f;
                if (reportFlight) { Debug.Log("[Sunshore] gull taking flight"); reportFlight=false; }
            }
            if (a.Flight>0)
            {
                a.Flight+=dt;
                if (a.Flight>=4 && distance<55) a.Flight=4;
                if (a.Flight>=6) { a.Flight=0; a.Cooldown=Time.time+3; }
            }
            bool flying=a.Flight>0;
            float u=Mathf.Clamp01(Mathf.Min(a.Flight,6-a.Flight)*.5f);
            float alpha=1-Mathf.SmoothStep(0,1,Mathf.InverseLerp(.73f,1,u));
            float arc=Mathf.Sin(u*1.57f);
            Vector2 p=a.Home+new Vector2(-86*u,14*u);
            a.Body.sprite=flying?glide:perch;
            a.Body.flipX=flying?a.Flight>4:Mathf.Sin(.54f*t)<0;
            a.Body.sortingOrder=flying?FeelConfig.FxOrder-105:GameConfig.OrderBase(a.Home.y)+2;
            a.Body.transform.position=p+Vector2.up*(10+47*arc+.28f*Mathf.Sin(t*4));
            a.Body.color=new Color(1,.98f,.94f,alpha);
            a.Wings.enabled=flying;
            if (flying)
            {
                a.Wings.sprite=wings[1+Mathf.RoundToInt(Mathf.Sin(t*21))];
                a.Wings.transform.position=a.Body.transform.position+Vector3.up*1.3f;
                a.Wings.color=new Color(.88f,.87f,.89f,alpha);
            }
            a.Shadow.transform.position=p+Vector2.right*(3+18*arc);
            a.Shadow.color=new Color(.32f,.2f,.16f,alpha*(.28f-.17f*arc));
        }

        void TickWildlife(Camera camera)
        {
            float t=Time.time, dt=Mathf.Min(Time.deltaTime,.08f);
            Vector2 center=camera.transform.position;
            Vector2 range=new Vector2(camera.aspect,1)*camera.orthographicSize+Vector2.one*60;
            Vector2 hero=tracking ? previous : new Vector2(-1000,-1000);
            foreach (var a in crabs) if (Visible(a,center,range)) Scuttle(a,hero,t+a.Phase,dt);
            foreach (var a in gulls) if (Visible(a,center,range+Vector2.one*50)) Fly(a,hero,t+a.Phase,dt);
            foreach (var a in butterflies)
            {
                if (!Visible(a,center,range)) continue;
                float s=t+a.Phase;
                var pos=a.Home+new Vector2(11*Mathf.Sin(s)+VisualPresetManager.Wind*4,6*Mathf.Sin(2*s));
                a.Shadow.transform.position=pos;
                a.Shadow.color=new Color(.32f,.2f,.16f,.14f);
                a.Body.transform.position=pos+Vector2.up*(14+3*Mathf.Sin(3*s));
                a.Body.sortingOrder=GameConfig.OrderBase(pos.y)+11;
                a.Body.transform.localScale=new Vector3(.22f+.78f*Mathf.Abs(Mathf.Cos(13*s)),1,1)*(6.2f/a.Body.sprite.bounds.size.x);
                a.Body.transform.rotation=Quaternion.Euler(0,0,21*Mathf.Sin(3*s));
            }
            for (int i=0;i<schools.Count;i++)
            {
                var a=schools[i];
                if (!Visible(a,center,range)) continue;
                int k=i%5;
                float s=t*.46f+a.Phase-k*.24f;
                float spread=(k%2==0?1:-1)*k*2;
                var pos=a.Home+new Vector2((25+spread)*Mathf.Cos(s),(17+spread)*Mathf.Sin(s));
                var dir=new Vector2(-(25+spread)*Mathf.Sin(s),(17+spread)*Mathf.Cos(s)).normalized;
                var r=a.Body;
                r.enabled=Surface(pos)==2 && Surface(pos+dir*5)==2 && Surface(pos-dir*5)==2;
                r.sprite=fish[1+Mathf.RoundToInt(Mathf.Sin(t*12+k))];
                r.transform.position=pos;
                r.transform.rotation=Quaternion.Euler(0,0,Mathf.Atan2(dir.y,dir.x)*Mathf.Rad2Deg);
                r.color=new Color(.025f,.29f,.38f,.36f+.08f*Mathf.Sin(s));
            }
        }

        void ResetWildlife()
        {
            foreach (var a in crabs) a.Pos=a.Home;
            foreach (var a in gulls) a.Flight=a.Cooldown=0;
        }
    }
}
