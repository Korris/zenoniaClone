using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// One hand-painted Moon Prison piece (BM04 hybrid, 23/12/2026) on a SpriteRenderer with Shaders/MoonPrisonSprite: the sprite's RGB is never
    /// remapped, only the shader values (reveal / dissolve / flow / glow) and the renderer colour (alpha) change.
    /// Placement helpers keep the 2.5D rules of ClericLightFx: an UPRIGHT piece stands on the camera-facing picture plane (heights x PictureRise,
    /// billboard rotation), a GROUND piece (the seal) lies flat and is squashed by ClericLightFx.Squash on the flat view; its spin turns a child
    /// so the squash does not shear it.
    /// Also owns the loading of the seven painted PNGs (Resources/Sprites/classes/wizard/skills/astral-kin/moon-prison/hybrid).
    /// </summary>
    public sealed class BattlemageMoonPrisonPiece
    {
        const string Dir = "Sprites/classes/wizard/skills/astral-kin/moon-prison/hybrid/";
        public const string Seal = "t01-prison-seal", Pillar = "t02-moon-pillar", Crown = "t03-moon-crown", Garland = "t04-star-garland",
            Panel = "t05-barrier-panel", Fragment = "t06-moon-fragment", Star = "t07-gold-star";

        static Shader shader;
        static bool failed;
        static readonly Dictionary<string, Texture2D> Tex = new Dictionary<string, Texture2D>();
        static readonly Dictionary<string, Sprite> Sprites = new Dictionary<string, Sprite>();
        static readonly Dictionary<string, Material> Mats = new Dictionary<string, Material>();

        static readonly int MainTexId = Shader.PropertyToID("_MainTex"), ModeId = Shader.PropertyToID("_RevealMode"), RevealId = Shader.PropertyToID("_Reveal"),
            DissolveId = Shader.PropertyToID("_Dissolve"), FlowId = Shader.PropertyToID("_Flow"), FlowAmtId = Shader.PropertyToID("_FlowAmt"),
            GlowId = Shader.PropertyToID("_Glow"), SeedId = Shader.PropertyToID("_Seed");

        /// <summary>True when the shader and every painted piece load (else the caller keeps the old picture).</summary>
        public static bool Ready
        {
            get
            {
                if (shader == null && !failed)
                {
                    shader = Resources.Load<Shader>("Shaders/MoonPrisonSprite");
                    failed = shader == null || !shader.isSupported;
                    if (failed) Debug.LogWarning("[ZenoniaProto] Moon Prison: shader MoonPrisonSprite missing or unsupported, old picture used");
                }
                if (failed) return false;
                foreach (string n in new[] { Seal, Pillar, Crown, Garland, Panel, Fragment, Star })
                    if (TextureOf(n) == null) { failed = true; Debug.LogWarning("[ZenoniaProto] Moon Prison: painted piece " + n + " missing, old picture used"); return false; }
                return true;
            }
        }

        public static Texture2D TextureOf(string name)
        {
            Texture2D t;
            if (!Tex.TryGetValue(name, out t))
            {
                t = Resources.Load<Texture2D>(Dir + name);
                if (t != null) { t.wrapMode = TextureWrapMode.Clamp; t.filterMode = FilterMode.Bilinear; }
                Tex[name] = t;
            }
            return t;
        }

        /// <summary>Sprite of `name`, 1 unit tall at scale 1, pivot (px, py) in uv (the painted foot / centre).</summary>
        static Sprite SpriteOf(string name, Vector2 pivot)
        {
            Sprite s;
            if (!Sprites.TryGetValue(name, out s))
            {
                Texture2D t = TextureOf(name);
                s = Sprite.Create(t, new Rect(0, 0, t.width, t.height), pivot, t.height, 0, SpriteMeshType.FullRect);
                Sprites[name] = s;
            }
            return s;
        }

        /// <summary>Shared material (the particle systems use it too, with the particle texture assigned).</summary>
        public static Material MatOf(string name)
        {
            Material m;
            if (!Mats.TryGetValue(name, out m))
            {
                m = new Material(shader) { name = "BmMoonPrison_" + name, hideFlags = HideFlags.DontSave, mainTexture = TextureOf(name) };
                Mats[name] = m;
            }
            return m;
        }

        public static float Aspect(string name) { Texture2D t = TextureOf(name); return (float)t.width / t.height; }

        // ---- instance ----
        readonly Transform holder, body;
        readonly SpriteRenderer sr;
        readonly MaterialPropertyBlock block = new MaterialPropertyBlock();
        readonly bool ground;
        readonly float aspect;
        readonly Texture2D tex;
        readonly float seed;

        public BattlemageMoonPrisonPiece(Transform parent, string name, Vector2 pivot, bool ground)
        {
            this.ground = ground;
            aspect = Aspect(name); tex = TextureOf(name); seed = Random.value * 50f;
            holder = new GameObject("Bm" + name).transform;
            holder.SetParent(parent, false);
            body = new GameObject("Sprite").transform;
            body.SetParent(holder, false);
            sr = body.gameObject.AddComponent<SpriteRenderer>();
            sr.sprite = SpriteOf(name, pivot);
            sr.sharedMaterial = MatOf(name);
            sr.enabled = false;
        }

        public SpriteRenderer Renderer { get { return sr; } }

        /// <summary>Upright piece: foot at ground point `foot` (+ `height` units up the picture), turned `deg` on screen, `w` x `h` units.</summary>
        public void PlaceUpright(Vector2 foot, float height, float deg, float w, float h, bool flipX, int order)
        {
            bool deep = ClericLightFx.Deep;
            holder.position = HybridFxAssets.Point(foot, new Vector2(0f, height));
            holder.rotation = HybridFxAssets.Billboard(deg);
            holder.localScale = Vector3.one;
            body.localRotation = Quaternion.identity;
            body.localScale = new Vector3(w / aspect, h * (deep ? ClericLightFx.PictureRise : 1f), 1f);
            sr.flipX = flipX;
            sr.sortingOrder = order;
        }

        /// <summary>Ground piece: centre at `at`, diameter `d` units, spinning `spinDeg`.</summary>
        public void PlaceGround(Vector2 at, float d, float spinDeg, int order)
        {
            holder.position = new Vector3(at.x, at.y, 0f);
            holder.rotation = Quaternion.identity;
            holder.localScale = new Vector3(1f, ClericLightFx.Deep ? 1f : ClericLightFx.Squash, 1f);
            body.localRotation = Quaternion.Euler(0f, 0f, spinDeg);
            body.localScale = new Vector3(d / aspect, d / aspect, 1f);   // width = d, painted proportions kept
            sr.sortingOrder = order;
        }

        /// <summary>Alpha envelope + shader values; alpha 0 hides the piece. mode: 0 none, 1 vertical rise, 2 angular.</summary>
        public void Look(float alpha, int mode = 0, float reveal = 1f, float dissolve = 0f, float glow = 0f, float flow = 0f, float flowAmt = 0f)
        {
            bool on = alpha > 0.003f && FeelConfig.FxOn;
            sr.enabled = on;
            if (!on) return;
            sr.color = new Color(1f, 1f, 1f, alpha);
            sr.GetPropertyBlock(block);
            block.SetTexture(MainTexId, tex);
            block.SetFloat(ModeId, mode); block.SetFloat(RevealId, reveal); block.SetFloat(DissolveId, dissolve);
            block.SetFloat(GlowId, glow); block.SetFloat(FlowId, flow); block.SetFloat(FlowAmtId, flowAmt); block.SetFloat(SeedId, seed);
            sr.SetPropertyBlock(block);
        }

        public void Remove() { if (holder != null) Object.Destroy(holder.gameObject); }
    }
}
