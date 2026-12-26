using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Test-only still Battlemage cat for `--astral-buddy cat-light,cat-dark` (22/12/2026, user: "2 con mèo 1 cái màu nhạt và 1 cái màu đậm
    /// bỏ vào game cho tui thử xem cái nào sẽ hợp hơn"): the idle-down cell of a ChatGPT 3x3 cat sheet in Resources/Sprites/astral-kin/compare/
    /// (keyed by Tools/astral-cat-battlemage-sheet-cut.py), drawn with the AstralCat ink material at the same on-screen height as the playing cat
    /// (same formula as AstralCatBattlemage.Cut: standing height in sheet px maps to FigureHeight).
    /// </summary>
    static class AstralCatCompareStill
    {
        const float FigureHeight = 405f; // AstralCatBattlemage.FigureHeight

        // idle-down cell measured on the 1254 px sheets: box (x0, y0, x1, y1, top-left origin) = own figure + 4 px, foot x, sole y
        static bool Lookup(string name, out int[] box, out int footX, out int sole)
        {
            footX = 225; sole = 360;
            switch (name)
            {
                case "cat-light": box = new[] { 87, 7, 390, 365 }; return true;  // cat-design-stride-3x3-r1.png (hue ~311°)
                // anime sheet the user picked (user-pick-image2-chatgpt.png) since 22/12/2026, so the 6-hero row shows the installed cat;
                // the dark cartoon still it replaced: plans/reports/f7-cat-rabbit-style/anime/compare-cat-dark-cartoon-backup.png
                case "cat-dark": box = new[] { 79, 8, 394, 392 }; footX = 229; sole = 387; return true;
                default: box = null; return false;
            }
        }

        public static bool Show(SpriteRenderer body, float ppu, string name)
        {
            if (!Lookup(name, out int[] box, out int footX, out int sole)) return false;
            var sheet = Resources.Load<Texture2D>("Sprites/astral-kin/compare/" + name);
            if (sheet == null) return false;
            float k = sheet.width / 1254f;
            float x0 = Mathf.Max(0, box[0] - 4), y0 = Mathf.Max(0, box[1] - 4);
            float w = Mathf.Min(1254, box[2] + 4) - x0, h = Mathf.Min(1254, box[3] + 4) - y0;
            float stand = sole - (box[1] + 4); // ear / crystal top -> sole
            var rect = new Rect(x0 * k, sheet.height - (y0 + h) * k, w * k, h * k);
            var pivot = new Vector2((footX - x0) / w, (y0 + h - sole) / h);
            // the playing cat stands FigureHeight / ppu world units tall (ppu * k * ActionHeight / FigureHeight); same here with this sheet's stand
            Sprite art = Sprite.Create(sheet, rect, pivot, ppu * k * stand / FigureHeight, 0, SpriteMeshType.FullRect);
            body.sprite = art;
            var shader = Resources.Load<Shader>("Shaders/AstralCat");
            if (shader != null && shader.isSupported)
            {
                var mat = new Material(shader);
                body.sharedMaterial = mat;
                float tw = art.texture.width, th = art.texture.height;
                Rect r = art.rect;
                mat.SetVector("_Frame", new Vector4(r.xMin / tw, r.yMin / th, r.xMax / tw, r.yMax / th));
                mat.SetVector("_InkPad", new Vector4(0, 0, 400 * art.pixelsPerUnit / (ppu * th), .5f));
            }
            return true;
        }
    }
}
