using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>The static pieces of the sea-floor look, built once per map (see UnderwaterAmbience).</summary>
    public sealed partial class UnderwaterAmbience
    {
        const string KelpArt = "Sprites/village/tiles/lunar-reef-kelp-"; // kelp-0.png .. kelp-N.png, ChatGPT-painted, foot at the bottom centre

        void BuildStatic()
        {
            BuildCaustics();
            BuildGlows();
            BuildKelp();
            BuildShafts();
            BuildWaterLayer();
            Shader add = Resources.Load<Shader>("Shaders/SpriteAdditive");
            Shader def = Shader.Find("Sprites/Default");
            if (def != null)
            {
                var mb = new Material(def) { name = "UW_Bubble", hideFlags = HideFlags.DontSave, mainTexture = UnderwaterAmbienceTextures.Bubble() };
                bubbles = WantedFxParticles.Create(transform, "UW_Bubbles", mb, FeelConfig.FxOrder - 60, 160, 0f);
                var bm = bubbles.main; bm.loop = true;
                var noise = bubbles.noise; noise.enabled = true; noise.strength = 1.9f; noise.frequency = 0.6f; noise.scrollSpeed = 0.4f; noise.damping = false; // +-0.12 tile wobble
                var sz = bubbles.sizeOverLifetime; sz.size = new ParticleSystem.MinMaxCurve(1f, new AnimationCurve(new Keyframe(0f, 0.7f), new Keyframe(1f, 1.15f)));
            }
            if (add != null)
            {
                var mp = new Material(add) { name = "UW_Plankton", hideFlags = HideFlags.DontSave, mainTexture = UnderwaterAmbienceTextures.Dot() };
                mp.SetFloat("_Intensity", 1f);
                plankton = WantedFxParticles.Create(transform, "UW_Plankton", mp, FeelConfig.FxOrder - 61, 120, 0f);
                var pm = plankton.main; pm.loop = true;
                var noise = plankton.noise; noise.enabled = true; noise.strength = 0.8f; noise.frequency = 0.15f; noise.scrollSpeed = 0.1f; noise.damping = false;
                var sz = plankton.sizeOverLifetime; sz.enabled = false;
            }
            ventDebt = new float[setup.BubbleVents.Length];
        }

        void BuildCaustics()
        {
            Shader s = Resources.Load<Shader>("Shaders/UnderwaterCaustics");
            if (s == null || !s.isSupported) return;
            var m = new Material(s) { name = "UW_Caustics", hideFlags = HideFlags.DontSave };
            m.SetColor("_Color", CausticTint);
            m.SetFloat("_Scale", 6f * T);                                                          // one period holds ~4 cells of ~1.5 tiles (2.6 tiles showed a visible grid)
            m.SetVector("_Drift", new Vector4(0.10f * T * 0.8f, 0.10f * T * 0.6f, -0.06f * T * 0.7f, 0.06f * T * 0.7f)); // 0.10 / 0.06 tile/s, opposite ways
            m.SetFloat("_Speed", 0.6f);                                                            // warp cycle ~8-12 s
            m.SetFloat("_Sharp", 4.5f);
            m.SetFloat("_Patch", 0.3f);
            RectInt q = setup.QuietRect;
            if (q.width > 0)
            {
                Vector2 c = World(q.x + q.width * 0.5f - 0.5f, q.y + q.height * 0.5f - 0.5f);
                m.SetVector("_Boost", new Vector4(c.x, c.y, Mathf.Min(q.width, q.height) * 0.5f * T + 2f * T, -0.64f)); // boss court: 36 % caustics
            }
            SpriteRenderer sr = ProceduralSprites.Child(transform, "UW_Caustics", ProceduralSprites.White(false));
            sr.sharedMaterial = m;
            sr.sortingOrder = GameConfig.GroundOrder + 2;                                          // over the painting, under every unit / prop / warning
            sr.transform.position = new Vector3(GameConfig.MapW * 0.5f, GameConfig.MapH * 0.5f, 0f);
            sr.transform.localScale = new Vector3(GameConfig.MapW + 64f, GameConfig.MapH + 64f, 1f);
        }

        void BuildGlows()
        {
            Shader add = Resources.Load<Shader>("Shaders/SpriteAdditive");
            int n = setup.Glows.Length;
            glows = new SpriteRenderer[n]; glowPhase = new float[n];
            if (add == null) return;
            var m = new Material(add) { name = "UW_Glow", hideFlags = HideFlags.DontSave };
            m.SetFloat("_Intensity", 1f);
            Texture2D dot = UnderwaterAmbienceTextures.Dot();
            Sprite sp = Sprite.Create(dot, new Rect(0, 0, dot.width, dot.height), new Vector2(0.5f, 0.5f), dot.width, 0, SpriteMeshType.FullRect); // 1 unit wide
            for (int i = 0; i < n; i++)
            {
                Vector4 g = setup.Glows[i];
                SpriteRenderer sr = ProceduralSprites.Child(transform, "UW_Glow" + i, sp);
                sr.sharedMaterial = m;
                sr.sortingOrder = GameConfig.GroundOrder + 3;
                sr.transform.position = World(g.x, g.y);
                float d = g.z * 2f * T;
                sr.transform.localScale = new Vector3(d, d * 0.8f, 1f);
                glows[i] = sr; glowPhase[i] = 4f + (i * 0.731f % 1f) * 3f;                          // 4-7 s breathing
            }
        }

        void BuildKelp()
        {
            Shader s = Resources.Load<Shader>("Shaders/UnderwaterSway");
            if (s == null || !s.isSupported) return;
            for (int i = 0; i < setup.Kelp.Length; i++)
            {
                Vector3 k = setup.Kelp[i];
                Texture2D tex = Resources.Load<Texture2D>(KelpArt + (int)k.z);
                if (tex == null) continue;
                float h = (k.z % 3 == 0 ? 3f : k.z % 3 == 1 ? 2.2f : 1.6f) * T;                    // design 1.5-3 tiles
                float w = h * tex.width / tex.height;
                var go = new GameObject("UW_Kelp" + i);
                go.transform.SetParent(transform, false);
                Vector2 foot = World(k.x, k.y) + new Vector2(0f, -0.35f * T);
                go.transform.position = new Vector3(foot.x, foot.y, 0f);
                go.AddComponent<MeshFilter>().sharedMesh = UnderwaterAmbienceTextures.KelpMesh(w, h);
                var mr = go.AddComponent<MeshRenderer>();
                var m = new Material(s) { name = "UW_Kelp", hideFlags = HideFlags.DontSave, mainTexture = tex };
                bool quiet = InQuiet(foot);
                m.SetFloat("_Amp", (quiet ? 0.25f : 1f) * Mathf.Lerp(1.8f, 3.2f, h / (3f * T)));   // tip swing ~+-5-8 deg (review 1), boss court 25 %
                m.SetFloat("_Period", 3.5f + (i * 0.618f % 1f) * 2.5f);                            // 3.5-6 s
                m.SetFloat("_Phase", i * 0.377f % 1f);
                mr.sharedMaterial = m;
                mr.sortingOrder = GameConfig.OrderBase(foot.y) + 2;                                 // y-sorted by its foot like a prop
            }
        }

        void BuildShafts()
        {
            int n = setup.Shafts.Length;
            shafts = new SpriteRenderer[n]; shaftBaseAlpha = new float[n];
            Texture2D tex = UnderwaterAmbienceTextures.Shaft();
            Shader add = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (add == null) return;
            var m = new Material(add) { name = "UW_Shaft", hideFlags = HideFlags.DontSave };
            m.SetFloat("_Intensity", 1f);
            Sprite sp = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), new Vector2(0.5f, 0f), tex.height, 0, SpriteMeshType.FullRect); // 1 unit tall, pivot at the floor end
            for (int i = 0; i < n; i++)
            {
                Vector3 d = setup.Shafts[i];
                SpriteRenderer sr = ProceduralSprites.Child(transform, "UW_Shaft" + i, sp);
                sr.sharedMaterial = m;
                sr.sortingOrder = FeelConfig.FxOrder - 70;                                          // layer 6: above units, under combat FX / HP bars
                sr.transform.position = World(d.x, d.y);
                float len = d.z * T, width = Mathf.Lerp(3f, 5f, (i * 0.53f) % 1f) * T;              // 3-5 tiles wide
                sr.transform.localScale = new Vector3(width / (tex.width / (float)tex.height), len, 1f);
                bool quiet = InQuiet(World(d.x, d.y));
                shaftBaseAlpha[i] = Mathf.Lerp(0.09f, 0.14f, (i * 0.71f) % 1f) * (quiet ? 0.45f : 1f);   // design 0.04-0.09 invisible over the painted reef (first shots)
                shafts[i] = sr;
            }
        }
    }
}
