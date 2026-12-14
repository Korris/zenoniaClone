using System;
using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Higher-resolution repaints laid over parts of a painted ground (13/12/2026, Sunshore "High Resolution Repaint V1" pilot, ChatGPT: the
    /// 40 px / tile ground is magnified x1.8 at 900p while sprites are only ~x1.1, so the ground looked soft / jagged next to them; a region is
    /// repainted at 80 px / tile instead). Each patch is one texture (<= 2048 px, Android limit) drawn over the ground chunks at a tile rect,
    /// just above the ground (GroundOrder + 1) and under every flat decor, shadow, prop and unit. Render only: collision stays in the rows.
    /// Data: Resources JSON named by TileMapBase.GroundPatchData, e.g. {"patches":[{"texture":"Sprites/village/tiles/x","x":96.4,"y":13,"w":19.2,"h":12.8}]}
    /// with x / y = the patch's top-left corner in tiles (y counted down from the top row, like the rows) and w / h its size in tiles.
    /// </summary>
    public static class GroundPatches
    {
        [Serializable] class Patch { public string texture; public float x, y, w, h; }
        [Serializable] class PatchFile { public Patch[] patches; }

        static PatchFile Read(IGameMap map)
        {
            var tm = map as TileMapBase;
            if (tm == null || string.IsNullOrEmpty(tm.GroundPatchData)) return null;
            TextAsset ta = Resources.Load<TextAsset>(tm.GroundPatchData);
            if (ta == null) { Debug.LogWarning("[ZenoniaProto] Missing ground patch data Resources/" + tm.GroundPatchData + ".json"); return null; }
            try { return JsonUtility.FromJson<PatchFile>(ta.text); }
            catch (Exception e) { Debug.LogWarning("[ZenoniaProto] Bad ground patch data " + tm.GroundPatchData + ": " + e.Message); return null; }
        }

        /// <summary>Called by WorldBuilder.BuildGround after the chunks (2D painted ground only).</summary>
        public static void Build(Transform parent, IGameMap map)
        {
            PatchFile f = Read(map);
            if (f == null || f.patches == null) return;
            float t = GameConfig.TileUnits;
            foreach (Patch p in f.patches)
            {
                Texture2D tex = SpriteSheet.TryLoad(p.texture);
                if (tex == null || p.w <= 0 || p.h <= 0) { Debug.LogWarning("[ZenoniaProto] Missing ground patch texture " + p.texture); continue; }
                // pixels per unit from the patch's tile width; the art is authored at exactly w x h tiles so the height matches too
                Sprite sprite = Sprite.Create(tex, new Rect(0, 0, tex.width, tex.height), Vector2.zero, tex.width / (p.w * t), 0, SpriteMeshType.FullRect);
                SpriteRenderer sr = ProceduralSprites.Child(parent, "GroundPatch_" + System.IO.Path.GetFileName(p.texture), sprite);
                sr.sortingOrder = GameConfig.GroundOrder + 1;
                View25DLighting.ApplyGround(sr);
                sr.transform.position = new Vector3(p.x * t, GameConfig.MapH - (p.y + p.h) * t, 0f);
            }
        }

        /// <summary>Frees the patch textures of a map that is no longer shown (WorldBuilder.UnloadGround).</summary>
        public static void Unload(IGameMap map)
        {
            PatchFile f = Read(map);
            if (f == null || f.patches == null) return;
            foreach (Patch p in f.patches) SpriteSheet.Unload(p.texture);
        }
    }
}
