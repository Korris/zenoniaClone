using System;
using System.Collections.Generic;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Occluders of a map painted as ONE picture (04/12/2026, docs/map-design-rules.md rule 11; user: "khi user đi qua các đồ vật, tòa nhà mà đi ở trên thì
    /// user sẽ bị che, nhưng khi đụng ngang cây cột đèn hoặc đi từ dưới lên thì sẽ bị đụng"). The rows block only an object's base; the height above it
    /// (roof, upper walls, lamp shaft / head, canopy, statue) is walkable and drawn again OVER the hero by these pieces: the same pixels as the ground,
    /// cut out by Tools/painted_map_occluders.py into atlas pages + a JSON list, each piece y-sorted at its object's base. A hero north of the base is
    /// drawn under it, south of it over it. A piece the local hero stands behind turns half transparent (the ground under it is the same picture, so
    /// only the hero shows through). Render only: collision stays in the rows (client and zone server).
    /// </summary>
    public static class PaintedMapOccluders
    {
        [Serializable] class Piece { public int p, ax, ay, w, h, mx, my, tx, ty, by, mc, mw; public string mask; }
        [Serializable] class OccluderFile { public string texture; public int pages; public int tile; public Piece[] pieces; }

        const float KeyAboveBase = 0.35f; // sort line in tiles above the bottom of the base row (the base ellipse of a lamp is ~0.15-0.55 up)

        /// <summary>Called by MapScenery.Build after the props. No-op on maps without occluder data, and in the 2.5D / 3D test views.</summary>
        public static void Build(Transform parent, IGameMap map)
        {
            var tm = map as TileMapBase;
            if (tm == null || string.IsNullOrEmpty(tm.OccluderData) || View25D.Active || Map3D.Active) return;
            TextAsset ta = Resources.Load<TextAsset>(tm.OccluderData);
            if (ta == null) { Debug.LogWarning("[ZenoniaProto] Missing occluder data Resources/" + tm.OccluderData + ".json"); return; }
            OccluderFile f;
            try { f = JsonUtility.FromJson<OccluderFile>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] Bad occluder data " + tm.OccluderData + ": " + e.Message); return; }
            if (f == null || f.pieces == null || f.pages <= 0) return;
            var pages = new Texture2D[f.pages];
            for (int i = 0; i < f.pages; i++) pages[i] = SpriteSheet.TryLoad(f.texture + i);
            float ppu = (float)f.tile / GameConfig.TileUnits; // ground: 64 px per 16-unit tile
            var root = new GameObject("PaintedOccluders").transform;
            root.SetParent(parent, false);
            var fade = root.gameObject.AddComponent<PaintedOccluderFade>();
            foreach (Piece p in f.pieces)
            {
                Texture2D tex = p.p >= 0 && p.p < pages.Length ? pages[p.p] : null;
                if (tex == null) continue;
                // 13/12/2026: an atlas taller than the APK's 2048 px clamp came out scaled, the rect fell outside and Sprite.Create threw, which
                // stopped the whole map build (blank screen on the phone). Skip such a piece instead; the tools keep atlases <= 2048 px.
                if (p.ax < 0 || p.ay < 0 || p.ax + p.w > tex.width || p.ay + p.h > tex.height)
                {
                    Debug.LogWarning("[ZenoniaProto] Occluder piece outside its " + tex.width + "x" + tex.height + " atlas (texture over the platform size limit?): " + f.texture + p.p);
                    continue;
                }
                Sprite s = Sprite.Create(tex, new Rect(p.ax, tex.height - p.ay - p.h, p.w, p.h), Vector2.zero, ppu, 0, SpriteMeshType.FullRect);
                SpriteRenderer sr = ProceduralSprites.Child(root, "Occ_" + p.tx + "_" + p.by, s);
                float x = p.mx / ppu, y = GameConfig.MapH - (p.my + p.h) / ppu;
                sr.transform.position = new Vector3(x, y, 0f);
                float key = GameConfig.MapH - (p.by + 1 - KeyAboveBase) * GameConfig.TileUnits;
                sr.sortingOrder = GameConfig.OrderBase(key) + GameConfig.OrderStride - 1; // over every unit whose feet are on or north of the sort line
                fade.Add(sr, new Rect(x, y, p.w / ppu, p.h / ppu), key, p.mask, p.mw, p.mc / ppu);
            }
        }

        /// <summary>Frees the atlas pages of a map that is no longer shown (WorldBuilder.UnloadGround).</summary>
        public static void Unload(IGameMap map)
        {
            var tm = map as TileMapBase;
            if (tm == null || string.IsNullOrEmpty(tm.OccluderData)) return;
            TextAsset ta = Resources.Load<TextAsset>(tm.OccluderData);
            if (ta == null) return;
            OccluderFile f = JsonUtility.FromJson<OccluderFile>(ta.text);
            if (f != null) for (int i = 0; i < f.pages; i++) SpriteSheet.Unload(f.texture + i);
            Resources.UnloadAsset(ta);
        }
    }

    /// <summary>
    /// Thins the occluder pieces the local hero stands behind so the player never loses the hero (whole piece, the ground under it is identical).
    /// 13/12/2026 (ChatGPT in-game review: a piece faded while the hero was clearly beside it): the fade fires only when the DRAWN part of the piece
    /// (coarse coverage mask from Tools/build-sunshore-beach-occluders.py, 'mask') covers the hero's drawn box (scaled by MapUnitScale), not
    /// anywhere in the piece's bounding rect; alpha 0.45, fade in ~0.12 s, back ~0.17 s. Pieces without a mask (older data) use the rect test.
    /// </summary>
    public sealed class PaintedOccluderFade : MonoBehaviour
    {
        sealed class Entry { public SpriteRenderer Sr; public Rect R; public float Key; public float Alpha = 1f; public string Mask; public int Mw, Mh; public float Cell; }

        const float FadedAlpha = 0.45f, FadeInSec = 0.12f, FadeOutSec = 0.17f;
        const float HeroHalfW = 6f, HeroH = 26f, HeroFootSkip = 2f; // drawn hero body round the feet at unit scale 1, world units (1 tile = 16)
        const float MinCoverShare = 0.08f; // share of the hero box that drawn piece cells must cover
        readonly List<Entry> entries = new List<Entry>();

        public void Add(SpriteRenderer sr, Rect r, float key) { Add(sr, r, key, null, 0, 0f); }

        public void Add(SpriteRenderer sr, Rect r, float key, string mask, int mw, float cell)
        {
            var e = new Entry { Sr = sr, R = r, Key = key };
            if (!string.IsNullOrEmpty(mask) && mw > 0 && cell > 0f) { e.Mask = mask; e.Mw = mw; e.Mh = mask.Length / mw; e.Cell = cell; }
            entries.Add(e);
        }

        /// <summary>Share of the box covered by drawn cells of the piece (cell grid, rows top-down from R.yMax).</summary>
        static float Cover(Entry e, Rect box)
        {
            if (e.Mask == null) return e.R.Overlaps(box) ? 1f : 0f;
            float x0 = Mathf.Max(box.xMin, e.R.xMin), x1 = Mathf.Min(box.xMax, e.R.xMax), y0 = Mathf.Max(box.yMin, e.R.yMin), y1 = Mathf.Min(box.yMax, e.R.yMax);
            if (x1 <= x0 || y1 <= y0) return 0f;
            int c0 = Mathf.Clamp((int)((x0 - e.R.xMin) / e.Cell), 0, e.Mw - 1), c1 = Mathf.Clamp((int)((x1 - e.R.xMin) / e.Cell), 0, e.Mw - 1);
            int r0 = Mathf.Clamp((int)((e.R.yMax - y1) / e.Cell), 0, e.Mh - 1), r1 = Mathf.Clamp((int)((e.R.yMax - y0) / e.Cell), 0, e.Mh - 1);
            int on = 0;
            for (int r = r0; r <= r1; r++)
                for (int c = c0; c <= c1; c++)
                    if (e.Mask[r * e.Mw + c] == '1') on++;
            float area = on * e.Cell * e.Cell, boxArea = Mathf.Max(1f, box.width * box.height);
            return area / boxArea;
        }

        /// <summary>16/12/2026, user: "cây che nhân vật nha chứ ko cho mờ như hiện tại": painted pieces now simply cover the hero behind them
        /// (sort key unchanged), no thinning. Kept behind this switch only for an A/B.</summary>
        public static bool Enabled = false;

        void Update()
        {
            if (!Enabled) return;
            HeroController hero = LocalPlayer.Hero;
            Vector2 feet = hero != null ? hero.Position : new Vector2(-9999f, -9999f);
            float k = MapUnitScale.Current;
            var box = new Rect(feet.x - HeroHalfW * k, feet.y + HeroFootSkip * k, HeroHalfW * 2f * k, (HeroH - HeroFootSkip) * k);
            float dt = Time.deltaTime;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                bool behind = feet.y > e.Key && e.R.Overlaps(box) && Cover(e, box) >= MinCoverShare;
                float target = behind ? FadedAlpha : 1f;
                if (Mathf.Approximately(e.Alpha, target)) continue;
                float speed = (1f - FadedAlpha) / (behind ? FadeInSec : FadeOutSec);
                e.Alpha = Mathf.MoveTowards(e.Alpha, target, speed * dt);
                if (e.Sr != null) e.Sr.color = new Color(1f, 1f, 1f, e.Alpha);
            }
        }
    }
}
