using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Ragnarok-style cast bar over the local hero's head (user 19/12/2026: "khi cast có 1 cái ống loading chạy, chạy hết thì mới ấn skill
    /// khác"): it fills while the after-cast delay (SkillDef.AfterCastMs) runs; when full, skills can be cast again. The hero may walk / attack
    /// meanwhile. Frame = the paper overhead bar art monsters use (PaperPiece.OverheadNormal), fill = a tinted quad in its groove. Local hero only.
    /// </summary>
    public partial class HeroController
    {
        const float CastBarWidth = 15f, CastBarY = 27f;
        // Groove of the cut frame: x 26..247 of 273, 29 px high (same art as Monster.RenderPaperBar)
        const float CastBarX0 = 26f / 273f, CastBarSpan = 221f / 273f, CastBarFillH = 29f / 273f;
        static readonly Color CastBarFill = new Color(0.98f, 0.82f, 0.3f);
        SpriteRenderer castBarBack, castBarFill;

        void UpdateCastBar()
        {
            if (view == null || this != LocalPlayer.Hero || !NetMode.RendersFx) return;
            float left = 0f, total = 0f;
            bool show = !dead && AfterCastDelay(out left, out total) && total > 0f;
            if (!show) { if (castBarBack != null) castBarBack.enabled = castBarFill.enabled = false; return; }
            if (castBarBack == null) BuildCastBar();
            float w = CastBarWidth, progress = Mathf.Clamp01(1f - left / total);
            castBarBack.enabled = castBarFill.enabled = true;
            castBarBack.transform.localPosition = new Vector3(-w * 0.5f, CastBarY, 0f);
            castBarFill.transform.localPosition = new Vector3(-w * 0.5f + w * CastBarX0, CastBarY, 0f);
            castBarFill.transform.localScale = new Vector3(w * CastBarSpan * progress, w * CastBarFillH, 1f);
            int order = GameConfig.OrderBase(y) + 20;
            castBarBack.sortingOrder = order;
            castBarFill.sortingOrder = order + 1;
        }

        void BuildCastBar()
        {
            string path = "Sprites/ui/paper/" + PaperPiece.OverheadNormal;
            Texture2D tex = SpriteSheet.TryLoad(path);
            float w = CastBarWidth;
            castBarBack = ProceduralSprites.Child(transform, "CastBarBack", tex != null ? SpriteSheet.Whole(path, tex.width, new Vector2(0f, 0.5f)) : ProceduralSprites.White(true));
            castBarBack.transform.localScale = tex != null ? new Vector3(w, w, 1f) : new Vector3(w, w * CastBarFillH * 1.6f, 1f); // art: 1 unit wide sprite
            if (tex == null) castBarBack.color = new Color(0f, 0f, 0f, 0.7f);                                                    // art missing: dark quad
            castBarFill = ProceduralSprites.Child(transform, "CastBarFill", ProceduralSprites.White(true));
            castBarFill.color = CastBarFill;
        }
    }
}
