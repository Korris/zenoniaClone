using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    // All festival art belongs to the map root so transfers clean up the whole effect.
    public sealed class WinterFestival : MonoBehaviour
    {
        enum Art { Fir, Lamp, Snowman, Parcels, Cottage, Fawn, Sled, Cane, Sign }
        // Top-left pixel coordinates in yule-atlas.
        static readonly RectInt[] Cuts = {
            new RectInt(41,3,337,407), new RectInt(510,2,227,407), new RectInt(880,3,319,405),
            new RectInt(34,463,349,357), new RectInt(423,419,408,408), new RectInt(901,419,278,407),
            new RectInt(24,865,383,374), new RectInt(500,842,217,404), new RectInt(862,844,362,404)
        };
        static readonly Sprite[] sprites = new Sprite[9];
        static Sprite haze;
        static bool festive = true;
        readonly List<SpriteRenderer> lights = new List<SpriteRenderer>();
        readonly List<Vector2> chimneys = new List<Vector2>();
        readonly List<SpriteRenderer> smoke = new List<SpriteRenderer>();
        readonly SpriteRenderer[] snow = new SpriteRenderer[135], tracks = new SpriteRenderer[20];
        Transform layer;
        SpriteRenderer breath;
        Vector2 previous;
        int step;

        public static void Build(Transform root, IGameMap map)
        {
            if (map.Id != FrostHollowLayout.ChristmasId) return;
            root.gameObject.AddComponent<WinterFestival>().Setup();
        }

        void Setup()
        {
            layer = new GameObject("Festival").transform;
            layer.SetParent(transform, false);
            if (!sprites[0])
            {
                var tex = Resources.Load<Texture2D>("Sprites/yule-atlas");
                for (int i = 0; i < Cuts.Length; i++)
                {
                    var c = Cuts[i];
                    sprites[i] = Sprite.Create(tex, new Rect(c.x, tex.height-c.yMax, c.width, c.height),
                        new Vector2(.5f,0), c.height, 0, SpriteMeshType.FullRect);
                }
            }
            if (!haze)
            {
                var gradient = new Texture2D(64,64,TextureFormat.RGBA32,false);
                for (int i=0;i<4096;i++)
                {
                    float a = Mathf.Clamp01(1f - new Vector2(i%64-31.5f,i/64-31.5f).magnitude/32f);
                    gradient.SetPixel(i%64,i/64,new Color(1,1,1,a*a*(3-2*a)));
                }
                gradient.Apply(false,true);
                haze = Sprite.Create(gradient,new Rect(0,0,64,64),Vector2.one*.5f,64);
            }
            Trail();
            for (int i=0;i<snow.Length;i++)
                snow[i] = Mist(Vector2.zero,1.1f+i%4*.48f,1.4f+i%4*.54f,new Color(1,1,1,.87f),1000);
            for (int i=0;i<tracks.Length;i++)
                tracks[i] = Mist(Vector2.zero,2.6f,3.6f,Color.clear,GameConfig.GroundOrder+7);
            breath = Mist(Vector2.zero,5,3,Color.clear,999);
            layer.gameObject.SetActive(festive);
        }

        void Trail()
        {
            Put(Art.Fir,2.2f,18.5f,54);
            Put(Art.Parcels,2.9f,18.7f,12);
            Put(Art.Lamp,4,18.6f,33);
            Put(Art.Sign,3.5f,19.35f,15);
            Put(Art.Snowman,6.1f,20.7f,22);
            Put(Art.Lamp,6.7f,24.8f,32);
            Put(Art.Sled,3.3f,26,24);
            Put(Art.Fawn,1.9f,26,22);
            Put(Art.Cane,8,27,17);
            Put(Art.Fir,9,28.3f,52);
            Put(Art.Parcels,8.4f,28.6f,11);
            Put(Art.Lamp,4,15,32);
            Put(Art.Fir,8,12,48);
            Put(Art.Snowman,13,11,21);
            Put(Art.Lamp,16,11,30);
            Put(Art.Lamp,22,11,30);
            Put(Art.Fawn,26,14,21);
            Put(Art.Fir,31,12,52);
            Put(Art.Sled,32,12,18);
            Put(Art.Fir,14,29,50);
            Put(Art.Lamp,24,29,31);
            Put(Art.Fir,32,31,54);
            Put(Art.Fir,49,17,54);
            Put(Art.Lamp,61,21,31);
            Put(Art.Snowman,67,21,22);
        }

        SpriteRenderer Mist(Vector2 p,float w,float h,Color color,int order)
        {
            var s = ProceduralSprites.Child(layer,"Mist",haze);
            s.transform.position = p;
            s.transform.localScale = new Vector3(w,h,1);
            s.color = color;
            s.sortingOrder = order;
            return s;
        }

        void Put(Art art,float x,float y,float h,bool flip=false)
        {
            Vector2 p = new Vector2((x+.5f)*16, GameConfig.MapH-(y+1)*16+2);
            var sr = ProceduralSprites.Child(layer,art.ToString(),sprites[(int)art]);
            sr.transform.position = p;
            sr.transform.localScale = new Vector3(h,h,1);
            sr.flipX = flip;
            int order = sr.sortingOrder = GameConfig.OrderBase(p.y);
            sr.color = new Color(.94f,.94f,1);
            float w = h * sr.sprite.bounds.size.x;
            Mist(p,w*1.26f,w*.39f,new Color(.21f,.17f,.39f,.52f),GameConfig.GroundOrder+8);
            if (art==Art.Lamp || art==Art.Cottage || art==Art.Fir)
            {
                Mist(p,h*1.5f,h*.79f,new Color(1,.64f,.21f,.34f),GameConfig.GroundOrder+6);
                Vector2 point = art==Art.Lamp ? new Vector2(flip ? -.12f : .12f,.59f) :
                    art==Art.Cottage ? new Vector2(0,.57f) : new Vector2(0,.91f);
                lights.Add(Mist(p+point*h,h*.5f,h*.5f,Color.white,order+1));
            }
            if (art==Art.Fir)
                for (int i=0;i<7;i++)
                {
                    float t = .24f+i*.086f;
                    lights.Add(Mist(p+h*new Vector2(Mathf.Sin(i*4f)*(.39f-.39f*t),t),h*.105f,h*.105f,Color.white,order+1));
                }
            if (art==Art.Cottage)
            {
                chimneys.Add(p+new Vector2(flip ? -.25f : .25f,.94f)*h);
                for (int i=0;i<5;i++) smoke.Add(Mist(p,10,10,Color.clear,order+2));
            }
        }

        void LateUpdate()
        {
            if (Input.GetKeyDown(KeyCode.Semicolon))
            {
                festive = !festive;
                layer.gameObject.SetActive(festive);
            }
            if (!layer.gameObject.activeSelf) return;
            float t = Time.time;
            for (int i=0;i<lights.Count;i++)
                lights[i].color = new Color(1,.79f,.32f,.46f+.23f*Mathf.Sin(t*3+i*13));
            for (int i=0;i<smoke.Count;i++)
            {
                float u = Mathf.Repeat(t*.32f+i*.2f,1);
                smoke[i].transform.position = chimneys[i/5]+new Vector2(12*u*u+Mathf.Sin(t+i),22*u);
                smoke[i].color = new Color(1,1,1,.52f*(1-u));
            }
            Camera cam = Camera.main;
            if (!cam) return;
            Vector2 center = cam.transform.position;
            float h = 2*cam.orthographicSize+8, w = h*cam.aspect;
            for (int i=0;i<snow.Length;i++)
            {
                float x = i*71.657f+Mathf.Sin(t+i)*3+t*(2+i%3);
                float y = i*123.78f-t*(6+i%7);
                snow[i].transform.position = center+new Vector2(Mathf.Repeat(x-center.x,w)-w*.5f,
                    Mathf.Repeat(y-center.y,h)-h*.5f);
            }
            var hero = GameSession.Hero;
            breath.enabled = hero != null && !hero.IsDead;
            if (!breath.enabled) return;
            Vector2 feet = hero.Position;
            float phase = Mathf.Repeat(t*.52f,1);
            breath.transform.position = feet+new Vector2((hero.Facing==2 ? -1 : 1)*(3+phase*6),13+phase*4);
            breath.color = new Color(1,1,1,.42f*Mathf.Sin(phase*Mathf.PI));
            float distance = Vector2.Distance(previous,feet);
            if (distance>5)
            {
                if (distance<20 && hero.Riding==null)
                {
                    Vector2 forward = (feet-previous).normalized;
                    var mark = tracks[step++%tracks.Length];
                    mark.transform.position = previous+Vector2.Perpendicular(forward)*(step%2==0 ? 1.6f : -1.6f);
                    mark.transform.up = forward;
                    mark.color = new Color(.28f,.28f,.53f,.43f);
                }
                previous = feet;
            }
            foreach (var track in tracks)
            {
                Color c = track.color;
                if (c.a<=0) continue;
                c.a = Mathf.Max(0,c.a-Time.deltaTime*.105f);
                track.color = c;
            }
        }
    }
}
