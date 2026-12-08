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
        [Serializable] class Piece { public int p, ax, ay, w, h, mx, my, tx, ty, by; }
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
                Sprite s = Sprite.Create(tex, new Rect(p.ax, tex.height - p.ay - p.h, p.w, p.h), Vector2.zero, ppu, 0, SpriteMeshType.FullRect);
                SpriteRenderer sr = ProceduralSprites.Child(root, "Occ_" + p.tx + "_" + p.by, s);
                float x = p.mx / ppu, y = GameConfig.MapH - (p.my + p.h) / ppu;
                sr.transform.position = new Vector3(x, y, 0f);
                float key = GameConfig.MapH - (p.by + 1 - KeyAboveBase) * GameConfig.TileUnits;
                sr.sortingOrder = GameConfig.OrderBase(key) + GameConfig.OrderStride - 1; // over every unit whose feet are on or north of the sort line
                fade.Add(sr, new Rect(x, y, p.w / ppu, p.h / ppu), key);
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

    /// <summary>Thins the occluder pieces the local hero stands behind so the player never loses the hero (whole piece, the ground under it is identical).</summary>
    public sealed class PaintedOccluderFade : MonoBehaviour
    {
        sealed class Entry { public SpriteRenderer Sr; public Rect R; public float Key; public float Alpha = 1f; }

        const float FadedAlpha = 0.5f, FadePerSec = 1f / 0.2f;
        const float HeroHalfW = 7f, HeroH = 30f; // drawn hero box round the feet, world units (1 tile = 16)
        readonly List<Entry> entries = new List<Entry>();

        public void Add(SpriteRenderer sr, Rect r, float key) { entries.Add(new Entry { Sr = sr, R = r, Key = key }); }

        void Update()
        {
            HeroController hero = LocalPlayer.Hero;
            Vector2 feet = hero != null ? hero.Position : new Vector2(-9999f, -9999f);
            var box = new Rect(feet.x - HeroHalfW, feet.y, HeroHalfW * 2f, HeroH);
            float step = FadePerSec * Time.deltaTime;
            for (int i = 0; i < entries.Count; i++)
            {
                Entry e = entries[i];
                float target = feet.y > e.Key && e.R.Overlaps(box) ? FadedAlpha : 1f;
                if (Mathf.Approximately(e.Alpha, target)) continue;
                e.Alpha = Mathf.MoveTowards(e.Alpha, target, step);
                if (e.Sr != null) e.Sr.color = new Color(1f, 1f, 1f, e.Alpha);
            }
        }
    }
}
