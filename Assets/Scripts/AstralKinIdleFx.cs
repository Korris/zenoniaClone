using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Little particle effects of the Astral Kin Warrior idle "Little Hero, Big Sword" (16/12/2026, user: "nếu hắt xì thì có 1 cục hơi bay
    /// ra, còn rớt thanh kiếm thì phải có hiệu ứng chạm xuống nền nhà chứ"). Particle System only (sprite-rules: no sprite-frame VFX),
    /// soft round puffs (the shared soft-ellipse texture), cozy pastel per world-art-direction-rules:
    ///   Sneeze      a small cream cloud bursting from the mouth, drifting and swelling, gone in ~0.55 s, + 3 tiny droplets.
    ///   SwordImpact where the heavy sword tip hits the ground: low dust puff in the map's ground colour, a few pebbles / crumbs hopping out,
    ///               2 sparkles, and a flat dent ring that widens and fades (~0.45 s).
    /// One ParticleSystem per kind, shared by every idle hero (world space, emit-only), sorted with the hero.
    /// </summary>
    public static class AstralKinIdleFx
    {
        static ParticleSystem puffPs, dustPs, bitsPs, ringPs;
        static Material mat;

        static Material Mat
        {
            get
            {
                if (mat == null)
                {
                    mat = new Material(Shader.Find("Sprites/Default")) { name = "AstralIdleFxSoft" };
                    mat.mainTexture = SoftDot(); // white soft round blob (the shadow blob texture is black: puffs came out black, 16/12)
                }
                return mat;
            }
        }

        static Texture2D SoftDot()
        {
            const int n = 64;
            var t = new Texture2D(n, n, TextureFormat.RGBA32, false) { wrapMode = TextureWrapMode.Clamp, filterMode = FilterMode.Bilinear, hideFlags = HideFlags.DontSave };
            var px = new Color32[n * n];
            for (int y = 0; y < n; y++)
                for (int x = 0; x < n; x++)
                {
                    float dx = (x + 0.5f) / n * 2f - 1f, dy = (y + 0.5f) / n * 2f - 1f;
                    float d = Mathf.Sqrt(dx * dx + dy * dy);
                    float a = Mathf.Clamp01((1f - d) / 0.35f); // solid core, soft rim (a puffy cartoon blob, not a gaussian haze)
                    px[y * n + x] = new Color32(255, 255, 255, (byte)(a * 255f));
                }
            t.SetPixels32(px);
            t.Apply(false, true);
            return t;
        }

        static ParticleSystem Get(ref ParticleSystem ps, string name, float gravity)
        {
            if (ps == null) ps = WantedFxParticles.Create(null, "AstralIdleFx_" + name, Mat, 0, 64, gravity);
            return ps;
        }

        static void Emit(ParticleSystem ps, Vector3 pos, Vector3 vel, Vector3 size3, Color c, float life, int order)
        {
            ps.GetComponent<ParticleSystemRenderer>().sortingOrder = order;
            var p = new ParticleSystem.EmitParams
            {
                position = pos, velocity = vel, startSize3D = size3, startColor = c, startLifetime = life, applyShapeToPosition = false
            };
            ps.Emit(p, 1);
        }

        /// <summary>Ground dust colour of the current map (pastel crumbs on Sweet Citadel, sand on Sunshore, snow on Frost Hollow).</summary>
        public static Color GroundDust()
        {
            string id = MapRegistry.Current != null ? MapRegistry.Current.Id : "";
            id = (id ?? "").ToLowerInvariant();
            if (id.Contains("sweet")) return new Color32(0xF2, 0xD6, 0xCF, 255);
            if (id.Contains("sunshore") || id.Contains("beach") || id.Contains("dune")) return new Color32(0xEB, 0xD2, 0xA0, 255);
            if (id.Contains("frost") || id.Contains("snow")) return new Color32(0xEE, 0xF3, 0xFA, 255);
            return new Color32(0xD9, 0xC3, 0xA0, 255);
        }

        /// <summary>Sneeze cloud at the mouth (world units; `u` = world units per idle-frame px, so sizes follow the hero scale).</summary>
        public static void Sneeze(Vector3 mouth, float u, int order)
        {
            ParticleSystem ps = Get(ref puffPs, "Sneeze", 0f);
            Color cream = new Color32(0xFF, 0xF7, 0xEA, 240), shade = new Color32(0xE6, 0xEA, 0xF4, 225);
            // the burst goes forward (towards the viewer = down the screen) and fans out, swelling as it drifts (user 16/12: "1 cục hơi bay ra")
            for (int i = 0; i < 8; i++)
            {
                float a = Mathf.Lerp(-55f, 55f, i / 7f) - 90f;
                Vector3 dir = Quaternion.Euler(0, 0, a) * Vector3.right;
                float s = Random.Range(20f, 30f) * u; // V3.2: -10 %, faster forward so the face reads again
                Emit(ps, mouth + dir * 6f * u, dir * Random.Range(95f, 140f) * u, new Vector3(s, s * 0.85f, 1f), i % 2 == 0 ? cream : shade, Random.Range(0.45f, 0.6f), order);
            }
            Emit(ps, mouth + new Vector3(0f, -6f * u, 0f), new Vector3(0f, -75f * u, 0f), new Vector3(41f * u, 34f * u, 1f), cream, 0.45f, order + 1); // the main cloud
            for (int i = 0; i < 4; i++) // tiny droplets
            {
                Vector3 v = Quaternion.Euler(0, 0, Random.Range(-150f, -30f)) * Vector3.right * Random.Range(130f, 180f) * u;
                Emit(ps, mouth, v, new Vector3(5f * u, 5f * u, 1f), new Color32(0xD8, 0xEE, 0xFF, 235), 0.32f, order + 2);
            }
        }

        /// <summary>Heavy sword tip hitting the ground at `tip` (world), feet row `groundY`.</summary>
        public static void SwordImpact(Vector3 tip, float groundY, float u, int order)
        {
            Color dust = GroundDust();
            Vector3 at = new Vector3(tip.x, Mathf.Max(groundY, tip.y), 0f);
            ParticleSystem ring = Get(ref ringPs, "Dent", 0f);
            Color dent = new Color(dust.r * 0.62f, dust.g * 0.55f, dust.b * 0.58f, 0.55f);
            Emit(ring, at, Vector3.zero, new Vector3(44f * u, 13f * u, 1f), dent, 0.45f, order - 1);
            ParticleSystem d = Get(ref dustPs, "Dust", 0f);
            for (int i = 0; i < 7; i++)
            {
                float side = i % 2 == 0 ? 1f : -1f;
                Vector3 v = new Vector3(side * Random.Range(45f, 110f), Random.Range(10f, 45f), 0f) * u;
                float s = Random.Range(12f, 22f) * u;
                Emit(d, at + new Vector3(side * 4f * u, 2f * u, 0f), v, new Vector3(s, s * 0.8f, 1f), new Color(dust.r, dust.g, dust.b, 0.85f), Random.Range(0.35f, 0.5f), order + 1);
            }
            ParticleSystem b = Get(ref bitsPs, "Bits", 22f);
            Color pebble = new Color(dust.r * 0.75f, dust.g * 0.68f, dust.b * 0.66f, 1f);
            for (int i = 0; i < 5; i++)
            {
                Vector3 v = new Vector3(Random.Range(-90f, 90f), Random.Range(110f, 170f), 0f) * u;
                float s = Random.Range(3.5f, 6f) * u;
                Emit(b, at, v, new Vector3(s, s, 1f), i < 3 ? pebble : new Color32(0xFF, 0xF4, 0xC9, 255), Random.Range(0.35f, 0.45f), order + 2);
            }
        }
    }
}
