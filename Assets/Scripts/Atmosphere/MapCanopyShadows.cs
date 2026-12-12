using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Canopy / dapple shadows (spec atlas D, V1.1): sprites FIXED to map anchors (config canopyShadows, placed by Tools/place-galecrest-canopy-shadows.py on bright
    /// walkable path / grass only: the painting already has its own dark shadows), drawn with the multiply shader just over the ground painting and under every
    /// unit. Strength, length (stretch along the sun direction, light from the top-left so shadows fall bottom-right) and warmth follow the hour curve
    /// (config shadowHours, linear between keys, wrapping at midnight). The colour is the transmitted tint (#647054 day, #716048 dusk), not an alpha overlay.
    /// </summary>
    public sealed class MapCanopyShadows : MonoBehaviour
    {
        sealed class Item { public SpriteRenderer Sr; public Vector2 Pos, Center, Radius; public float Size, Aspect, Strength, Now; }
        static MapCanopyShadows current;
        Material mat;
        void OnDestroy() { if (mat != null) Destroy(mat); if (current == this) current = null; }

        /// <summary>0..1 canopy shade at a world point: soft ellipse of each shadow x its current strength (1 = a full-strength 0.24 shadow). Used by MapEntityShade.</summary>
        public static float Field(Vector2 p)
        {
            if (current == null) return 0f;
            float best = 0f;
            foreach (Item it in current.items)
            {
                Vector2 d = p - it.Center; float u = d.x / it.Radius.x, v = d.y / it.Radius.y, q = u * u + v * v;
                if (q >= 1f) continue;
                best = Mathf.Max(best, (1f - q) * Mathf.Clamp01(it.Now / 0.24f));
            }
            return Mathf.Clamp01(best * 1.6f); // the mask is mostly dim: the ellipse core counts as full shade
        }

        static readonly Vector2 SunDir = new Vector2(0.75f, -0.66f).normalized; // same as FakeSun.Direction: top-left sun, shadows fall bottom-right
        MapAtmosphereConfig cfg; readonly System.Collections.Generic.List<Item> items = new System.Collections.Generic.List<Item>();
        Color tintDay = Color.gray, tintWarm = Color.gray;

        public static void Create(Transform parent, MapAtmosphereConfig c, Transform mapRoot)
        {
            var anchors = new System.Collections.Generic.List<MapAtmosphereConfig.ShadowAnchor>();
            if (c.canopyShadows != null) anchors.AddRange(c.canopyShadows);
            if (MapAtmosphereDebug.LayerOff("canopy-shadows")) return; // dev A/B
            if (c.treeShadows != null) anchors.AddRange(FromTrees(c.treeShadows, mapRoot));
            if (anchors.Count == 0) return;
            c.canopyShadows = anchors.ToArray();
            var go = new GameObject("CanopyShadows");
            go.transform.SetParent(parent, false);
            go.AddComponent<MapCanopyShadows>().Init(c);
        }

        /// <summary>One shadow per big tree sprite (largest first), thinned so two shadows never stack; falls bottom-right of the trunk base (sun top-left).</summary>
        static System.Collections.Generic.List<MapAtmosphereConfig.ShadowAnchor> FromTrees(MapAtmosphereConfig.TreeShadows t, Transform root)
        {
            var list = new System.Collections.Generic.List<MapAtmosphereConfig.ShadowAnchor>();
            var trees = new System.Collections.Generic.List<SpriteRenderer>();
            foreach (SpriteRenderer sr in root.GetComponentsInChildren<SpriteRenderer>(true))
                if (sr.sprite != null && sr.name.Contains(t.match) && sr.transform.parent == root) trees.Add(sr);
            trees.Sort((a, b) => b.sprite.bounds.size.x.CompareTo(a.sprite.bounds.size.x));
            string[] tex = t.textures != null && t.textures.Length > 0 ? t.textures : new[] { "GF_D_Shadow_CanopyRound" };
            foreach (SpriteRenderer sr in trees)
            {
                Vector2 b = sr.transform.position;
                float size = Mathf.Max(t.minSize, sr.sprite.bounds.size.x * t.sizeMul);
                Vector2 c = b + SunDir * size * 0.28f + Vector2.up * size * 0.06f;
                bool near = false;
                foreach (MapAtmosphereConfig.ShadowAnchor a in list) if ((new Vector2(a.x, a.y) - c).sqrMagnitude < t.minSpacing * t.minSpacing) { near = true; break; }
                if (near) continue;
                list.Add(new MapAtmosphereConfig.ShadowAnchor { tex = tex[list.Count % tex.Length], x = c.x, y = c.y, size = size, strength = t.strength });
            }
            return list;
        }

        void Init(MapAtmosphereConfig c)
        {
            cfg = c;
            ColorUtility.TryParseHtmlString(c.shadowTint, out tintDay); ColorUtility.TryParseHtmlString(c.shadowTintWarm, out tintWarm);
            Shader sh = Resources.Load<Shader>("Shaders/AtmosphereMultiply");
            if (sh == null || !sh.isSupported) { Debug.LogWarning("[ZenoniaProto] AtmosphereMultiply shader missing: no canopy shadows"); enabled = false; return; }
            mat = new Material(sh) { hideFlags = HideFlags.HideAndDontSave };
            current = this;
            mat.SetFloat("_Gain", c.maskGain); mat.SetFloat("_Gamma", c.maskGamma);
            var sprites = new System.Collections.Generic.Dictionary<string, Sprite>();
            foreach (MapAtmosphereConfig.ShadowAnchor a in c.canopyShadows)
            {
                Sprite s;
                if (!sprites.TryGetValue(a.tex, out s))
                {
                    Texture2D tex = SpriteSheet.TryLoad(c.texRoot + a.tex);
                    if (tex == null) { Debug.LogWarning("[ZenoniaProto] Atmosphere texture missing Resources/" + c.texRoot + a.tex + ".png: shadow skipped"); sprites[a.tex] = null; continue; }
                    tex.wrapMode = TextureWrapMode.Clamp;
                    sprites[a.tex] = s = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0.5f), tex.width);
                }
                if (s == null) continue;
                SpriteRenderer sr = ProceduralSprites.Child(transform, "Shadow_" + a.tex, s);
                sr.sharedMaterial = mat;
                sr.sortingOrder = GameConfig.GroundOrder + 2;
                sr.transform.rotation = Quaternion.Euler(0f, 0f, a.rot);
                items.Add(new Item { Sr = sr, Pos = new Vector2(a.x, a.y), Size = a.size, Aspect = (float)s.texture.height / s.texture.width, Strength = a.strength });
            }
        }

        void LateUpdate()
        {
            var mark = MapAtmosphereStats.Start();
            Tick();
            MapAtmosphereStats.Stop(mark);
        }

        void Tick()
        {
            float h = (float)DayNightTime.Hour;
            float strength = 1f, length = 1f, warm = 0f;
            MapAtmosphereConfig.ShadowHourKey[] k = cfg.shadowHours;
            if (k != null && k.Length > 0) Sample(k, h, out strength, out length, out warm);
            Color tint = Color.Lerp(tintDay, tintWarm, warm);
            Camera cam = Camera.main; Vector2 camPos = cam != null ? (Vector2)cam.transform.position : Vector2.zero;
            Vector2 viewHalf = cam != null && cam.orthographic ? new Vector2(cam.orthographicSize * cam.aspect, cam.orthographicSize) : new Vector2(1e5f, 1e5f);
            foreach (Item it in items)
            {
                float a = it.Strength * strength * cfg.canopyShadowGain;
                // only shadows near the view are enabled: hundreds of off-screen quads cost culling time for nothing
                it.Sr.enabled = a > 0.004f && Mathf.Abs(it.Pos.x - camPos.x) < viewHalf.x + it.Size && Mathf.Abs(it.Pos.y - camPos.y) < viewHalf.y + it.Size;
                it.Sr.color = new Color(tint.r, tint.g, tint.b, a);
                // stretch along the sun direction by `length`, the shadow keeps its noon centre on the anchor's tree side
                Vector2 c = it.Pos + SunDir * (it.Size * 0.5f * (length - 1f));
                it.Sr.transform.position = new Vector3(c.x, c.y, 0f);
                float sw = it.Size * (1f + 0.5f * (length - 1f)), sh = it.Size * it.Aspect;
                it.Sr.transform.localScale = new Vector3(sw, sh, 1f);
                it.Center = c; it.Radius = new Vector2(sw * 0.4f, sh * 0.4f); it.Now = a;
            }
        }

        /// <summary>Linear blend of the two hour keys round `h` (keys sorted by hour, wrapping over midnight).</summary>
        static void Sample(MapAtmosphereConfig.ShadowHourKey[] k, float h, out float strength, out float length, out float warm)
        {
            int n = k.Length, hi = 0;
            while (hi < n && k[hi].hour <= h) hi++;
            MapAtmosphereConfig.ShadowHourKey a = k[(hi - 1 + n) % n], b = k[hi % n];
            float ah = a.hour, bh = b.hour + (hi >= n ? 24f : 0f), hh = h + (h < ah ? 24f : 0f);
            float t = bh > ah ? Mathf.Clamp01((hh - ah) / (bh - ah)) : 0f;
            strength = Mathf.Lerp(a.strength, b.strength, t); length = Mathf.Lerp(a.length, b.length, t); warm = Mathf.Lerp(a.warm, b.warm, t);
        }
    }
}
