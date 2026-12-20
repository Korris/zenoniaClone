using UnityEngine;

namespace ZenoniaProto
{
    internal sealed partial class SunshoreSoftLife
    {
        // A bounded pool of cosmetic sprites. No physics, AI or shared random state.
        struct Trail
        {
            public Monster Owner;
            public Vector2 Pos;
            public float Distance;
            public int Side;
        }

        struct Mark
        {
            public SpriteRenderer Render;
            public Vector2 Origin, Drift;
            public float Elapsed;
        }

        Trail[] trails = new Trail[64];
        readonly Mark[] prints = new Mark[72], dust = new Mark[18];
        Sprite claw, pad, smallBoot, puff;
        SpriteRenderer wash;
        int printIndex, dustIndex;
        bool running, reportPrint, reportDust, reportWash;
        float lastRun;
        Vector2 travel;

        Sprite Art(string path)
        {
            var t = Resources.Load<Texture2D>(path);
            if (!t) { Debug.LogWarning("[Sunshore] Missing F8 art " + path); return null; }
            return Make(t);
        }

        Sprite Silhouette(int w, int h, System.Func<float,float,float> alpha)
        {
            var tex = Texture(w,h);
            var pixels = new Color[w*h];
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                    pixels[y*w+x] = new Color(1,1,1,Mathf.Clamp01(alpha((x+.5f)*2/w-1, (y+.5f)*2/h-1)));
            tex.SetPixels(pixels);
            tex.Apply(false,true);
            return Make(tex);
        }

        static float Oval(float x, float y, float w, float h) =>
            Mathf.Clamp01(5 * (1 - x*x/(w*w) - y*y/(h*h)));

        void BuildTracks()
        {
            reportPrint = reportDust = reportWash = logSand;
            claw = Silhouette(48,48,(x,y) => Oval(x-.25f*y,y,.14f,.5f) +
                Oval(x+.52f,y-.25f,.14f,.48f) + Oval(x-.52f,y+.25f,.14f,.48f));
            pad = Silhouette(48,48,(x,y) => Oval(x,y+.26f,.57f,.42f) + Oval(x,y-.51f,.18f,.25f)
                + Oval(Mathf.Abs(x)-.5f,y-.34f,.18f,.24f));
            smallBoot = Silhouette(48,48,(x,y) => Oval(x,y,.61f,.84f));
            puff = Silhouette(48,48,(x,y) => Mathf.Pow(Mathf.Max(0,1-x*x-y*y),2)
                * (.4f + .6f * Mathf.PerlinNoise(4*x,4*y)));
            wash = Add("Wash over boots", Art("Sprites/fx/sunshore/foam1"), 0);
            wash.enabled = false;
            for (int i=0; i<prints.Length; i++)
            {
                prints[i].Render = Add("Animal tracks", pad, GameConfig.GroundOrder + 5);
                prints[i].Render.enabled = false;
            }
            for (int i=0; i<dust.Length; i++)
            {
                dust[i].Render = Add("Sand kick", puff, 0);
                dust[i].Render.enabled = false;
            }
        }

        void SandMotion(Vector2 pos, Vector2 move)
        {
            if (move.sqrMagnitude > .0001f)
            {
                if (move.magnitude < 36 * Time.deltaTime) return;
                travel = move.normalized;
                lastRun = Time.time;
                running = true;
                if (distance + move.magnitude >= 9) Kick(pos, 1);
            }
            else if (running && Time.time - lastRun > .065f)
            {
                Kick(pos, 4);
                running = false;
            }
        }

        void Kick(Vector2 pos, int count)
        {
            var probe = pos;
            if (Surface(pos) != 1 || Surf(ref probe)) return;
            if (reportDust && count > 1) { Debug.Log("[Sunshore] F8 stopping dust"); reportDust = false; }
            for (int i=0; i<count; i++)
            {
                int k = dustIndex++ % dust.Length;
                ref Mark m = ref dust[k];
                Vector2 side = new Vector2(-travel.y, travel.x) * (k%2 == 0 ? 1 : -1);
                m.Origin = pos + 2*side;
                m.Drift = side * (2 + k%4) + (count == 1 ? -6 : 4) * travel + Vector2.up * (3 + k%3);
                m.Elapsed = 0;
                m.Render.enabled = true;
                m.Render.sortingOrder = GameConfig.OrderBase(pos.y) + (count == 1 ? 1 : 11);
            }
        }

        void Tread(Monster m, ref Trail track, Vector2 dir)
        {
            Sprite stamp;
            switch (m.Type)
            {
                case "sunHermitBouncer": stamp = claw; break;
                case "sunSandyPuffle": case "sunCoralHopper": stamp = pad; break;
                case "sunCoconutBruiser": case "sunReefShaman": stamp = smallBoot; break;
                default: return; // swimming, floating or stationary
            }
            bool pair = m.Type == "sunCoralHopper";
            for (int i=0; i<(pair ? 2 : 1); i++)
            {
                track.Side = -track.Side;
                Vector2 p = m.Feet + new Vector2(-dir.y,dir.x) * track.Side * (stamp == claw ? 4 : 2.5f);
                if (Surface(p) != 1) continue;
                ref Mark mark = ref prints[printIndex++ % prints.Length];
                mark.Elapsed = 0;
                var r = mark.Render;
                r.enabled = true;
                r.sprite = stamp;
                r.transform.position = p;
                r.transform.localScale = Vector3.one * ((stamp == claw ? 5.6f : 4.3f) / 48);
                r.transform.rotation = Quaternion.Euler(0,0,Mathf.Atan2(-dir.x,dir.y)*Mathf.Rad2Deg + track.Side*12);
                if (reportPrint) { Debug.Log("[Sunshore] trail " + m.Type); reportPrint = false; }
            }
        }

        void TickTracks(Camera camera)
        {
            var all = Monster.All;
            if (trails.Length < all.Count) System.Array.Resize(ref trails, all.Count + 16);
            Vector2 center = camera.transform.position;
            for (int i=0; i<all.Count; i++)
            {
                var m = all[i];
                ref Trail t = ref trails[i];
                if (!m || m.IsDying || !m.isActiveAndEnabled) { t = default; continue; }
                Vector2 p = m.Feet, delta = p - t.Pos;
                if (t.Owner != m || delta.sqrMagnitude > 24*24 ||
                    Mathf.Abs(p.x-center.x) > camera.orthographicSize*camera.aspect+20 ||
                    Mathf.Abs(p.y-center.y) > camera.orthographicSize+20)
                {
                    t = new Trail { Owner=m, Pos=p, Side=1 };
                    continue;
                }
                t.Pos = p;
                t.Distance += delta.magnitude;
                if (t.Distance < 11) continue;
                t.Distance %= 11;
                Tread(m, ref t, delta.normalized);
            }
            for (int i=0; i<prints.Length; i++)
            {
                ref Mark m = ref prints[i];
                if (!m.Render.enabled) continue;
                float u = m.Elapsed += Time.deltaTime / 2.65f;
                m.Render.enabled = u < 1;
                m.Render.color = new Color(.49f,.29f,.18f,.29f*Mathf.Clamp01(1-u));
            }
            if (!VisualPresetManager.SoftWorld) return;
            for (int i=0; i<dust.Length; i++)
            {
                ref Mark m = ref dust[i];
                if (!m.Render.enabled) continue;
                float u = Mathf.Min(1, m.Elapsed += Time.deltaTime / .43f);
                m.Render.enabled = u < 1;
                m.Render.transform.position = m.Origin + m.Drift * (u*(2-u));
                m.Render.transform.localScale = Vector3.one * ((6 + 12*u) / 48);
                m.Render.color = new Color(1,.87f,.64f,.61f*Mathf.Sin(Mathf.PI*u));
            }
            wash.enabled = false;
            if (!tracking || !wash.sprite || Surface(previous)==3) return;
            Vector2 edge = previous;
            if (!Surf(ref edge)) return;
            float tide = .5f + .5f * Mathf.Sin(Time.time * 2.24f + edge.y * .015f);
            float reach = Vector2.Distance(edge,previous);
            float cover = Mathf.SmoothStep(0,1,Mathf.InverseLerp(reach-4,reach+2,14*tide));
            if (cover < .01f) return;
            wash.enabled = true;
            wash.sortingOrder = GameConfig.OrderBase(previous.y)+14;
            wash.transform.position = Vector2.Lerp(edge,previous,cover) + Vector2.up*.65f;
            wash.transform.localScale = new Vector3(23/wash.sprite.bounds.size.x, (3+3*tide)/wash.sprite.bounds.size.y,1);
            wash.color = new Color(1,1,1,.84f*cover);
            if (reportWash && cover>.5f) { Debug.Log("[Sunshore] F8 foam over boots"); reportWash=false; }
        }

        void ResetTracks()
        {
            running = false;
            System.Array.Clear(trails,0,trails.Length);
            foreach (var p in prints) p.Render.enabled = false;
            foreach (var d in dust) d.Render.enabled = false;
            wash.enabled = false;
        }
    }
}
