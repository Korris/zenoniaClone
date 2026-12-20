using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    // Share wildlife and tracks across presets. Keep the painted scenery in a separate subtree. No gameplay state or shared random stream.
    internal sealed partial class SunshoreSoftLife
    {
        const string Folder = "Sprites/village/sunshore-soft/";
        const int T = GameConfig.TileUnits;
        readonly int width = GameConfig.TilesW * 4;
        readonly byte[] surface;
        readonly Transform root, painted;
        internal Transform Root => root;
        readonly List<Object> owned = new List<Object>();
        readonly SpriteRenderer[] steps = new SpriteRenderer[24], leaves = new SpriteRenderer[7];
        readonly float[] age = new float[24];
        readonly List<Vector2> plants = new List<Vector2>();
        readonly Sprite boot, ring;
        readonly Texture2D shade;
        readonly SpriteRenderer clouds;
        readonly Color32[] pixels = new Color32[64 * 40];
        float nextCloud, distance;
        Vector2 previous;
        int cursor;
        bool tracking;
        bool logSand, logSurf;

        public SunshoreSoftLife(Transform parent)
        {
            root = new GameObject("Sunshore_Life").transform;
            logSand = logSurf = System.Array.IndexOf(System.Environment.GetCommandLineArgs(), "--offscreen-capture") >= 0;
            root.SetParent(parent, false);
            painted = new GameObject("PaintedExtras").transform;
            painted.SetParent(root, false);
            painted.gameObject.SetActive(VisualPresetManager.SoftWorld);
            var data = Resources.Load<TextAsset>(Folder + MapRegistry.Current.Id + "-surface");
            surface = data != null ? data.bytes : new byte[0];
            if (surface.Length != width * GameConfig.TilesH * 4) Debug.LogWarning("Missing Sunshore surface data");
            shade = Texture(64, 40);
            clouds = Add("Cloud light", Make(shade), 1200, softOnly: true);
            boot = Stamp(false);
            ring = Stamp(true);
            for (int i = 0; i < steps.Length; i++)
            {
                steps[i] = Add("Footfall", boot, GameConfig.GroundOrder + 6);
                steps[i].enabled = false;
            }
            Details();
            BuildTracks();
            BuildLightPools(parent);
            BuildWildlife();
            Debug.Log($"[Sunshore] surface {surface.Length} samples, {plants.Count} grass anchors");
        }

        Texture2D Texture(int w, int h)
        {
            var t = new Texture2D(w, h, TextureFormat.RGBA32, false)
                { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            owned.Add(t);
            return t;
        }

        Sprite Make(Texture2D tex)
        {
            Sprite s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.one * .5f, 1, 0, SpriteMeshType.FullRect);
            owned.Add(s);
            return s;
        }

        SpriteRenderer Add(string label, Sprite sprite, int order, bool softOnly = false)
        {
            var r = ProceduralSprites.Child(softOnly ? painted : root, label, sprite);
            r.sortingOrder = order;
            return r;
        }

        // 4 samples per tile, stored north to south in the same order as the ground chunks.
        // Exclude bridges, pier boards and the stone court from sand/water contact.
        // These painted surfaces use the same ochre as sand. Beach 2 is master column minus 36.
        bool HardSurface(int x, int y)
        {
            if (beach == null) return false;
            if (beach.Id == SunshoreBeachMap.Beach1Id)
                return (x>=64 && x<=73 && y>=42 && y<=45) ||
                    (y==65 && x>=63 && x<=73) || (y==74 && x>=59 && x<=71);
            return (x>=70 && x<=74 && y>=18 && y<=23) || (x>=77 && x<=96 && y>=6 && y<=14) ||
                (x>=74 && x<=92 && y>=75 && y<=78) || (x>=80 && x<=92 && y>=79 && y<=81);
        }

        int Surface(Vector2 p)
        {
            int x = Mathf.FloorToInt(p.x * 4 / T), y = Mathf.FloorToInt((GameConfig.MapH - p.y) * 4 / T);
            int i = y * width + x;
            if (HardSurface(x/4,y/4)) return 4;
            return x >= 0 && x < width && i >= 0 && i < surface.Length ? surface[i] : 0;
        }

        public float SeaLight(Vector2 p)
        {
            for (int i = 0; i <= 5; i++)
            {
                float d = i * 8;
                if (Surface(p + Vector2.right * d) == 2 || Surface(p - Vector2.right * d) == 2 ||
                    Surface(p + Vector2.up * d) == 2 || Surface(p - Vector2.up * d) == 2) return 1 - i / 6f;
            }
            return 0;
        }

        // The walkable beach ends before the painted white wash. Search one tile
        // toward water and keep the ring on the foam, never on the dry sand.
        static readonly Vector2[] ShoreDirections = {
            Vector2.left, Vector2.down, Vector2.right, Vector2.up,
            new Vector2(-.707f, -.707f), new Vector2(.707f, -.707f),
            new Vector2(.707f, .707f), new Vector2(-.707f, .707f)
        };

        bool Surf(ref Vector2 foot)
        {
            if (Surface(foot) == 4) return false;
            if (Surface(foot) == 2) return true;
            for (int d = 4; d <= T; d += 4)
                foreach (var dir in ShoreDirections)
                {
                    Vector2 water = foot + dir * d;
                    if (Surface(water) != 2) continue;
                    Vector2 foam = water - dir * 4;
                    if (Surface(foam) == 1 && d > 8) continue;
                    foot = foam;
                    return true;
                }
            return false;
        }

        // Extra low blades in front of existing clumps use foot sorting, never a screen overlay.
        void Details()
        {
            Texture2D tex = Resources.Load<Texture2D>(Folder + "props/sunshore-ground-cover-atlas");
            if (!tex) return;
            var art = new Dictionary<string, Sprite>();
            Sprite Slice(string key)
            {
                if (art.TryGetValue(key, out var s)) return s;
                var a = SunshoreGroundCover.Detail(key);
                s = Sprite.Create(tex, new Rect(a.X, a.Y, a.W, a.H), new Vector2(.5f, 0), 4, 0, SpriteMeshType.FullRect);
                owned.Add(s);
                return art[key] = s;
            }
            int n = 0;
            foreach (var p in SunshoreGroundCover.DetailAnchors())
            {
                bool blade = p.Type.StartsWith("sscBladeGrass", System.StringComparison.Ordinal);
                bool shell = p.Type == "ssdShellPinkA";
                if (!blade && !shell) continue;
                Vector2 f = new Vector2(p.X * T, GameConfig.MapH - p.Y * T);
                if (blade) plants.Add(f);
                f += new Vector2(p.Flip ? -5 : 5, -3);
                if (Surface(f) != (blade ? 3 : 1)) continue;
                string name = shell ? "ssdPebblesC" : ++n % 6 == 0 ? "sscWildflowerB" : p.Type;
                var r = Add("Shore detail", Slice(name), shell ? GameConfig.GroundOrder + 4 : GameConfig.OrderBase(f.y) + 12, softOnly: true);
                r.transform.position = f;
                r.flipX = !p.Flip;
                r.transform.localScale = Vector3.one * (shell ? .62f : Mathf.Clamp(.42f * p.Scale, .32f, .56f));
                r.color = new Color(.98f, .96f, .91f, .94f);
                if (!blade) continue;
                VisualPresetManager.Foliage.Register(r.transform);
                // Place the near skirt only on the sandy side of a grass bank.
                Vector2 front = f + new Vector2(p.Flip ? 3 : -3, -5);
                if (Surface(front) != 1 && (n % 3 != 0 || Surface(front) != 3)) continue;
                var tuft = Add("Bank fringe", Slice(p.Type), GameConfig.OrderBase(front.y) + 12, softOnly: true);
                tuft.transform.position = front;
                tuft.transform.localScale = Vector3.one * Mathf.Clamp(p.Scale * .68f, .46f, .82f);
                tuft.flipX = p.Flip;
                tuft.color = new Color(.83f, .89f, .84f);
                VisualPresetManager.Foliage.Register(tuft.transform);
                var contact = Add("Bank shade", ProceduralSprites.Shadow(), GameConfig.GroundOrder + 4, softOnly: true);
                contact.transform.position = front + Vector2.right * 1.5f;
                float span = tuft.bounds.size.x;
                contact.transform.localScale = new Vector3(span, span * .36f, 1);
                contact.color = new Color(.42f, .24f, .16f, .24f);
            }
            if (plants.Count == 0) return;
            for (int i = 0; i < leaves.Length; i++)
            {
                leaves[i] = Add("Wind", Slice("sscEdgeLeafletsA"), FeelConfig.FxOrder - 110);
                leaves[i].enabled = false;
            }
        }

        float leafTime;
        void Wind(Camera cam)
        {
            if (plants.Count == 0) return;
            leafTime += Time.deltaTime * (.19f + .10f * VisualPresetManager.Wind);
            Vector2 center = cam.transform.position;
            for (int i = 0; i < leaves.Length; i++)
            {
                var r = leaves[i];
                float t = leafTime + i * .618f, u = t % 1f;
                if (u > .76f) { r.enabled = false; continue; }
                if (!r.enabled)
                {
                    int start = (i * 83 + Mathf.FloorToInt(t) * 31) % plants.Count;
                    for (int j = 0; j < plants.Count; j++)
                    {
                        var p = plants[(start + j) % plants.Count];
                        if ((p - center).sqrMagnitude > cam.orthographicSize * cam.orthographicSize * 1.65f) continue;
                        origins[i] = p;
                        r.enabled = true;
                        break;
                    }
                }
                if (!r.enabled) continue;
                r.transform.position = origins[i] + new Vector2(u * 74, 25 - 35 * u + 3 * Mathf.Sin(t * 14));
                r.transform.rotation = Quaternion.Euler(0, 0, t * 260);
                r.transform.localScale = new Vector3(.84f, .72f * Mathf.Cos(19 * t), 1);
                r.color = new Color(1, .95f, .74f, .8f * Mathf.Sin(u * Mathf.PI / .76f));
            }
        }
        readonly Vector2[] origins = new Vector2[7];

        readonly List<Transform> foamEdges = new List<Transform>();
        readonly SpriteRenderer[] pools = new SpriteRenderer[72];
        int litCount;
        bool loggedReflection;

        void BuildLightPools(Transform parent)
        {
            foreach (var sr in parent.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.name == "SS_Foam") foamEdges.Add(sr.transform);
            var tex = Texture(64, 32);
            for (int y = 0; y < 32; y++)
                for (int x = 0; x < 64; x++)
                {
                    float dx = (x - 31.5f) / 32, dy = (y - 15.5f) / 16;
                    float a = Mathf.Max(0, 1 - dx*dx - dy*dy);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a*a));
                }
            tex.Apply();
            Sprite spot = Make(tex);
            for (int i = 0; i < pools.Length; i++)
            {
                pools[i] = Add("Filtered sunlight", spot, GameConfig.GroundOrder + 9, softOnly: true);
                pools[i].enabled = false;
            }
            Debug.Log($"[Sunshore] F8 reflected light: {foamEdges.Count} foam edges");
        }

        void Pool(Vector2 at, float w, float h, Quaternion rotation, Color color)
        {
            if (litCount >= pools.Length) return;
            var r = pools[litCount++];
            r.transform.SetPositionAndRotation(at, rotation);
            r.transform.localScale = new Vector3(w / 64, h / 32, 1);
            r.color = color;
            r.enabled = true;
        }

        int lastCast = -1;
        float pulseStart = -100f;
        Vector2 pulseCenter;

        void CastLight(float now)
        {
            var hero = GameSession.Hero;
            if (!VisualPresetManager.AnimeLight || !hero || hero.IsDead)
            {
                lastCast = -1;
                pulseStart = -100f;
                return;
            }
            if (lastCast >= 0 && hero.SkillCasts > lastCast)
            {
                pulseStart = now;
                pulseCenter = hero.Position;
            }
            lastCast = hero.SkillCasts;
            float age = now - pulseStart;
            if (age >= .62f) return;
            float power = Mathf.SmoothStep(0, 1, age / .07f) * Mathf.SmoothStep(1, 0, (age - .07f) / .55f);
            float size = 48 + 34 * Mathf.Sqrt(age / .62f);
            Pool(pulseCenter, size, size * .55f, Quaternion.identity, new Color(1f,.84f,.43f,.52f * power));
            Pool(pulseCenter, 35, 16, Quaternion.identity, new Color(1f,.99f,.9f,.83f * power));
        }

        void GroundLight(Camera cam)
        {
            int old = litCount;
            litCount = 0;
            Vector2 center = cam.transform.position;
            float half = cam.orthographicSize + 30, wide = cam.orthographicSize * cam.aspect + 30;
            float t = Time.time;
            CastLight(t);
            var trees = VisualPresetManager.Foliage;
            for (int i = 0; i < trees.CrownCount && litCount < 36; i++)
            {
                Vector2 p = trees.CrownCenter(i);
                if (Mathf.Abs(p.x-center.x)>wide || Mathf.Abs(p.y-center.y)>half || trees.ShadeAt(p)<.1f) continue;
                p.x += VisualPresetManager.Wind * 1.2f;
                Pool(p, 37, 14, Quaternion.Euler(0,0,15), new Color(.27f,.19f,.28f,.14f));
                for (int j = 0; j < 4; j++)
                {
                    float phase = i*7 + j*2.4f;
                    Vector2 dot = p + new Vector2(9*Mathf.Cos(phase)+Mathf.Sin(t+phase), 4*Mathf.Sin(phase));
                    float a = (.11f + .07f*Mathf.Sin(t*1.6f+phase)) * (.5f + VisualPresetManager.Sunlight(dot,t));
                    Pool(dot, 5+j, 2+j*.4f, Quaternion.Euler(0,0,22), new Color(1,.91f,.58f,a));
                }
            }
            int shadeCount = litCount;
            foreach (var edge in foamEdges)
            {
                if (!edge || litCount >= pools.Length) break;
                Vector2 p = edge.position;
                if (Mathf.Abs(p.x-center.x)>wide || Mathf.Abs(p.y-center.y)>half) continue;
                Vector2 n = edge.up;
                if (Surface(p)==4) continue;
                int d = 0;
                while (d <= 12 && Surface(p+n*d)==2) d += 2;
                if (d > 12 || Surface(p+n*d)!=1 || Surface(p-n*8)!=2) continue;
                float u = .5f + .5f*Mathf.Sin(t*2.2f + p.x*.34f + p.y*.19f);
                Pool(p+n*(d+1), 32, 10, edge.rotation, new Color(.65f,.88f,1,.09f+.085f*u));
                Pool(p+n*d+(Vector2)edge.right*(8*u-4), 10+5*u, 1.5f, edge.rotation, new Color(1,.99f,.86f,.4f*u*u));
            }
            if (!loggedReflection && litCount > shadeCount)
            {
                loggedReflection = true;
                Debug.Log($"[Sunshore] reflected strips {(litCount-shadeCount)/2}, palm pools {shadeCount}");
            }
            for (int i = litCount; i < old; i++) pools[i].enabled = false;
        }

        void CloudLight(Camera cam)
        {
            Vector2 center = cam.transform.position;
            Vector2 size = new Vector2(cam.aspect, 1) * (2.4f * cam.orthographicSize);
            Vector2 focus = GameSession.Hero ? GameSession.Hero.Position : center;
            float falloff = 1f / Mathf.Max(1f,cam.orthographicSize*cam.orthographicSize);
            // F7 casts cloud shade onto terrain only, even after switching presets.
            clouds.sortingOrder = VisualPresetManager.AnimeLight ? GameConfig.GroundOrder + 10 : 1200;
            if (Time.time < nextCloud && ((Vector2)clouds.transform.position - center).sqrMagnitude < 64 &&
                Mathf.Abs(clouds.transform.localScale.y * 40 - size.y) < 1) return;
            nextCloud = Time.time + .09f;
            clouds.transform.position = center;
            clouds.transform.localScale = new Vector3(size.x / 64, size.y / 40, 1);
            for (int y = 0; y < 40; y++)
                for (int x = 0; x < 64; x++)
                {
                    Vector2 p = center + new Vector2(((x + .5f) / 64 - .5f) * size.x, ((y + .5f) / 40 - .5f) * size.y);
                    float sun = VisualPresetManager.Sunlight(p, Time.time);
                    // Keep the center legible, with a cooler falloff toward the outer banks.
                    float nx = (x - 31.5f) / 27f, ny = (y - 19.5f) / 17f;
                    float edge = Mathf.SmoothStep(0, 1, (nx*nx + ny*ny - .32f) / 1.3f);
                    Color light = Color.Lerp(new Color(.29f, .27f, .4f, .115f), new Color(1, .94f, .73f, .014f), sun);
                    light = Color.Lerp(light, new Color(.26f, .23f, .34f, .21f), edge * .58f);
                    if (VisualPresetManager.AnimeLight)
                    {
                        float broad = Mathf.PerlinNoise(p.x / 330f - Time.time * .012f, p.y / 260f + 3f);
                        float drift = Mathf.PerlinNoise(p.x/104f-Time.time*.055f, p.y/72f+Time.time*.018f);
                        float direct = Mathf.SmoothStep(0, 1, sun*.45f + broad*.27f + drift*.67f - .20f);
                        light = Color.Lerp(new Color(.25f, .34f, .48f, .26f), new Color(1f, .97f, .82f, .075f), direct);
                        light = Color.Lerp(light, new Color(.40f, .41f, .52f, .20f), edge * .72f);
                        float shelter=Mathf.SmoothStep(0,1,(p-focus).sqrMagnitude*falloff*1.72f);
                        light.a*=Mathf.Lerp(.14f,.89f,shelter);
                    }
                    pixels[y * 64 + x] = light;
                }
            shade.SetPixels32(pixels);
            shade.Apply(false, false);
        }

        Sprite Stamp(bool wet)
        {
            var tex = Texture(64, 64);
            for (int y = 0; y < 64; y++)
                for (int x = 0; x < 64; x++)
                {
                    float u = (x - 31.5f) / 32, v = (y - 31.5f) / 32;
                    float d = Mathf.Sqrt(u * u + v * v);
                    float a = wet ? (1 - Mathf.SmoothStep(0, 1, Mathf.Abs(d - .81f) * 12)) *
                        (.75f + .25f * Mathf.Sin(9 * Mathf.Atan2(v, u) + d * 4)) :
                        Mathf.Clamp01((.93f - d) * 7) * Mathf.Clamp01((Mathf.Abs(v + .28f) - .055f) * 16);
                    tex.SetPixel(x, y, new Color(1, 1, 1, a));
                }
            tex.Apply(false, true);
            return Make(tex);
        }

        void Walk()
        {
            var hero = GameSession.Hero;
            if (hero == null || hero.IsDead || hero.Riding != null) { tracking = false; running = false; return; }
            Vector2 pos = hero.Position, move = pos - previous;
            previous = pos;
            if (!tracking || move.sqrMagnitude > 24 * 24) { tracking = true; running = false; distance = 0; return; }
            if (VisualPresetManager.SoftWorld) SandMotion(pos, move);
            distance += move.magnitude;
            if (distance < 9) return;
            distance %= 9;
            Vector2 dir = move.normalized;
            var foot = pos + new Vector2(-dir.y, dir.x) * (cursor % 2 == 0 ? 2.15f : -2.15f);
            int ground = Surface(foot);
            bool wet = VisualPresetManager.SoftWorld && ground != 3 && Surf(ref foot);
            if (!wet && ground != 1) return;
            if (wet && logSurf) { Debug.Log("[Sunshore] F8 shore ripple"); logSurf = false; }
            if (!wet && logSand) { Debug.Log("[Sunshore] sand footprint"); logSand = false; }
            var r = steps[cursor];
            age[cursor] = 0;
            cursor = (cursor + 1) % steps.Length;
            r.sprite = wet ? ring : boot;
            r.transform.position = foot;
            r.transform.rotation = wet ? Quaternion.identity : Quaternion.Euler(0, 0, Mathf.Atan2(-dir.x, dir.y) * Mathf.Rad2Deg);
            r.enabled = true;
        }

        public void Tick(Camera camera)
        {
            if (!camera || !FeelConfig.FxOn) { Hide(); return; }
            if (!root.gameObject.activeSelf) root.gameObject.SetActive(true);
            bool soft = VisualPresetManager.SoftWorld;
            if (painted.gameObject.activeSelf != soft)
            {
                painted.gameObject.SetActive(soft);
                if (!soft)
                {
                    lastCast = -1;
                    pulseStart = -100f;
                    running = false;
                    wash.enabled = false;
                    foreach (var d in dust) d.Render.enabled = false;
                    foreach (var step in steps) if (step.sprite == ring) step.enabled = false;
                }
            }
            TickDepth(camera);
            if (soft)
            {
                CloudLight(camera);
                GroundLight(camera);
            }
            Wind(camera);
            Walk();
            TickTracks(camera);
            TickWildlife(camera);
            for (int i = 0; i < steps.Length; i++)
            {
                var r = steps[i];
                if (!r.enabled) continue;
                bool wet = r.sprite == ring;
                float u = age[i] += Time.deltaTime / (wet ? .82f : 3.8f);
                if (u >= 1) { r.enabled = false; continue; }
                float w = 6 + u * 17;
                r.transform.localScale = (wet ? new Vector3(w, w * .46f, 1) : new Vector3(3.1f, 5, 1)) / 64;
                r.color = wet ? new Color(1, 1, .98f, .84f * (1-u)) : new Color(.53f, .31f, .17f, .31f * (1-u));
            }
        }

        public void Hide()
        {
            if (!root || !root.gameObject.activeSelf) return;
            root.gameObject.SetActive(false);
            tracking = false;
            ResetTracks();
            ResetWildlife();
            foreach (var r in steps) r.enabled = false;
            foreach (var r in leaves) if (r) r.enabled = false;
        }

        public void Dispose()
        {
            if (root) Object.Destroy(root.gameObject);
            foreach (var asset in owned) Object.Destroy(asset);
        }
    }
}
