using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    internal sealed partial class SunshoreSoftLife
    {
        readonly List<SpriteRenderer> foreground = new List<SpriteRenderer>();
        Transform animeRoot;
        Material tide;
        Material stoneInk;
        readonly Dictionary<SpriteRenderer,Material> paintedRocks = new Dictionary<SpriteRenderer,Material>();
        static readonly int FocusId=Shader.PropertyToID("_Focus");

        void TickDepth(Camera cam)
        {
            bool active=VisualPresetManager.AnimeLight;
            if(active && !animeRoot)
            {
                animeRoot=new GameObject("F7 coastal depth").transform;
                animeRoot.SetParent(painted,false);
                var shader = Resources.Load<Shader>("Shaders/SunshoreStone");
                if (shader && shader.isSupported)
                {
                    stoneInk = new Material(shader);
                    owned.Add(stoneInk);
                    foreach (var rock in paintedRocks.Keys) rock.sharedMaterial = stoneInk;
                }
                BuildTide();
                BuildBanks();
                Debug.Log($"[Sunshore] F7 detail layers={animeRoot.childCount}, tide={tide!=null}");
            }
            if(!animeRoot) return;
            if(animeRoot.gameObject.activeSelf!=active)
            {
                animeRoot.gameObject.SetActive(active);
                if (stoneInk)
                    foreach (var rock in paintedRocks)
                        if (rock.Key) rock.Key.sharedMaterial = active ? stoneInk : rock.Value;
                nextCloud=0;
            }
            if(!active || !tide) return;
            var hero=GameSession.Hero;
            Vector2 focus=hero ? hero.Position : (Vector2)cam.transform.position;
            // Keep the actor readable even on the near side of a raised bank.
            foreach(var r in foreground)
            {
                if(!r.isVisible) continue;
                var b=r.bounds;
                bool overlap=Mathf.Abs(b.center.x-focus.x)<b.extents.x+5 &&
                    focus.y>r.transform.position.y && focus.y<b.max.y+4;
                Color c=r.color;
                c.a=Mathf.MoveTowards(c.a,overlap ? .34f : 1f,Time.deltaTime*6);
                r.color=c;
            }
            tide.SetVector(FocusId,new Vector4(focus.x,focus.y+7,1f/Mathf.Max(48,cam.orthographicSize),0));
        }

        void BuildTide()
        {
            int h=GameConfig.TilesH*4;
            var shader=Resources.Load<Shader>("Shaders/SunshoreTide");
            if(!shader || !shader.isSupported || surface.Length!=width*h) return;
            // Smooth the existing surface map once, keeping the dock and paths unpainted.
            var mask=Texture(width,h);
            var weights=new Color32[width*h];
            for(int y=0;y<h;y++)
            for(int x=0;x<width;x++)
            {
                int water=0,sand=0,grass=0;
                if(!HardSurface(x/4,y/4))
                for(int j=-2;j<=2;j++)
                for(int i=-2;i<=2;i++)
                {
                    int k=(3-Mathf.Abs(i))*(3-Mathf.Abs(j));
                    int index=Mathf.Clamp(y+j,0,h-1)*width+Mathf.Clamp(x+i,0,width-1);
                    switch(surface[index])
                    {
                        case 1: sand+=k; break;
                        case 2: water+=k; break;
                        case 3: grass+=k; break;
                    }
                }
                weights[(h-y-1)*width+x]=new Color32((byte)(water*255/81),(byte)(sand*255/81),(byte)(grass*255/81),255);
            }
            // Store distance to dry land in the unused alpha channel. Two sweeps
            // over the quarter-tile grid, once per map, including diagonal shores.
            for (int pass = 0; pass < 2; pass++)
            {
                int step = pass == 0 ? 1 : -1;
                for (int n = 0; n < weights.Length; n++)
                {
                    int i = pass == 0 ? n : weights.Length - 1 - n;
                    int x = i % width, prev = i - step * width;
                    int dist = weights[i].r < 130 ? 0 : weights[i].a;
                    if (x - step >= 0 && x - step < width)
                        dist = Mathf.Min(dist, weights[i - step].a + 10);
                    if (prev >= 0 && prev < weights.Length)
                    {
                        dist = Mathf.Min(dist, weights[prev].a + 10);
                        if (x > 0) dist = Mathf.Min(dist, weights[prev-1].a + 14);
                        if (x+1 < width) dist = Mathf.Min(dist, weights[prev+1].a + 14);
                    }
                    weights[i].a = (byte)dist;
                }
            }
            mask.SetPixels32(weights);
            mask.Apply(false,true);
            tide=new Material(shader);
            owned.Add(tide);
            var layer=ProceduralSprites.Child(animeRoot,"Tidal margin and sunlight",Make(mask));
            layer.sharedMaterial=tide;
            layer.sortingOrder=GameConfig.GroundOrder+11;
            layer.transform.position=new Vector3(GameConfig.MapW*.5f,GameConfig.MapH*.5f,0);
            layer.transform.localScale=new Vector3(T*.25f,T*.25f,1);
        }

        void BankSprite(Sprite sprite,Vector2 p,float span,bool flip,Color tint)
        {
            if(!sprite) return;
            var sr=ProceduralSprites.Child(animeRoot,"Bank edge",sprite);
            if (stoneInk) sr.sharedMaterial = stoneInk;
            sr.transform.position=p;
            sr.transform.localScale=Vector3.one*(span/sprite.bounds.size.x);
            sr.sortingOrder=GameConfig.OrderBase(p.y)+2;
            if(span>=16) foreground.Add(sr);
            sr.flipX=flip;
            sr.color=tint;
            BankShadow(p,span*.84f);
        }

        void BankShadow(Vector2 p,float span)
        {
            var r=ProceduralSprites.Child(animeRoot,"Contact shade",ProceduralSprites.Shadow());
            r.transform.position=p+new Vector2(span*.09f,1);
            r.sortingOrder=GameConfig.GroundOrder+5;
            r.transform.localScale=new Vector3(span,span*.39f,1);
            r.color=new Color(.27f,.17f,.21f,.36f);
        }

        void BuildBanks()
        {
            var bushes=new Sprite[3];
            for(int i=0;i<3;i++)
            {
                var tex=Resources.Load<Texture2D>(Folder+"props/ssbBushLow"+(char)('A'+i));
                if(!tex) continue;
                bushes[i]=Sprite.Create(tex,new Rect(0,0,tex.width,tex.height),new Vector2(.5f,0),1,0,SpriteMeshType.FullRect);
                owned.Add(bushes[i]);
            }
            // Lower fronds overlap the bank in front of a tall palm, never a new obstacle.
            var fronds=Resources.Load<Texture2D>("Sprites/village/sunshore-painted/ssbPalmLowB");
            Sprite palmArt=null;
            if(fronds)
            {
                palmArt=Sprite.Create(fronds,new Rect(0,0,fronds.width,fronds.height),new Vector2(.5f,0),1,0,SpriteMeshType.FullRect);
                owned.Add(palmArt);
            }
            // Fixed world anchors leave the central combat lanes and boardwalk clear.
            void Outcrop(float x,float y,int variant,float span,bool frond)
            {
                var p=new Vector2(x*T,GameConfig.MapH-y*T);
                if(Surface(p)==2 || HardSurface((int)x,(int)y)) return;
                bool mirror=variant%2!=0;
                float side=mirror?-1:1;
                var moss=new Color(.88f,.94f,.79f);
                if(frond) BankSprite(palmArt,p+new Vector2(-side*6,2),49,mirror,moss);
                BankSprite(stones[variant],p,span,mirror,new Color(1,.94f,.82f));
                BankSprite(stones[(variant+2)%6],p+new Vector2(side*span*.55f,-2),span*.48f,!mirror,Color.white);
                BankSprite(bushes[variant%3],p+new Vector2(-side*span*.38f,-4),span*.78f,mirror,moss);
            }
            if(beach.Id==SunshoreBeachMap.Beach1Id)
            {
                Outcrop(29.2f,46.5f,1,32,true);
                Outcrop(39.1f,35.4f,2,27,false);
                Outcrop(47.2f,33.5f,3,31,true);
                Outcrop(32.4f,30.6f,4,18,false);
                Outcrop(43.8f,49.1f,0,34,true);
                Outcrop(29.7f,53.6f,5,25,false);
                Outcrop(48.8f,57.3f,4,29,false);
            }
            else
            {
                Outcrop(38.1f,75.3f,3,28,true);
                Outcrop(47.5f,71.6f,0,31,false);
                Outcrop(55.3f,81.6f,5,32,true);
                Outcrop(18.2f,61.3f,2,25,false);
            }
            foreach(var prop in beach.Props)
            {
                bool palm=prop.Type.StartsWith("ssbPalm",System.StringComparison.Ordinal);
                if(!palm && !prop.Type.StartsWith("ssbBush",System.StringComparison.Ordinal)) continue;
                Vector2 foot=new Vector2((prop.Tx+.5f)*T,GameConfig.MapH-(prop.Ty+1)*T);
                BankShadow(foot,palm?24:18);
                int seed=prop.Tx*37+prop.Ty*53;
                if(!palm && seed%4!=0) continue;
                int side=seed%2==0?1:-1;
                Vector2 low=foot+new Vector2(side*10,-5);
                if(Surface(low)!=3) continue;
                BankSprite(bushes[seed%3],low,21+seed%12,side<0,new Color(.87f,.94f,.83f));
                if(palm && seed%3==1 && Surface(low+Vector2.right*(side*8))==3)
                    BankSprite(palmArt,low+Vector2.right*(side*8),42+seed%10,side>0,new Color(.86f,.92f,.82f));
                if(seed%3!=0) continue;
                Vector2 toe=low+new Vector2(side*10,-3);
                if(Surface(toe)!=3) continue;
                BankSprite(stones[seed%6],toe,12+seed%9,false,Color.white);
                BankSprite(stones[(seed+1)%6],toe+new Vector2(-6,-3),7,true,new Color(.91f,.86f,.81f));
            }
            // Loose pebbles taper out from the base of a rock onto dry sand.
            // Keep these below the actors and use fixed anchors across visits.
            void Pebbles(Vector2 p, int seed)
            {
                if (Surface(p) != 1) return;
                float side = seed % 2 == 0 ? 1 : -1;
                for (int k = 0; k < 3; k++)
                {
                    var at = p + new Vector2(side * (k == 0 ? 0 : k == 1 ? 6 : 11), k == 1 ? -2 : 0);
                    if (Surface(at) != 1) continue;
                    var art = stones[(seed + k * 2) % stones.Length];
                    if (!art) continue;
                    float span = (k == 0 ? 8 : k == 1 ? 5 : 3) * (.85f + .12f * (seed % 4));
                    var r = ProceduralSprites.Child(animeRoot, "Sand pebbles", art);
                    if (stoneInk) r.sharedMaterial = stoneInk;
                    r.transform.position = at;
                    r.transform.localScale = new Vector3(span, span * .61f, 1) / art.bounds.size.x;
                    r.sortingOrder = GameConfig.GroundOrder + 6;
                    r.flipX = k == 1;
                    r.color = new Color(1f,.97f,.9f,.87f);
                }
            }
            foreach (var prop in beach.Props)
            {
                if (!prop.Type.StartsWith("ssbPalm", System.StringComparison.Ordinal)) continue;
                int seed = Mathf.Abs(prop.Tx * 23 + prop.Ty * 11);
                if (seed % 3 == 0) continue;
                Vector2 foot = new Vector2((prop.Tx + .5f) * T, GameConfig.MapH - (prop.Ty + 1) * T);
                Pebbles(foot + new Vector2(seed % 2 == 0 ? 17 : -17, -9), seed);
            }
            if (beach.Id == SunshoreBeachMap.Beach1Id)
            {
                Pebbles(new Vector2(39.7f*T,GameConfig.MapH-35.95f*T), 11);
                Pebbles(new Vector2(46.4f*T,GameConfig.MapH-37.4f*T), 6);
                Pebbles(new Vector2(37.9f*T,GameConfig.MapH-41.1f*T), 4);
                Pebbles(new Vector2(44.7f*T,GameConfig.MapH-40.6f*T), 9);
            }
            // Scatter small rock groups at grass/sand boundaries only, away from open combat lanes.
            for(int j=7;j<plants.Count;j+=13)
            {
                Vector2 p=plants[j];
                if(Surface(p)!=3 || Surface(p+Vector2.down*8)!=1) continue;
                BankSprite(stones[j%6],p,16+j%10,j%2==0,Color.white);
                BankSprite(stones[(j+2)%6],p+new Vector2(9,-3),9,j%2!=0,Color.white);
            }
        }
    }
}
