using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>Static pieces and per-frame ticks of the Nullstar Wastes ambience (see NullstarAmbience).</summary>
    public sealed partial class NullstarAmbience
    {
        void BuildStatic()
        {
            Shader def = Shader.Find("Sprites/Default");
            Shader add = Resources.Load<Shader>("Shaders/SpriteAdditive");
            if (def != null)
            {
                Texture2D dot = UnderwaterAmbienceTextures.Dot(), puff = NullstarAmbienceTextures.Puff();
                Sprite ds = Sprite.Create(dot, new Rect(0, 0, dot.width, dot.height), new Vector2(0.5f, 0.5f), dot.width, 0, SpriteMeshType.FullRect);   // 1 unit wide
                Sprite ps = Sprite.Create(puff, new Rect(0, 0, puff.width, puff.height), new Vector2(0.5f, 0.5f), puff.width, 0, SpriteMeshType.FullRect);
                ashMotes = Pool("NS_Ash", ds, def, GameConfig.GroundOrder + 6, 48);
                breathMotes = Pool("NS_Breath", ps, def, GameConfig.GroundOrder + 4, 16);
                BuildCrater(def);
            }
            if (add != null) BuildVeins(add);
            // void tiles far enough from every walkable tile that a puff rising ~1 tile fades out before a road / camp
            for (int y = 0; y < map.Height - 3; y++)
                for (int x = 0; x < map.Width; x++)
                {
                    if (!map.IsSolidTile(x, y)) continue;
                    bool near = false;
                    for (int dy = -2; dy <= 3 && !near; dy++)                   // more room north: the puff rises
                        for (int dx = -2; dx <= 2 && !near; dx++)
                        {
                            int nx = x + dx, ny = y - dy;
                            if (nx >= 0 && ny >= 0 && nx < map.Width && ny < map.Height && !map.IsSolidTile(nx, ny)) near = true;
                        }
                    if (!near) breathTiles.Add(new Vector2Int(x, y));
                }
        }

        void BuildCrater(Shader def)
        {
            Vector2 c = World(CraterCentre.x - 0.5f, CraterCentre.y - 0.5f);
            swirlPivotA = Pivot("NS_CraterA", c); swirlPivotB = Pivot("NS_CraterB", c);
            Texture2D sw = NullstarAmbienceTextures.Swirl();
            Sprite sp = Sprite.Create(sw, new Rect(0, 0, sw.width, sw.height), new Vector2(0.5f, 0.5f), sw.width, 0, SpriteMeshType.FullRect);   // 1 unit wide
            swirlA = Layer(swirlPivotA, "NS_SwirlA", sp, def, GameConfig.GroundOrder + 2, 1f);
            swirlB = Layer(swirlPivotB, "NS_SwirlB", sp, def, GameConfig.GroundOrder + 3, -1f);
            Texture2D dot = UnderwaterAmbienceTextures.Dot();
            Sprite ds = Sprite.Create(dot, new Rect(0, 0, dot.width, dot.height), new Vector2(0.5f, 0.5f), dot.width, 0, SpriteMeshType.FullRect);
            Transform cp = Pivot("NS_CraterCore", World(CraterCentre.x - 0.5f, CraterCentre.y + 0.4f - 0.5f));
            core = Layer(cp, "NS_Core", ds, def, GameConfig.GroundOrder + 4, 1f);
            core.transform.localScale = new Vector3(0.24f, 0.24f, 1f);           // the black eye: ~4.5 x 2.2 tiles inside the 19 x 9 pit
        }

        Transform Pivot(string name, Vector2 at)
        {
            var go = new GameObject(name);
            go.transform.SetParent(transform, false);
            go.transform.position = new Vector3(at.x, at.y, 0f);
            go.transform.localScale = new Vector3(CraterHalf.x * 2f * T, CraterHalf.y * 2f * T, 1f);   // the pit is an ellipse: children spin inside it (skew = perspective)
            return go.transform;
        }

        static SpriteRenderer Layer(Transform parent, string name, Sprite sp, Shader s, int order, float flip)
        {
            SpriteRenderer sr = ProceduralSprites.Child(parent, name, sp);
            sr.sharedMaterial = new Material(s) { name = name, hideFlags = HideFlags.DontSave };
            sr.sortingOrder = order;
            sr.transform.localScale = new Vector3(flip, 1f, 1f);
            return sr;
        }

        void BuildVeins(Shader add)
        {
            var m = new Material(add) { name = "NS_Vein", hideFlags = HideFlags.DontSave };
            m.SetFloat("_Intensity", 1f);
            Texture2D dot = UnderwaterAmbienceTextures.Dot();
            Sprite sp = Sprite.Create(dot, new Rect(0, 0, dot.width, dot.height), new Vector2(0.5f, 0.5f), dot.width, 0, SpriteMeshType.FullRect);
            veins = new SpriteRenderer[Veins.Length];
            for (int i = 0; i < Veins.Length; i++)
            {
                SpriteRenderer sr = ProceduralSprites.Child(transform, "NS_Vein" + i, sp);
                sr.sharedMaterial = m;
                sr.sortingOrder = GameConfig.GroundOrder + 3;
                sr.transform.position = World(Veins[i].x, Veins[i].y);
                float len = Mathf.Lerp(0.9f, 1.6f, (i * 0.61f) % 1f) * T;          // soft halo round a 0.5-1.2 tile crack
                sr.transform.localScale = new Vector3(len * 0.55f, len, 1f);
                veins[i] = sr;
            }
        }

        void TickCrater(float t)
        {
            if (swirlA == null) return;
            float breathe = 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / 8.5f);
            float k = Mathf.Lerp(0.2f, 1f, quiet);                               // -80 % while the boss casts
            swirlA.transform.localRotation = Quaternion.Euler(0f, 0f, -3f * t);  // 3 deg/s inward spin
            swirlB.transform.localRotation = Quaternion.Euler(0f, 0f, 2f * t + 40f);
            Color a = SwirlA; a.a = Mathf.Lerp(0.30f, 0.50f, breathe) * k; swirlA.color = a;   // spec 0.12-0.28 unreadable over the painted pit
            Color b = SwirlB; b.a = Mathf.Lerp(0.30f, 0.45f, 1f - breathe) * k; swirlB.color = b;
            float s = 0.24f * (1f + 0.04f * Mathf.Sin(t * 2f * Mathf.PI / 8.5f + 1.2f));   // core breathes 3-5 %
            core.transform.localScale = new Vector3(s, s, 1f);
            Color cc = Core; cc.a = 0.55f; core.color = cc;
        }

        void TickVeins(float t)
        {
            if (veins == null) return;
            for (int i = 0; i < veins.Length; i++)
            {
                float period = 4f + (i * 0.37f % 1f) * 3f;                      // 4-7 s, phases spread
                float a = Mathf.Lerp(0.15f, 0.45f, 0.5f + 0.5f * Mathf.Sin(t * 2f * Mathf.PI / period + i * 1.9f));
                if (InCourt(veins[i].transform.position)) a *= 0.2f;
                Color c = VeinTint; c.a = a * quiet * quiet; veins[i].color = c;
            }
        }

        void TickAsh(Vector2 c, float halfW, float halfH, float lod)
        {
            if (ashMotes == null) return;
            TickMotes(ashMotes, Time.deltaTime, 0.25f * T);
            ashDebt += 30f / 8f * lod * Mathf.Lerp(0.5f, 1f, quiet) * Time.deltaTime;   // ~30 alive in view, life 6-10 s
            while (ashDebt >= 1f)
            {
                ashDebt -= 1f;
                Vector2 p = new Vector2(c.x + Random.Range(-1.1f, 1.1f) * halfW, c.y + Random.Range(-1.1f, 1.1f) * halfH);
                if (InCourt(p) && Random.value < 0.5f) continue;                  // boss court -50 %
                Vector2 v = new Vector2(Random.Range(0.6f, 1f), Random.Range(0.5f, 0.9f)).normalized * Random.Range(0.15f, 0.35f) * T;
                Color col = Random.value < 0.3f ? Ember : Color.Lerp(AshA, AshB, Random.value); col.a = Random.Range(0.5f, 0.8f);
                Spawn(ashMotes, p, v, Random.Range(0.26f, 0.42f) * T, col, Random.Range(6f, 10f), 0f);   // spec 0.035-0.075 tile / alpha 0.18-0.35: measured in game 8 px, contrast ~15 levels = invisible; ~5x size, 2x alpha
            }
        }

        void TickBreath(Vector2 c, float halfW, float halfH, float lod, float t)
        {
            if (breathMotes == null || breathTiles.Count == 0) return;
            TickMotes(breathMotes, Time.deltaTime, 0.1f * T);
            float pulse = 0.6f + 0.4f * Mathf.Sin(t * 2f * Mathf.PI / 7.5f);   // the abyss breathes (6-9 s)
            breathDebt += 8f / 6.5f * lod * pulse * Time.deltaTime;              // ~8 alive in view, life 5-8 s
            int guard = 0;
            while (breathDebt >= 1f && guard++ < 24)
            {
                Vector2Int tile = breathTiles[Random.Range(0, breathTiles.Count)];
                Vector2 p = World(tile.x, tile.y) + new Vector2(Random.Range(-0.5f, 0.5f) * T, Random.Range(-0.5f, 0.5f) * T);
                if (Mathf.Abs(p.x - c.x) > halfW + T || Mathf.Abs(p.y - c.y) > halfH + T) continue;   // only where the camera looks
                breathDebt -= 1f;
                Color col = Color.Lerp(BreathA, BreathB, Random.value); col.a = Random.Range(0.3f, 0.45f) * (InCourt(p) ? 0.4f : 1f);   // spec 0.08-0.18 vanished on the near-black void
                Spawn(breathMotes, p, new Vector2(Random.Range(-0.03f, 0.03f), Random.Range(0.08f, 0.18f)) * T, Random.Range(0.7f, 1.5f) * T, col, Random.Range(5f, 8f), 1f);
            }
            if (guard >= 24) breathDebt = Mathf.Min(breathDebt, 1f);              // camera over a road: nothing to emit, do not pile up
        }
    }
}
