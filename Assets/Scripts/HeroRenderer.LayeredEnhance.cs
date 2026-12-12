using UnityEngine;

namespace ZenoniaProto
{
    /// <summary>
    /// Enhance effect (+7..+15 glow, particles, swing trail: HeldEnhanceFx) on the layered hero's weapon and offhand. Until 09/12/2026 only the
    /// paper-doll path drew it (HeroRenderer.ApplyPart), so every layered skin (trickster-baked, greatsword, RO Fantasy) showed no enhance look.
    /// The item's band and glow colour come from the paper-doll parts (SetEquipmentGear fills them on every path). Each held renderer (back /
    /// front) gets its own effect; the one without a sprite this frame hides. Other players' heroes get the light particle budget (Own = false).
    /// </summary>
    public partial class HeroRenderer
    {
        readonly HeldEnhanceFx[] layeredFx = new HeldEnhanceFx[4];                          // weapon back, weapon front, offhand back, offhand front
        readonly OverlayEntry[] layeredGlow = { new OverlayEntry(), new OverlayEntry() };     // carries the manifest glow colour into the bake

        void DrawLayeredEnhance(int orderBase, float alpha)
        {
            bool on = HeldEnhanceFx.Enabled && !HideHeldGear && !SkillHidesWeapon;
            bool own = LocalPlayer.Hero == null || LocalPlayer.Hero.View == this; // previews (no local hero yet) draw the full look
            for (int part = 0; part < 2; part++)
            {
                string glow = null;
                int band = on ? LayeredBand(part, out glow) : 0;
                if (band <= 0) glow = null;
                layeredGlow[part].glow = glow;
                for (int side = 0; side < 2; side++)
                {
                    bool behind = side == 0;
                    SpriteRenderer sr = layered.HeldRenderer(part, behind);
                    HeldEnhanceFx fx = layeredFx[part * 2 + side];
                    if (band <= 0 || sr == null || sr.sprite == null) { if (fx != null) fx.Hide(); continue; }
                    if (fx == null) fx = layeredFx[part * 2 + side] = new HeldEnhanceFx(sr, transform, part == 0 ? 1f : 0.5f, 1f, false, layered.Set.Ppu);
                    fx.Own = own;
                    fx.SetMirror(sr.flipX);
                    fx.Draw(null, layeredGlow[part], band, sr.sortingOrder, orderBase + HeroLayeredView.EnhanceTopOrder, behind, alpha, sr.sprite, motion);
                }
            }
        }

        /// <summary>Visual band (0 = none) and manifest glow (null = taken from the art) of the worn weapon (part 0) or offhand (part 1).</summary>
        int LayeredBand(int part, out string glow)
        {
            glow = null;
            foreach (Part p in parts)
            {
                if (p.Spec.IsOffhand != (part == 1) || p.Empty || !p.Enhanced) continue;
                OverlayEntry[] manifest = gear != null ? gear.Manifest(p.Spec.Id) : null;
                if (manifest != null && p.Tier < manifest.Length) glow = manifest[p.Tier].glow;
                return p.Band;
            }
            return 0;
        }
    }
}
