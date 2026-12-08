using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// The "seen through water" layer of the sea-floor look (ChatGPT mood test V4, 05/12/2026, user: "sao cái map cứ có sàn cát vậy, đây là ở dưới đáy biển mà"):
    /// a light teal water tint + a faint caustic pass over EVERYTHING (heroes and monsters too, so they sit in the water), a deep-blue edge vignette,
    /// drifting jellyfish glowing over the abyss and small fish schools crossing the view. All picture-only and cheap (a few quads + one particle system).
    /// </summary>
    public sealed partial class UnderwaterAmbience
    {
        static readonly Color WaterTint = new Color(0.09f, 0.36f, 0.47f, 0.09f);      // teal veil over the whole scene (review 1: 0.06-0.10; it also lies over the ground warnings)
        static readonly Color VignetteTint = new Color(0.03f, 0.12f, 0.24f, 0.42f);   // #082C50-ish deep water at the screen edges
        static readonly Color JellyTint = new Color(0.62f, 0.78f, 1f, 0.55f);
        static readonly Color FishTint = new Color(0.09f, 0.294f, 0.412f, 0.35f);    // review 1: #174B69 a0.35, softer than black

        SpriteRenderer tint, vignette, overCaustics;
        ParticleSystem fish, fishL;
        float nextSchool = 1.5f;

        void BuildWaterLayer()
        {
            Shader def = Shader.Find("Sprites/Default");
            if (def != null)
            {
                tint = ProceduralSprites.Child(transform, "UW_WaterTint", ProceduralSprites.White(false));
                tint.color = WaterTint;
                tint.sortingOrder = FeelConfig.FxOrder - 90;                                     // over units / props, under combat FX, HP bars and HUD
                Texture2D v = UnderwaterAmbienceTextures.Vignette();
                vignette = ProceduralSprites.Child(transform, "UW_Vignette", Sprite.Create(v, new Rect(0, 0, v.width, v.height), new Vector2(0.5f, 0.5f), v.width, 0, SpriteMeshType.FullRect));
                vignette.color = VignetteTint;
                vignette.sortingOrder = FeelConfig.FxOrder - 89;
                var mf = new Material(def) { name = "UW_Fish", hideFlags = HideFlags.DontSave, mainTexture = UnderwaterAmbienceTextures.Fish() };
                fish = WantedFxParticles.Create(transform, "UW_Fish", mf, FeelConfig.FxOrder - 88, 60, 0f);
                var fm = fish.main; fm.loop = true;
                var fr = fish.GetComponent<ParticleSystemRenderer>(); fr.renderMode = ParticleSystemRenderMode.Billboard;
                var noise = fish.noise; noise.enabled = true; noise.strength = 2.5f; noise.frequency = 0.25f; noise.scrollSpeed = 0.2f; noise.damping = false;
                var sz = fish.sizeOverLifetime; sz.enabled = false;
                fishL = Object.Instantiate(fish.gameObject, transform).GetComponent<ParticleSystem>();   // the same school swimming left: the sprite mirrored
                fishL.name = "UW_FishL";
                fishL.GetComponent<ParticleSystemRenderer>().flip = new Vector3(1f, 0f, 0f);
            }
            Shader cs = Resources.Load<Shader>("Shaders/UnderwaterCaustics");
            if (cs != null && cs.isSupported)
            {
                var m = new Material(cs) { name = "UW_CausticsOver", hideFlags = HideFlags.DontSave };
                m.SetColor("_Color", new Color(0.737f, 0.91f, 0.875f, 0.1f));                  // faint: the hero visibly stands in the same moving light
                m.SetFloat("_Scale", 7f * T); m.SetFloat("_Speed", 0.5f);
                m.SetVector("_Drift", new Vector4(1.2f, 0.8f, -0.9f, 1.1f));
                overCaustics = ProceduralSprites.Child(transform, "UW_CausticsOver", ProceduralSprites.White(false));
                overCaustics.sharedMaterial = m;
                overCaustics.sortingOrder = FeelConfig.FxOrder - 91;
            }
            Shader add = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (add != null && setup.Jellies != null)
            {
                var mj = new Material(add) { name = "UW_Jelly", hideFlags = HideFlags.DontSave };
                mj.SetFloat("_Intensity", 1f);
                Texture2D jt = UnderwaterAmbienceTextures.Jelly();
                Sprite js = Sprite.Create(jt, new Rect(0, 0, jt.width, jt.height), new Vector2(0.5f, 0.5f), jt.width / 14f, 0, SpriteMeshType.FullRect); // 14 units wide
                jellies = new SpriteRenderer[setup.Jellies.Length];
                for (int i = 0; i < jellies.Length; i++)
                {
                    jellies[i] = ProceduralSprites.Child(transform, "UW_Jelly" + i, js);
                    jellies[i].sharedMaterial = mj;
                    jellies[i].color = JellyTint;
                    jellies[i].sortingOrder = GameConfig.GroundOrder + 4;                      // drifting deep in the trench: under every unit
                }
            }
        }

        SpriteRenderer[] jellies;

        /// <summary>Per frame: the veil / vignette / over-caustics follow the camera; jellies bob and drift; a fish school crosses the view every 10-18 s.</summary>
        void TickWater(Camera cam, float halfW, float halfH, float lod)
        {
            Vector3 c = cam.transform.position;
            foreach (SpriteRenderer s in new[] { tint, vignette, overCaustics })
            {
                if (s == null) continue;
                s.transform.position = new Vector3(c.x, c.y, 0f);
                s.transform.localScale = new Vector3(halfW * 2.2f, halfH * 2.2f, 1f);
            }
            float t = Time.time;
            if (jellies != null)
                for (int i = 0; i < jellies.Length; i++)
                {
                    Vector2 j = setup.Jellies[i];
                    Vector2 p = World(j.x, j.y) + new Vector2(Mathf.Sin(t * 0.13f + i * 2.1f) * 18f, Mathf.Sin(t * 0.45f + i) * 6f + Mathf.Sin(t * 0.21f + i * 1.3f) * 10f);
                    jellies[i].transform.position = p;
                    float pulse = 0.85f + 0.15f * Mathf.Sin(t * 1.6f + i * 0.9f);
                    jellies[i].transform.localScale = new Vector3(pulse, 2f - pulse, 1f);
                }
            if (fish == null || t < nextSchool) return;
            nextSchool = t + Random.Range(10f, 18f);
            int n = Mathf.Max(3, Mathf.RoundToInt(Random.Range(8, 14) * lod));
            bool right = Random.value < 0.5f;
            Vector2 start = new Vector2(c.x + (right ? -1f : 1f) * (halfW + 20f), c.y + Random.Range(-0.4f, 0.6f) * halfH);
            float vx = (right ? 1f : -1f) * Random.Range(22f, 32f);
            ParticleSystem ps = right ? fish : fishL;
            for (int i = 0; i < n; i++)
                ps.Emit(new ParticleSystem.EmitParams
                {
                    position = new Vector3(start.x + Random.Range(-24f, 24f), start.y + Random.Range(-12f, 12f), 0f),
                    velocity = new Vector3(vx * Random.Range(0.92f, 1.08f), Random.Range(-1.5f, 1.5f), 0f),
                    startSize = Random.Range(5f, 7f), startColor = FishTint,
                    startLifetime = (halfW * 2f + 60f) / Mathf.Abs(vx), applyShapeToPosition = false,
                }, 1);
        }
    }
}
