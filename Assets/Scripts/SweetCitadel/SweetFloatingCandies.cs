using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Candies and biscuits drifting down the chocolate river (living world plan 2.2, P0): pooled sprites on three lanes of the river centre line
    /// (SweetChocolateRiver.Lanes), each lane a little faster than the last (0.35-0.65 tiles/s), slow sideways wander 0.2-0.6 tile, bob 0.02-0.04 H
    /// every 1.8-3 s, rock +-8-15 deg every 3-6 s, size 0.16-0.26 H. A new piece every 2.5-5 s enters just above the view (only while the river is in view,
    /// target 3-6 on screen); when the view arrives on an empty river a few are seeded inside it, fading in. Under the wafer bridges they are cut by a
    /// SpriteMask over each bridge span, so they pass UNDER the deck. Client only, no collider / rigidbody. Art: Sprites/fx/sweet-citadel/candy0..11.
    /// </summary>
    public sealed class SweetFloatingCandies
    {
        const float T = SweetCitadelAmbience.T, H = SweetCitadelAmbience.HeroH;
        const int Pool = 14;
        static readonly float[] LaneSpeed = { 0.42f, 0.5f, 0.6f }, LaneOffset = { -0.45f, 0f, 0.45f };   // speed tiles/s; offset share of the half width

        sealed class Candy
        {
            public SpriteRenderer Sr; public bool Live;
            public float Row, Speed, Lane, Wander, WanderPeriod, Bob, BobPeriod, Rock, RockPeriod, Phase, Size, Age;
        }

        readonly SweetChocolateRiver.Lanes lanes;
        readonly Sprite[] sprites;
        readonly List<Candy> pool = new List<Candy>();
        float nextSpawn = 1f;

        public SweetFloatingCandies(Transform owner, SweetChocolateRiver.Lanes lanes, List<Renderer> all)
        {
            this.lanes = lanes;
            sprites = SweetCitadelAmbience.LoadSet("candy", 12);
            if (sprites.Length == 0) return;
            var root = new GameObject("SC_Candies").transform;
            root.SetParent(owner, false);
            for (int i = 0; i < Pool; i++)
            {
                SpriteRenderer sr = ProceduralSprites.Child(root, "SC_Candy", sprites[0]);
                sr.sortingOrder = GameConfig.GroundOrder + 3;
                sr.maskInteraction = SpriteMaskInteraction.VisibleOutsideMask;
                sr.enabled = false;
                all.Add(sr);
                pool.Add(new Candy { Sr = sr });
            }
            foreach (Vector2Int b in lanes.Bridges) BridgeMask(root, b);
        }

        /// <summary>A mask over one bridge's rows, as wide as the river + 3 tiles each side: candies under it are hidden (they swim under the deck).</summary>
        void BridgeMask(Transform root, Vector2Int rows)
        {
            float c = 0f, half = 0f;
            for (int r = rows.x; r <= rows.y; r++) { c += lanes.Centre[r]; half = Mathf.Max(half, lanes.Half[r]); }
            c /= rows.y - rows.x + 1;
            var go = new GameObject("SC_BridgeMask");
            go.transform.SetParent(root, false);
            var m = go.AddComponent<SpriteMask>();
            m.sprite = ProceduralSprites.White(false);   // 1 x 1 unit, centred
            m.isCustomRangeActive = true;
            m.backSortingOrder = GameConfig.GroundOrder + 2; m.frontSortingOrder = GameConfig.GroundOrder + 3;   // only the candies' order
            float wTiles = (half + 3f) * 2f, hTiles = rows.y - rows.x + 1;
            go.transform.position = SweetCitadelAmbience.World(c, rows.x + hTiles * 0.5f);
            go.transform.localScale = new Vector3(wTiles * T, hTiles * T, 1f);
        }

        /// <summary>Diagnostics line: sprites, pool, live pieces, bridge masks.</summary>
        public string Describe()
        {
            int live = 0; foreach (Candy k in pool) if (k.Live) live++;
            return "sprites " + sprites.Length + " pool " + pool.Count + " live " + live + " bridges " + lanes.Bridges.Count + " rows " + lanes.FirstRow + "-" + lanes.LastRow + " inView " + lastInView;
        }

        bool lastInView;

        public void Tick(float t, float dt, Vector2 cam, float halfW, float halfH, float lod)
        {
            if (pool.Count == 0) return;
            float topRow = (GameConfig.MapH - (cam.y + halfH)) / T, bottomRow = (GameConfig.MapH - (cam.y - halfH)) / T;
            float midCentre = SweetChocolateRiver.CentreAt(lanes, (topRow + bottomRow) * 0.5f) * T;
            bool inView = Mathf.Abs(midCentre - cam.x) < halfW + 6f * T && bottomRow > lanes.FirstRow && topRow < lanes.LastRow;
            lastInView = inView;
            int visible = 0;
            foreach (Candy k in pool)
            {
                if (!k.Live) continue;
                k.Row += k.Speed * dt; k.Age += dt;
                if (k.Row > Mathf.Min(bottomRow + 2f, lanes.LastRow + 0.5f) || !inView) { k.Live = false; k.Sr.enabled = false; continue; }
                visible++;
                Place(k, t);
            }
            if (!inView) return;
            nextSpawn -= dt;
            float want = Mathf.Max(1f, 5f * lod);
            if (visible == 0)   // the view arrived on an empty river (start, teleport): seed a few inside it, fading in
            {
                for (int i = 0; i < Mathf.CeilToInt(want * 0.6f); i++) Spawn(Random.Range(Mathf.Max(topRow, lanes.FirstRow), Mathf.Min(bottomRow, lanes.LastRow)), t);
                return;
            }
            if (nextSpawn > 0f || visible >= want + 1f) return;
            nextSpawn = Random.Range(2.5f, 5f) / Mathf.Max(0.25f, lod);
            Spawn(Mathf.Max(lanes.FirstRow, topRow - 1.5f), t);
        }

        void Spawn(float row, float t)
        {
            foreach (Candy k in pool)
            {
                if (k.Live) continue;
                int lane = Random.Range(0, 3);
                k.Live = true; k.Age = 0f; k.Row = row;
                k.Speed = LaneSpeed[lane] + Random.Range(-0.05f, 0.05f);
                k.Lane = LaneOffset[lane] + Random.Range(-0.12f, 0.12f);
                k.Wander = Random.Range(0.2f, 0.6f); k.WanderPeriod = Random.Range(7f, 12f);
                k.Bob = Random.Range(0.02f, 0.04f) * H; k.BobPeriod = Random.Range(1.8f, 3f);
                k.Rock = Random.Range(8f, 15f); k.RockPeriod = Random.Range(3f, 6f);
                k.Phase = Random.value;
                k.Sr.sprite = sprites[Random.Range(0, sprites.Length)];
                k.Size = Random.Range(0.16f, 0.26f) * H * MapUnitScale.Current;   // H as drawn: units are drawn x1.5 on the Vivid maps (first in-game run: candies read as crumbs)
                Vector2 s = k.Sr.sprite.bounds.size;
                float sc = k.Size / Mathf.Max(0.001f, Mathf.Max(s.x, s.y));
                k.Sr.transform.localScale = new Vector3(Random.value < 0.5f ? -sc : sc, sc, 1f);
                k.Sr.enabled = true;
                Place(k, t);
                return;
            }
        }

        void Place(Candy k, float t)
        {
            float half = Mathf.Max(0.8f, lanes.Half[Mathf.Clamp(Mathf.FloorToInt(k.Row), lanes.FirstRow, lanes.LastRow)] - 0.9f);   // keep off the bank
            float side = k.Lane * half + k.Wander * Mathf.Sin((t / k.WanderPeriod + k.Phase) * Mathf.PI * 2f);
            float x = SweetChocolateRiver.CentreAt(lanes, k.Row) + side;
            Vector2 p = SweetCitadelAmbience.World(x, k.Row);
            p.y += k.Bob * Mathf.Sin((t / k.BobPeriod + k.Phase) * Mathf.PI * 2f);
            k.Sr.transform.position = new Vector3(p.x, p.y, 0f);
            k.Sr.transform.rotation = Quaternion.Euler(0f, 0f, k.Rock * Mathf.Sin((t / k.RockPeriod + k.Phase * 0.7f) * Mathf.PI * 2f));
            Color c = Color.white; c.a = Mathf.Clamp01(k.Age / 0.6f);
            k.Sr.color = c;
        }
    }
}
